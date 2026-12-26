import re
from concurrent.futures import ThreadPoolExecutor
from datetime import UTC, datetime, timedelta
from pathlib import Path
from threading import Barrier
from uuid import uuid4

import pytest
from alembic.migration import MigrationContext
from alembic.operations import Operations
from alembic.script import ScriptDirectory
from sqlalchemy import event, text
from test_claims_api import CLAIMS, REPORTS, mod, notices, post, publish
from test_moderation_api import ACTION, QUESTION, QUEUE, REPORT

from app.modules.platform.infrastructure.database import AuditRepo


@pytest.fixture
def isolated_accounts(accounts):
    # Real commits from independent connections need an isolated, append-only audit log.
    engine = accounts[1].app.state.engine
    schema = "approval_" + uuid4().hex
    scripts = ScriptDirectory(str(Path(__file__).resolve().parents[2] / "alembic"))

    def use_schema(connection):
        connection.exec_driver_sql(f"SET LOCAL search_path TO {schema}, public")

    with engine.begin() as db:
        db.exec_driver_sql(f"CREATE SCHEMA {schema}")
        use_schema(db)
        with Operations.context(MigrationContext.configure(db)):
            for revision in reversed(list(scripts.walk_revisions())):
                revision.module.upgrade()

    event.listen(engine, "begin", use_schema)
    try:
        yield accounts
    finally:
        event.remove(engine, "begin", use_schema)
        with engine.begin() as db:
            db.exec_driver_sql(f"DROP SCHEMA {schema} CASCADE")


def approve(client, ident, **data):
    return client.post(ACTION + ident + "/approve", json=data)


def test_approval_preserves_competing_claims_and_private_desk_slip(isolated_accounts):
    create, guest = isolated_accounts
    staff = mod(create)
    finder, owner, other, waiting = create(), create(), create(), create()
    found = publish(finder)
    winner, rival, asked = [
        post(c, found).json()["id"] for c in (owner, other, waiting)
    ]
    assert owner.get(CLAIMS + winner).json()["pickupSlip"] is None
    assert approve(guest, winner).status_code == 401
    assert approve(finder, winner).status_code == 403
    assert approve(staff, str(uuid4())).status_code == 404
    assert (
        staff.post(
            ACTION + winner + "/approve", headers={"X-CSRF-Token": "bad"}
        ).status_code
        == 403
    )
    for invalid in (45, "a" * 501, "nul\x00"):
        assert approve(staff, winner, note=invalid).status_code == 400
    for ident in (winner, asked):
        assert (
            staff.post(
                ACTION + ident + "/request-info", json={"reason": QUESTION}
            ).status_code
            == 200
        )
    note = "Đã kiểm tra dấu khắc"
    response = approve(staff, winner, note=note)
    assert (
        response.status_code == 200
        and response.headers["cache-control"] == "private, no-store"
    )
    assert response.json()["status"] == "AWAITING_HANDOVER"
    records = {c["id"]: c for c in response.json()["claims"]}
    assert records[winner]["status"] == "APPROVED"
    for ident, previous in ((rival, "PENDING"), (asked, "NEED_MORE_INFO")):
        assert records[ident]["status"] == "ON_HOLD"
        assert records[ident]["preHoldStatus"] == previous
        assert approve(staff, ident).status_code == 409
    assert records[asked]["moderatorNote"] == QUESTION
    assert approve(staff, winner).status_code == 409
    assert other.get(CLAIMS + rival).json()["pickupSlip"] is None
    path = CLAIMS + winner
    assert guest.get(path).status_code == 401
    for client in (finder, staff, other):
        assert client.get(path).status_code == 403
    detail = owner.get(path)
    assert (
        detail.status_code == 200
        and detail.headers["cache-control"] == "private, no-store"
    )
    assert note not in detail.text
    slip = detail.json()["pickupSlip"]
    assert set(slip) == {
        "handoverCode",
        "handoverMode",
        "handoverExpiresAt",
        "deskName",
    }
    assert slip["deskName"] == "Quầy một" and slip["handoverMode"] == "DROPPED_AT_DESK"
    code = slip["handoverCode"]
    assert re.fullmatch("[A-HJ-KM-NP-Z2-9]{6}", code)
    with owner.app.state.engine.connect() as db:
        row = db.execute(
            text("SELECT * FROM claims WHERE id=:id"), {"id": winner}
        ).one()
        assert row.handover_attempts == 0 and row.handover_code == code
        assert row.handover_expires_at == row.reviewed_at + timedelta(hours=72)
        assert (
            datetime.fromisoformat(slip["handoverExpiresAt"]) == row.handover_expires_at
        )
    audit = staff.get(REPORT + found + "/audit-logs")
    event = audit.json()["items"][0]
    assert event["action"] == "APPROVE_CLAIM" and event["reason"] == note
    assert event["entityId"] == winner
    assert not notices(finder)
    assert notices(owner)[0]["type"] == "CLAIM_APPROVED"
    assert notices(owner)[0]["targetUrl"] == f"/reports/{found}?claimId={winner}"
    for body in (
        response.text,
        staff.get(REPORT + found).text,
        audit.text,
        staff.get(QUEUE + "?tab=AWAITING_HANDOVER").text,
        finder.get(REPORTS + found).text,
        str(notices(owner)),
    ):
        assert "handoverCode" not in body and code not in body


def test_approval_finder_contact_and_notifications(isolated_accounts):
    create, _ = isolated_accounts
    staff, finder, owner = mod(create), create(), create()
    report = finder.post(
        REPORTS[:-1],
        data={
            "type": "FOUND",
            "categoryCode": "KEYS",
            "title": "Chìa khóa cửa chính",
            "zoneCode": "LIBRARY",
            "occurredAt": datetime.now(UTC).isoformat(),
            "handoverMode": "HELD_BY_FINDER",
            "finderContactInfo": "Gặp An ở sảnh",
            "preferredMeetupNote": "Từ 15 giờ đến 16 giờ",
        },
    )
    assert report.status_code == 201
    found = report.json()["id"]
    ident = post(owner, found).json()["id"]
    result = staff.post(ACTION + ident + "/approve")
    assert result.status_code == 200
    slip = owner.get(CLAIMS + ident).json()["pickupSlip"]
    assert slip["finderContactInfo"] == "Gặp An ở sảnh"
    assert slip["preferredMeetupNote"] == "Từ 15 giờ đến 16 giờ"
    assert slip["finderDisplayName"] == "Hà Nguyễn" and "deskName" not in slip
    for client in (finder, owner):
        (notice,) = notices(client)
        assert notice["type"] == "CLAIM_APPROVED"
        assert slip["handoverCode"] not in str(notice)
    assert notices(finder)[0]["targetUrl"] == "/reports/" + found
    assert slip["handoverCode"] not in result.text


def test_approval_race_commits_only_once(isolated_accounts):
    create, _ = isolated_accounts
    first, second = mod(create), mod(create)
    finder, a, b = create(), create(), create()
    found = publish(finder)
    ids = [post(c, found).json()["id"] for c in (a, b)]
    engine = a.app.state.engine
    both = Barrier(2, timeout=10)
    locks = {}

    def observe(conn, cursor, statement, params, ctx, many):
        if "FOR UPDATE" in statement:
            kind = "reports" if "FROM reports" in statement else "claims"
            sequence = locks.setdefault(conn, [])
            sequence.append(kind)
            if len(sequence) == 1 and kind == "reports":
                both.wait()

    event.listen(engine, "before_cursor_execute", observe)
    try:
        with ThreadPoolExecutor(2) as pool:
            responses = list(pool.map(approve, (first, second), ids))
    finally:
        event.remove(engine, "before_cursor_execute", observe)
    assert sorted(r.status_code for r in responses) == [200, 409]
    assert len(locks) == 2 and all(row[0] == "reports" for row in locks.values())
    assert any(row[:2] == ["reports", "claims"] for row in locks.values())
    case = first.get(REPORT + found).json()
    assert sorted(c["status"] for c in case["claims"]) == ["APPROVED", "ON_HOLD"]
    assert case["auditLogCount"] == 1
    assert len(notices(a)) + len(notices(b)) == 1
    assert (
        sum(
            bool(c.get(CLAIMS + i).json()["pickupSlip"])
            for c, i in zip([a, b], ids, strict=True)
        )
        == 1
    )


def test_approval_rollback_and_conflicts(isolated_accounts, monkeypatch):
    create, _ = isolated_accounts
    staff, finder, owner = mod(create), mod(create), mod(create)
    found = publish(finder)
    ident = post(owner, found).json()["id"]
    rival = create()
    second = post(rival, found).json()["id"]
    for client in (owner, finder):
        assert approve(client, second).status_code == 403

    def fail(*args):
        raise RuntimeError("audit failed")

    with monkeypatch.context() as patch:
        patch.setattr(AuditRepo, "record", fail)
        with pytest.raises(RuntimeError, match="audit failed"):
            approve(staff, ident)
    case = staff.get(REPORT + found).json()
    assert case["status"] == "UNDER_VERIFICATION"
    assert all(c["status"] == "PENDING" for c in case["claims"])
    assert not any(n["type"] == "CLAIM_APPROVED" for n in notices(owner))
    assert approve(staff, ident).status_code == 200
    assert owner.get(CLAIMS + ident).json()["pickupSlip"] is None
