"""Create accounts, rotating session records and audit actor references."""

from alembic import op

revision = "0002_auth"
down_revision = "0001_platform"


def upgrade():
    op.execute("""
        CREATE TABLE users (
            id UUID PRIMARY KEY,
            email VARCHAR(255) NOT NULL UNIQUE,
            full_name VARCHAR(120) NOT NULL,
            password_hash TEXT NOT NULL,
            role VARCHAR(20) NOT NULL CHECK (role IN ('USER','MODERATOR')),
            created_at TIMESTAMPTZ NOT NULL,
            updated_at TIMESTAMPTZ NOT NULL
        )
    """)
    op.execute("""
        CREATE TABLE refresh_tokens (
            id UUID PRIMARY KEY,
            user_id UUID NOT NULL REFERENCES users(id) ON DELETE CASCADE,
            family_id UUID NOT NULL,
            token_hash VARCHAR(64) NOT NULL UNIQUE,
            replaced_by_id UUID REFERENCES refresh_tokens(id) ON DELETE SET NULL,
            used_at TIMESTAMPTZ,
            revoked_at TIMESTAMPTZ,
            expires_at TIMESTAMPTZ NOT NULL,
            created_at TIMESTAMPTZ NOT NULL
        )
    """)
    op.create_index("idx_refresh_tokens_family", "refresh_tokens", ["family_id"])
    op.create_index("idx_refresh_tokens_user", "refresh_tokens", ["user_id"])
    op.create_foreign_key(
        "fk_audit_actor",
        "audit_logs",
        "users",
        ["actor_id"],
        ["id"],
        ondelete="RESTRICT",
    )


def downgrade():
    op.drop_constraint("fk_audit_actor", "audit_logs", type_="foreignkey")
    op.drop_table("refresh_tokens")
    op.drop_table("users")
