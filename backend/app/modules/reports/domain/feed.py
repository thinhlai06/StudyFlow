import re
from dataclasses import dataclass
from datetime import UTC, datetime, timedelta, timezone
from unicodedata import normalize

from app.modules.platform.ports import (
    DomainError,
    normalize_vietnamese_ascii,
    tokenize_vietnamese,
)

VIETNAM = timezone(timedelta(hours=7))


def invalid_filter():
    return DomainError("Vui lòng kiểm tra lại bộ lọc.", code="INVALID_FILTER")


def boundary(day: str | None, *, until=False) -> datetime | None:
    if day is None:
        return None
    if not re.fullmatch(r"[0-9]{4}-[0-9]{2}-[0-9]{2}", day):
        raise invalid_filter()
    try:
        local = datetime.fromisoformat(day).replace(tzinfo=VIETNAM)
        return local.astimezone(UTC) + timedelta(days=int(until))
    except (ValueError, OverflowError):
        raise invalid_filter() from None


@dataclass(frozen=True)
class FeedQuery:
    page: int
    size: int
    terms: tuple[str, ...]
    kind: str | None
    category: str | None
    zone: str | None
    start: datetime | None
    end: datetime | None
    statuses: tuple[str, ...]

    @classmethod
    def parse(cls, params, catalog):
        page, size = params.get("page", "1"), params.get("pageSize", "20")
        q = params.get("q", "")
        kind = params.get("type")
        category = params.get("categoryCode")
        zone = params.get("zoneCode")
        start = boundary(params.get("dateFrom"))
        end = boundary(params.get("dateTo"), until=True)
        resolved = params.get("includeResolved", "false")
        if (
            not re.fullmatch("[0-9]{1,19}", page)
            or not re.fullmatch("[0-9]{1,2}", size)
            or not 1 <= int(size) <= 50
            or int(page) < 1
            or (int(page) - 1) * int(size) > 2**63 - 1
            or len(q) > 120
            or kind not in (None, "LOST", "FOUND")
            or (category is not None and not catalog.get_category(category))
            or (zone is not None and not any(z.code == zone for z in catalog.zones))
            or (start and end and start >= end)
            or resolved not in ("true", "false")
        ):
            raise invalid_filter()
        statuses = ("OPEN", "UNDER_VERIFICATION")
        if resolved == "true":
            statuses += ("AWAITING_HANDOVER", "RESOLVED")
        tokens = tokenize_vietnamese(normalize_vietnamese_ascii(q))
        return cls(
            int(page),
            int(size),
            tuple(dict.fromkeys(tokens)),
            kind,
            category,
            zone,
            start,
            end,
            statuses,
        )


def snippet(title: str, description: str, terms: tuple[str, ...]) -> str | None:
    if not terms or not description:
        return None
    heading = normalize_vietnamese_ascii(title)
    original = normalize("NFC", description)
    body = normalize_vietnamese_ascii(original)
    for word in terms:
        if word not in heading and (index := body.find(word)) >= 0:
            start = max(0, min(index - 32, len(original) - 160))
            return original[start : start + 160].strip()
    return None
