"""Optional CR-02 attributes follow their report image's lifetime."""

from alembic import op

revision = "0010_vision"
down_revision = "0009_expiry"


def upgrade():
    op.execute("""
        ALTER TABLE report_images ADD COLUMN vision_attributes JSONB
        CHECK (vision_attributes IS NULL OR
              (sort_order=0 AND jsonb_typeof(vision_attributes)='object'))
    """)


def downgrade():
    op.execute("ALTER TABLE report_images DROP COLUMN vision_attributes")
