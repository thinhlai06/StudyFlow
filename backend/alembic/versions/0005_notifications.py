"""Store inbox entries for the ten v1 events."""

from alembic import op

revision = "0005_notifications"
down_revision = "0004_reports"


def upgrade():
    op.execute("""
        CREATE TABLE notifications (
            id UUID PRIMARY KEY,
            user_id UUID NOT NULL REFERENCES users(id) ON DELETE CASCADE,
            type VARCHAR(30) NOT NULL CONSTRAINT chk_notifications_type CHECK (type IN (
                'MATCH_FOUND', 'LOST_HINT_FOUND', 'CLAIM_SUBMITTED', 'CLAIM_SUPPLEMENTED',
                'CLAIM_NEED_MORE_INFO', 'CLAIM_APPROVED', 'CLAIM_REJECTED', 'CLAIM_REVOKED',
                'HANDOVER_COMPLETED', 'REPORT_REMOVED'
            )),
            title VARCHAR(160) NOT NULL,
            message TEXT NOT NULL,
            target_url VARCHAR(255) NOT NULL,
            is_read BOOLEAN NOT NULL DEFAULT false,
            created_at TIMESTAMPTZ NOT NULL
        )
    """)
    op.execute(
        "CREATE INDEX idx_notifications_user_unread ON notifications(user_id,is_read,created_at DESC)"
    )


def downgrade():
    op.drop_table("notifications")
