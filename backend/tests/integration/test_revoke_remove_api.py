from concurrent.futures import ThreadPoolExecutor
from threading import Barrier
from uuid import uuid4

import pytest
from sqlalchemy import event, text
from test_approval_api import approve
from test_claims_api import CLAIMS, REPORTS, mod, notices, photo, post, publish, update
from test_found_reports import photo as item_photo
from test_handover_api import confirm, held, read, slip
from test_moderation_api import ACTION, QUESTION, REPORT

from app.modules.platform.infrastructure.database import AuditRepo

WHY = "Sai sót đối chiếu"


def revoke(client, ident, reason=WHY):
    return client.post(ACTION + ident + "/revoke", json={"reason": reason})


def remove(client, ident, reason=WHY):
    return client.post(REPORT + ident + "/remove", json={"reason": reason})


def removed_notices(client):
    return [
        n
        for n in client.get("/api/v1/notifications").json()["items"]
        if n["type"] == "REPORT_REMOVED"
    ]


def pending(client):
    with client.app.state.engine.connect() as db:
        return db.execute(text("SELECT * FROM storage_cleanup_queue")).all()


def test_independent_moderator_reason_and_csrf(isolated_accounts):
    create, guest = isolated_accounts
    staff, finder, owner, user = mod(create), mod(create), mod(create), create()
    found = publish(finder)
    ident = post(owner, found).json()["id"]
    assert revoke(staff, ident).status_code == 409
    assert approve(staff, ident).status_code == 200
    for action, target, path in [
        (revoke, ident, ACTION + ident + "/revoke"),
        (remove, found, REPORT + found + "/remove"),
    ]:
        assert action(guest, target).status_code == 401
        for client in (user, finder, owner):
            assert action(client, target).status_code == 403
        assert action(staff, str(uuid4())).status_code == 404
        assert (
            staff.post(
                path, json={"reason": WHY}, headers={"X-CSRF-Token": "bad"}
            ).status_code
            == 403
        )
        for value in (" 123456789 ", 99, None, "a" * 1001):
            assert action(staff, target, value).status_code == 400
    assert read(owner, ident).status == "APPROVED"


def test_revoke_restores_both_states_and_voids_old_code(isolated_accounts):
    create, _ = isolated_accounts
    staff, finder, owner = mod(create), create(), create()
    found = held(finder)
    winner, asked, waiting = [
        post(c, found).json()["id"] for c in (owner, create(), create())
    ]
    staff.post(ACTION + asked + "/request-info", json={"reason": QUESTION})
    assert approve(staff, winner).status_code == 200
    code = slip(owner, winner)
    result = revoke(staff, winner, "  " + WHY + "  ")
    assert result.status_code == 200 and code not in result.text
    assert result.json()["status"] == "UNDER_VERIFICATION"
    items = {c["id"]: c for c in result.json()["claims"]}
    assert {k: v["status"] for k, v in items.items()} == {
        winner: "REVOKED",
        asked: "NEED_MORE_INFO",
        waiting: "PENDING",
    }
    assert items[asked]["moderatorNote"] == QUESTION
    assert all(c["preHoldStatus"] is None for c in items.values())
    row = read(owner, winner)
    assert row.handover_code is None and row.handover_expires_at is None
    assert owner.get(CLAIMS + winner).json()["pickupSlip"] is None
    assert confirm(finder, winner, handoverCode=code).status_code == 409
    assert revoke(staff, winner).status_code == 409
    for client in (owner, finder):
        assert [n["type"] for n in notices(client)].count("CLAIM_REVOKED") == 1
    log = staff.get(REPORT + found + "/audit-logs").json()["items"][0]
    assert log["action"] == "REVOKE_APPROVAL" and log["reason"] == WHY


@pytest.mark.parametrize(
    "change", ["handover_attempts=5", "handover_expires_at=now()-interval '1 day'"]
)
def test_revoke_locked_or_expired_desk_reopens_without_alerting_finder(
    isolated_accounts, change
):
    create, _ = isolated_accounts
    staff, finder, owner = mod(create), create(), create()
    found = publish(finder)
    ident = post(owner, found).json()["id"]
    approve(staff, ident)
    update(owner, f"UPDATE claims SET {change} WHERE id=:id", id=ident)
    assert revoke(staff, ident).json()["status"] == "OPEN"
    assert not notices(finder)


@pytest.mark.parametrize("fail", [True, False])
def test_remove_found_cancels_open_and_purges_even_historical_evidence(
    isolated_accounts, monkeypatch, fail
):
    create, guest = isolated_accounts
    staff, finder, owner, other, prior = (
        mod(create),
        create(),
        create(),
        create(),
        create(),
    )
    found = publish(finder)
    path = REPORTS + found
    image = finder.post(path + "/images", files=[item_photo()]).json()["images"][0]
    retired = post(prior, found, files=[photo()]).json()["id"]
    staff.post(ACTION + retired + "/reject", json={"reason": WHY})
    claim = post(owner, found, files=[photo()]).json()
    ident = claim["id"]
    rival = post(other, found).json()["id"]
    approve(staff, ident)
    storage = owner.app.state.storage
    original = storage.delete_objects
    keys = set()

    def delete(batch):
        keys.update(batch)
        assert read(owner, found, "reports").status == "REMOVED"
        assert set(batch) <= {r.r2_key for r in pending(owner)}
        if fail:
            raise OSError("offline")
        original(batch)

    monkeypatch.setattr(storage, "delete_objects", delete)
    result = remove(staff, found)
    assert result.status_code == 200
    data = result.json()
    assert (
        data["status"] == "REMOVED"
        and not data["isOwner"]
        and not data["canSubmitClaim"]
    )
    assert data["images"] == [] and data["thumbnail"] is None
    assert "ownerDetails" not in data and "secretVerificationNote" not in result.text
    assert len(keys) == 4
    assert remove(staff, found).status_code == 409
    assert guest.get(path).status_code == 404
    assert found not in guest.get(REPORTS[:-1]).text
    for cid in (ident, rival):
        row = read(owner, cid)
        assert row.status == "CANCELLED" and row.pre_hold_status is None
        assert row.handover_code is None and row.handover_expires_at is None
    assert read(owner, retired).status == "REJECTED" and not removed_notices(prior)
    for client in (owner, finder, other):
        assert len(removed_notices(client)) == 1 and WHY not in str(
            removed_notices(client)
        )
    assert (
        staff.get(REPORT + found + "/audit-logs").json()["items"][0]["action"]
        == "REMOVE_REPORT"
    )
    assert (
        finder.get(path + "/images/" + image["id"] + "/url?variant=orig").status_code
        == 404
    )
    assert (
        owner.get(
            CLAIMS + ident + "/evidence/" + claim["evidencePhotos"][0]["id"] + "/url"
        ).status_code
        == 404
    )
    case = staff.get(REPORT + found).json()
    assert not case["images"] and not any(c["evidencePhotos"] for c in case["claims"])
    rows = pending(owner)
    if fail:
        assert {r.r2_key for r in rows} == keys
        assert all(
            r.retry_count == 1 and r.last_attempt_at and r.reason == "REPORT_REMOVED"
            for r in rows
        )
    else:
        assert not rows and not list(storage.root.rglob("*.webp"))


def test_remove_lost_locks_new_links_and_keeps_claim_and_evidence(isolated_accounts):
    create, _ = isolated_accounts
    staff, owner, finder = mod(create), create(), create()
    found, late, lost = publish(finder), publish(finder), publish(owner, "LOST")
    claim = post(owner, found, lost=lost, files=[photo()]).json()
    ident = claim["id"]
    approve(staff, ident)
    engine = owner.app.state.engine
    locks, linked = [], []

    def submit(conn, cursor, sql, params, ctx, many):
        if "FROM reports" in sql and "ORDER BY id ASC FOR UPDATE" in sql:
            ids = set(map(str, params["ids"]))
            if found in ids:
                locks.append(ids)
                if len(locks) == 1:
                    linked.append(post(owner, late, lost=lost).json()["id"])

    event.listen(engine, "before_cursor_execute", submit)
    try:
        result = remove(staff, lost)
    finally:
        event.remove(engine, "before_cursor_execute", submit)
    assert result.status_code == 200 and result.json()["type"] == "LOST"
    assert locks == [{found, lost}, {found, lost, late}]
    for cid, status in ((ident, "APPROVED"), (linked[0], "PENDING")):
        row = read(owner, cid)
        assert row.status == status and row.lost_report_id is None
    assert slip(owner, ident)
    assert (
        owner.get(
            CLAIMS + ident + "/evidence/" + claim["evidencePhotos"][0]["id"] + "/url"
        ).status_code
        == 200
    )
    assert len(removed_notices(owner)) == 1 and not removed_notices(finder)


def test_rollback_before_cleanup_and_notifications(isolated_accounts, monkeypatch):
    create, _ = isolated_accounts
    staff, finder, owner = mod(create), create(), create()
    found = publish(finder)
    ident = post(owner, found, files=[photo()]).json()["id"]
    approve(staff, ident)

    def fail(*args):
        raise RuntimeError("audit failed")

    monkeypatch.setattr(AuditRepo, "record", fail)
    for action, target in ((remove, found), (revoke, ident)):
        with pytest.raises(RuntimeError, match="audit failed"):
            action(staff, target)
        assert read(owner, found, "reports").status == "AWAITING_HANDOVER"
        assert slip(owner, ident) and owner.get(CLAIMS + ident).json()["evidencePhotos"]
        assert not pending(owner) and not removed_notices(owner)
        assert list(owner.app.state.storage.root.rglob("*.webp"))


def test_remove_and_confirm_serialize_without_resurrecting_report(isolated_accounts):
    create, _ = isolated_accounts
    staff, finder, owner = mod(create), create(), create()
    found = held(finder)
    ident = post(owner, found).json()["id"]
    approve(staff, ident)
    code = slip(owner, ident)
    barrier = Barrier(2)

    def run(action):
        barrier.wait(timeout=10)
        return action().status_code

    with ThreadPoolExecutor(2) as pool:
        results = list(
            pool.map(
                run,
                [
                    lambda: remove(staff, found),
                    lambda: confirm(finder, ident, handoverCode=code),
                ],
            )
        )
    assert results in ([200, 200], [200, 409])
    assert read(owner, found, "reports").status == "REMOVED"
    assert read(owner, ident).status == (
        "HANDED_OVER" if results[1] == 200 else "CANCELLED"
    )


@pytest.mark.parametrize("status", ["CLOSED", "RESOLVED"])
def test_remove_terminal_report(isolated_accounts, status):
    create, _ = isolated_accounts
    staff, owner = mod(create), create()
    lost = publish(owner, "LOST")
    update(
        owner, "UPDATE reports SET status=:status WHERE id=:id", status=status, id=lost
    )
    assert remove(staff, lost).status_code == 200
    assert remove(staff, lost).status_code == 409
