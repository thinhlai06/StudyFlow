from datetime import UTC, datetime
from unicodedata import normalize

from app.modules.reports.application.catalog import CampusCatalog


def test_feed_normalization_and_vietnam_day_boundaries():
    from app.modules.reports.domain.feed import FeedQuery

    query = FeedQuery.parse(
        {
            "q": normalize("NFD", " ĐỒNG_hồ% đồng "),
            "dateFrom": "2026-02-28",
            "dateTo": "2026-02-28",
        },
        CampusCatalog((), ()),
    )
    assert query.terms == ("dong", "ho")
    assert query.start == datetime(2026, 2, 27, 17, tzinfo=UTC)
    assert query.end == datetime(2026, 2, 28, 17, tzinfo=UTC)


def test_feed_snippet_follows_a_long_decomposed_prefix():
    from app.modules.reports.domain.feed import snippet

    description = normalize("NFD", "Ở gần " * 90 + "bàn đọc tầng hai")
    match = snippet("Ví da", description, ("vi", "doc", "fnd"))
    assert "bàn đọc" in normalize("NFC", match) and len(match) <= 160
    assert snippet("Bàn đọc", description, ("doc",)) is None
    assert snippet("Ví da", description, ("fnd",)) is None
    assert snippet("Ví da", description, ()) is None
