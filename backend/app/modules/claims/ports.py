from dataclasses import dataclass
from datetime import datetime
from typing import Protocol
from uuid import UUID


@dataclass(frozen=True)
class QueueGroup:
    id: UUID
    case_code: str
    title: str
    status: str
    category_code: str
    handover_mode: str
    category_name: str
    sensitive: bool
    zone_name: str | None
    total: int
    pending: int
    oldest: datetime | None
    expires: datetime | None
    approved_name: str | None


@dataclass(frozen=True)
class ReviewClaim:
    id: UUID
    claimant_id: UUID
    status: str
    pre_hold_status: str | None
    proof_text: str
    moderator_note: str | None
    lost_report_id: UUID | None
    handover_attempts: int
    handover_expires_at: datetime | None
    created_at: datetime
    rejections: int


@dataclass(frozen=True)
class Evidence:
    id: UUID
    r2_key: str
    sort_order: int


@dataclass(frozen=True)
class DashboardClaimStats:
    pending: int
    overdue: int


class IClaimQueryPort(Protocol):
    def linked_found_ids(self, lost_id: UUID) -> set[UUID]: ...
    def require_independent(self, found_id: UUID, reporter_id: UUID) -> None: ...
    def list_claims_for_found_report(
        self, found_id: UUID
    ) -> tuple[list[ReviewClaim], dict[UUID, list[Evidence]]]: ...
    def count_past_rejections(self, user_id: UUID) -> int: ...
    def list_queue_grouped_by_found(
        self, status_tab, page, page_size
    ) -> tuple[int, list[QueueGroup]]: ...
    def list_finder_handovers(self, finder_user_id: UUID): ...
    def get_dashboard_claim_stats(self, now_utc: datetime) -> DashboardClaimStats: ...


class IClaimResolutionPort(Protocol):
    def approve_claim(
        self, claim_id: UUID, moderator_id: UUID, note: str | None
    ) -> UUID: ...
    def request_more_info(self, claim_id, moderator_id, question): ...
    def reject_claim(self, claim_id, moderator_id, reason): ...
    def revoke_approval(
        self, claim_id: UUID, moderator_id: UUID, reason: str
    ) -> UUID: ...
    def cancel_all_open_claims_for_removed_report(
        self, found_id, moderator_id, reason
    ) -> list[str]: ...
    def unlink_removed_lost_report(self, lost_id: UUID): ...


class IClaimMediaPort(Protocol):
    def collect_evidence_r2_keys_for_reports(
        self, report_ids: list[UUID]
    ) -> list[str]: ...
