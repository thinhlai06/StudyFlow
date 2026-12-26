from dataclasses import dataclass
from hashlib import sha256
from secrets import token_urlsafe
from uuid import uuid4

from app.modules.platform.ports import ForbiddenError, IClock, IUnitOfWork

from ..domain.policy import (
    GRACE,
    REFRESH,
    Unauthorized,
    email_address,
    invalid,
    validate_registration,
)
from ..ports import UserSummary


def digest(raw: str) -> str:
    return sha256(raw.encode()).hexdigest()


@dataclass(frozen=True)
class Grant:
    user: UserSummary
    access: str
    refresh: str | None


@dataclass(frozen=True)
class Identity:
    profile: UserSummary | None

    def get_optional(self):
        return self.profile

    def require_user(self):
        if self.profile is None:
            raise Unauthorized()
        return self.profile

    def require_moderator(self):
        user = self.require_user()
        if user.role != "MODERATOR":
            raise ForbiddenError(
                "Bạn không có quyền thực hiện thao tác này.", code="FORBIDDEN"
            )
        return user


class AuthService:
    def __init__(
        self, users, work: IUnitOfWork, passwords, tokens, clock: IClock, domains
    ):
        self.users = users
        self.work = work
        self.passwords = passwords
        self.tokens = tokens
        self.clock = clock
        self.domains = domains

    def register(self, email, full_name, password):
        email, name = validate_registration(email, full_name, password, self.domains)
        encoded = self.passwords.hash(password)
        with self.work:
            user = self.users.create(email, name, encoded, "USER", self.clock.now_utc())
            return self._issue(user, uuid4())

    def login(self, email, password):
        if not 1 <= len(password) <= 128:
            raise invalid()
        with self.work:
            row = self.users.credentials(email_address(email))
            verified = self.passwords.verify(
                row.password_hash if row else None, password
            )
            if not row or not verified:
                raise Unauthorized()
            return self._issue(self.users.get_by_id(row.id), uuid4())

    def _issue(self, user, family, previous=None):
        now = self.clock.now_utc()
        raw = token_urlsafe(48)
        ident = self.users.add_refresh(user.id, family, digest(raw), now, now + REFRESH)
        if previous:
            self.users.replace(previous, ident, now)
        access = self.tokens.encode(user.id, family, now)
        self.work.commit()
        return Grant(user, access, raw)

    def refresh(self, raw):
        with self.work:
            row = self.users.lock_token(digest(raw)) if raw else None
            now = self.clock.now_utc()
            if not row:
                raise Unauthorized()
            if row.revoked_at is not None:
                if row.replaced_by_id and now - row.revoked_at > GRACE:
                    self.users.revoke(row.family_id, now)
                    self.work.commit()
                    raise Unauthorized()
                if (
                    not row.replaced_by_id
                    or row.expires_at <= now
                    or not self.users.active(row.user_id, row.family_id, now)
                ):
                    raise Unauthorized()
                user = self.users.get_by_id(row.user_id)
                return Grant(
                    user, self.tokens.encode(user.id, row.family_id, now), None
                )
            if row.expires_at <= now:
                raise Unauthorized()
            return self._issue(self.users.get_by_id(row.user_id), row.family_id, row.id)

    def identity(self, access):
        now = self.clock.now_utc()
        subject = self.tokens.read(access, now)
        if not subject or not self.users.active(*subject, now):
            return Identity(None)
        return Identity(self.users.get_by_id(subject[0]))

    def current(self, access):
        return self.identity(access).require_user()

    def logout(self, raw, access):
        with self.work:
            row = self.users.lock_token(digest(raw)) if raw else None
            now = self.clock.now_utc()
            subject = self.tokens.read(access, now)
            if row and row.expires_at > now:
                family = row.family_id
            elif subject:
                family = subject[1]
                self.users.lock_family(family)
            else:
                raise Unauthorized()
            self.users.revoke(family, now)
            self.work.commit()
