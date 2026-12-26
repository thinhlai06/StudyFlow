from secrets import token_urlsafe
from threading import BoundedSemaphore
from uuid import UUID, uuid4

import jwt
from argon2 import PasswordHasher
from argon2.exceptions import InvalidHashError, VerificationError
from argon2.low_level import Type

from ..domain.policy import ACCESS

_slots = BoundedSemaphore(2)


class Passwords:
    def __init__(self):
        self.hasher = PasswordHasher(
            memory_cost=19456, time_cost=2, parallelism=1, type=Type.ID
        )

    def hash(self, value):
        with _slots:
            return self.hasher.hash(value)

    def verify(self, encoded, value):
        if not encoded:
            self.hash(value)
            return False
        try:
            with _slots:
                return self.hasher.verify(encoded, value)
        except (VerificationError, InvalidHashError):
            return False


class AccessTokens:
    def __init__(self, key):
        self.key = key

    def encode(self, user_id, family_id, now):
        return jwt.encode(
            {
                "sub": str(user_id),
                "sid": str(family_id),
                "jti": str(uuid4()),
                "iat": now,
                "exp": now + ACCESS,
            },
            self.key,
            algorithm="HS256",
        )

    def read(self, raw, now):
        if not raw:
            return None
        try:
            data = jwt.decode(
                raw,
                self.key,
                algorithms=["HS256"],
                options={
                    "verify_exp": False,
                    "verify_iat": False,
                    "require": ["sub", "sid", "exp", "iat", "jti"],
                },
            )
            if not data["iat"] <= now.timestamp() < data["exp"]:
                return None
            return UUID(data["sub"]), UUID(data["sid"])
        except (jwt.InvalidTokenError, ValueError, TypeError, AttributeError):
            return None


def local_secret():
    return token_urlsafe(48)
