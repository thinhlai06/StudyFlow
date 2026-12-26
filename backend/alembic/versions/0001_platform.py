"""Install search support and append-only platform records."""

from alembic import op

revision = "0001_platform"
down_revision = None


def upgrade() -> None:
    op.execute("CREATE EXTENSION IF NOT EXISTS pg_trgm")
    # References to users and reports follow their parent tables in US-02 and US-04.
    op.execute("""
        CREATE TABLE audit_logs (
            id UUID PRIMARY KEY,
            actor_id UUID,
            actor_role VARCHAR(20) NOT NULL CHECK (actor_role IN ('USER','MODERATOR','SYSTEM')),
            action VARCHAR(40) NOT NULL CHECK (action IN (
                'APPROVE_CLAIM','REQUEST_MORE_INFO','REJECT_CLAIM',
                'REVOKE_APPROVAL','CONFIRM_HANDOVER','REMOVE_REPORT'
            )),
            entity_type VARCHAR(20) NOT NULL CHECK (entity_type IN ('REPORT','CLAIM')),
            entity_id UUID NOT NULL,
            report_id UUID,
            reason TEXT,
            metadata JSONB NOT NULL DEFAULT '{}',
            created_at TIMESTAMPTZ NOT NULL,
            CHECK (actor_id IS NOT NULL OR actor_role = 'SYSTEM')
        )
    """)
    op.execute(
        "CREATE INDEX idx_audit_report ON audit_logs (report_id, created_at DESC)"
    )
    op.execute(
        "CREATE INDEX idx_audit_entity ON audit_logs (entity_type, entity_id, created_at DESC)"
    )
    op.execute("""
        CREATE FUNCTION protect_audit_log() RETURNS trigger LANGUAGE plpgsql AS $$
        BEGIN
            IF TG_OP = 'UPDATE' AND pg_trigger_depth() > 1 THEN
                IF OLD.report_id IS NOT NULL AND NEW.report_id IS NULL AND
                   to_jsonb(NEW) - 'report_id' = to_jsonb(OLD) - 'report_id' THEN
                    RETURN NEW;
                END IF;
            END IF;
            RAISE EXCEPTION 'audit_logs is append-only';
        END
        $$
    """)
    op.execute("""
        CREATE TRIGGER audit_immutable BEFORE UPDATE OR DELETE ON audit_logs
        FOR EACH ROW EXECUTE FUNCTION protect_audit_log()
    """)
    op.execute("""
        CREATE TRIGGER audit_no_truncate BEFORE TRUNCATE ON audit_logs
        FOR EACH STATEMENT EXECUTE FUNCTION protect_audit_log()
    """)
    op.execute("""
        CREATE TABLE storage_cleanup_queue (
            id UUID PRIMARY KEY,
            r2_key VARCHAR(255) NOT NULL,
            reason VARCHAR(40) NOT NULL CHECK (reason IN (
                'IMAGE_DELETED','REPORT_REMOVED','PII_30D_PURGE'
            )),
            retry_count INT NOT NULL DEFAULT 0 CHECK (retry_count >= 0),
            created_at TIMESTAMPTZ NOT NULL,
            last_attempt_at TIMESTAMPTZ
        )
    """)
    op.execute(
        "CREATE INDEX idx_cleanup_created ON storage_cleanup_queue (created_at ASC)"
    )


def downgrade() -> None:
    op.drop_table("storage_cleanup_queue")
    op.drop_table("audit_logs")
    op.execute("DROP FUNCTION protect_audit_log()")
    # pg_trgm may predate the app and may serve other tables.
