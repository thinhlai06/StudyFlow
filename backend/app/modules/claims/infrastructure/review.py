from collections import defaultdict

from sqlalchemy import text
from sqlalchemy.exc import IntegrityError

from app.modules.platform.ports import ConflictError

from ..domain.policy import independent
from ..ports import DashboardClaimStats, Evidence, QueueGroup, ReviewClaim
from .repository import ClaimRepository

# One read-only projection for grouping, precedence and pagination before loading dossiers.
GROUPS = """
WITH grouped AS (
    SELECT r.id,r.case_code,r.title,r.status,r.category_code,r.handover_mode,r.updated_at,
        k.name AS category_name,k.force_blur_found AS sensitive,z.name AS zone_name,
        count(c.id) AS total,count(*) FILTER (WHERE c.status='PENDING') AS pending,
        min(c.updated_at) FILTER (WHERE c.status='PENDING') AS waiting,
        min(c.updated_at) FILTER (WHERE c.status='NEED_MORE_INFO') AS asked,
        min(c.reviewed_at) FILTER (WHERE c.status='APPROVED') AS approved_at,
        min(c.handover_expires_at) FILTER (WHERE c.status='APPROVED') AS expires,
        max(u.full_name) FILTER (WHERE c.status='APPROVED') AS approved_name
    FROM reports r JOIN item_categories k ON k.code=r.category_code
    LEFT JOIN campus_zones z ON z.code=r.zone_code
    LEFT JOIN claims c ON c.found_report_id=r.id
    LEFT JOIN users u ON u.id=c.claimant_id
    WHERE r.type='FOUND' AND r.status<>'OPEN' AND r.reporter_id<>:actor
        AND NOT EXISTS (SELECT 1 FROM claims x WHERE x.found_report_id=r.id AND x.claimant_id=:actor)
    GROUP BY r.id,k.name,k.force_blur_found,z.name
), classified AS (
    SELECT *,CASE
        WHEN status='UNDER_VERIFICATION' AND pending>0 THEN 'PENDING_REVIEW'
        WHEN status='UNDER_VERIFICATION' AND asked IS NOT NULL THEN 'NEED_MORE_INFO'
        WHEN status='AWAITING_HANDOVER' THEN 'AWAITING_HANDOVER'
        WHEN status IN ('RESOLVED','CLOSED','REMOVED') AND
            (total>0 OR EXISTS(SELECT 1 FROM audit_logs a WHERE a.report_id=grouped.id)) THEN 'COMPLETED'
    END AS tab FROM grouped
), filtered AS (
    SELECT *,CASE tab WHEN 'PENDING_REVIEW' THEN waiting
        WHEN 'NEED_MORE_INFO' THEN asked WHEN 'AWAITING_HANDOVER' THEN approved_at END AS oldest
    FROM classified WHERE tab=:tab
), numbered AS (
    SELECT *,row_number() OVER (ORDER BY
        CASE WHEN tab='PENDING_REVIEW' THEN sensitive END DESC,
        CASE WHEN tab='COMPLETED' THEN updated_at END DESC,
        CASE WHEN tab='AWAITING_HANDOVER' THEN expires ELSE oldest END ASC,id) AS n
    FROM filtered
)
SELECT counts.total_items,id,case_code,title,status,category_code,handover_mode,category_name,
    sensitive,zone_name,total,pending,oldest,expires,approved_name
FROM (SELECT count(*) AS total_items FROM filtered) counts
LEFT JOIN numbered ON n>:skip AND n<=:stop ORDER BY n
"""


class ReviewRepository(ClaimRepository):
    def __init__(self, db, moderator_id):
        super().__init__(db)
        self.moderator_id = moderator_id

    def get_dashboard_claim_stats(self, now_utc) -> DashboardClaimStats:
        counts = self.db.execute(
            text("""
                SELECT count(*) FILTER (WHERE status IN ('PENDING','NEED_MORE_INFO')),
                       count(*) FILTER (WHERE status='APPROVED' AND handover_expires_at < :now)
                FROM claims
            """),
            {"now": now_utc},
        ).one()
        return DashboardClaimStats(*counts)

    def require_independent(self, found_id, reporter_id):
        independent(
            reporter_id, self.moderator_id, self.has_claim(found_id, self.moderator_id)
        )

    def list_queue_grouped_by_found(self, status_tab, page, page_size):
        rows = self.db.execute(
            text(GROUPS),
            {
                "actor": self.moderator_id,
                "tab": status_tab,
                "skip": (page - 1) * page_size,
                "stop": page * page_size,
            },
        ).all()
        return rows[0].total_items, [
            QueueGroup(*r[1:]) for r in rows if r.id is not None
        ]

    def list_claims_for_found_report(self, found_id):
        rows = self.db.execute(
            text("""
            SELECT c.id,c.claimant_id,c.status,c.pre_hold_status,c.proof_text,c.moderator_note,
                c.lost_report_id,c.handover_attempts,c.handover_expires_at,c.created_at,
                (SELECT count(*) FROM claims prior WHERE prior.claimant_id=c.claimant_id
                    AND prior.status IN ('REJECTED','REVOKED')) AS rejections
            FROM claims c WHERE c.found_report_id=:id ORDER BY c.created_at,c.id
        """),
            {"id": found_id},
        ).all()
        images = defaultdict(list)
        if rows:
            for image in self.db.execute(
                text("""
                SELECT claim_id,id,r2_key,sort_order FROM claim_evidence_images
                WHERE claim_id=ANY(:ids) ORDER BY sort_order
            """),
                {"ids": [r.id for r in rows]},
            ):
                images[image.claim_id].append(Evidence(*image[1:]))
        return [ReviewClaim(*row) for row in rows], images

    def approve(self, row, actor, code, expires, now):
        try:
            self.db.execute(
                text("""
                UPDATE claims SET status='APPROVED', reviewed_by_id=:actor,
                    reviewed_at=:now, updated_at=:now, handover_code=:code,
                    handover_expires_at=:expires, handover_attempts=0
                WHERE id=:id
            """),
                {
                    "actor": actor,
                    "now": now,
                    "code": code,
                    "expires": expires,
                    "id": row.id,
                },
            )
        except IntegrityError as error:
            if error.orig.diag.constraint_name != "uq_claims_one_approved_per_report":
                raise
            raise ConflictError(
                "Đã duyệt người nhận khác.", code="CLAIM_STATE"
            ) from None

        # PostgreSQL evaluates the right-hand side against the pre-update row.
        self.db.execute(
            text("""
            UPDATE claims SET pre_hold_status=status, status='ON_HOLD', updated_at=:now
            WHERE found_report_id=:found AND status IN ('PENDING','NEED_MORE_INFO')
        """),
            {"found": row.found_report_id, "now": now},
        )

    def revoke(self, row, actor, reason, now):
        self.db.execute(
            text("""
            UPDATE claims SET status='REVOKED',reviewed_by_id=:actor,reviewed_at=:now,
                updated_at=:now,moderator_note=:reason,handover_code=NULL,handover_expires_at=NULL
            WHERE id=:id
        """),
            {"id": row.id, "actor": actor, "reason": reason, "now": now},
        )
        self.db.execute(
            text("""
            UPDATE claims SET status=pre_hold_status,pre_hold_status=NULL,updated_at=:now
            WHERE found_report_id=:found AND status='ON_HOLD'
        """),
            {"found": row.found_report_id, "now": now},
        )

    def linked_found_ids(self, lost_id):
        return set(
            self.db.scalars(
                text("""
            SELECT DISTINCT found_report_id FROM claims WHERE lost_report_id=:lost
        """),
                {"lost": lost_id},
            )
        )

    def unlink(self, lost_id, now):
        self.db.execute(
            text("""
            UPDATE claims SET lost_report_id=NULL,updated_at=:now WHERE lost_report_id=:lost
        """),
            {"lost": lost_id, "now": now},
        )

    def cancel_open(self, found_id, actor, now):
        return self.db.scalars(
            text("""
            UPDATE claims SET status='CANCELLED',pre_hold_status=NULL,handover_code=NULL,
                handover_expires_at=NULL,reviewed_by_id=:actor,reviewed_at=:now,updated_at=:now
            WHERE found_report_id=:found AND status IN ('APPROVED','ON_HOLD','PENDING','NEED_MORE_INFO')
            RETURNING claimant_id
        """),
            {"found": found_id, "actor": actor, "now": now},
        ).all()

    def remove_evidence(self, found_id):
        return self.db.scalars(
            text("""
            DELETE FROM claim_evidence_images i USING claims c
            WHERE i.claim_id=c.id AND c.found_report_id=:found RETURNING i.r2_key
        """),
            {"found": found_id},
        ).all()

    def review(self, ident, actor, status, reason, now):
        self.db.execute(
            text("""
            UPDATE claims SET status=:s,reviewed_at=:now,updated_at=:now,reviewed_by_id=:actor,
            moderator_note=:reason WHERE id=:id
        """),
            {"s": status, "actor": actor, "now": now, "id": ident, "reason": reason},
        )
