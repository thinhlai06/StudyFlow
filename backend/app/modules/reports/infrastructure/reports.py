from dataclasses import asdict

from psycopg.types.json import Jsonb
from sqlalchemy import text

from app.modules.platform.ports import NotFoundError

from ..domain.lost import check_count


class ReportRepository:
    def __init__(self, session):
        self.db = session

    def lock_due(self, now, cutoff):
        return self.db.execute(
            text("""
            SELECT id,reporter_id,case_code,status FROM reports
            WHERE (status='OPEN' AND expires_at<=:now)
               OR (media_purged_at IS NULL AND (
                   (status='CLOSED' AND updated_at<=:cutoff)
                OR (status='RESOLVED' AND resolved_at<=:cutoff)))
            ORDER BY id FOR UPDATE
        """),
            {"now": now, "cutoff": cutoff},
        ).all()

    def detach_media(self, ids, now):
        self.db.execute(
            text("UPDATE reports SET media_purged_at=:now WHERE id=ANY(:ids)"),
            {"ids": ids, "now": now},
        )
        images = self.db.execute(
            text("""
            DELETE FROM report_images WHERE report_id=ANY(:ids)
            RETURNING orig_r2_key,blur_r2_key
        """),
            {"ids": ids},
        )
        return [key for row in images for key in row if key]

    def feed(self, query, now, *, owner=None):
        clauses = ["status = ANY(:statuses)"]
        args = {
            "statuses": list(query.statuses),
            "limit": query.size,
            "offset": (query.page - 1) * query.size,
        }
        if owner is not None:
            clauses = ["reporter_id = :owner"]
            args["owner"] = owner
        else:
            clauses.append("(expires_at IS NULL OR expires_at > :now)")
            args["now"] = now
        for column, name, value in (
            ("type =", "kind", query.kind),
            ("category_code =", "category", query.category),
            ("zone_code =", "zone", query.zone),
            ("occurred_at >=", "start", query.start),
            ("occurred_at <", "end", query.end),
        ):
            if value is not None:
                clauses.append(f"{column} :{name}")
                args[name] = value
        for index, term in enumerate(query.terms):
            clauses.append(f"search_text_ascii LIKE :term{index}")
            args[f"term{index}"] = f"%{term}%"

        # Count and paginate the same snapshot. Only fetch photos for the requested page.
        statement = text(f"""
            WITH matching AS (
                SELECT id, created_at FROM reports WHERE {" AND ".join(clauses)}
            ), page AS (
                SELECT id FROM matching ORDER BY created_at DESC, id DESC
                LIMIT :limit OFFSET :offset
            )
            SELECT totals.n, r.id, r.type, r.status, r.case_code, r.category_code,
                   r.zone_code, r.title, r.public_description, r.masked_identifier,
                   r.occurred_at, r.created_at, r.handover_mode, r.blur_public_photo,
                   i.id AS image_id, i.sort_order, i.orig_r2_key, i.blur_r2_key
            FROM (SELECT count(*) AS n FROM matching) totals
            LEFT JOIN page ON true
            LEFT JOIN reports r ON r.id = page.id
            LEFT JOIN LATERAL (
                SELECT id, sort_order, orig_r2_key, blur_r2_key FROM report_images
                WHERE report_id = r.id ORDER BY sort_order LIMIT 1
            ) i ON true
            ORDER BY r.created_at DESC, r.id DESC
        """)
        rows = self.db.execute(statement, args).mappings().all()
        return [r for r in rows if r.id is not None], rows[0]["n"]

    def detail(self, ident):
        # Read policy and photos from one snapshot, including reports without photos.
        rows = (
            self.db.execute(
                text("""
            SELECT r.id, r.reporter_id, r.case_code, r.type, r.status, r.category_code,
                r.zone_code, r.title, r.public_description, r.occurred_at, r.created_at,
                r.updated_at, r.masked_identifier, r.handover_mode, r.blur_public_photo,
                r.private_proof_note, r.secret_verification_note, r.desk_name,
                r.desk_locker_detail, r.finder_contact_info, r.preferred_meetup_note,
                i.id AS image_id, i.orig_r2_key, i.blur_r2_key, i.sort_order
            FROM reports r LEFT JOIN report_images i ON i.report_id=r.id
            WHERE r.id=:id ORDER BY i.sort_order
        """),
                {"id": ident},
            )
            .mappings()
            .all()
        )
        if not rows:
            raise NotFoundError("Không tìm thấy tin.", code="REPORT_NOT_FOUND")
        return rows[0], [row for row in rows if row.image_id is not None]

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

    def lock_reports_for_update(self, report_ids):
        rows = self.db.execute(
            text("""
            SELECT id,reporter_id,type,status,handover_mode FROM reports
            WHERE id=ANY(:ids) ORDER BY id ASC FOR UPDATE
        """),
            {"ids": report_ids},
        ).mappings()
        result = {row.id: row for row in rows}
        if len(result) != len(set(report_ids)):
            raise NotFoundError("Không tìm thấy tin.", code="REPORT_NOT_FOUND")
        return result

    def mark_removed(self, report_id):
        self.db.execute(
            text("""
            UPDATE reports SET status='REMOVED',updated_at=now() WHERE id=:id
        """),
            {"id": report_id},
        )
        self.db.execute(
            text("DELETE FROM report_images WHERE report_id=:id"), {"id": report_id}
        )

    def mark_under_verification(self, found_id):
        self.db.execute(
            text("""
            UPDATE reports SET status='UNDER_VERIFICATION',updated_at=now()
            WHERE id=:id AND type='FOUND' AND status IN ('OPEN','AWAITING_HANDOVER')
        """),
            {"id": found_id},
        )

    def mark_awaiting_handover(self, found_id):
        self.db.execute(
            text("""
            UPDATE reports SET status='AWAITING_HANDOVER',updated_at=now()
            WHERE id=:id AND type='FOUND' AND status='UNDER_VERIFICATION'
        """),
            {"id": found_id},
        )

    def mark_open(self, found_id):
        self.db.execute(
            text("""
            UPDATE reports SET status='OPEN',updated_at=now()
            WHERE id=:id AND type='FOUND' AND status IN ('UNDER_VERIFICATION','AWAITING_HANDOVER')
        """),
            {"id": found_id},
        )

    def create(self, ident, actor, values, now):
        if values["type"] == "FOUND":
            prefix = "FND"
            number = self.db.scalar(text("SELECT nextval('found_case_code_seq')"))
        else:
            prefix = "LST"
            number = self.db.scalar(text("SELECT nextval('lost_case_code_seq')"))
        self.db.execute(
            text("""
            INSERT INTO reports (id,case_code,reporter_id,type,status,category_code,zone_code,
                title,public_description,occurred_at,private_proof_note,blur_public_photo,
                masked_identifier,secret_verification_note,handover_mode,desk_name,desk_locker_detail,
                finder_contact_info,preferred_meetup_note,hint_lost_report_id,
                search_text_ascii,text_term_counts,created_at,updated_at)
            VALUES (:id,CAST(:case_code AS varchar),:actor,:type,'OPEN',:category_code,:zone_code,:title,
                :public_description,:occurred_at,:private_proof_note,:blur_public_photo,
                :masked_identifier,:secret_verification_note,:handover_mode,:desk_name,:desk_locker_detail,
                :finder_contact_info,:preferred_meetup_note,:hint_lost_report_id,
                :search_text_ascii || ' ' || lower(:case_code),:text_term_counts,:now,:now)
        """),
            {
                **values,
                "text_term_counts": Jsonb(values["text_term_counts"]),
                "case_code": f"{prefix}-{number:04d}",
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
                masked_identifier=:masked_identifier,blur_public_photo=:blur_public_photo,
                secret_verification_note=:secret_verification_note,handover_mode=:handover_mode,
                desk_name=:desk_name,desk_locker_detail=:desk_locker_detail,
                finder_contact_info=:finder_contact_info,preferred_meetup_note=:preferred_meetup_note,
                private_proof_note=:private_proof_note,
                search_text_ascii=:search_text_ascii || ' ' || lower(case_code),
                text_term_counts=:text_term_counts,updated_at=:now WHERE id=:id
        """),
            {
                **values,
                "text_term_counts": Jsonb(values["text_term_counts"]),
                "id": ident,
                "now": now,
            },
        )

    def save_vision(self, ident, image, attributes, now):
        self.db.execute(
            text("""
            UPDATE report_images SET vision_attributes=:attributes
            WHERE report_id=:id AND id=:image AND sort_order=0
        """),
            {"id": ident, "image": image, "attributes": Jsonb(asdict(attributes))},
        )
        self.touch(ident, now)

    def clear_vision(self, ident):
        self.db.execute(
            text(
                "UPDATE report_images SET vision_attributes=NULL WHERE report_id=:id AND vision_attributes IS NOT NULL"
            ),
            {"id": ident},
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
        for photo, key, blur_key, size, vector in images:
            self.db.execute(
                text("""
                INSERT INTO report_images(id,report_id,orig_r2_key,blur_r2_key,byte_size,sort_order,
                    hsv_histogram,edge_orientation_32,phash_hex,created_at)
                VALUES (:photo,:id,:key,:blur,:size,:slot,:hsv,:hog,:phash,:now)
            """),
                {
                    "photo": photo,
                    "id": ident,
                    "key": key,
                    "blur": blur_key,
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

    def mark_resolved(self, report_id, resolved_at):
        self.close(report_id, "RESOLVED", resolved_at)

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
