"""Persist ranked pairs and retain dismissal state across recalculations."""

from alembic import op

revision = "0007_match_candidates"
down_revision = "0006_search_case_code"


def upgrade():
    op.execute("""
        CREATE TABLE match_candidates (
            id UUID PRIMARY KEY,
            lost_report_id UUID NOT NULL REFERENCES reports(id) ON DELETE CASCADE,
            found_report_id UUID NOT NULL REFERENCES reports(id) ON DELETE CASCADE,
            text_score DOUBLE PRECISION NOT NULL CHECK (text_score BETWEEN 0 AND 1),
            image_score DOUBLE PRECISION CHECK (image_score BETWEEN 0 AND 1),
            context_score DOUBLE PRECISION NOT NULL CHECK (context_score BETWEEN 0 AND 1),
            total_score DOUBLE PRECISION NOT NULL CHECK (total_score BETWEEN 0 AND 1),
            confidence_tier VARCHAR(16) NOT NULL CHECK (confidence_tier IN ('HIGH','MEDIUM','POSSIBLE')),
            used_image_weight BOOLEAN NOT NULL CHECK (used_image_weight = (image_score IS NOT NULL)),
            public_reasons JSONB NOT NULL,
            is_dismissed_by_loser BOOLEAN NOT NULL DEFAULT false,
            is_current BOOLEAN NOT NULL DEFAULT true,
            scorer_version VARCHAR(16) NOT NULL DEFAULT 'v1.0',
            computed_at TIMESTAMPTZ NOT NULL,
            CHECK (lost_report_id <> found_report_id),
            UNIQUE (lost_report_id,found_report_id)
        )
    """)
    op.execute(
        "CREATE INDEX idx_match_lost_score ON match_candidates(lost_report_id,is_dismissed_by_loser,total_score DESC)"
    )
    op.execute(
        "CREATE INDEX idx_match_found_score ON match_candidates(found_report_id,total_score DESC)"
    )


def downgrade():
    op.drop_table("match_candidates")
