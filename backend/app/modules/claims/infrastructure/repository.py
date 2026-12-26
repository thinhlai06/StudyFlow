from collections import defaultdict

from sqlalchemy import text
from sqlalchemy.exc import IntegrityError

from app.modules.platform.ports import ConflictError, NotFoundError


class ClaimRepository:
    def __init__(self, db):
        self.db = db

    def collect_evidence_r2_keys_for_reports(self, report_ids):
        # Evidence belongs to the FOUND case, even when a different LOST was linked.
        return list(
            self.db.scalars(
                text("""
            WITH locked AS (
                SELECT id FROM claims WHERE found_report_id=ANY(:ids) ORDER BY id FOR UPDATE
            )
            DELETE FROM claim_evidence_images WHERE claim_id IN (SELECT id FROM locked)
            RETURNING r2_key
        """),
                {"ids": report_ids},
            )
        )

    def personal_page(self, actor, page, size):
        # Read one consistent snapshot across the page, evidence and pickup lookups.
        self.db.execute(
            text("SET TRANSACTION ISOLATION LEVEL REPEATABLE READ, READ ONLY")
        )
        args = {"actor": actor, "skip": (page - 1) * size, "size": size}
        total = self.db.scalar(
            text("SELECT count(*) FROM claims WHERE claimant_id=:actor"), args
        )
        rows = self.db.execute(
            text("""
            SELECT id,found_report_id,lost_report_id,status,proof_text,moderator_note,
                   handover_attempts,created_at,updated_at,handover_code,handover_expires_at
            FROM claims WHERE claimant_id=:actor
            ORDER BY (status='APPROVED') DESC,created_at DESC,id DESC LIMIT :size OFFSET :skip
        """),
            args,
        ).all()
        images = defaultdict(list)
        if rows:
            for image in self.db.execute(
                text("""
                SELECT claim_id,id,sort_order FROM claim_evidence_images
                WHERE claim_id=ANY(:ids) ORDER BY sort_order
            """),
                {"ids": [r.id for r in rows]},
            ):
                images[image.claim_id].append(image)
        return total, rows, images

    def parent(self, ident):
        found = self.db.scalar(
            text("SELECT found_report_id FROM claims WHERE id=:id"), {"id": ident}
        )
        if found is None:
            raise NotFoundError("Không tìm thấy yêu cầu.", code="CLAIM_NOT_FOUND")
        return found

    def get(self, ident, *, lock=False):
        statement = """
            SELECT id,found_report_id,lost_report_id,claimant_id,status,proof_text,
                   moderator_note,reviewed_by_id,handover_attempts,created_at,updated_at,
                   handover_code,handover_expires_at
            FROM claims WHERE id=:id
        """
        if lock:
            statement += " FOR UPDATE"
        row = self.db.execute(text(statement), {"id": ident}).one_or_none()
        if row is None:
            raise NotFoundError("Không tìm thấy yêu cầu.", code="CLAIM_NOT_FOUND")
        return row

    def history(self, found, actor):
        # The parent report is locked until the submission commits.
        return self.db.execute(
            text("""
            SELECT bool_or(status IN ('PENDING','NEED_MORE_INFO','ON_HOLD','APPROVED')),
                   count(*),max(created_at)
            FROM claims WHERE found_report_id=:found AND claimant_id=:actor
              AND status NOT IN ('CANCELLED','AUTO_CLOSED')
        """),
            {"found": found, "actor": actor},
        ).one()

    def create(self, ident, actor, found, lost, proof, now):
        try:
            self.db.execute(
                text("""
                INSERT INTO claims(id,found_report_id,lost_report_id,claimant_id,status,proof_text,created_at,updated_at)
                VALUES (:id,:found,:lost,:actor,'PENDING',:proof,:now,:now)
            """),
                {
                    "id": ident,
                    "found": found,
                    "lost": lost,
                    "actor": actor,
                    "proof": proof,
                    "now": now,
                },
            )
        except IntegrityError as error:
            if error.orig.diag.constraint_name != "uq_claims_one_open_per_user_report":
                raise
            raise ConflictError(
                "Bạn đã gửi yêu cầu cho món đồ này.", code="ACTIVE_CLAIM"
            ) from None

    def images(self, ident):
        return self.db.execute(
            text("""
            SELECT id,r2_key,sort_order FROM claim_evidence_images WHERE claim_id=:id ORDER BY sort_order
        """),
            {"id": ident},
        ).all()

    def add_images(self, ident, images, start, now):
        if images:
            self.db.execute(
                text("""
                INSERT INTO claim_evidence_images(id,claim_id,r2_key,byte_size,sort_order,created_at)
                VALUES (:id,:claim,:key,:size,:position,:now)
            """),
                [
                    {
                        "id": image,
                        "claim": ident,
                        "key": key,
                        "size": size,
                        "position": i,
                        "now": now,
                    }
                    for i, (image, key, size) in enumerate(images, start)
                ],
            )

    def supplement(self, ident, proof, now):
        self.db.execute(
            text("""
            UPDATE claims SET status='PENDING',proof_text=:proof,updated_at=:now WHERE id=:id
        """),
            {"id": ident, "proof": proof, "now": now},
        )

    def withdraw(self, ident, now):
        self.db.execute(
            text("""
            UPDATE claims SET status='WITHDRAWN',pre_hold_status=NULL,updated_at=:now WHERE id=:id
        """),
            {"id": ident, "now": now},
        )

    def has_active(self, found_id):
        return self.db.scalar(
            text("""
            SELECT EXISTS(SELECT 1 FROM claims WHERE found_report_id=:id
                AND status IN ('PENDING','NEED_MORE_INFO','ON_HOLD','APPROVED'))
        """),
            {"id": found_id},
        )

    def has_claim(self, found_id, actor):
        return self.db.scalar(
            text("""
            SELECT EXISTS(SELECT 1 FROM claims WHERE found_report_id=:id AND claimant_id=:actor)
        """),
            {"id": found_id, "actor": actor},
        )
