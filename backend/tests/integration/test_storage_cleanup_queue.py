from datetime import UTC, datetime

import pytest


def test_rollback_keeps_storage_queue_empty(session):
    from app.modules.platform.infrastructure.database import (
        SqlAlchemyUnitOfWork,
        StorageCleanupQueue,
        SystemClock,
    )

    queue = StorageCleanupQueue(session, SystemClock())
    with pytest.raises(RuntimeError), SqlAlchemyUnitOfWork(session):
        queue.enqueue(["a.webp"], "REPORT_REMOVED")
        raise RuntimeError()
    assert queue.fetch_pending(10) == []


def test_failed_deletion_survives_and_retry_limit_is_respected(session):
    from app.modules.platform.infrastructure.database import (
        SqlAlchemyUnitOfWork,
        StorageCleanupQueue,
        SystemClock,
    )

    queue = StorageCleanupQueue(session, SystemClock())
    now = datetime(2026, 1, 1, tzinfo=UTC)
    with SqlAlchemyUnitOfWork(session) as work:
        queue.enqueue(["a.webp", "b.webp"], "IMAGE_DELETED")
        work.commit()
    assert len(queue.fetch_pending(1)) == 1
    first, second = queue.fetch_pending(10)
    queue.record_failure(first.id, now)
    queue.mark_deleted([second.id])
    (item,) = queue.fetch_pending(10)
    assert (item.r2_key, item.retry_count, item.last_attempt_at) == (
        first.r2_key,
        1,
        now,
    )
    for _ in range(4):
        queue.record_failure(first.id, now)
    assert queue.fetch_pending(10) == []
    assert queue.fetch_pending(10, max_retries=6)[0].retry_count == 5
