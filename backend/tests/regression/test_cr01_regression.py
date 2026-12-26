from datetime import timedelta
from secrets import token_urlsafe

import pytest
from sqlalchemy import text
from test_approval_api import approve
from test_claims_api import CLAIMS, REPORTS, mod, photo, post, update
from test_handover_api import confirm, held, read, slip
from test_matching_api import matches, path, publish
from test_revoke_remove_api import revoke

CRON = "/api/v1/internal/cron/expire-reports"


@pytest.fixture
def cron(monkeypatch):
    value = token_urlsafe()
    monkeypatch.setenv("CRON_SECRET", value)
    return {"X-Cron-Secret": value}


def test_v10_public_feed_and_search_unchanged(isolated_accounts):
    account, guest = isolated_accounts
    owner = account()
    lost = publish(owner)
    publish(owner, False)
    response = guest.get(REPORTS[:-1], params={"q": "dong ho", "type": "LOST"})
    assert [r["id"] for r in response.json()["items"]] == [lost]


def test_v10_privacy_blur_and_orig_acl_intact(isolated_accounts):
    account, guest = isolated_accounts
    finder, other, claimant = account(), account(), account()
    found = publish(
        finder,
        False,
        True,
        categoryCode="DOCUMENTS_CARDS",
        title="Thẻ sinh viên",
        maskedIdentifier="***044",
    )
    assert post(claimant, found).status_code == 201
    item = guest.get(REPORTS + found).json()
    assert item["maskedIdentifier"] == "***044"
    url = REPORTS + found + "/images/" + item["images"][0]["id"] + "/url?variant="
    assert guest.get(url + "public").status_code == 200
    for viewer, expected in [
        (guest, 401),
        (other, 403),
        (claimant, 403),
        (finder, 200),
    ]:
        assert viewer.get(url + "orig").status_code == expected


def test_v10_csrf_still_enforced_after_cron_route(cron, isolated_accounts):
    account, _ = isolated_accounts
    user, finder = account(), account()
    lost, found = publish(user), publish(finder, False)
    del user.headers["X-CSRF-Token"]
    user.headers.update(cron)
    assert user.post(path(lost)).status_code == 403
    assert post(user, found).status_code == 403
    assert user.patch(REPORTS + lost, json={"title": "Mô tả mới"}).status_code == 403


def test_cr01_cron_auth_fail_closed_503_and_403(
    cron, isolated_accounts, monkeypatch, local_settings
):
    from fastapi.testclient import TestClient

    from app.main import create_app

    _, guest = isolated_accounts
    assert guest.post(CRON).status_code == 403
    assert (
        guest.post(CRON, headers={"X-Cron-Secret": token_urlsafe()}).status_code == 403
    )
    with TestClient(
        create_app(local_settings.model_copy(update={"cron_secret": None}))
    ) as disabled:
        assert disabled.post(CRON, headers=cron).status_code == 503


def test_cr01_30day_expiry_lazy_and_cron_idempotent(
    cron, isolated_accounts, monkeypatch
):
    account, guest = isolated_accounts
    owner, finder = account(), account()
    lost, found = publish(owner), publish(finder, False, True)
    state = guest.app.state
    now = state.clock.now_utc()
    monkeypatch.setattr(state.clock, "now_utc", lambda: now)
    with state.engine.begin() as db:
        assert db.scalar(
            text("SELECT expires_at-created_at FROM reports WHERE id=:id"),
            {"id": found},
        ) == timedelta(days=30)
    assert owner.get(matches(lost)).json()["items"]
    update(guest, "UPDATE reports SET expires_at=:now WHERE id=:id", now=now, id=found)
    assert [r["id"] for r in guest.get(REPORTS[:-1]).json()["items"]] == [lost]
    assert owner.get(matches(lost)).json()["items"] == []
    assert owner.post(path(lost)).json()["items"] == []
    old = publish(finder, False, True)
    assert post(owner, old, files=[photo()]).status_code == 201
    update(
        guest,
        "UPDATE reports SET status='RESOLVED',resolved_at=:cut WHERE id=:id",
        cut=now - timedelta(days=30),
        id=old,
    )
    closed = publish(owner, True, True)
    update(
        guest,
        "UPDATE reports SET status='CLOSED',updated_at=:cut WHERE id=:id",
        cut=now - timedelta(days=30),
        id=closed,
    )
    with state.engine.begin() as db:
        keys = set(
            db.scalars(
                text("""
            SELECT orig_r2_key FROM report_images WHERE report_id<>:id
            UNION SELECT blur_r2_key FROM report_images WHERE report_id<>:id
            UNION SELECT r2_key FROM claim_evidence_images
        """),
                {"id": found},
            )
        ) - {None}
    assert len(keys) >= 4
    original = state.storage.delete_objects
    attempted = set()

    def unavailable(batch):
        with state.engine.begin() as db:
            assert (
                db.scalar(
                    text(
                        "SELECT count(*) FROM reports WHERE media_purged_at IS NOT NULL"
                    )
                )
                == 2
            )
        attempted.update(batch)
        raise OSError

    monkeypatch.setattr(state.storage, "delete_objects", unavailable)
    first = guest.post(CRON, headers=cron)
    assert first.json() == {
        "expiredReportsCount": 1,
        "purgedReportsCount": 2,
        "queuedStorageKeys": len(keys),
        "deletedStorageKeys": 0,
        "failedStorageKeys": len(keys),
    }
    assert attempted == keys
    with state.engine.begin() as db:
        assert db.scalar(
            text("""SELECT count(*) FROM storage_cleanup_queue
            WHERE reason='PII_30D_PURGE' AND retry_count=1 AND last_attempt_at IS NOT NULL""")
        ) == len(keys)
    monkeypatch.setattr(state.storage, "delete_objects", original)
    empty = dict.fromkeys(first.json(), 0)
    assert guest.post(CRON, headers=cron).json() == empty | {
        "deletedStorageKeys": len(keys)
    }
    assert guest.post(CRON, headers=cron).json() == empty
    with state.engine.begin() as db:
        assert db.scalar(text("SELECT count(*) FROM storage_cleanup_queue")) == 0
        assert (
            db.scalar(
                text("SELECT count(*) FROM notifications WHERE type='REPORT_EXPIRED'")
            )
            == 1
        )
        assert (
            db.scalar(
                text(
                    "SELECT count(*) FROM audit_logs WHERE action='EXPIRE_REPORTS_CRON' AND actor_role='SYSTEM' AND report_id=:id"
                ),
                {"id": found},
            )
            == 1
        )
        assert db.scalar(
            text(
                "SELECT status='CLOSED' AND media_purged_at IS NULL FROM reports WHERE id=:id"
            ),
            {"id": found},
        )
        assert db.scalar(text("SELECT count(*) FROM claim_evidence_images")) == 0
        assert (
            db.scalar(
                text("SELECT count(*) FROM report_images WHERE report_id<>:id"),
                {"id": found},
            )
            == 0
        )


def test_v10_claim_approve_on_hold_revoke_restore_no_spam_penalty(isolated_accounts):
    account, _ = isolated_accounts
    staff, owner, rival = mod(account), account(), account()
    found = held(account())
    winner = post(owner, found).json()["id"]
    other = post(rival, found).json()["id"]
    created = read(rival, other).created_at
    assert approve(staff, winner).status_code == 200
    assert read(rival, other).status == "ON_HOLD"
    assert revoke(staff, winner).status_code == 200
    restored = read(rival, other)
    assert restored.status == "PENDING" and restored.created_at == created
    assert rival.post(CLAIMS + other + "/withdraw").status_code == 200
    for _ in range(2):
        update(
            rival,
            "UPDATE claims SET created_at=created_at-interval '15 minutes' WHERE found_report_id=:id",
            id=found,
        )
        another = post(rival, found)
        assert another.status_code == 201
        assert (
            rival.post(CLAIMS + another.json()["id"] + "/withdraw").status_code == 200
        )


def test_v10_handover_code_and_lost_auto_resolve_intact(isolated_accounts):
    account, _ = isolated_accounts
    staff, owner, finder = mod(account), account(), account()
    found, lost = held(finder), publish(owner)
    claim = post(owner, found, lost=lost).json()["id"]
    assert approve(staff, claim).status_code == 200
    code = slip(owner, claim)
    assert len(code) == 6
    assert confirm(finder, claim, handoverCode=code).status_code == 200
    assert read(owner, claim).status == "HANDED_OVER"
    for report in (lost, found):
        assert read(owner, report, "reports").status == "RESOLVED"


def test_v10_active_claim_409_precedes_cr01_429(isolated_accounts):
    account, _ = isolated_accounts
    owner, found = account(), held(account())
    for _ in range(2):
        ident = post(owner, found).json()["id"]
        assert owner.post(CLAIMS + ident + "/withdraw").status_code == 200
        update(
            owner,
            "UPDATE claims SET created_at=created_at-interval '15 minutes' WHERE id=:id",
            id=ident,
        )
    assert post(owner, found).status_code == 201
    duplicate = post(owner, found)
    assert duplicate.status_code == 409 and duplicate.json()["code"] == "ACTIVE_CLAIM"
    assert "Retry-After" not in duplicate.headers


def test_cr01_claim_antispam_returns_429_with_retry_after(
    isolated_accounts, monkeypatch
):
    account, guest = isolated_accounts
    owner, finder = account(), account()
    found = held(finder)
    now = guest.app.state.clock.now_utc()
    monkeypatch.setattr(guest.app.state.clock, "now_utc", lambda: now)
    for status in ("CANCELLED", "AUTO_CLOSED"):
        item = post(owner, found)
        assert item.status_code == 201
        update(
            owner,
            "UPDATE claims SET status=:s WHERE id=:id",
            s=status,
            id=item.json()["id"],
        )
    for attempt in range(3):
        response = post(owner, found)
        assert response.status_code == 201
        ident = response.json()["id"]
        assert owner.post(CLAIMS + ident + "/withdraw").status_code == 200
        update(
            owner,
            "UPDATE claims SET created_at=:at WHERE id=:id",
            at=now - timedelta(seconds=899, microseconds=900000),
            id=ident,
        )
        blocked = post(owner, found)
        assert blocked.status_code == 429
        if attempt == 2:
            assert blocked.json()["code"] == "CLAIM_MAX_ATTEMPTS_REACHED"
            assert "Retry-After" not in blocked.headers
        else:
            assert blocked.json()["code"] == "CLAIM_COOLDOWN_ACTIVE"
            assert blocked.headers["Retry-After"] == "1"
        update(
            owner,
            "UPDATE claims SET created_at=:at WHERE id=:id",
            at=now - timedelta(minutes=15),
            id=ident,
        )
    assert post(account(), found).status_code == 201
    assert post(owner, held(finder)).status_code == 201


def test_cr01_matching_v11_reduces_hard_negative_fp_without_hurting_recall():
    from evaluation.maintenance import evaluate_versions, hard_fp
    from evaluation.validation import CORPUS, DATASET, HOLDOUT

    frozen, unseen = evaluate_versions(DATASET, CORPUS, HOLDOUT)
    for before, after in (frozen, unseen):
        assert hard_fp(after) < hard_fp(before)
    assert frozen[1].group(0.55).recall >= frozen[0].group(0.55).recall
    assert (
        next(row for row in frozen[1].rows if row.pair["pairId"] == "P-01").total
        >= 0.55
    )
