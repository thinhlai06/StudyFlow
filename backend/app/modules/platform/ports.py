from collections.abc import Callable
from dataclasses import dataclass
from datetime import datetime
from typing import Protocol, Self
from uuid import UUID

from .domain.text_norm import normalize_vietnamese_ascii, tokenize_vietnamese
from .errors import ConflictError, DomainError, ForbiddenError, NotFoundError
from .events import LostReportResolvedEvent, ReportPublishedEvent

__all__ = [
    "AuditLogRecord",
    "CleanupItem",
    "ConflictError",
    "DomainError",
    "ForbiddenError",
    "IAuditLogReader",
    "IAuditLogger",
    "IClock",
    "IDomainEventBus",
    "IFileStorage",
    "IStorageCleanupQueue",
    "IUnitOfWork",
    "LostReportResolvedEvent",
    "NotFoundError",
    "ReportPublishedEvent",
    "normalize_vietnamese_ascii",
    "tokenize_vietnamese",
]


class IClock(Protocol):
    def now_utc(self) -> datetime: ...


class IFileStorage(Protocol):
    def put_bytes(self, key: str, data: bytes, content_type: str) -> None: ...
    def delete_objects(self, keys: list[str]) -> None: ...
    def presign_get(
        self, key: str, expires_seconds: int, cache_control: str
    ) -> str: ...


class IUnitOfWork(Protocol):
    def __enter__(self) -> Self: ...
    def __exit__(self, exc_type, exc, tb) -> None: ...
    def commit(self) -> None: ...
    def rollback(self) -> None: ...
    def flush(self) -> None: ...


class IDomainEventBus(Protocol):
    def publish(self, event: object) -> None: ...
    def subscribe(self, event_type: type, handler: Callable) -> None: ...


@dataclass(frozen=True)
class AuditLogRecord:
    id: UUID
    actor_id: UUID | None
    actor_role: str
    action: str
    entity_type: str
    entity_id: UUID
    report_id: UUID | None
    reason: str | None
    metadata: dict
    created_at: datetime


class IAuditLogger(Protocol):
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
    ) -> None: ...


class IAuditLogReader(Protocol):
    def list_by_report(self, report_id: UUID) -> list[AuditLogRecord]: ...
    def count_by_report(self, report_id: UUID) -> int: ...


@dataclass(frozen=True)
class CleanupItem:
    id: UUID
    r2_key: str
    reason: str
    retry_count: int
    created_at: datetime
    last_attempt_at: datetime | None


class IStorageCleanupQueue(Protocol):
    def enqueue(self, r2_keys: list[str], reason: str) -> list[UUID]: ...
    def pending_batch(
        self, after: CleanupItem | None, limit: int
    ) -> list[CleanupItem]: ...
    def fetch_pending(self, limit: int, max_retries: int = 5) -> list[CleanupItem]: ...
    def mark_deleted(self, ids: list[UUID]) -> None: ...
    def record_failure(self, id: UUID, now_utc: datetime) -> None: ...
