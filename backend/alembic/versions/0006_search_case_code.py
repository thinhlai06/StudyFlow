"""Index the case code without affecting matching features."""

from alembic import op

revision = "0006_search_case_code"
down_revision = "0005_notifications"


def upgrade():
    op.execute("""
        UPDATE reports SET search_text_ascii = search_text_ascii || ' ' || lower(case_code)
    """)


def downgrade():
    op.execute("""
        UPDATE reports SET search_text_ascii = left(search_text_ascii, -1 - length(case_code))
        WHERE right(search_text_ascii, 1 + length(case_code)) = ' ' || lower(case_code)
    """)
