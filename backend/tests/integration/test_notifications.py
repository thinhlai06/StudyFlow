from secrets import token_hex
from uuid import UUID, uuid4

import pytest
from fastapi.testclient import TestClient
from sqlalchemy import text
from sqlalchemy.orm import Session

from app.main import create_app

ROOT = "/api/v1/notifications"
TYPES = [
    "MATCH_FOUND",
    "LOST_HINT_FOUND",
    "CLAIM_SUBMITTED",
    "CLAIM_SUPPLEMENTED",
    "CLAIM_NEED_MORE_INFO",
    "CLAIM_APPROVED",
    "CLAIM_REJECTED",
    "CLAIM_REVOKED",
    "HANDOVER_COMPLETED",
    "REPORT_REMOVED",
]


@pytest.fixture
def inbox(local_settings):
    origin = "http://localhost:8000"
    app = create_app(
        local_settings.model_copy(
            update={
                "allowed_origins": origin,
                "allowed_email_domains": "",
                "cookie_secure": False,
                "jwt_secret_key": None,
            }
        )
    )
    ids = []

    def user():
        client = TestClient(app, base_url=origin, headers={"Origin": origin})
        response = client.post(
            "/api/v1/auth/register",
            json={
                "email": f"{uuid4()}@example.test",
                "password": token_hex(10),
                "fullName": "An Nguyễn",
            },
        )
        assert response.status_code == 201
        ids.append(UUID(response.json()["id"]))
        client.headers["X-CSRF-Token"] = client.cookies["csrf_token"]
        return client

    try:
        owner, other = user(), user()
        with Session(app.state.engine) as db:
            service = app.state.notifications(db)
            service.notify(ids[0], TYPES[0], "Bỏ qua", "Không lưu", "/matches")
            db.rollback()
            for kind in TYPES:
                service.notify(ids[0], kind, "Có tin mới", "Vui lòng kiểm tra", "/me")
            service.notify(ids[1], TYPES[1], "Tin cá nhân", "Nội dung khác", "/me")
            db.commit()
        yield owner, other, TestClient(app, base_url=origin)
    finally:
        with app.state.engine.begin() as db:
            db.execute(text("DELETE FROM users WHERE id=ANY(:ids)"), {"ids": ids})
        app.state.engine.dispose()


def test_notify_uses_recipient_and_does_not_commit(inbox):
    owner, _, _ = inbox
    with Session(owner.app.state.engine) as db:
        service = owner.app.state.notifications(db)
        actor = owner.get("/api/v1/auth/me").json()
        sent = []

        class Capture:
            def send(self, *args):
                sent.append(args)

        service.sender = Capture()
        for url in (
            "//outside.test",
            "/\\outside.test",
            "https://other.test",
            "/api/v1/auth/me",
        ):
            with pytest.raises(ValueError):
                service.notify(UUID(actor["id"]), TYPES[0], "Tin", "Mô tả", url)
        for kind in TYPES:
            service.notify(UUID(actor["id"]), kind, "Tin", "Mô tả", "/me")
        assert sent == [(actor["email"], "Tin", "Mô tả")] * len(TYPES)
        db.rollback()
    assert owner.get(ROOT).json()["unreadCount"] == 10


def test_private_pagination_with_total_across_pages(inbox):
    owner, other, guest = inbox
    assert guest.get(ROOT).status_code == 401
    for query in ["page=0", "pageSize=51", "pageSize=0"]:
        assert owner.get(ROOT + "?" + query).status_code == 422
    all_items = owner.get(ROOT)
    assert (
        all_items.status_code == 200
        and "no-store" in all_items.headers["cache-control"]
    )
    entries = all_items.json()["items"]
    assert {item["type"] for item in entries} == set(TYPES)
    assert len(entries) == 10 and all(not x["isRead"] for x in entries)
    assert set(entries[0]) == {
        "id",
        "title",
        "message",
        "targetUrl",
        "type",
        "isRead",
        "createdAt",
    }
    assert entries == sorted(
        entries, key=lambda x: (x["createdAt"], x["id"]), reverse=True
    )
    assert other.get(ROOT).json()["unreadCount"] == 1
    page = owner.get(ROOT + "?page=2&pageSize=3").json()
    assert page["items"] == entries[3:6] and page["unreadCount"] == 10
    assert page["meta"] == {"page": 2, "pageSize": 3, "totalItems": 10, "totalPages": 4}
    empty = owner.get(ROOT + "?page=99&pageSize=50").json()
    assert empty["items"] == [] and empty["unreadCount"] == 10


def test_only_owner_can_mark_read_idempotently(inbox):
    owner, other, guest = inbox
    ident = owner.get(ROOT).json()["items"][0]["id"]
    read = ROOT + "/" + ident + "/read"
    every = ROOT + "/read-all"
    assert guest.patch(read).status_code == 401
    assert guest.post(every).status_code == 401
    assert other.patch(read).status_code == 403
    assert other.patch(f"{ROOT}/{uuid4()}/read").status_code == 404
    token = owner.headers.pop("X-CSRF-Token")
    assert owner.patch(read).status_code == 403
    assert owner.post(every).status_code == 403
    owner.headers["X-CSRF-Token"] = token
    assert owner.get(ROOT).json()["unreadCount"] == 10
    for _ in range(2):
        response = owner.patch(read)
        assert response.status_code == 204 and response.content == b""
        assert owner.get(ROOT).json()["unreadCount"] == 9
    for _ in range(2):
        assert owner.post(every).status_code == 204
        assert owner.get(ROOT).json()["unreadCount"] == 0
    assert other.get(ROOT).json()["unreadCount"] == 1
