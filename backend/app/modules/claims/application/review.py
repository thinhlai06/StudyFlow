from app.modules.notifications.ports import INotificationService
from app.modules.platform.ports import IAuditLogger, IClock
from app.modules.reports.ports import IReportStatusPort

from ..domain.policy import independent, reopen, review_decision


class ClaimReview:
    """The caller owns the transaction, including the refreshed case."""

    def __init__(
        self,
        repo,
        reports: IReportStatusPort,
        audit: IAuditLogger,
        notifications: INotificationService,
        clock: IClock,
    ):
        self.repo, self.reports, self.audit = repo, reports, audit
        self.notifications, self.clock = notifications, clock

    def request_more_info(self, claim_id, moderator_id, question):
        return self._decide(claim_id, moderator_id, question, True)

    def reject_claim(self, claim_id, moderator_id, reason):
        return self._decide(claim_id, moderator_id, reason, False)

    def _decide(self, ident, actor, reason, ask):
        found_id = self.repo.parent(ident)
        found = self.reports.lock_reports_for_update([found_id])[found_id]
        independent(found.reporter_id, actor, self.repo.has_claim(found_id, actor))
        row = self.repo.get(ident, lock=True)
        reason = review_decision(row.status, ask, reason)
        status = "NEED_MORE_INFO" if ask else "REJECTED"
        self.repo.review(ident, actor, status, reason, self.clock.now_utc())
        if not ask and reopen(found.status, self.repo.has_active(found_id)):
            self.reports.mark_open(found_id)
        self.notifications.notify(
            row.claimant_id,
            "CLAIM_" + status,
            "Cần bổ sung bằng chứng" if ask else "Yêu cầu chưa được duyệt",
            "Mở yêu cầu nhận đồ để xem phản hồi của kiểm duyệt viên.",
            f"/reports/{found_id}?claimId={ident}",
        )
        self.audit.record(
            actor,
            "MODERATOR",
            "REQUEST_MORE_INFO" if ask else "REJECT_CLAIM",
            "CLAIM",
            ident,
            found_id,
            reason,
            {"proofLength": len(row.proof_text)} if ask else {},
        )
        return found_id
