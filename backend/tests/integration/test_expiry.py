from concurrent.futures import ThreadPoolExecutor
from secrets import token_hex
from threading import Barrier
from time import sleep

import pytest
from sqlalchemy import text
from test_claims_api import update
from test_matching_api import publish

from app.modules.platform.infrastructure.database import StorageCleanupQueue

CRON = "/api/v1/internal/cron/expire-reports"


@pytest.fixture
def headers(monkeypatch):
    secret = token_hex()
    monkeypatch.setenv("CRON_SECRET", secret)
    return {"X-Cron-Secret": secret}


def test_concurrent_expiry_sweeps_once(headers, isolated_accounts, monkeypatch):
    account, guest = isolated_accounts
    owner = account()
    publish(owner)
    publish(owner, False, True)
    now = guest.app.state.clock.now_utc()
    monkeypatch.setattr(guest.app.state.clock, "now_utc", lambda: now)
    update(guest, "UPDATE reports SET expires_at=:now WHERE type='LOST'", now=now)
    update(
        guest,
        "UPDATE reports SET status='CLOSED', updated_at=:now-interval '31 days' WHERE type='FOUND'",
        now=now,
    )
    barrier = Barrier(2)
    deleted = []

    def slow_delete(keys):
        sleep(0.05)
        deleted.extend(keys)

    def run(client):
        barrier.wait(timeout=10)
        return client.post(CRON, headers=headers).json()

    monkeypatch.setattr(guest.app.state.storage, "delete_objects", slow_delete)
    with ThreadPoolExecutor(2) as pool:
        responses = list(pool.map(run, [guest, owner]))
    for key in (
        "expiredReportsCount",
        "purgedReportsCount",
        "queuedStorageKeys",
        "deletedStorageKeys",
    ):
        assert sum(r[key] for r in responses) == (2 if "Keys" in key else 1), key
    assert len(set(deleted)) == len(deleted) == 2


def test_enqueue_failure_rolls_back_media_and_expiry(
    headers, isolated_accounts, monkeypatch
):
    account, guest = isolated_accounts
    owner = account()
    publish(owner)
    publish(owner, False, True)
    now = guest.app.state.clock.now_utc()
    monkeypatch.setattr(guest.app.state.clock, "now_utc", lambda: now)
    update(guest, "UPDATE reports SET expires_at=:now WHERE type='LOST'", now=now)
    update(
        guest,
        "UPDATE reports SET status='CLOSED', updated_at=:now-interval '31 days' WHERE type='FOUND'",
        now=now,
    )

    def fail(*args):
        raise RuntimeError

    monkeypatch.setattr(StorageCleanupQueue, "enqueue", fail)
    with pytest.raises(RuntimeError):
        guest.post(CRON, headers=headers)
    with guest.app.state.engine.begin() as db:
        assert db.scalar(text("SELECT count(*) FROM reports WHERE status='OPEN'")) == 1
        assert (
            db.scalar(
                text("SELECT count(*) FROM reports WHERE media_purged_at IS NOT NULL")
            )
            == 0
        )
        assert db.scalar(text("SELECT count(*) FROM report_images")) == 1
        assert db.scalar(text("SELECT count(*) FROM audit_logs")) == 0
        assert (
            db.scalar(
                text("SELECT count(*) FROM notifications WHERE type='REPORT_EXPIRED'")
            )
            == 0
        )
