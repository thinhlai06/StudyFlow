from app.modules.auth.ports import IUserLookup
from app.modules.claims.ports import IClaimQueryPort, IClaimResolutionPort
from app.modules.matching.ports import IMatchingService
from app.modules.platform.ports import (
    IAuditLogReader,
    IClock,
    IFileStorage,
    IUnitOfWork,
    NotFoundError,
)
from app.modules.reports.ports import IReportReadPort

from ..domain.policy import (
    alert_for,
    decision_reason,
    history,
    instant,
    overdue,
    recovery_rate,
)
from .removal import Removal


def queue_item(row, tab, now):
    awaiting = tab == "AWAITING_HANDOVER"
    return {
        "foundReportId": row.id,
        "caseCode": row.case_code,
        "title": row.title,
        "categoryCode": row.category_code,
        "categoryName": row.category_name,
        "isSensitiveCategory": row.sensitive,
        "zoneName": row.zone_name,
        "handoverMode": row.handover_mode,
        "status": row.status,
        "pendingClaimCount": row.pending,
        "totalClaimCount": row.total,
        "oldestWaitingAt": instant(row.oldest),
        "handoverExpiresAt": instant(row.expires) if awaiting else None,
        "approvedClaimantName": row.approved_name if awaiting else None,
        "isOverdue": overdue(tab, row.oldest, row.expires, now),
    }


def breakdown(pair):
    if not pair:
        return None
    return {
        "textScore": pair.text_score,
        "imageScore": pair.image_score,
        "contextScore": pair.context_score,
        "totalScore": pair.total_score,
        "usedImageWeight": pair.used_image_weight,
    }


class Workbench:
    def __init__(
        self,
        actor,
        claims: IClaimQueryPort,
        decisions: IClaimResolutionPort,
        reports: IReportReadPort,
        users: IUserLookup,
        matches: IMatchingService,
        audit: IAuditLogReader,
        storage: IFileStorage,
        clock: IClock,
        work: IUnitOfWork,
        removal: Removal,
    ):
        self.actor, self.claims, self.decisions, self.reports = (
            actor,
            claims,
            decisions,
            reports,
        )
        self.users, self.matches, self.audit = users, matches, audit
        self.storage, self.clock, self.work = storage, clock, work
        self.removal = removal

    def dashboard(self):
        reports = self.reports.get_dashboard_report_stats()
        claims = self.claims.get_dashboard_claim_stats(self.clock.now_utc())
        return {
            "openReportsCount": reports.opened,
            "pendingClaimsCount": claims.pending,
            "awaitingHandoverCount": reports.awaiting,
            "overdueHandoverCount": claims.overdue,
            "resolvedReportsCount": reports.resolved,
            "recoveryRatePercent": recovery_rate(reports.resolved, reports.total_found),
            "byCategory": reports.by_category,
            "byZone": reports.by_zone,
        }

    def queue(self, tab, page, size):
        total, rows = self.claims.list_queue_grouped_by_found(tab, page, size)
        now = self.clock.now_utc()
        return {
            "items": [queue_item(row, tab, now) for row in rows],
            "meta": {
                "page": page,
                "pageSize": size,
                "totalItems": total,
                "totalPages": (total + size - 1) // size,
            },
        }

    def _report(self, ident):
        result = self.reports.get_moderation_report_detail(ident)
        self.claims.require_independent(ident, result[0].reporter_id)
        return result

    def audit_logs(self, ident):
        report, *_ = self._report(ident)
        logs = self.audit.list_by_report(ident)
        claims, _ = self.claims.list_claims_for_found_report(ident)
        targets = {c.id: c.claimant_id for c in claims}
        users = self.users.get_by_ids(
            list(set(targets.values()) | {e.actor_id for e in logs if e.actor_id})
        )
        items = []
        for e in logs:
            user = users.get(e.actor_id)
            target = (
                users.get(targets.get(e.entity_id))
                if e.entity_type == "CLAIM"
                else None
            )
            items.append(
                {
                    "id": e.id,
                    "actorName": user.full_name if user else "Hệ thống",
                    "actorRole": e.actor_role,
                    "action": e.action,
                    "entityType": e.entity_type,
                    "entityId": e.entity_id,
                    "targetSummary": target.full_name if target else report.case_code,
                    "reason": e.reason,
                    "createdAt": instant(e.created_at),
                }
            )
        return {"items": items}

    def _sign(self, key):
        return self.storage.presign_get(key, 300, "private, no-store")

    def _claim(self, row, claimant, photos, lost, found, logs, pairs, by_lost):
        if lost and lost.reporter_id != claimant.id:
            lost = None
        return {
            "id": row.id,
            "claimantId": claimant.id,
            "claimantName": claimant.full_name,
            "claimantEmail": claimant.email,
            "claimantAccountCreatedAt": instant(claimant.created_at),
            "claimantPastRejections": row.rejections,
            "status": row.status,
            "preHoldStatus": row.pre_hold_status,
            "proofText": row.proof_text,
            "qaHistory": history(row, logs),
            "moderatorNote": row.moderator_note,
            "linkedLostReportId": lost.id if lost else None,
            "linkedLostCaseCode": lost.case_code if lost else None,
            "linkedLostTitle": lost.title if lost else None,
            "linkedLostPrivateProofNote": lost.private_proof_note if lost else None,
            "linkedLostCreatedBeforeFound": bool(
                lost and lost.created_at < found.created_at
            ),
            "linkedMatchBreakdown": breakdown(by_lost.get(lost.id)) if lost else None,
            "poachingAlert": alert_for(row.claimant_id, pairs),
            "evidencePhotos": [
                {
                    "id": image.id,
                    "sortOrder": image.sort_order,
                    "presignedUrl": self._sign(image.r2_key),
                }
                for image in photos
            ],
            "handoverAttempts": row.handover_attempts,
            "handoverExpiresAt": instant(row.handover_expires_at),
            "createdAt": instant(row.created_at),
        }

    def case(self, ident):
        r, images, category, zone = self._report(ident)
        if r.type != "FOUND":
            raise NotFoundError("Không tìm thấy tin nhặt.", code="REPORT_NOT_FOUND")
        rows, photos = self.claims.list_claims_for_found_report(ident)
        users = self.users.get_by_ids([r.reporter_id, *(c.claimant_id for c in rows)])
        finder = users[r.reporter_id]
        lost = self.reports.linked_lost_reports(
            [c.lost_report_id for c in rows if c.lost_report_id]
        )
        pairs = self.matches.get_top_matches_for_moderator(ident)
        by_lost = {p.lost_report_id: p for p in pairs}
        logs = self.audit.list_by_report(ident)
        return {
            "id": r.id,
            "caseCode": r.case_code,
            "status": r.status,
            "title": r.title,
            "publicDescription": r.public_description,
            "categoryCode": r.category_code,
            "categoryName": category.name,
            "isSensitiveCategory": category.force_blur_found,
            "maskedIdentifier": r.masked_identifier,
            "zoneName": zone,
            "occurredAt": instant(r.occurred_at),
            "handoverMode": r.handover_mode,
            "deskName": r.desk_name,
            "deskLockerDetail": r.desk_locker_detail,
            "finderName": finder.full_name,
            "finderEmail": finder.email,
            "finderContactInfo": r.finder_contact_info,
            "preferredMeetupNote": r.preferred_meetup_note,
            "secretVerificationNote": r.secret_verification_note,
            "images": [
                {
                    "id": i.image_id,
                    "sortOrder": i.sort_order,
                    "origUrl": self._sign(i.orig_r2_key),
                }
                for i in images
            ],
            "claims": [
                self._claim(
                    c,
                    users[c.claimant_id],
                    photos[c.id],
                    lost.get(c.lost_report_id),
                    r,
                    logs,
                    pairs,
                    by_lost,
                )
                for c in rows
            ],
            "auditLogCount": len(logs),
            "createdAt": instant(r.created_at),
        }

    def decide(self, ident, reason, *, ask):
        action = (
            self.decisions.request_more_info if ask else self.decisions.reject_claim
        )
        return self._apply(action, ident, reason)

    def approve(self, ident, note):
        return self._apply(self.decisions.approve_claim, ident, note)

    def revoke(self, ident, reason):
        return self._apply(
            self.decisions.revoke_approval, ident, decision_reason(reason)
        )

    def remove(self, ident, reason):
        return self.removal.remove(self.actor, ident, decision_reason(reason))

    def _apply(self, action, ident, reason):
        with self.work:
            report_id = action(ident, self.actor, reason)
            result = self.case(report_id)
            self.work.commit()
        return result
