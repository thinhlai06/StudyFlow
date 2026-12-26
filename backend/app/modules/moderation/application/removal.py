from collections.abc import Callable

from app.modules.claims.ports import IClaimQueryPort, IClaimResolutionPort
from app.modules.notifications.ports import INotificationService
from app.modules.platform.ports import (
    IAuditLogger,
    IClock,
    IStorageCleanupQueue,
    IUnitOfWork,
)
from app.modules.reports.ports import IReportReadPort, IReportStatusPort

from ..domain.policy import require_removable


class Removal:
    def __init__(
        self,
        reports: IReportReadPort,
        status: IReportStatusPort,
        claims: IClaimQueryPort,
        decisions: IClaimResolutionPort,
        notifications: INotificationService,
        audit: IAuditLogger,
        cleanup: IStorageCleanupQueue,
        delete: Callable[[list[str]], None],
        clock: IClock,
        work: IUnitOfWork,
    ):
        self.reports, self.status = reports, status
        self.claims, self.decisions = claims, decisions
        self.notifications, self.audit = notifications, audit
        self.cleanup, self.delete = cleanup, delete
        self.clock, self.work = clock, work

    def remove(self, actor, ident, reason):
        while True:
            with self.work:
                related = self.claims.linked_found_ids(ident)
                locked = self.status.lock_reports_for_update(sorted(related | {ident}))
                report = locked[ident]
                require_removable(report.status)
                self.claims.require_independent(ident, report.reporter_id)
                if report.type == "LOST" and not self.claims.linked_found_ids(
                    ident
                ).issubset(locked):
                    # A new submission committed before the LOST lock. Reacquire in order.
                    continue
                keys = self.reports.list_report_image_r2_keys(ident)
                if report.type == "FOUND":
                    keys.extend(
                        self.decisions.cancel_all_open_claims_for_removed_report(
                            ident, actor, reason
                        )
                    )
                else:
                    self.decisions.unlink_removed_lost_report(ident)
                self.status.mark_removed(ident)
                ids = self.cleanup.enqueue(keys, "REPORT_REMOVED")
                self.notifications.notify(
                    report.reporter_id,
                    "REPORT_REMOVED",
                    "Tin của bạn đã được gỡ",
                    "Kiểm duyệt viên đã gỡ tin. Bạn có thể xem trạng thái trong trang cá nhân.",
                    "/me",
                )
                self.audit.record(
                    actor,
                    "MODERATOR",
                    "REMOVE_REPORT",
                    "REPORT",
                    ident,
                    ident,
                    reason,
                    {},
                )
                detail, *_ = self.reports.get_moderation_report_detail(ident)
                result = {
                    **self.reports.claim_card(ident),
                    "publicDescription": detail.public_description,
                    "images": [],
                    "isOwner": False,
                    "canSubmitClaim": False,
                }
                self.work.commit()
                break
        if keys:
            self._purge(keys, ids)
        return result

    def _purge(self, keys, ids):
        # No database locks during storage I/O. Only acknowledge this removal's batch.
        try:
            self.delete(keys)
        except OSError:
            with self.work:
                now = self.clock.now_utc()
                for ident in ids:
                    self.cleanup.record_failure(ident, now)
                self.work.commit()
        else:
            with self.work:
                self.cleanup.mark_deleted(ids)
                self.work.commit()
