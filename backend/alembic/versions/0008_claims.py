"""Record private ownership claims and at most two evidence images."""

from alembic import op

revision = "0008_claims"
down_revision = "0007_match_candidates"


def upgrade():
    op.execute("""
        CREATE TABLE claims (
            id UUID PRIMARY KEY,
            found_report_id UUID NOT NULL REFERENCES reports(id) ON DELETE RESTRICT,
            lost_report_id UUID REFERENCES reports(id) ON DELETE SET NULL,
            claimant_id UUID NOT NULL REFERENCES users(id) ON DELETE RESTRICT,
            status VARCHAR(20) NOT NULL CHECK (status IN (
                'PENDING','NEED_MORE_INFO','ON_HOLD','APPROVED','HANDED_OVER',
                'REJECTED','REVOKED','WITHDRAWN','AUTO_CLOSED','CANCELLED')),
            pre_hold_status VARCHAR(20) CHECK (pre_hold_status IN ('PENDING','NEED_MORE_INFO')),
            proof_text TEXT NOT NULL,
            moderator_note TEXT,
            handover_code VARCHAR(6),
            handover_expires_at TIMESTAMPTZ,
            handover_attempts INT NOT NULL DEFAULT 0 CHECK (handover_attempts >= 0),
            reviewed_by_id UUID REFERENCES users(id) ON DELETE SET NULL,
            reviewed_at TIMESTAMPTZ,
            handed_over_at TIMESTAMPTZ,
            created_at TIMESTAMPTZ NOT NULL,
            updated_at TIMESTAMPTZ NOT NULL,
            CONSTRAINT chk_claims_pre_hold_consistency CHECK (
                (status='ON_HOLD') = (pre_hold_status IS NOT NULL)),
            CONSTRAINT chk_claims_distinct_reports CHECK (
                lost_report_id IS NULL OR lost_report_id <> found_report_id)
        )
    """)
    op.execute("""
        CREATE UNIQUE INDEX uq_claims_one_approved_per_report ON claims(found_report_id)
        WHERE status IN ('APPROVED','HANDED_OVER')
    """)
    op.execute("""
        CREATE UNIQUE INDEX uq_claims_one_open_per_user_report ON claims(found_report_id,claimant_id)
        WHERE status IN ('PENDING','NEED_MORE_INFO','ON_HOLD','APPROVED')
    """)
    op.execute(
        "CREATE INDEX idx_claims_found_status ON claims(found_report_id,status,created_at ASC)"
    )
    op.execute(
        "CREATE INDEX idx_claims_claimant ON claims(claimant_id,created_at DESC)"
    )
    op.execute("""
        CREATE INDEX idx_claims_lost_open ON claims(lost_report_id)
        WHERE lost_report_id IS NOT NULL AND status IN ('PENDING','NEED_MORE_INFO','ON_HOLD')
    """)
    op.execute("""
        CREATE TABLE claim_evidence_images (
            id UUID PRIMARY KEY,
            claim_id UUID NOT NULL REFERENCES claims(id) ON DELETE CASCADE,
            r2_key VARCHAR(255) NOT NULL,
            mime_type VARCHAR(40) NOT NULL DEFAULT 'image/webp',
            byte_size INT NOT NULL CHECK (byte_size BETWEEN 1 AND 5242880),
            sort_order INT NOT NULL CHECK (sort_order IN (0,1)),
            created_at TIMESTAMPTZ NOT NULL,
            CONSTRAINT idx_claim_evidence_claim UNIQUE (claim_id,sort_order)
        )
    """)


def downgrade():
    op.drop_table("claim_evidence_images")
    op.drop_table("claims")
