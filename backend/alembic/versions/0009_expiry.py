"""Add CR-01 retention deadlines, claim history lookup and system events."""

from alembic import op

revision = "0009_expiry"
down_revision = "0008_claims"


def _events(extended):
    # On downgrade retain the immutable audit history. Enforce v1.0 for new writes.
    expiry = ",'REPORT_EXPIRED'" if extended else ""
    cron = ",'EXPIRE_REPORTS_CRON'" if extended else ""
    validation = "" if extended else " NOT VALID"
    op.execute(f"""
        ALTER TABLE notifications DROP CONSTRAINT chk_notifications_type,
        ADD CONSTRAINT chk_notifications_type CHECK (type IN (
            'MATCH_FOUND','LOST_HINT_FOUND','CLAIM_SUBMITTED','CLAIM_SUPPLEMENTED',
            'CLAIM_NEED_MORE_INFO','CLAIM_APPROVED','CLAIM_REJECTED','CLAIM_REVOKED',
            'HANDOVER_COMPLETED','REPORT_REMOVED'{expiry}
        )){validation}
    """)
    op.execute(f"""
        ALTER TABLE audit_logs DROP CONSTRAINT audit_logs_action_check,
        ADD CONSTRAINT audit_logs_action_check CHECK (action IN (
            'APPROVE_CLAIM','REQUEST_MORE_INFO','REJECT_CLAIM',
            'REVOKE_APPROVAL','CONFIRM_HANDOVER','REMOVE_REPORT'{cron}
        )){validation}
    """)


def upgrade():
    op.execute(
        "ALTER TABLE reports ADD expires_at TIMESTAMPTZ, ADD media_purged_at TIMESTAMPTZ"
    )
    op.execute(
        "UPDATE reports SET expires_at=created_at+interval '720 hours' WHERE status='OPEN'"
    )
    op.execute("""
        CREATE FUNCTION set_report_expiry() RETURNS trigger LANGUAGE plpgsql AS $$
        BEGIN
            NEW.expires_at := COALESCE(NEW.expires_at, NEW.created_at + interval '720 hours');
            RETURN NEW;
        END
        $$
    """)
    op.execute(
        "CREATE TRIGGER report_expiry BEFORE INSERT ON reports FOR EACH ROW EXECUTE FUNCTION set_report_expiry()"
    )
    op.execute("CREATE INDEX idx_reports_expires ON reports(status, expires_at)")
    op.execute(
        "CREATE INDEX idx_reports_media_purge ON reports(status, resolved_at, updated_at) WHERE media_purged_at IS NULL"
    )
    op.execute(
        "CREATE INDEX idx_claims_found_claimant_created ON claims(found_report_id, claimant_id, created_at DESC)"
    )
    _events(True)


def downgrade():
    _events(False)
    op.drop_index("idx_claims_found_claimant_created", table_name="claims")
    op.execute("DROP TRIGGER report_expiry ON reports")
    op.execute("DROP FUNCTION set_report_expiry()")
    op.execute(
        "ALTER TABLE reports DROP COLUMN media_purged_at, DROP COLUMN expires_at"
    )
