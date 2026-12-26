from psycopg.types.json import Jsonb
from sqlalchemy import text

from app.modules.platform.ports import NotFoundError

from ..domain.lost import check_count


class ReportRepository:
    def __init__(self, session):
        self.db = session

    def read(self, ident, lock=False):
        stmt = "SELECT * FROM reports WHERE id=:id"
        if lock:
            stmt += " ORDER BY id ASC FOR UPDATE"
        row = self.db.execute(text(stmt), {"id": ident}).mappings().one_or_none()
        if not row:
            raise NotFoundError("Không tìm thấy tin.", code="REPORT_NOT_FOUND")
        return row

    def open_count_locked(self, actor):
        self.db.execute(
            text("SELECT pg_advisory_xact_lock(:scope)"),
            {"scope": int.from_bytes(actor.bytes[:8], signed=True)},
        )
        return self.db.scalar(
            text("""
            SELECT count(*) FROM reports WHERE reporter_id=:id AND status='OPEN'
        """),
            {"id": actor},
        )

    def create(self, ident, actor, values, now):
        number = self.db.scalar(text("SELECT nextval('lost_case_code_seq')"))
        self.db.execute(
            text("""
            INSERT INTO reports (id,case_code,reporter_id,type,status,category_code,zone_code,
                title,public_description,occurred_at,private_proof_note,blur_public_photo,
                search_text_ascii,text_term_counts,created_at,updated_at)
            VALUES (:id,:case_code,:actor,'LOST','OPEN',:category_code,:zone_code,:title,
                :public_description,:occurred_at,:private_proof_note,false,
                :search_text_ascii,:text_term_counts,:now,:now)
        """),
            {
                **values,
                "text_term_counts": Jsonb(values["text_term_counts"]),
                "case_code": f"LST-{number:04d}",
                "id": ident,
                "actor": actor,
                "now": now,
            },
        )

    def update(self, ident, values, now):
        self.db.execute(
            text("""
            UPDATE reports SET category_code=:category_code,zone_code=:zone_code,title=:title,
                public_description=:public_description,occurred_at=:occurred_at,
                private_proof_note=:private_proof_note,search_text_ascii=:search_text_ascii,
                text_term_counts=:text_term_counts,updated_at=:now WHERE id=:id
        """),
            {
                **values,
                "text_term_counts": Jsonb(values["text_term_counts"]),
                "id": ident,
                "now": now,
            },
        )

    def photos(self, ident):
        return self.db.execute(
            text("""
            SELECT id,orig_r2_key,blur_r2_key,sort_order FROM report_images
            WHERE report_id=:id ORDER BY sort_order
        """),
            {"id": ident},
        ).all()

    def add(self, ident, images, now):
        if not images:
            return
        taken = {p.sort_order for p in self.photos(ident)}
        check_count(len(taken) + len(images))
        slots = (slot for slot in range(3) if slot not in taken)
        for photo, key, size, vector in images:
            self.db.execute(
                text("""
                INSERT INTO report_images(id,report_id,orig_r2_key,byte_size,sort_order,
                    hsv_histogram,edge_orientation_32,phash_hex,created_at)
                VALUES (:photo,:id,:key,:size,:slot,:hsv,:hog,:phash,:now)
            """),
                {
                    "photo": photo,
                    "id": ident,
                    "key": key,
                    "size": size,
                    "slot": next(slots),
                    "hsv": Jsonb(vector.hsv_histogram) if vector else None,
                    "hog": Jsonb(vector.edge_orientation_32) if vector else None,
                    "phash": vector.phash_hex if vector else None,
                    "now": now,
                },
            )
        self.touch(ident, now)

    def remove_photo(self, ident, image, now):
        row = self.db.execute(
            text("""
            DELETE FROM report_images WHERE report_id=:id AND id=:image
            RETURNING orig_r2_key,blur_r2_key
        """),
            {"id": ident, "image": image},
        ).one_or_none()
        if row is None:
            raise NotFoundError("Không tìm thấy ảnh.", code="IMAGE_NOT_FOUND")
        # Move toward the empty slot in order so the unique key always holds.
        for slot, remaining in enumerate(self.photos(ident)):
            if slot != remaining.sort_order:
                self.db.execute(
                    text("UPDATE report_images SET sort_order=:slot WHERE id=:id"),
                    {"slot": slot, "id": remaining.id},
                )
        self.touch(ident, now)
        return [key for key in row if key]

    def touch(self, ident, now):
        self.db.execute(
            text("UPDATE reports SET updated_at=:now WHERE id=:id"),
            {"id": ident, "now": now},
        )

    def close(self, ident, status, now):
        self.db.execute(
            text("""
            UPDATE reports SET status=:status,updated_at=:now,resolved_at=:resolved WHERE id=:id
        """),
            {
                "id": ident,
                "status": status,
                "now": now,
                "resolved": now if status == "RESOLVED" else None,
            },
        )
