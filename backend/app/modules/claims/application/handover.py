from app.modules.notifications.ports import INotificationService
from app.modules.platform.ports import IAuditLogger, IClock, IUnitOfWork
from app.modules.reports.ports import IReportStatusPort

from ..domain.handover import (
    MAX_ATTEMPTS,
    check_confirmation,
    handover_note,
    incorrect_code,
    matches,
)
from ..domain.policy import reopen
from .service import instant


class Handover:
    def __init__(
        self,
        repo,
        work: IUnitOfWork,
        reports: IReportStatusPort,
        audit: IAuditLogger,
        notifications: INotificationService,
        clock: IClock,
    ):
        self.repo, self.work, self.reports = repo, work, reports
        self.audit, self.notifications, self.clock = audit, notifications, clock

    def list_finder_handovers(self, finder_user_id):
        return {
            "items": [
                {
                    "claimId": r.id,
                    "foundReportId": r.found_report_id,
                    "foundCaseCode": r.case_code,
                    "foundTitle": r.title,
                    "claimantDisplayName": r.full_name,
                    "handoverExpiresAt": instant(r.handover_expires_at),
                    "handoverAttempts": r.handover_attempts,
                    "maxHandoverAttempts": MAX_ATTEMPTS,
                    "isHandoverLocked": r.handover_attempts >= MAX_ATTEMPTS,
                }
                for r in self.repo.list_finder_handovers(finder_user_id)
            ]
        }

    def _lock_reports(self, lost_id, found_id=None):
        ids = {found_id} if found_id else set()
        if lost_id:
            ids.add(lost_id)
            ids.update(self.repo.other_found_ids(lost_id))
        locked = self.reports.lock_reports_for_update(sorted(ids))
        # Submissions also lock LOST. A previously unseen sibling requires a fresh
        # ordered acquisition, never a second lock out of order.
        if lost_id and not self.repo.other_found_ids(lost_id).issubset(locked):
            return None
        return locked

    def _withdraw_siblings(self, lost_id, locked, now):
        for ident in self.repo.withdraw_linked(lost_id, now):
            if reopen(locked[ident].status, self.repo.has_active(ident)):
                self.reports.mark_open(ident)

    def on_lost_resolved(self, event):
        # Owner-initiated resolution publishes only after the reports transaction.
        while True:
            with self.work:
                locked = self._lock_reports(event.report_id)
                if locked is None:
                    continue
                if locked[event.report_id].status == "RESOLVED":
                    self._withdraw_siblings(
                        event.report_id, locked, self.clock.now_utc()
                    )
                self.work.commit()
                return

    def confirm(self, actor, ident, data) -> dict:
        while True:
            with self.work:
                initial = self.repo.get(ident)
                locked = self._lock_reports(
                    initial.lost_report_id, initial.found_report_id
                )
                if locked is None:
                    continue  # Leaving the unit of work releases the entire set.
                row = self.repo.get(ident, lock=True)
                if row.lost_report_id != initial.lost_report_id:
                    continue
                found = locked[row.found_report_id]
                now = self.clock.now_utc()
                check_confirmation(
                    actor, found, row, now, data.get("verifiedStudentId")
                )
                if not matches(data.get("handoverCode"), row.handover_code):
                    attempts = self.repo.record_miss(ident, now)
                    self.work.commit()
                    raise incorrect_code(attempts)
                note = handover_note(data.get("note"), row.handover_code)
                result = self._complete(actor, found, row, locked, now, note)
                self.work.commit()
                return result

    def _complete(self, actor, found, row, locked, now, note):
        self.repo.complete(row, now)
        self.reports.mark_resolved(found.id, now)
        lost = locked.get(row.lost_report_id)
        resolved = lost is not None and lost.status == "OPEN"
        if resolved:
            self.reports.mark_resolved(lost.id, now)
            self._withdraw_siblings(lost.id, locked, now)

        for user in (row.claimant_id, found.reporter_id):
            self.notifications.notify(
                user,
                "HANDOVER_COMPLETED",
                "Đã bàn giao đồ",
                "Việc trao trả đã được xác nhận. Cảm ơn bạn đã cùng CampusFind tìm lại đồ thất lạc.",
                f"/reports/{found.id}",
            )
        self.audit.record(
            actor.id,
            actor.role,
            "CONFIRM_HANDOVER",
            "CLAIM",
            row.id,
            found.id,
            note,
            {"linkedLostReportResolved": resolved},
        )
        return {
            "claimId": row.id,
            "claimStatus": "HANDED_OVER",
            "foundReportId": found.id,
            "foundReportStatus": "RESOLVED",
            "handedOverAt": instant(now),
            "linkedLostReportResolved": resolved,
            **({"linkedLostReportId": lost.id} if lost else {}),
        }
