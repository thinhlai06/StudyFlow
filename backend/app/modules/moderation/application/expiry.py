from collections.abc import Callable
from datetime import timedelta

from app.modules.claims.ports import IClaimMediaPort
from app.modules.notifications.ports import INotificationService
from app.modules.platform.ports import (
    IAuditLogger,
    IClock,
    IStorageCleanupQueue,
    IUnitOfWork,
)
from app.modules.reports.ports import IReportExpiryPort


class Expiry:
    def __init__(
        self,
        reports: IReportExpiryPort,
        claims: IClaimMediaPort,
        notifications: INotificationService,
        audit: IAuditLogger,
        queue: IStorageCleanupQueue,
        delete: Callable[[list[str]], None],
        clock: IClock,
        work: IUnitOfWork,
    ):
        self.reports, self.claims = reports, claims
        self.notifications, self.audit = notifications, audit
        self.queue, self.delete = queue, delete
        self.clock, self.work = clock, work

    def run(self):
        now = self.clock.now_utc()
        expired, purge = 0, []
        with self.work:
            for row in self.reports.lock_due(now, now - timedelta(days=30)):
                if row.status != "OPEN":
                    purge.append(row.id)
                    continue
                self.reports.close(row.id, "CLOSED", now)
                self.notifications.notify(
                    row.reporter_id,
                    "REPORT_EXPIRED",
                    "Tin của bạn đã hết hạn",
                    f"Tin {row.case_code} đã tự đóng sau 30 ngày. Bạn có thể xem lại trong trang cá nhân.",
                    "/me",
                )
                self.audit.record(
                    None,
                    "SYSTEM",
                    "EXPIRE_REPORTS_CRON",
                    "REPORT",
                    row.id,
                    row.id,
                    None,
                    {},
                )
                expired += 1
            queued = []
            if purge:
                keys = self.reports.detach_media(purge, now)
                keys.extend(self.claims.collect_evidence_r2_keys_for_reports(purge))
                queued = self.queue.enqueue(keys, "PII_30D_PURGE")
            self.work.commit()
        deleted, failed = self._sweep()
        return {
            "expiredReportsCount": expired,
            "purgedReportsCount": len(purge),
            "queuedStorageKeys": len(queued),
            "deletedStorageKeys": deleted,
            "failedStorageKeys": failed,
        }

    def _sweep(self):
        # No SQL transaction during storage I/O. A failed key is visited once per run.
        after = None
        deleted = failed = 0
        while True:
            with self.work:
                batch = self.queue.pending_batch(after, 100)
            if not batch:
                return deleted, failed
            successes, failures = [], []
            for item in batch:
                try:
                    self.delete([item.r2_key])
                except OSError:
                    failures.append(item.id)
                else:
                    successes.append(item.id)
            with self.work:
                self.queue.mark_deleted(successes)
                for ident in failures:
                    self.queue.record_failure(ident, self.clock.now_utc())
                self.work.commit()
            deleted += len(successes)
            failed += len(failures)
            after = batch[-1]
