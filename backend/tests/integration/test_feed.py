from datetime import UTC, datetime
from io import BytesIO
from uuid import uuid4

from PIL import Image
from sqlalchemy import text

ROOT = "/api/v1/reports"


def publish(client, title, *, lost=False, photos=0, **changes):
    data = {
        "type": "LOST" if lost else "FOUND",
        "categoryCode": "DOCUMENTS_CARDS",
        "title": title,
        "occurredAt": datetime.now(UTC).isoformat(),
        "zoneCode": "LIBRARY",
    }
    if lost:
        data.update(privateProofNote="DauHieuBiMat")
    else:
        data.update(
            handoverMode="DROPPED_AT_DESK",
            deskName="QuayRieng",
            secretVerificationNote="LoiNhanRieng",
            deskLockerDetail="TuRieng",
        )
    image = BytesIO()
    Image.new("RGB", (600, 300), "green").save(image, "PNG")
    files = [
        ("images", ("item.png", image.getvalue(), "image/png")) for _ in range(photos)
    ]
    result = client.post(ROOT, data={**data, **changes}, files=files)
    assert result.status_code == 201
    return result.json()


def feed(client, **params):
    result = client.get(ROOT, params=params)
    assert result.status_code == 200
    return result.json()


def test_feed_status_scope_order_total_even_on_empty_page(clients):
    owner, other, guest = clients
    tag = uuid4().hex[:10].translate(str.maketrans("0123456789", "ghijklmnop"))
    statuses = [
        "OPEN",
        "UNDER_VERIFICATION",
        "AWAITING_HANDOVER",
        "RESOLVED",
        "CLOSED",
        "REMOVED",
    ]
    ids = [publish(owner if i < 4 else other, f"Ví da {tag}")["id"] for i in range(6)]
    with owner.app.state.engine.begin() as db:
        for i, (ident, status) in enumerate(zip(ids, statuses, strict=True)):
            db.execute(
                text("UPDATE reports SET status=:s, created_at=:ts WHERE id=:id"),
                {
                    "s": status,
                    "ts": datetime(2025, 1, 1 if i < 2 else 2, tzinfo=UTC),
                    "id": ident,
                },
            )
    first = feed(guest, q=tag)
    assert [row["id"] for row in first["items"]] == sorted(ids[:2], reverse=True)
    assert first["meta"] == {
        "page": 1,
        "pageSize": 20,
        "totalItems": 2,
        "totalPages": 1,
    }
    filters = {"q": tag, "includeResolved": "true", "pageSize": 3}
    combined = feed(other, **filters)["items"] + feed(guest, page=2, **filters)["items"]
    assert [r["id"] for r in combined] == sorted(ids[2:4], reverse=True) + sorted(
        ids[:2], reverse=True
    )
    assert feed(guest, page=3, **filters) == {
        "items": [],
        "meta": {"page": 3, "pageSize": 3, "totalItems": 4, "totalPages": 2},
    }


def test_feed_search_public_only_after_edit_and_blurred_thumbnail(clients):
    owner, _, guest = clients
    desc = "Bên cạnh bàn đọc tầng hai"
    found = publish(
        owner,
        "Đồng hồ đen",
        publicDescription=desc,
        maskedIdentifier="***044",
        photos=2,
    )
    lost = publish(owner, "Ví da đen", lost=True, zoneCode="HALL_A1")
    code = found["caseCode"]
    assert feed(guest, q=code)["items"][0]["matchSnippet"] is None
    path = ROOT + "/" + found["id"]
    assert owner.patch(path, json={"title": "Đồng hồ xanh"}).status_code == 200
    with owner.app.state.engine.begin() as db:
        row = db.execute(
            text("""
            UPDATE reports SET status='UNDER_VERIFICATION' WHERE id=:id
            RETURNING search_text_ascii, text_term_counts
        """),
            {"id": found["id"]},
        ).one()
        assert row[0].endswith(code.lower()) and row[0].count(code.lower()) == 1
        assert "fnd" not in row[1]
    for term in ["dong ho", "ĐỒNG HỒ", "thu vien ***044", "xanh%_ho", "bàn đọc dong"]:
        (card,) = feed(guest, q=term + " " + code)["items"]
        assert card["matchSnippet"] == (desc if term.startswith("bàn") else None)
        assert (
            card["status"] == "UNDER_VERIFICATION"
            and card["maskedIdentifier"] == "***044"
        )
    assert card["thumbnail"]["id"] == found["images"][0]["id"]
    assert card["thumbnail"]["isBlurred"] is True
    assert Image.open(
        BytesIO(guest.get(card["thumbnail"]["previewUrl"]).content)
    ).size == (400, 200)
    for viewer in (owner, guest):
        for secret in ("LoiNhanRieng", "QuayRieng", "TuRieng", "DauHieuBiMat", "den"):
            assert feed(viewer, q=secret + " " + code)["items"] == []
        assert feed(viewer, q="DauHieuBiMat " + lost["caseCode"])["items"] == []
        (item,) = feed(viewer, q="vi da giang duong " + lost["caseCode"])["items"]
        assert item["thumbnail"] is None
        for value in (
            "claimCount",
            "secretVerificationNote",
            "privateProofNote",
            "reporterId",
            "ownerDetails",
            "publicDescription",
            "TuRieng",
            "DauHieuBiMat",
            "QuayRieng",
            "LoiNhanRieng",
        ):
            assert value not in str([item, *feed(viewer, q=code)["items"]])


def test_feed_intersection_and_midnight_edges(clients):
    owner, _, guest = clients
    tag = uuid4().hex[:10].translate(str.maketrans("0123456789", "ghijklmnop"))
    dates = [
        "2025-11-28T16:59:59.999999Z",
        "2025-11-28T17:00:00Z",
        "2025-11-29T16:59:59.999999Z",
        "2025-11-29T17:00:00Z",
    ]
    ids = [publish(owner, "Thẻ " + tag)["id"] for _ in dates]
    publish(owner, "Thẻ " + tag, lost=True)
    with owner.app.state.engine.begin() as db:
        for ident, date in zip(ids, dates, strict=True):
            db.execute(
                text("UPDATE reports SET occurred_at=:ts WHERE id=:id"),
                {"ts": date, "id": ident},
            )
    params = {
        "q": tag,
        "type": "FOUND",
        "categoryCode": "DOCUMENTS_CARDS",
        "zoneCode": "LIBRARY",
        "dateFrom": "2025-11-29",
        "dateTo": "2025-11-29",
    }
    assert {r["id"] for r in feed(guest, **params)["items"]} == set(ids[1:3])
    for change in ({"type": "LOST"}, {"zoneCode": "CANTEEN"}, {"categoryCode": "KEYS"}):
        assert feed(guest, **(params | change))["items"] == []


def test_feed_bad_parameters_return_400(clients):
    _, _, guest = clients
    for params in [
        {"dateFrom": "2025-02-01", "dateTo": "2025-01-31"},
        {"dateTo": "2025-02-29"},
        {"dateFrom": "20250301"},
        {"page": 0},
        {"pageSize": 51},
        {"pageSize": 0},
        {"page": "2.5"},
        {"type": "BAD"},
        {"includeResolved": "x"},
        {"categoryCode": "xyz"},
        {"zoneCode": "xyz"},
        {"q": "a" * 121},
        {"page": "9" * 40},
    ]:
        assert guest.get(ROOT, params=params).status_code == 400, params
