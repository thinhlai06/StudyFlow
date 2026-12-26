import itertools
from collections import Counter
from datetime import UTC, datetime, timedelta

from app.modules.platform.ports import (
    ConflictError,
    DomainError,
    ForbiddenError,
    normalize_vietnamese_ascii,
    tokenize_vietnamese,
)

from .found import check_public, found_fields


class InvalidReport(DomainError):
    status = 422

    def __init__(self):
        super().__init__(
            "Vui lòng kiểm tra lại thông tin báo cáo.", code="INVALID_REPORT"
        )


class LimitReached(DomainError):
    status = 429

    def __init__(self, code: str, wait: int = 0):
        super().__init__("Đã đến giới hạn đăng tin hoặc tải ảnh.", code=code)
        self.wait = wait


def validate_time(value: datetime, now: datetime) -> None:
    if value.tzinfo is None or not now - timedelta(
        days=365
    ) <= value <= now + timedelta(minutes=15):
        raise InvalidReport()


def check_edit(row, actor):
    if row["reporter_id"] != actor:
        raise ForbiddenError("Bạn không phải chủ tin.", code="NOT_OWNER")
    if row["status"] != "OPEN":
        raise ConflictError("Tin đã khóa chỉnh sửa.", code="REPORT_LOCKED")


def check_count(n):
    if n > 3:
        raise DomainError("Mỗi tin có tối đa ba ảnh.", code="TOO_MANY_IMAGES")


def public_fields(data, catalog, features, now, previous=None):
    old = previous or {}
    title = data.get("title", old.get("title"))
    category = data.get("categoryCode", old.get("category_code"))
    zone = data.get("zoneCode", old.get("zone_code"))
    desc = data.get("publicDescription", old.get("public_description", ""))
    proof = data.get("privateProofNote", old.get("private_proof_note"))
    if not isinstance(title, str) or not 5 <= len(title.strip()) <= 160:
        raise InvalidReport()
    if (
        not isinstance(desc, str)
        or len(desc) > 2000
        or (proof is not None and (not isinstance(proof, str) or len(proof) > 1000))
    ):
        raise InvalidReport()
    if any("\x00" in s for s in (title, desc, proof or "")):
        raise InvalidReport()
    zones = {z.code: z.name for z in catalog.zones}
    if (
        not isinstance(category, str)
        or not catalog.get_category(category)
        or zone is not None
        and (not isinstance(zone, str) or zone not in zones)
    ):
        raise InvalidReport()
    occurred = old.get("occurred_at")
    if "occurredAt" in data or previous is None:
        try:
            occurred = datetime.fromisoformat(data.get("occurredAt"))
        except (TypeError, ValueError):
            raise InvalidReport() from None
        validate_time(occurred, now)
    title = title.strip()
    name = zones.get(zone)
    kind = old.get("type", data.get("type", "LOST"))
    if kind == "FOUND":
        check_public(title, desc)
        extra = found_fields(data, old, catalog.get_category(category))
    else:
        if any(
            data.get(field) is not None
            for field in (
                "maskedIdentifier",
                "secretVerificationNote",
                "handoverMode",
                "deskName",
                "deskLockerDetail",
                "finderContactInfo",
                "preferredMeetupNote",
                "hintLostReportId",
            )
        ):
            raise InvalidReport()
        extra = dict.fromkeys(
            (
                "masked_identifier",
                "secret_verification_note",
                "handover_mode",
                "desk_name",
                "desk_locker_detail",
                "finder_contact_info",
                "preferred_meetup_note",
            )
        )
        extra["blur_public_photo"] = False
    mask = extra["masked_identifier"]
    return {
        **extra,
        "type": kind,
        "title": title,
        "category_code": category,
        "zone_code": zone,
        "private_proof_note": proof,
        "public_description": desc,
        "occurred_at": occurred.astimezone(UTC),
        "search_text_ascii": normalize_vietnamese_ascii(
            " ".join(filter(None, [title, desc, mask, name]))
        ),
        "text_term_counts": features.extract_term_counts(title, desc, mask, name),
    }


class PublicText:
    def extract_term_counts(
        self, title, public_description, masked_identifier, zone_name
    ):
        words = tokenize_vietnamese(
            " ".join(
                filter(None, [title, public_description, masked_identifier, zone_name])
            )
        )
        counts = Counter(words)
        counts.update(a + " " + b for a, b in itertools.pairwise(words))
        joined = " ".join(words)
        counts.update("char:" + joined[i : i + 3] for i in range(len(joined) - 2))
        return dict(counts)
