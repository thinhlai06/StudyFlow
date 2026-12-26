from app.modules.notifications.ports import INotificationService
from app.modules.platform.ports import IAuditLogger, IClock
from app.modules.reports.ports import IReportStatusPort

from ..domain.policy import (
    approval,
    approval_note,
    independent,
    reopen,
    require_approval,
    review_decision,
)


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

    def _lock(self, ident, actor):
        found_id = self.repo.parent(ident)
        found = self.reports.lock_reports_for_update([found_id])[found_id]
        independent(found.reporter_id, actor, self.repo.has_claim(found_id, actor))
        return found, self.repo.get(ident, lock=True)

    def approve_claim(self, claim_id, moderator_id, note):
        found, row = self._lock(claim_id, moderator_id)
        note = approval_note(note)
        now = self.clock.now_utc()
        code, expires = approval(found.status, row.status, now)
        self.repo.approve(row, moderator_id, code, expires, now)
        self.reports.mark_awaiting_handover(found.id)
        self.notifications.notify(
            row.claimant_id,
            "CLAIM_APPROVED",
            "Yêu cầu nhận đồ đã được duyệt",
            "Mở phiếu nhận đồ để xem nơi nhận và thời hạn bàn giao.",
            f"/reports/{found.id}?claimId={claim_id}",
        )
        if found.handover_mode == "HELD_BY_FINDER":
            self.notifications.notify(
                found.reporter_id,
                "CLAIM_APPROVED",
                "Đã xác minh người nhận đồ",
                "Chỉ trao đồ khi gặp trực tiếp và xác nhận bàn giao thành công.",
                f"/reports/{found.id}",
            )
        self.audit.record(
            moderator_id,
            "MODERATOR",
            "APPROVE_CLAIM",
            "CLAIM",
            claim_id,
            found.id,
            note,
            {},
        )
        return found.id

    def revoke_approval(self, claim_id, moderator_id, reason):
        found, row = self._lock(claim_id, moderator_id)
        require_approval(found.status, row.status)
        self.repo.revoke(row, moderator_id, reason, self.clock.now_utc())
        if self.repo.has_active(found.id):
            self.reports.mark_under_verification(found.id)
        else:
            self.reports.mark_open(found.id)
        self.notifications.notify(
            row.claimant_id,
            "CLAIM_REVOKED",
            "Đã thu hồi phê duyệt",
            "Phiếu nhận đồ hết hiệu lực. Vui lòng kiểm tra lại yêu cầu của bạn.",
            "/me",
        )
        if found.handover_mode == "HELD_BY_FINDER":
            self.notifications.notify(
                found.reporter_id,
                "CLAIM_REVOKED",
                "Tạm dừng bàn giao đồ",
                "Phê duyệt đã được thu hồi. Vui lòng giữ lại đồ và chờ thông báo mới.",
                f"/reports/{found.id}",
            )
        self.audit.record(
            moderator_id,
            "MODERATOR",
            "REVOKE_APPROVAL",
            "CLAIM",
            claim_id,
            found.id,
            reason,
            {},
        )
        return found.id

    def cancel_all_open_claims_for_removed_report(self, found_id, moderator_id, reason):
        users = self.repo.cancel_open(found_id, moderator_id, self.clock.now_utc())
        for user in users:
            self.notifications.notify(
                user,
                "REPORT_REMOVED",
                "Tin nhặt được đã được gỡ",
                "Yêu cầu nhận đồ đã được hủy. Việc này không ảnh hưởng đến hồ sơ của bạn.",
                "/me",
            )
        return self.repo.remove_evidence(found_id)

    def unlink_removed_lost_report(self, lost_id):
        self.repo.unlink(lost_id, self.clock.now_utc())

    def _decide(self, ident, actor, reason, ask):
        found, row = self._lock(ident, actor)
        found_id = found.id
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
