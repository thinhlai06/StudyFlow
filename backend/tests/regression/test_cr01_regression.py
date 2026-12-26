from datetime import timedelta
from secrets import token_urlsafe

import pytest
from sqlalchemy import text
from test_claims_api import REPORTS, photo, post, update
from test_matching_api import matches, path, publish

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
