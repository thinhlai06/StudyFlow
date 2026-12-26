from concurrent.futures import ThreadPoolExecutor
from datetime import UTC, datetime, timedelta
from io import BytesIO
from secrets import token_hex
from uuid import UUID, uuid4

import pytest
from fastapi.testclient import TestClient
from PIL import Image
from sqlalchemy import text

from app.main import create_app
from app.modules.platform.ports import LostReportResolvedEvent, ReportPublishedEvent

ROOT = "/api/v1/reports"
ORIGIN = "http://localhost:8000"


def photo():
    data = BytesIO()
    Image.new("RGB", (80, 40), "blue").save(data, "PNG")
    return ("images", ("item.png", data.getvalue(), "image/png"))


@pytest.fixture
def clients(local_settings):
    settings = local_settings.model_copy(
        update={
            "allowed_origins": ORIGIN,
            "allowed_email_domains": "",
            "cookie_secure": False,
            "jwt_secret_key": None,
        }
    )
    app = create_app(settings)
    users = []

    def account():
        client = TestClient(app, base_url=ORIGIN, headers={"Origin": ORIGIN})
        email = f"{uuid4()}@example.test"
        response = client.post(
            "/api/v1/auth/register",
            json={
                "email": email,
                "password": token_hex(12),
                "fullName": "Hà Nguyễn",
            },
        )
        assert response.status_code == 201
        users.append(UUID(response.json()["id"]))
        client.headers.update({"X-CSRF-Token": client.cookies["csrf_token"]})
        return client

    try:
        yield account(), account(), TestClient(app, base_url=ORIGIN)
    finally:
        with app.state.engine.begin() as db:
            if db.scalar(text("SELECT to_regclass('reports')")):
                db.execute(
                    text("""
                    DELETE FROM storage_cleanup_queue WHERE split_part(r2_key,'/',2) IN (
                        SELECT id::text FROM reports WHERE reporter_id=ANY(:users))
                """),
                    {"users": users},
                )
                db.execute(
                    text("DELETE FROM reports WHERE reporter_id=ANY(:users)"),
                    {"users": users},
                )
            db.execute(text("DELETE FROM users WHERE id=ANY(:users)"), {"users": users})
        app.state.engine.dispose()


@pytest.fixture
def fields():
    return {
        "type": "LOST",
        "categoryCode": "KEYS",
        "title": "Chìa khóa đỏ",
        "publicDescription": "Có móc đeo",
        "zoneCode": "LIBRARY",
        "occurredAt": datetime.now(UTC).isoformat(),
        "privateProofNote": "SaoBiMat",
    }


def create(owner, fields, count=0):
    response = owner.post(ROOT, data=fields, files=[photo() for _ in range(count)])
    assert response.status_code == 201
    return response.json()


def test_publish_and_private_detail(clients, fields):
    owner, other, guest = clients
    events = []
    owner.app.state.events.subscribe(ReportPublishedEvent, events.append)
    assert guest.post(ROOT, data=fields).status_code == 401
    headers = owner.headers.pop("X-CSRF-Token")
    assert owner.post(ROOT, data=fields).status_code == 403
    owner.headers.update({"X-CSRF-Token": headers})
    item = create(owner, fields, 1)
    assert item["caseCode"].startswith("LST-") and len(item["caseCode"]) >= 8
    assert item["status"] == "OPEN" and item["isOwner"]
    assert item["ownerDetails"]["privateProofNote"] == "SaoBiMat"
    ident = UUID(item["id"])
    assert events == [ReportPublishedEvent(ident)]
    path = ROOT + "/" + item["id"]
    assert owner.get(path).json()["ownerDetails"] == item["ownerDetails"]
    for viewer in (other, guest):
        page = viewer.get(path)
        assert page.status_code == 200
        assert "no-store" in page.headers["cache-control"]
        for private in [
            "SaoBiMat",
            "ownerDetails",
            "privateProofNote",
            "reporterId",
            "@example",
            "finderContactInfo",
        ]:
            assert private not in page.text
        assert not page.json()["isOwner"] and not page.json()["canSubmitClaim"]
        image = page.json()["images"][0]
        assert not image["isBlurred"]
        assert viewer.get(image["previewUrl"]).headers["content-type"] == "image/webp"
    with owner.app.state.engine.connect() as db:
        row = db.execute(
            text("""
            SELECT search_text_ascii,text_term_counts,phash_hex,hsv_histogram,edge_orientation_32
            FROM reports JOIN report_images ON reports.id=report_images.report_id WHERE reports.id=:id
        """),
            {"id": ident},
        ).one()
        assert "chia khoa do" in row[0] and "thu vien" in row[0]
        assert "saobimat" not in str(row).lower()
        assert row[1]["đỏ"] == 1 and row[2:] == (None, None, None)


def test_reject_invalid_time_input_and_images(clients, fields):
    owner, _, _ = clients
    for change in [
        {"occurredAt": (datetime.now(UTC) + timedelta(minutes=16)).isoformat()},
        {"occurredAt": "2026-01-01T09:00:00"},
        {"categoryCode": "INVALID"},
        {"zoneCode": "INVALID"},
        {"title": "a"},
        {"publicDescription": "a" * 2001},
        {"privateProofNote": "x" * 1001},
    ]:
        assert owner.post(ROOT, data=fields | change).status_code == 422
    for files in [
        [("images", ("fake.jpg", b"wrong", "image/jpeg"))],
        [photo() for _ in range(4)],
    ]:
        assert owner.post(ROOT, data=fields, files=files).status_code == 400


@pytest.mark.parametrize("resolution", ["CLOSED", "RESOLVED"])
def test_owner_edits_images_and_closes(clients, fields, resolution):
    owner, other, guest = clients
    published, resolved = [], []
    owner.app.state.events.subscribe(ReportPublishedEvent, published.append)
    owner.app.state.events.subscribe(LostReportResolvedEvent, resolved.append)
    item = create(owner, fields)
    path = ROOT + "/" + item["id"]
    patch = {"title": "Thẻ từ xanh", "zoneCode": None, "privateProofNote": None}
    assert other.patch(path, json=patch).status_code == 403
    assert other.post(path + "/close").status_code == 403
    assert other.post(path + "/images", files=[photo()]).status_code == 403
    edited = owner.patch(path, json=patch)
    assert edited.status_code == 200
    assert edited.json()["zoneCode"] is None
    assert edited.json()["ownerDetails"]["privateProofNote"] is None
    assert len(published) == 2
    with owner.app.state.engine.connect() as db:
        row = db.execute(
            text("SELECT search_text_ascii,text_term_counts FROM reports WHERE id=:id"),
            {"id": item["id"]},
        ).one()
        assert "the tu xanh" in row[0] and "thu vien" not in row[0]
        assert row[1]["xanh"] and "đỏ" not in row[1]
    upload = path + "/images"
    result = owner.post(upload, files=[photo(), photo(), photo()])
    assert result.status_code == 200
    assert owner.post(upload, files=[photo()]).status_code == 400
    img = result.json()["images"][1]
    delete = upload + "/" + img["id"]
    assert other.delete(delete).status_code == 403
    assert len(owner.delete(delete).json()["images"]) == 2
    assert owner.get(img["previewUrl"]).status_code == 404
    assert owner.post(upload, files=[photo()]).status_code == 200
    payload = {} if resolution == "CLOSED" else {"json": {"resolution": resolution}}
    closed = owner.post(path + "/close", **payload)
    assert closed.status_code == 200 and closed.json()["status"] == resolution
    assert resolved == (
        [LostReportResolvedEvent(UUID(item["id"]))] if resolution == "RESOLVED" else []
    )
    assert guest.get(path).status_code == (404 if resolution == "CLOSED" else 200)
    assert owner.patch(path, json=patch).status_code == 409
    assert owner.post(upload, files=[photo()]).status_code == 409
    assert owner.delete(delete).status_code == 409
    assert owner.post(path + "/close").status_code == 409


def test_report_and_image_limits(clients, fields, monkeypatch):
    owner, _, _ = clients
    now = datetime.now(UTC)
    monkeypatch.setattr(owner.app.state.clock, "now_utc", lambda: now)
    items = [create(owner, fields, 3) for _ in range(5)]
    assert owner.post(ROOT, data=fields).status_code == 429
    path = ROOT + "/" + items[0]["id"] + "/images"
    for _ in range(5):
        img = items[0]["images"][0]
        assert owner.delete(path + "/" + img["id"]).status_code == 200
        items[0] = owner.post(path, files=[photo()]).json()
    assert owner.delete(path + "/" + items[0]["images"][0]["id"]).status_code == 200
    assert owner.post(path, files=[photo()]).status_code == 429
    for _ in range(2):
        now += timedelta(hours=1)
        assert owner.post("/api/v1/auth/refresh").status_code == 200
        if _ == 0:
            for _j in range(5):
                create(owner, fields)
    assert owner.post(ROOT, data=fields).status_code == 429


def test_last_photo_slot_is_serialized(clients, fields):
    owner, _, _ = clients
    item = create(owner, fields, 2)
    path = ROOT + "/" + item["id"]
    with ThreadPoolExecutor(2) as pool:
        codes = list(
            pool.map(
                lambda _: owner.post(path + "/images", files=[photo()]).status_code,
                range(2),
            )
        )
    assert sorted(codes) == [200, 400]
    assert len(owner.get(path).json()["images"]) == 3
    assert len(list(owner.app.state.storage.root.rglob("orig.webp"))) == 3


def test_cleanup_failure_and_compensation(clients, fields, monkeypatch):
    from app.modules.platform.infrastructure.database import SqlAlchemyUnitOfWork

    owner, _, _ = clients
    storage = owner.app.state.storage
    calls = []
    put = storage.put_bytes

    def track(*args):
        calls.append(args[0])
        put(*args)

    def fail(*args):
        raise OSError("simulated failure")

    monkeypatch.setattr(storage, "put_bytes", track)
    with monkeypatch.context() as patch:
        patch.setattr(SqlAlchemyUnitOfWork, "commit", fail)
        with pytest.raises(OSError):
            owner.post(ROOT, data=fields, files=[photo()])
    assert len(calls) == 1 and not list(storage.root.rglob("orig.webp"))
    item = create(owner, fields, 1)
    monkeypatch.setattr(storage, "delete_objects", fail)
    assert (
        owner.delete(
            ROOT + "/" + item["id"] + "/images/" + item["images"][0]["id"]
        ).status_code
        == 200
    )
    with owner.app.state.engine.connect() as db:
        assert (
            db.scalar(
                text("SELECT retry_count FROM storage_cleanup_queue WHERE r2_key=:key"),
                {"key": calls[-1]},
            )
            == 1
        )


def test_remote_cleanup_error_is_retryable(clients, fields, monkeypatch):
    from botocore.exceptions import ClientError

    owner, _, _ = clients
    item = create(owner, fields, 1)
    image = item["images"][0]

    def fail(keys):
        raise ClientError({"Error": {"Code": "ServiceUnavailable"}}, "DeleteObjects")

    monkeypatch.setattr(owner.app.state.storage, "delete_objects", fail)
    response = owner.delete(ROOT + "/" + item["id"] + "/images/" + image["id"])
    assert response.status_code == 200
    with owner.app.state.engine.connect() as db:
        assert (
            db.scalar(
                text(
                    "SELECT retry_count FROM storage_cleanup_queue WHERE split_part(r2_key,'/',3)=:img"
                ),
                {"img": image["id"]},
            )
            == 1
        )


def test_invalid_patch_does_not_clear_zone(clients, fields):
    owner, _, _ = clients
    item = create(owner, fields)
    path = ROOT + "/" + item["id"]
    assert owner.patch(path, json={"zoneCode": False}).status_code == 422
    assert owner.get(path).json()["zoneCode"] == "LIBRARY"


@pytest.mark.parametrize("failed", [True, False])
def test_cleanup_with_backlog(clients, fields, monkeypatch, failed):
    owner, _, _ = clients
    item = create(owner, fields, 1)
    image = item["images"][0]
    prefix = f"reports/{item['id']}/"
    with owner.app.state.report_session() as service, service.work:
        service.queue.enqueue([prefix + str(i) for i in range(105)], "IMAGE_DELETED")
        service.work.commit()

    def unavailable(keys):
        raise OSError("offline")

    if failed:
        monkeypatch.setattr(owner.app.state.storage, "delete_objects", unavailable)
    assert owner.delete(f"{ROOT}/{item['id']}/images/{image['id']}").status_code == 200
    with owner.app.state.engine.connect() as db:
        rows = db.execute(
            text("""
            SELECT r2_key, retry_count FROM storage_cleanup_queue WHERE r2_key LIKE :prefix
        """),
            {"prefix": prefix + "%"},
        ).all()
        expected = {prefix + str(i): 0 for i in range(105)}
        if failed:
            expected[prefix + image["id"] + "/orig.webp"] = 1
        assert dict(rows) == expected


def test_replacement_appends_after_remaining_images(clients, fields):
    owner, _, _ = clients
    item = create(owner, fields, 3)
    path = ROOT + "/" + item["id"] + "/images"
    assert owner.delete(path + "/" + item["images"][0]["id"]).status_code == 200
    images = owner.post(path, files=[photo()]).json()["images"]
    assert [p["id"] for p in images[:2]] == [p["id"] for p in item["images"][1:]]
    assert [p["sortOrder"] for p in images] == [0, 1, 2]


def test_committed_delete_survives_queue_ack_failure(clients, fields, monkeypatch):
    from sqlalchemy.exc import OperationalError

    from app.modules.platform.infrastructure.database import StorageCleanupQueue

    owner, _, _ = clients
    item = create(owner, fields, 1)
    image_id = item["images"][0]["id"]
    events = []
    owner.app.state.events.subscribe(ReportPublishedEvent, events.append)

    def offline(self, ids):
        raise OperationalError(None, None, Exception("offline"))

    monkeypatch.setattr(StorageCleanupQueue, "mark_deleted", offline)
    result = owner.delete(f"{ROOT}/{item['id']}/images/{image_id}")
    assert result.status_code == 200 and not result.json()["images"]
    assert events == [ReportPublishedEvent(UUID(item["id"]))]
    with owner.app.state.engine.connect() as db:
        assert (
            db.scalar(
                text("""
            SELECT count(*) FROM storage_cleanup_queue WHERE split_part(r2_key,'/',3)=:id
        """),
                {"id": image_id},
            )
            == 1
        )


def test_tenth_open_report_is_serialized(clients, fields, monkeypatch):
    owner, _, _ = clients
    now = datetime.now(UTC)
    monkeypatch.setattr(owner.app.state.clock, "now_utc", lambda: now)
    for count in (5, 4):
        for _ in range(count):
            create(owner, fields)
        now += timedelta(hours=1)
        assert owner.post("/api/v1/auth/refresh").status_code == 200
    with ThreadPoolExecutor(2) as pool:
        codes = list(
            pool.map(lambda _: owner.post(ROOT, data=fields).status_code, range(2))
        )
    assert sorted(codes) == [201, 429]


def test_large_file_stops_before_spooling(clients, fields, monkeypatch):
    from starlette.datastructures import UploadFile

    owner, _, _ = clients
    item = create(owner, fields)
    sizes = []
    write = UploadFile.write

    async def track(self, data):
        sizes.append(len(data))
        await write(self, data)

    monkeypatch.setattr(UploadFile, "write", track)
    file = ("images", ("sample.png", b"x" * (5242880 + 2000), "image/png"))
    result = owner.post(f"{ROOT}/{item['id']}/images", files=[file])
    assert result.status_code == 400
    assert sum(sizes) <= 5242880
