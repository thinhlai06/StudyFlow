from concurrent.futures import ThreadPoolExecutor
from datetime import UTC, datetime
from threading import Barrier
from uuid import uuid4

import pytest
from sqlalchemy import event, text
from test_approval_api import approve
from test_claims_api import CLAIMS, REPORTS, mod, post, publish, update
from test_moderation_api import ACTION, QUESTION, REPORT

from app.modules.platform.infrastructure.database import AuditRepo

LIST = "/api/v1/me/finder-handovers"


def held(finder):
    result = finder.post(
        REPORTS[:-1],
        data={
            "type": "FOUND",
            "categoryCode": "KEYS",
            "zoneCode": "LIBRARY",
            "title": "Chùm chìa khóa vàng",
            "occurredAt": datetime.now(UTC).isoformat(),
            "handoverMode": "HELD_BY_FINDER",
            "finderContactInfo": "Gặp tại sảnh thư viện",
        },
    )
    assert result.status_code == 201
    return result.json()["id"]


def confirm(client, ident, **data):
    return client.post(CLAIMS + ident + "/confirm-handover", json=data)


def slip(owner, ident):
    return owner.get(CLAIMS + ident).json()["pickupSlip"]["handoverCode"]


def read(client, ident, table="claims"):
    with client.app.state.engine.connect() as db:
        return db.execute(
            text(f"SELECT * FROM {table} WHERE id=:id"), {"id": ident}
        ).one()


def completed(client):
    return [
        n
        for n in client.get("/api/v1/notifications").json()["items"]
        if n["type"] == "HANDOVER_COMPLETED"
    ]


def test_finder_only_sees_personal_direct_exchanges_and_safe_receipt(isolated_accounts):
    create, guest = isolated_accounts
    staff, owner, finder = mod(create), create(), create()
    found = held(finder)
    ident = post(owner, found).json()["id"]
    assert guest.get(LIST).status_code == 401
    assert finder.get(LIST).json() == {"items": []}
    for report in (found, publish(finder), held(create())):
        claim = ident if report == found else post(owner, report).json()["id"]
        assert approve(staff, claim).status_code == 200
    assert owner.get(LIST).json() == {"items": []}
    result = finder.get(LIST)
    assert result.headers["cache-control"] == "private, no-store"
    (item,) = result.json()["items"]
    assert set(item) == {
        "claimId",
        "foundReportId",
        "foundTitle",
        "foundCaseCode",
        "claimantDisplayName",
        "handoverExpiresAt",
        "handoverAttempts",
        "maxHandoverAttempts",
        "isHandoverLocked",
    }
    assert (
        item["claimantDisplayName"] == "Hà Nguyễn"
        and item["foundReportId"] == found
        and item["claimId"] == ident
    )
    assert (
        item["handoverAttempts"] == 0
        and item["maxHandoverAttempts"] == 5
        and not item["isHandoverLocked"]
    )
    code = slip(owner, ident)
    assert code not in result.text
    assert confirm(owner, ident, handoverCode=code).status_code == 403
    assert (
        confirm(create(), ident, handoverCode=code, role="MODERATOR").status_code == 403
    )
    formatted = code[:3].lower() + " - " + code[3:].lower()
    assert (
        confirm(finder, ident, handoverCode=code, note="Mã " + formatted).status_code
        == 400
    )
    result = confirm(finder, ident, handoverCode=formatted, note="Đã nhận trực tiếp")
    assert result.status_code == 200 and "no-store" in result.headers["cache-control"]
    assert result.json() == {
        "claimId": ident,
        "claimStatus": "HANDED_OVER",
        "foundReportId": found,
        "foundReportStatus": "RESOLVED",
        "linkedLostReportResolved": False,
        "handedOverAt": result.json()["handedOverAt"],
    }
    assert finder.get(LIST).json() == {"items": []}
    assert owner.get(CLAIMS + ident).json()["pickupSlip"] is None
    assert read(owner, ident).handover_code is None
    audit = staff.get(REPORT + found + "/audit-logs").json()["items"][0]
    assert (
        audit["action"] == "CONFIRM_HANDOVER" and audit["reason"] == "Đã nhận trực tiếp"
    )
    for client in (finder, owner):
        (notice,) = completed(client)
        assert code not in str(notice)


def test_guards_do_not_spend_attempts_and_misses_survive_new_sessions(
    isolated_accounts,
):
    create, guest = isolated_accounts
    staff, owner, finder = mod(create), create(), create()
    found = publish(finder)
    ident = post(owner, found).json()["id"]
    assert confirm(guest, str(uuid4())).status_code == 401
    assert confirm(staff, str(uuid4())).status_code == 404
    assert confirm(owner, ident).status_code == 403
    assert confirm(staff, ident).status_code == 409
    approve(staff, ident)
    code = slip(owner, ident)
    assert (
        confirm(finder, ident, handoverCode=code, verifiedStudentId=True).status_code
        == 403
    )
    assert (
        staff.post(
            CLAIMS + ident + "/confirm-handover",
            headers={"X-CSRF-Token": "wrong"},
            json={},
        ).status_code
        == 403
    )
    for data in ({}, {"verifiedStudentId": False}, {"verifiedStudentId": "true"}):
        assert confirm(staff, ident, handoverCode=code, **data).status_code == 400
    assert read(owner, ident).handover_attempts == 0
    for n, data in enumerate(
        (
            {},
            {"handoverCode": "dấu"},
            {"handoverCode": 234567},
            {"handoverCode": "0" * 6},
            {"handoverCode": "!"},
        ),
        1,
    ):
        result = confirm(staff, ident, verifiedStudentId=True, **data)
        assert result.status_code == (400 if n < 5 else 423)
        assert result.json()["remainingAttempts"] == 5 - n
        assert "no-store" in result.headers["cache-control"]
        assert read(owner, ident).handover_attempts == n
    assert (
        confirm(staff, ident, handoverCode=code, verifiedStudentId=True).status_code
        == 423
    )
    update(
        owner,
        "UPDATE claims SET handover_expires_at=now()-interval '1 hour' WHERE id=:id",
        id=ident,
    )
    assert confirm(staff, ident).status_code == 423
    assert read(owner, ident).handover_attempts == 5
    assert not completed(owner)


def test_expiration_precedes_card_and_locks_are_visible(isolated_accounts):
    create, _ = isolated_accounts
    staff, owner, finder = mod(create), create(), create()
    for found in (publish(finder), held(finder)):
        ident = post(owner, found).json()["id"]
        approve(staff, ident)
        update(
            owner,
            "UPDATE claims SET handover_expires_at=now()-interval '1 second' WHERE id=:id",
            id=ident,
        )
        result = confirm(staff, ident)
        assert result.status_code == 409 and result.json()["code"] == "HANDOVER_EXPIRED"
        assert read(owner, ident).handover_attempts == 0
        update(owner, "UPDATE claims SET handover_attempts=5 WHERE id=:id", id=ident)
    assert finder.get(LIST).json()["items"][0]["isHandoverLocked"]


def test_canonical_locks_siblings_and_transaction_rollback(
    isolated_accounts, monkeypatch
):
    create, _ = isolated_accounts
    staff, owner, finder, other = mod(create), create(), create(), create()
    lost = publish(owner, "LOST")
    found, single, busy, held_back = [publish(finder) for _ in range(4)]
    winner, s1, s2, s3 = [
        post(owner, f, lost=lost).json()["id"] for f in (found, single, busy, held_back)
    ]
    rival, active, approved = [
        post(other, f).json()["id"] for f in (found, busy, held_back)
    ]
    assert (
        staff.post(ACTION + s1 + "/request-info", json={"reason": QUESTION}).status_code
        == 200
    )
    approve(staff, winner)
    approve(staff, approved)
    data = {"handoverCode": slip(owner, winner), "verifiedStudentId": True}

    def fail(*args):
        raise RuntimeError("audit failed")

    with monkeypatch.context() as patch:
        patch.setattr(AuditRepo, "record", fail)
        with pytest.raises(RuntimeError, match="audit failed"):
            confirm(staff, winner, **data)
    assert (
        read(owner, winner).status == "APPROVED"
        and read(owner, s1).status == "NEED_MORE_INFO"
    )
    assert read(owner, lost, "reports").status == "OPEN" and not completed(owner)
    engine = owner.app.state.engine
    locks = []

    def record(conn, cursor, statement, params, ctx, many):
        if "FOR UPDATE" in statement:
            locks.append((statement, params))

    event.listen(engine, "before_cursor_execute", record)
    try:
        result = confirm(staff, winner, **data)
    finally:
        event.remove(engine, "before_cursor_execute", record)
    assert result.status_code == 200 and result.json()["linkedLostReportResolved"]
    assert result.json()["linkedLostReportId"] == lost
    sql, values = locks[0]
    assert "FROM reports" in sql and "ORDER BY id ASC FOR UPDATE" in sql
    assert {str(v) for v in values["ids"]} == {lost, found, single, busy, held_back}
    assert len(locks) > 1 and all("FROM claims" in sql for sql, _ in locks[1:])
    now = datetime.fromisoformat(result.json()["handedOverAt"])
    assert read(owner, winner).handed_over_at == now
    for report in (found, lost):
        row = read(owner, report, "reports")
        assert row.status == "RESOLVED" and row.resolved_at == now
    for claim, status in [
        (rival, "AUTO_CLOSED"),
        (s1, "WITHDRAWN"),
        (s2, "WITHDRAWN"),
        (s3, "WITHDRAWN"),
        (active, "PENDING"),
        (approved, "APPROVED"),
    ]:
        row = read(owner, claim)
        assert row.status == status and row.pre_hold_status is None
    assert read(owner, single, "reports").status == "OPEN"
    assert read(owner, busy, "reports").status == "UNDER_VERIFICATION"
    assert read(owner, held_back, "reports").status == "AWAITING_HANDOVER"
    assert len(completed(owner)) == len(completed(finder)) == 1


@pytest.mark.parametrize("resolution", ["CLOSED", "RESOLVED"])
def test_previously_closed_or_found_by_owner(isolated_accounts, resolution):
    create, _ = isolated_accounts
    staff, owner, finder = mod(create), create(), create()
    lost = publish(owner, "LOST")
    found, other = held(finder), publish(finder)
    ident, sibling = [post(owner, f, lost=lost).json()["id"] for f in (found, other)]
    approve(staff, ident)
    assert (
        owner.post(
            REPORTS + lost + "/close", json={"resolution": resolution}
        ).status_code
        == 200
    )
    before = read(owner, lost, "reports")
    if resolution == "RESOLVED":
        assert (
            read(owner, sibling).status == "WITHDRAWN"
            and read(owner, other, "reports").status == "OPEN"
        )
    result = confirm(staff, ident, handoverCode=slip(owner, ident))
    assert result.status_code == 200 and not result.json()["linkedLostReportResolved"]
    assert read(owner, lost, "reports") == before


def test_concurrent_confirmation_commits_one_receipt(isolated_accounts):
    create, _ = isolated_accounts
    staff, owner, finder = mod(create), create(), create()
    found = held(finder)
    ident = post(owner, found).json()["id"]
    approve(staff, ident)
    code = slip(owner, ident)
    both = Barrier(2, timeout=10)
    engine = owner.app.state.engine

    def meet(conn, cursor, statement, params, ctx, many):
        if "FROM reports" in statement and "FOR UPDATE" in statement:
            both.wait()

    event.listen(engine, "before_cursor_execute", meet)
    try:
        with ThreadPoolExecutor(2) as pool:
            futures = [
                pool.submit(confirm, c, ident, handoverCode=code)
                for c in (finder, staff)
            ]
            assert sorted(f.result().status_code for f in futures) == [200, 409]
    finally:
        event.remove(engine, "before_cursor_execute", meet)
    assert len(completed(owner)) == len(completed(finder)) == 1
    assert len(staff.get(REPORT + found + "/audit-logs").json()["items"]) == 2


def test_claim_linked_during_discovery_restarts_lock_set(isolated_accounts):
    create, _ = isolated_accounts
    staff, owner, finder = mod(create), create(), create()
    found, late, lost = held(finder), publish(finder), publish(owner, "LOST")
    winner = post(owner, found, lost=lost).json()["id"]
    approve(staff, winner)
    engine = owner.app.state.engine
    locks = []
    sibling = []

    def submit_before_lock(conn, cursor, statement, params, ctx, many):
        if "FROM reports" in statement and "FOR UPDATE" in statement:
            ids = set(map(str, params["ids"]))
            if found in ids:
                locks.append(ids)
                if len(locks) == 1:
                    sibling.append(post(owner, late, lost=lost).json()["id"])

    event.listen(engine, "before_cursor_execute", submit_before_lock)
    try:
        result = confirm(finder, winner, handoverCode=slip(owner, winner))
    finally:
        event.remove(engine, "before_cursor_execute", submit_before_lock)
    assert result.status_code == 200
    assert locks == [{found, lost}, {found, lost, late}]
    assert read(owner, sibling[0]).status == "WITHDRAWN"
    assert read(owner, late, "reports").status == "OPEN"
