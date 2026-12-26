from datetime import UTC, datetime
from io import BytesIO
from uuid import uuid4

import pytest
from PIL import Image
from sqlalchemy import text

ROOT = "/api/v1/reports"
BELL = "/api/v1/notifications"
DESK = {
    "handoverMode": "DROPPED_AT_DESK",
    "deskName": "Quầy A",
    "deskLockerDetail": "Tuxanh",
}
HELD = {
    "handoverMode": "HELD_BY_FINDER",
    "finderContactInfo": "LienHeRieng",
    "preferredMeetupNote": "Gặp sáng",
}
SECRET = "DauHieuRieng"
CARDS = "DOCUMENTS_CARDS"


def fields(**changes):
    return {
        "type": "FOUND",
        "title": "Thẻ tên An Nguyễn",
        "categoryCode": CARDS,
        "zoneCode": "LIBRARY",
        "occurredAt": datetime.now(UTC).isoformat(),
        **DESK,
        **changes,
    }


def photo():
    stream = BytesIO()
    Image.new("RGB", (720, 360), "red").save(stream, "PNG")
    return ("images", ("item.png", stream.getvalue(), "image/png"))


def create(client, data=None, n=0):
    result = client.post(
        ROOT, data=fields() if data is None else data, files=[photo() for _ in range(n)]
    )
    assert result.status_code == 201
    return result.json()


def make_lost(client):
    data = fields(type="LOST")
    for key in DESK:
        del data[key]
    return create(client, data)["id"]


@pytest.mark.parametrize("category", ["ELECTRONICS", "WALLET_MONEY", CARDS])
def test_found_private_variants(clients, category):
    owner, other, guest = clients
    item = create(
        owner,
        fields(
            categoryCode=category,
            blurPublicPhoto="false",
            secretVerificationNote=SECRET,
        ),
        1,
    )
    assert item["caseCode"].startswith("FND-") and len(item["caseCode"]) >= 8
    assert item["ownerDetails"]["blurPublicPhoto"] is True
    assert item["ownerDetails"]["deskLockerDetail"] == "Tuxanh"
    path = ROOT + "/" + item["id"]
    image = item["images"][0]
    assert image["isBlurred"]
    endpoint = path + "/images/" + image["id"] + "/url?variant="
    for client in (other, guest):
        public = client.get(path)
        assert public.status_code == 200
        for value in [
            "ownerDetails",
            "Quầy A",
            "Tuxanh",
            SECRET,
            "secretVerificationNote",
            "finderContactInfo",
            "deskName",
        ]:
            assert value not in public.text
        reply = client.get(endpoint + "public").json()
        assert reply["expiresInSeconds"] == 900
        for url in (reply["url"], public.json()["images"][0]["previewUrl"]):
            response = client.get(url)
            assert response.headers["cache-control"] == "public, max-age=600"
            assert Image.open(BytesIO(response.content)).size == (400, 200)
    assert guest.get(endpoint + "orig").status_code == 401
    assert other.get(endpoint + "orig").status_code == 403
    uid = other.get("/api/v1/auth/me").json()["id"]
    with owner.app.state.engine.begin() as db:
        db.execute(
            text("UPDATE users SET role='MODERATOR' WHERE id=:uid"), {"uid": uid}
        )
    for viewer in (owner, other):
        link = viewer.get(endpoint + "orig")
        assert link.status_code == 200 and link.json()["expiresInSeconds"] == 300
        assert link.headers["cache-control"] == "private, no-store"
        raw = viewer.get(link.json()["url"])
        assert raw.headers["cache-control"] == "private, no-store"
        assert Image.open(BytesIO(raw.content)).size == (720, 360)
    assert (
        owner.post(path + "/close", json={"resolution": "RESOLVED"}).status_code == 409
    )
    assert owner.post(path + "/close").json()["status"] == "CLOSED"
    assert guest.get(endpoint + "public").status_code == 404


def test_found_ordinary_default_and_opt_out(clients):
    owner, _, guest = clients
    for code in [
        "KEYS",
        "BAGS_BACKPACKS",
        "BOOKS_STATIONERY",
        "CLOTHING_ACCESSORIES",
        "OTHER",
    ]:
        item = create(owner, fields(categoryCode=code), 1)
        assert item["images"][0]["isBlurred"]
        path = ROOT + "/" + item["id"]
        updated = owner.patch(path, json={"blurPublicPhoto": False}).json()
        assert not updated["images"][0]["isBlurred"]
        url = path + "/images/" + updated["images"][0]["id"] + "/url?variant=public"
        assert (
            Image.open(BytesIO(guest.get(guest.get(url).json()["url"]).content)).width
            == 720
        )
        assert owner.patch(path, json={"categoryCode": CARDS}).json()["images"][0][
            "isBlurred"
        ]
        assert (
            Image.open(BytesIO(guest.get(guest.get(url).json()["url"]).content)).width
            == 400
        )


def test_found_card_and_custody(clients):
    owner, _, guest = clients
    for bad in [
        {"maskedIdentifier": "22520044"},
        {"categoryCode": "KEYS", "maskedIdentifier": "***44"},
        {"title": "Thẻ 01234567"},
        {"publicDescription": "012345678912"},
    ]:
        assert owner.post(ROOT, data=fields(**bad)).status_code == 422
    item = create(
        owner, fields(maskedIdentifier="***044", **HELD, secretVerificationNote=SECRET)
    )
    assert item["ownerDetails"]["deskName"] is None
    path = ROOT + "/" + item["id"]
    public = guest.get(path)
    assert (
        public.json()["maskedIdentifier"] == "***044"
        and public.json()["title"] == "Thẻ tên An Nguyễn"
    )
    assert "LienHeRieng" not in public.text and SECRET not in public.text
    with owner.app.state.engine.connect() as db:
        record = db.execute(
            text("SELECT search_text_ascii,text_term_counts FROM reports WHERE id=:id"),
            {"id": item["id"]},
        ).one()
        assert "044" in record[0]
        for value in ("dauhieurieng", "lienherieng", "tuxanh"):
            assert value not in str(record).lower()
    for change in [
        {"maskedIdentifier": "****12345"},
        {"secretVerificationNote": "short"},
        {"blurPublicPhoto": "false"},
        {"title": "Thẻ 01234567"},
    ]:
        assert owner.patch(path, json=change).status_code == 422
    changed = owner.patch(
        path, json={**DESK, "categoryCode": "KEYS", "secretVerificationNote": None}
    ).json()
    assert (
        changed["maskedIdentifier"] is None
        and changed["ownerDetails"]["finderContactInfo"] is None
    )
    assert changed["ownerDetails"]["preferredMeetupNote"] is None


def test_found_required_fields_and_upload_limit(clients):
    owner, _, _ = clients
    for key in (
        "handoverMode",
        "deskName",
        "finderContactInfo",
        "secretVerificationNote",
    ):
        data = (
            fields(**HELD, secretVerificationNote=SECRET)
            if key in HELD or key == "secretVerificationNote"
            else fields()
        )
        del data[key]
        response = owner.post(ROOT, data=data)
        assert response.status_code in (
            (400, 422) if key == "secretVerificationNote" else (400,)
        )
        assert "application/problem+json" in response.headers["content-type"]
    report = create(owner, fields(categoryCode="KEYS", blurPublicPhoto="false"), 2)
    assert not report["images"][0]["isBlurred"]
    url = ROOT + "/" + report["id"] + "/images"
    for _ in range(18):
        latest = owner.post(url, files=[photo()])
        assert latest.status_code == 200
        assert (
            owner.delete(url + "/" + latest.json()["images"][-1]["id"]).status_code
            == 200
        )
    assert owner.post(url, files=[photo()]).status_code == 429


def test_found_locked_and_cleanup(clients, monkeypatch):
    owner, other, _ = clients
    item = create(owner, n=1)
    path = ROOT + "/" + item["id"]
    image = path + "/images/" + item["images"][0]["id"]
    assert other.delete(image).status_code == 403
    for status in [
        "UNDER_VERIFICATION",
        "AWAITING_HANDOVER",
        "RESOLVED",
        "CLOSED",
        "REMOVED",
        "OPEN",
    ]:
        with owner.app.state.engine.begin() as db:
            db.execute(
                text("UPDATE reports SET status=:s WHERE id=:id"),
                {"s": status, "id": item["id"]},
            )
        if status == "OPEN":
            break
        assert owner.patch(path, json={"deskName": "Quầy mới"}).status_code == 409
        assert owner.post(path + "/images", files=[photo()]).status_code == 409
        assert owner.delete(image).status_code == 409
        assert owner.post(path + "/close").status_code == 409

    def fail(keys):
        raise OSError

    monkeypatch.setattr(owner.app.state.storage, "delete_objects", fail)
    assert owner.delete(image).status_code == 200
    with owner.app.state.engine.connect() as db:
        pending = db.execute(
            text(
                "SELECT r2_key,retry_count FROM storage_cleanup_queue WHERE r2_key LIKE :key"
            ),
            {"key": "reports/" + item["id"] + "/%"},
        ).all()
        assert {(key.split("/")[-1], n) for key, n in pending} == {
            ("orig.webp", 1),
            ("blur.webp", 1),
        }


def test_found_close_during_upload_rechecks_and_rolls_back(clients, monkeypatch):
    owner, _, _ = clients
    item = create(owner)
    state = owner.app.state
    put = state.storage.put_bytes

    def close_after_upload(key, *args):
        assert state.engine.pool.checkedout() == 0
        put(key, *args)
        if key.endswith("blur.webp"):
            with state.engine.begin() as db:
                db.execute(
                    text("UPDATE reports SET status='CLOSED' WHERE id=:id"),
                    {"id": item["id"]},
                )

    monkeypatch.setattr(state.storage, "put_bytes", close_after_upload)
    assert (
        owner.post(ROOT + "/" + item["id"] + "/images", files=[photo()]).status_code
        == 409
    )
    assert not list(state.storage.root.rglob("*.webp"))


@pytest.mark.parametrize("matching", [False, True])
def test_found_hint_is_private_and_atomic(clients, monkeypatch, matching):
    finder, owner, _ = clients
    if not matching:
        from app.modules.platform.events import DomainEventBus

        monkeypatch.setattr(owner.app.state, "events", DomainEventBus())
    lost = make_lost(owner)
    linked = fields(hintLostReportId=lost, secretVerificationNote=SECRET)
    assert owner.post(ROOT, data=linked).status_code == 403
    assert (
        finder.post(ROOT, data=fields(hintLostReportId=str(uuid4()))).status_code == 404
    )
    item = create(finder, linked)
    notices = owner.get(BELL).json()
    assert notices["unreadCount"] == (2 if matching else 1)
    assert finder.get(BELL).json()["unreadCount"] == 0
    (notice,) = [n for n in notices["items"] if n["type"] == "LOST_HINT_FOUND"]
    assert sum(n["type"] == "MATCH_FOUND" for n in notices["items"]) == int(matching)
    assert (
        notice["type"] == "LOST_HINT_FOUND"
        and notice["targetUrl"] == "/reports/" + item["id"]
    )
    assert SECRET not in str(notice) and "Tuxanh" not in str(notice)
    assert owner.post(ROOT, data=fields(hintLostReportId=item["id"])).status_code == 409
    assert owner.post(ROOT + "/" + lost + "/close").status_code == 200
    assert finder.post(ROOT, data=linked).status_code == 409
    second = make_lost(owner)
    state = finder.app.state
    with state.report_session() as service:
        notify = type(service.notifications).notify

        def fail(self, *args):
            notify(self, *args)
            raise RuntimeError("rollback")

        monkeypatch.setattr(type(service.notifications), "notify", fail)
    with pytest.raises(RuntimeError, match="rollback"):
        finder.post(ROOT, data=fields(hintLostReportId=second), files=[photo()])
    assert owner.get(BELL).json()["unreadCount"] == (3 if matching else 1)
    assert not list(state.storage.root.rglob("*.webp"))
    with state.engine.connect() as db:
        assert [
            str(x)
            for x in db.scalars(
                text(
                    "SELECT hint_lost_report_id FROM reports WHERE hint_lost_report_id IN (:a,:b)"
                ),
                {"a": lost, "b": second},
            )
        ] == [lost]


def test_found_detail_never_combines_an_old_public_policy_with_a_new_private_photo(
    clients,
):
    from sqlalchemy import event

    owner, _, guest = clients
    item = create(owner, fields(categoryCode="KEYS", blurPublicPhoto="false"))
    path = ROOT + "/" + item["id"]
    state = owner.app.state
    changed = False

    def publish_after_report_read(conn, cursor, statement, params, context, many):
        nonlocal changed
        if changed or "from reports" not in statement.lower():
            return
        changed = True
        with state.engine.begin() as db:
            db.execute(
                text("UPDATE reports SET blur_public_photo=true WHERE id=:id"),
                {"id": item["id"]},
            )
            db.execute(
                text("""
              INSERT INTO report_images(id, report_id, orig_r2_key, blur_r2_key, byte_size,created_at)
              VALUES (:image,:id,'private/orig.webp','private/blur.webp',200,now())
            """),
                {"image": uuid4(), "id": item["id"]},
            )

    event.listen(state.engine, "after_cursor_execute", publish_after_report_read)
    try:
        response = guest.get(path)
    finally:
        event.remove(state.engine, "after_cursor_execute", publish_after_report_read)
    assert changed and response.status_code == 200
    assert all(p["isBlurred"] for p in response.json()["images"])
    assert guest.get(path).json()["images"][0]["isBlurred"] is True
