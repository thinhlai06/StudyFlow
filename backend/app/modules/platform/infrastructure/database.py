import json
from datetime import UTC, datetime
from uuid import UUID, uuid4

from sqlalchemy import text
from sqlalchemy.orm import Session

from ..ports import AuditLogRecord, CleanupItem, IClock


class SystemClock:
    def now_utc(self) -> datetime:
        return datetime.now(UTC)


class SqlAlchemyUnitOfWork:
    """The request owns the session. Only the use case may commit."""

    def __init__(self, session: Session):
        self.session = session

    def __enter__(self):
        return self

    def __exit__(self, exc_type, exc, tb) -> None:
        if self.session.in_transaction():
            self.rollback()

    def commit(self) -> None:
        self.session.commit()

    def flush(self) -> None:
        self.session.flush()

    def rollback(self) -> None:
        self.session.rollback()


class AuditRepo:
    def __init__(self, session: Session, clock: IClock):
        self.session = session
        self.clock = clock

    def record(
        self,
        actor_id: UUID | None,
        actor_role: str,
        action: str,
        entity_type: str,
        entity_id: UUID,
        report_id: UUID | None,
        reason: str | None,
        metadata: dict,
    ) -> None:
        self.session.execute(
            text("""
            INSERT INTO audit_logs
                (id, actor_id, actor_role, action, entity_type, entity_id,
                 report_id, reason, metadata, created_at)
            VALUES (:id, :actor, :role, :action, :kind, :entity,
                    :report, :reason, CAST(:metadata AS jsonb), :now)
        """),
            {
                "id": uuid4(),
                "actor": actor_id,
                "role": actor_role,
                "action": action,
                "kind": entity_type,
                "entity": entity_id,
                "report": report_id,
                "reason": reason,
                "metadata": json.dumps(metadata),
                "now": self.clock.now_utc(),
            },
        )

    def list_by_report(self, report_id: UUID) -> list[AuditLogRecord]:
        rows = self.session.execute(
            text("""
            SELECT * FROM audit_logs WHERE report_id = :report
            ORDER BY created_at DESC, id DESC
        """),
            {"report": report_id},
        )
        return [AuditLogRecord(**row) for row in rows.mappings()]

    def count_by_report(self, report_id: UUID) -> int:
        return self.session.scalar(
            text("SELECT count(*) FROM audit_logs WHERE report_id = :report"),
            {"report": report_id},
        )


class StorageCleanupQueue:
    def __init__(self, session: Session, clock: IClock):
        self.session = session
        self.clock = clock

    def enqueue(self, r2_keys: list[str], reason: str) -> list[UUID]:
        ids = {key: uuid4() for key in r2_keys}
        if r2_keys:
            self.session.execute(
                text("""
                INSERT INTO storage_cleanup_queue (id, r2_key, reason, created_at)
                VALUES (:id, :key, :reason, :now)
            """),
                [
                    {
                        "id": ids[key],
                        "key": key,
                        "reason": reason,
                        "now": self.clock.now_utc(),
                    }
                    for key in ids
                ],
            )
        return list(ids.values())

    def pending_batch(self, after, limit):
        cursor = "WHERE (created_at,id) > (:at,:id)" if after else ""
        params = {"limit": limit}
        if after:
            params.update(at=after.created_at, id=after.id)
        rows = self.session.execute(
            text(f"""
            SELECT * FROM storage_cleanup_queue {cursor}
            ORDER BY created_at, id LIMIT :limit
        """),
            params,
        )
        return [CleanupItem(**row) for row in rows.mappings()]

    def fetch_pending(self, limit: int, max_retries: int = 5) -> list[CleanupItem]:
        rows = self.session.execute(
            text("""
            SELECT * FROM storage_cleanup_queue WHERE retry_count < :maximum
            ORDER BY created_at, id LIMIT :amount
        """),
            {"maximum": max_retries, "amount": limit},
        )
        return [CleanupItem(**row) for row in rows.mappings()]

    def mark_deleted(self, ids: list[UUID]) -> None:
        if ids:
            self.session.execute(
                text("DELETE FROM storage_cleanup_queue WHERE id = ANY(:ids)"),
                {"ids": ids},
            )

    def record_failure(self, id: UUID, now_utc: datetime) -> None:
        self.session.execute(
            text("""
            UPDATE storage_cleanup_queue SET retry_count = retry_count + 1,
                last_attempt_at = :now WHERE id = :id
        """),
            {"now": now_utc, "id": id},
        )
