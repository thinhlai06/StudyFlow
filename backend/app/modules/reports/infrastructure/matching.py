from collections import defaultdict
from dataclasses import fields

from sqlalchemy import text

from app.modules.platform.ports import ConflictError

from ..domain.vision import VisionAttributes
from ..ports import (
    DashboardReportStats,
    ImageFeatureVector,
    LinkedLost,
    MatchingCandidateReport,
    OriginalImage,
    PickupDetails,
    ReviewReport,
)
from .reports import ReportRepository


class MatchingReports:
    """Read only public text and feature vectors. Keep private storage keys inside reports."""

    def __init__(
        self, db, model, catalog, storage, card, clock, *, refresh_terms=False
    ):
        self.refresh_terms = refresh_terms
        self.clock = clock
        self.db, self.model, self.catalog, self.storage, self.card = (
            db,
            model,
            catalog,
            storage,
            card,
        )
        self.zones = {z.code: z.name for z in catalog.zones}

    def get_dashboard_report_stats(self) -> DashboardReportStats:
        # Keep report totals, distributions and the subsequent claim counts consistent.
        self.db.execute(
            text("SET TRANSACTION ISOLATION LEVEL REPEATABLE READ, READ ONLY")
        )
        totals = self.db.execute(
            text("""
            SELECT count(*) FILTER (WHERE status IN ('OPEN','UNDER_VERIFICATION')),
                   count(*) FILTER (WHERE type='FOUND' AND status='AWAITING_HANDOVER'),
                   count(*) FILTER (WHERE type='FOUND' AND status='RESOLVED'),
                   count(*) FILTER (WHERE type='FOUND')
            FROM reports WHERE status <> 'REMOVED'
        """)
        ).one()
        categories, zones = {}, {}
        for category, zone, count in self.db.execute(
            text("""
            SELECT category_code, zone_code, count(*)
            FROM reports WHERE status <> 'REMOVED'
            GROUP BY GROUPING SETS ((category_code), (zone_code))
        """)
        ):
            if category is not None:
                categories[category] = count
            elif zone is not None:
                zones[zone] = count

        def distribution(catalog, counts):
            return [
                {
                    "code": item.code,
                    "name": item.name,
                    "count": counts.get(item.code, 0),
                }
                for item in catalog
            ]

        return DashboardReportStats(
            *totals,
            distribution(self.catalog.categories, categories),
            distribution(self.catalog.zones, zones),
        )

    def get_report_summary(self, report_id):
        return self.get_report_summaries([report_id]).get(report_id)

    def get_moderation_report_detail(self, report_id):
        row, images = ReportRepository(self.db).detail(report_id)
        return (
            ReviewReport(
                **{field.name: row[field.name] for field in fields(ReviewReport)}
            ),
            [OriginalImage(i.image_id, i.orig_r2_key, i.sort_order) for i in images],
            self.catalog.get_category(row.category_code),
            self.zones.get(row.zone_code),
        )

    def list_report_image_r2_keys(self, report_id):
        rows = self.db.execute(
            text("""
            SELECT orig_r2_key, blur_r2_key FROM report_images WHERE report_id=:id
        """),
            {"id": report_id},
        )
        return [key for row in rows for key in row if key]

    def linked_lost_reports(self, report_ids):
        if not report_ids:
            return {}
        rows = self.db.execute(
            text("""
            SELECT id,case_code,title,created_at,private_proof_note,reporter_id FROM reports
            WHERE type='LOST' AND id=ANY(:ids) AND status<>'REMOVED'
        """),
            {"ids": report_ids},
        )
        return {r.id: LinkedLost(*r) for r in rows}

    def get_report_summaries(self, report_ids):
        reports = self.db.execute(
            text("""
            SELECT id,reporter_id,type,status,category_code,zone_code,occurred_at,updated_at,
                   title,public_description,masked_identifier,text_term_counts,expires_at
            FROM reports WHERE id=ANY(:ids)
        """),
            {"ids": report_ids},
        ).all()
        images = defaultdict(list)
        for row in self.db.execute(
            text("""
            SELECT report_id,hsv_histogram,edge_orientation_32,phash_hex,vision_attributes
            FROM report_images WHERE report_id=ANY(:ids)
              AND hsv_histogram IS NOT NULL AND edge_orientation_32 IS NOT NULL AND phash_hex IS NOT NULL
            ORDER BY report_id,sort_order
        """),
            {"ids": report_ids},
        ):
            attributes = None
            if row.vision_attributes:
                try:
                    attributes = VisionAttributes(**row.vision_attributes)
                except (ValueError, TypeError):
                    pass
            images[row.report_id].append(ImageFeatureVector(*row[1:4], attributes))
        result = {}
        now = self.clock.now_utc()
        for r in reports:
            # Sprint 1 stored unweighted unigrams. Rebuild from the same public fields.
            counts = r.text_term_counts or {}
            if (
                self.refresh_terms
                or not counts
                or any(key.startswith("char:") for key in counts)
            ):
                counts = self.model.extract_term_counts(
                    r.title,
                    r.public_description,
                    r.masked_identifier,
                    self.zones.get(r.zone_code),
                )
            result[r.id] = MatchingCandidateReport(
                *r[:8],
                counts,
                tuple(images[r.id]),
                r.expires_at is not None and r.expires_at <= now,
                r.title + " " + (r.public_description or ""),
            )
        return result

    def list_matching_candidates(
        self,
        target_type,
        compatible_category_codes,
        min_occurred_at,
        max_occurred_at,
        exclude_reporter_id,
        limit=200,
        *,
        source,
    ):
        # Lock the union in canonical order. A concurrent edit must not mix
        # old descriptors and a new blur policy or invalidate a newer result.
        locked = self.db.execute(
            text("""
            WITH nearest AS (
                SELECT id FROM reports
                WHERE type=:kind AND reporter_id<>:owner AND category_code=ANY(:categories)
                  AND (status='OPEN' OR (type='FOUND' AND status='UNDER_VERIFICATION'))
                  AND (expires_at IS NULL OR expires_at > :now)
                  AND occurred_at BETWEEN :start AND :end
                ORDER BY abs(extract(epoch FROM occurred_at-:anchor)),id LIMIT :cap
            )
            SELECT id,updated_at,status FROM reports WHERE id=:source OR id IN (SELECT id FROM nearest)
            ORDER BY id FOR UPDATE
        """),
            {
                "now": self.clock.now_utc(),
                "kind": target_type,
                "owner": exclude_reporter_id,
                "categories": compatible_category_codes,
                "start": min_occurred_at,
                "end": max_occurred_at,
                "anchor": source.occurred_at,
                "source": source.id,
                "cap": min(limit, 200),
            },
        ).all()
        current = next((r for r in locked if r.id == source.id), None)
        if (
            current is None
            or current.updated_at != source.updated_at
            or current.status != source.status
        ):
            raise ConflictError(
                "Tin vừa thay đổi. Vui lòng thử lại.", code="REPORT_CHANGED"
            )
        ids = [
            r.id
            for r in locked
            if r.id != source.id and r.status in ("OPEN", "UNDER_VERIFICATION")
        ]
        if not ids:
            return []
        return [
            r
            for r in self.get_report_summaries(ids).values()
            if not r.expired
            and r.category_code in compatible_category_codes
            and min_occurred_at <= r.occurred_at <= max_occurred_at
        ]

    def public_cards(self, report_ids):
        return self._cards(report_ids, active_only=True)

    def claim_cards(self, report_ids):
        return self._cards(report_ids, active_only=False)

    def pickup_locations(self, report_ids):
        if not report_ids:
            return {}
        rows = self.db.execute(
            text("""
            SELECT id,reporter_id,handover_mode,desk_name,finder_contact_info,preferred_meetup_note
            FROM reports WHERE id=ANY(:ids) AND type='FOUND'
        """),
            {"ids": report_ids},
        )
        return {r.id: PickupDetails(*r[1:]) for r in rows}

    def pickup_details(self, report_id):
        return self.pickup_locations([report_id])[report_id]

    def claim_card(self, report_id):
        return self._cards([report_id], active_only=False)[report_id]

    def reporter_id(self, report_id):
        return self.db.execute(
            text("SELECT reporter_id FROM reports WHERE id=:id"), {"id": report_id}
        ).scalar_one()

    def _cards(self, report_ids, *, active_only):
        if not report_ids:
            return {}
        rows = self.db.execute(
            text("""
            SELECT r.id,r.type,r.status,r.case_code,r.category_code,r.zone_code,r.title,
                r.masked_identifier,r.occurred_at,r.created_at,r.handover_mode,r.blur_public_photo,
                i.id AS image_id,i.sort_order,i.orig_r2_key,i.blur_r2_key
            FROM reports r LEFT JOIN LATERAL (
                SELECT id,sort_order,orig_r2_key,blur_r2_key FROM report_images
                WHERE report_id=r.id AND r.status NOT IN ('REMOVED','CLOSED') ORDER BY sort_order LIMIT 1
            ) i ON true
            WHERE r.id=ANY(:ids) AND (NOT :active_only OR (
                (r.expires_at IS NULL OR r.expires_at > :now)
                AND (r.status='OPEN' OR (r.type='FOUND' AND r.status='UNDER_VERIFICATION'))))
        """),
            {
                "ids": report_ids,
                "active_only": active_only,
                "now": self.clock.now_utc(),
            },
        ).mappings()
        return {r.id: self.card(self, r) for r in rows}
