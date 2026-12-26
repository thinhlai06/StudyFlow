from uuid import uuid4

from psycopg.types.json import Jsonb
from sqlalchemy import text

from ..domain.scorer import THRESHOLD


class MatchRepository:
    def __init__(self, db, version):
        self.version = version
        self.db = db

    def moderator_pairs(self, found_id, now, lost_id=None):
        return self.db.execute(
            text("""
            SELECT m.lost_report_id,m.text_score,m.image_score,m.context_score,m.total_score,
                m.used_image_weight,m.confidence_tier,r.reporter_id,r.status,r.case_code
            FROM match_candidates m JOIN reports r ON r.id=m.lost_report_id
            WHERE m.scorer_version=:version AND m.found_report_id=:found AND m.is_current AND r.status<>'REMOVED'
                AND (r.expires_at IS NULL OR r.expires_at > :now)
                AND (CAST(:lost AS uuid) IS NULL OR m.lost_report_id=:lost)
            ORDER BY m.total_score DESC,m.lost_report_id
        """),
            {"version": self.version, "found": found_id, "lost": lost_id, "now": now},
        ).all()

    def replace(self, source, hits, now):
        # The original UUID survives every conflict, so RETURNING distinguishes
        # genuinely new pairs without depending on PostgreSQL system columns.
        proposed = {uuid4(): hit for hit in hits}
        saved = self.db.execute(
            text("""
            INSERT INTO match_candidates (id,lost_report_id,found_report_id,text_score,
                image_score,context_score,total_score,confidence_tier,used_image_weight,
                public_reasons,scorer_version,computed_at)
            SELECT id,lost_report_id,found_report_id,text_score,image_score,context_score,
                total_score,confidence_tier,image_score IS NOT NULL,public_reasons,:version,:now
            FROM jsonb_to_recordset(:hits) AS input(
                id uuid,lost_report_id uuid,found_report_id uuid,text_score float8,
                image_score float8,context_score float8,total_score float8,confidence_tier text,
                public_reasons jsonb)
            ORDER BY lost_report_id,found_report_id
            ON CONFLICT (lost_report_id,found_report_id) DO UPDATE SET
                text_score=excluded.text_score,image_score=excluded.image_score,
                context_score=excluded.context_score,total_score=excluded.total_score,
                confidence_tier=excluded.confidence_tier,used_image_weight=excluded.used_image_weight,
                public_reasons=excluded.public_reasons,scorer_version=excluded.scorer_version,
                computed_at=excluded.computed_at,is_current=true
            RETURNING id,lost_report_id
        """),
            {
                "hits": Jsonb([dict(hit, id=str(i)) for i, hit in proposed.items()]),
                "version": self.version,
                "now": now,
            },
        ).all()
        self.db.execute(
            text("""
            UPDATE match_candidates SET is_current=false
            WHERE (lost_report_id=:source OR found_report_id=:source)
              AND is_current AND NOT (id=ANY(CAST(:keep AS uuid[])))
        """),
            {"source": source, "keep": [r.id for r in saved]},
        )
        return [r.lost_report_id for r in saved if r.id in proposed]

    def lost_id(self, match_id):
        return self.db.scalar(
            text("SELECT lost_report_id FROM match_candidates WHERE id=:id"),
            {"id": match_id},
        )

    def dismiss(self, match_id):
        self.db.execute(
            text(
                "UPDATE match_candidates SET is_dismissed_by_loser=true WHERE id=:id AND NOT is_dismissed_by_loser"
            ),
            {"id": match_id},
        )

    def ranked(self, source, lost_side):
        key, other = (
            ("lost_report_id", "found_report_id")
            if lost_side
            else ("found_report_id", "lost_report_id")
        )
        with self.db.execute(
            text(f"""
            SELECT *,{other} AS other_id FROM match_candidates
            WHERE {key}=:source AND is_current AND NOT is_dismissed_by_loser
              AND total_score>=:threshold AND scorer_version=:version
            ORDER BY total_score DESC,id
        """).execution_options(yield_per=10),
            {"source": source, "threshold": THRESHOLD, "version": self.version},
        ) as result:
            yield from result.partitions(10)
