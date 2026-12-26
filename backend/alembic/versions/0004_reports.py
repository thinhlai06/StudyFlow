"""Create reports, image metadata and references from audit records."""

from alembic import op

revision = "0004_reports"
down_revision = "0003_catalog"


def upgrade():
    op.execute("CREATE SEQUENCE lost_case_code_seq")
    op.execute("CREATE SEQUENCE found_case_code_seq")
    op.execute("""
        CREATE TABLE reports (
            id UUID PRIMARY KEY,
            case_code VARCHAR(20) NOT NULL UNIQUE,
            reporter_id UUID NOT NULL REFERENCES users(id) ON DELETE RESTRICT,
            type VARCHAR(10) NOT NULL CHECK (type IN ('LOST','FOUND')),
            status VARCHAR(25) NOT NULL CHECK (status IN
              ('OPEN','UNDER_VERIFICATION','AWAITING_HANDOVER','RESOLVED','CLOSED','REMOVED')),
            category_code VARCHAR(40) NOT NULL REFERENCES item_categories(code) ON DELETE RESTRICT,
            zone_code VARCHAR(40) REFERENCES campus_zones(code) ON DELETE RESTRICT,
            title VARCHAR(160) NOT NULL,
            public_description TEXT NOT NULL DEFAULT '',
            search_text_ascii TEXT NOT NULL DEFAULT '',
            masked_identifier VARCHAR(40),
            occurred_at TIMESTAMPTZ NOT NULL,
            secret_verification_note TEXT,
            private_proof_note TEXT,
            handover_mode VARCHAR(20) CHECK (handover_mode IN ('DROPPED_AT_DESK','HELD_BY_FINDER')),
            desk_name VARCHAR(120), desk_locker_detail VARCHAR(120),
            finder_contact_info VARCHAR(160), preferred_meetup_note VARCHAR(200),
            blur_public_photo BOOLEAN NOT NULL DEFAULT true,
            hint_lost_report_id UUID REFERENCES reports(id) ON DELETE SET NULL,
            text_term_counts JSONB,
            resolved_at TIMESTAMPTZ,
            created_at TIMESTAMPTZ NOT NULL, updated_at TIMESTAMPTZ NOT NULL,
            CONSTRAINT chk_reports_found_handover CHECK ((type='FOUND' AND handover_mode IS NOT NULL)
                OR (type='LOST' AND handover_mode IS NULL)),
            CONSTRAINT chk_reports_lost_status CHECK (type<>'LOST' OR status NOT IN
                ('UNDER_VERIFICATION','AWAITING_HANDOVER')),
            CONSTRAINT chk_reports_secret_side CHECK ((type='LOST' AND secret_verification_note IS NULL)
                OR (type='FOUND' AND private_proof_note IS NULL)),
            CONSTRAINT chk_reports_desk_required CHECK (handover_mode<>'DROPPED_AT_DESK' OR desk_name IS NOT NULL),
            CONSTRAINT chk_reports_finder_contact_required CHECK (handover_mode<>'HELD_BY_FINDER' OR finder_contact_info IS NOT NULL),
            CONSTRAINT chk_reports_no_self_hint CHECK (hint_lost_report_id IS NULL OR hint_lost_report_id<>id)
        )
    """)
    op.execute(
        "CREATE INDEX idx_reports_public_created ON reports(status, created_at DESC)"
    )
    op.execute(
        "CREATE INDEX idx_reports_search_trgm ON reports USING GIN(search_text_ascii gin_trgm_ops)"
    )
    op.execute("CREATE INDEX idx_reports_feed ON reports(type,status,occurred_at DESC)")
    op.execute(
        "CREATE INDEX idx_reports_reporter ON reports(reporter_id,created_at DESC)"
    )
    op.execute(
        "CREATE INDEX idx_reports_category_zone ON reports(category_code,zone_code,status)"
    )
    op.execute("""
        CREATE TABLE report_images (
            id UUID PRIMARY KEY,
            report_id UUID NOT NULL REFERENCES reports(id) ON DELETE CASCADE,
            orig_r2_key VARCHAR(255) NOT NULL, blur_r2_key VARCHAR(255),
            mime_type VARCHAR(40) NOT NULL DEFAULT 'image/webp',
            byte_size INT NOT NULL CHECK (byte_size BETWEEN 1 AND 5242880),
            hsv_histogram JSONB, edge_orientation_32 JSONB, phash_hex VARCHAR(16),
            sort_order INT NOT NULL DEFAULT 0 CHECK (sort_order BETWEEN 0 AND 2),
            created_at TIMESTAMPTZ NOT NULL,
            CONSTRAINT idx_report_images_report UNIQUE(report_id,sort_order)
        )
    """)
    op.create_foreign_key(
        "fk_audit_report",
        "audit_logs",
        "reports",
        ["report_id"],
        ["id"],
        ondelete="SET NULL",
    )


def downgrade():
    op.drop_constraint("fk_audit_report", "audit_logs", type_="foreignkey")
    op.drop_table("report_images")
    op.drop_table("reports")
    op.execute("DROP SEQUENCE found_case_code_seq")
    op.execute("DROP SEQUENCE lost_case_code_seq")
