from uuid import uuid4

from sqlalchemy import text

from app.modules.platform.ports import ConflictError

from ..ports import UserSummary


class Users:
    def __init__(self, session):
        self.db = session

    def create(self, email, name, encoded, role, now):
        row = self.db.execute(
            text("""
            INSERT INTO users (id,email,full_name,password_hash,role,created_at,updated_at)
            VALUES (:id,:email,:name,:encoded,:role,:now,:now)
            ON CONFLICT (email) DO NOTHING
            RETURNING id,email,full_name,role,created_at
        """),
            {
                "id": uuid4(),
                "email": email,
                "name": name,
                "encoded": encoded,
                "role": role,
                "now": now,
            },
        ).one_or_none()
        if not row:
            raise ConflictError("Email đã được đăng ký.", code="EMAIL_IN_USE")
        return UserSummary(*row)

    def credentials(self, email):
        return self.db.execute(
            text("SELECT id,password_hash,role FROM users WHERE email=:email"),
            {"email": email},
        ).one_or_none()

    def get_by_id(self, user_id):
        return self.get_by_ids([user_id]).get(user_id)

    def get_by_ids(self, user_ids):
        if not user_ids:
            return {}
        rows = self.db.execute(
            text("""
            SELECT id,email,full_name,role,created_at FROM users WHERE id=ANY(:ids)
        """),
            {"ids": user_ids},
        )
        return {row.id: UserSummary(*row) for row in rows}

    def list_moderator_ids(self):
        return list(
            self.db.scalars(
                text("SELECT id FROM users WHERE role='MODERATOR' ORDER BY id")
            )
        )

    def add_refresh(self, user_id, family, hashed, now, expiry):
        ident = uuid4()
        self.db.execute(
            text("""
            INSERT INTO refresh_tokens (id,user_id,family_id,token_hash,created_at,expires_at)
            VALUES (:id,:user_id,:family,:hashed,:now,:expiry)
        """),
            {
                "id": ident,
                "user_id": user_id,
                "family": family,
                "hashed": hashed,
                "now": now,
                "expiry": expiry,
            },
        )
        return ident

    def lock_family(self, family):
        # Serialize rotation, reuse and sign-out even when they refer to different generations.
        self.db.execute(
            text("""
            SELECT id FROM refresh_tokens WHERE family_id=:family
            ORDER BY created_at,id LIMIT 1 FOR UPDATE
        """),
            {"family": family},
        ).first()

    def lock_token(self, hashed):
        family = self.db.scalar(
            text("SELECT family_id FROM refresh_tokens WHERE token_hash=:hashed"),
            {"hashed": hashed},
        )
        if family is None:
            return None
        self.lock_family(family)
        return self.db.execute(
            text("""
            SELECT id,user_id,family_id,revoked_at,replaced_by_id,expires_at
            FROM refresh_tokens WHERE token_hash=:hashed FOR UPDATE
        """),
            {"hashed": hashed},
        ).one_or_none()

    def active(self, user_id, family, now):
        return self.db.scalar(
            text("""
            SELECT EXISTS(SELECT FROM refresh_tokens WHERE user_id=:user_id
                AND family_id=:family AND revoked_at IS NULL AND expires_at>:now)
        """),
            {"user_id": user_id, "family": family, "now": now},
        )

    def replace(self, previous, ident, now):
        self.db.execute(
            text("""
            UPDATE refresh_tokens SET used_at=:now,revoked_at=:now,replaced_by_id=:next_id
            WHERE id=:id
        """),
            {"now": now, "next_id": ident, "id": previous},
        )

    def revoke(self, family, now):
        self.db.execute(
            text("""
            UPDATE refresh_tokens SET revoked_at=:now
            WHERE family_id=:family AND revoked_at IS NULL
        """),
            {"family": family, "now": now},
        )
