from sqlalchemy import text

from .repository import ClaimRepository


class HandoverRepository(ClaimRepository):
    def list_finder_handovers(self, finder_user_id):
        return self.db.execute(
            text("""
            SELECT c.id,c.found_report_id,c.handover_expires_at,c.handover_attempts,
                   r.case_code,r.title,u.full_name
            FROM reports r JOIN claims c ON c.found_report_id=r.id
            JOIN users u ON u.id=c.claimant_id
            WHERE r.type='FOUND' AND r.reporter_id=:actor AND r.handover_mode='HELD_BY_FINDER'
                AND r.status='AWAITING_HANDOVER' AND c.status='APPROVED'
            ORDER BY c.handover_expires_at,c.id
        """),
            {"actor": finder_user_id},
        ).all()

    def other_found_ids(self, lost_id):
        return set(
            self.db.scalars(
                text("""
            SELECT found_report_id FROM claims WHERE lost_report_id=:lost
            AND status IN ('PENDING','NEED_MORE_INFO','ON_HOLD')
        """),
                {"lost": lost_id},
            )
        )

    def record_miss(self, ident, now):
        return self.db.execute(
            text("""
            UPDATE claims SET handover_attempts=handover_attempts+1,updated_at=:now
            WHERE id=:id RETURNING handover_attempts
        """),
            {"id": ident, "now": now},
        ).scalar_one()

    def complete(self, row, now):
        self.db.execute(
            text("""
            UPDATE claims SET status='HANDED_OVER',handed_over_at=:now,
                updated_at=:now,handover_code=NULL WHERE id=:id
        """),
            {"id": row.id, "now": now},
        )
        self.db.execute(
            text("""
            UPDATE claims SET status='AUTO_CLOSED',pre_hold_status=NULL,updated_at=:now
            WHERE found_report_id=:found AND status='ON_HOLD'
        """),
            {"found": row.found_report_id, "now": now},
        )

    def withdraw_linked(self, lost_id, now):
        return set(
            self.db.scalars(
                text("""
            UPDATE claims SET status='WITHDRAWN',pre_hold_status=NULL,updated_at=:now
            WHERE lost_report_id=:lost AND status IN ('PENDING','NEED_MORE_INFO','ON_HOLD')
            RETURNING found_report_id
        """),
                {"lost": lost_id, "now": now},
            )
        )
