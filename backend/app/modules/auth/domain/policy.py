import re
from datetime import timedelta

from app.modules.platform.ports import DomainError

ACCESS = timedelta(minutes=15)
REFRESH = timedelta(days=7)
GRACE = timedelta(seconds=10)


class Unauthorized(DomainError):
    status = 401

    def __init__(self):
        super().__init__("Không thể xác thực tài khoản.", code="UNAUTHORIZED")


def invalid():
    return DomainError("Vui lòng kiểm tra lại thông tin.", code="INVALID_INPUT")


def email_address(value: str, domains: set[str] | None = None) -> str:
    email = value.strip().lower()
    local, _, host = email.partition("@")
    if (
        len(email) > 255
        or len(local) > 64
        or not re.fullmatch(
            r"[a-z0-9!#$%&'*+/=?^_`{|}~-]+(?:\.[a-z0-9!#$%&'*+/=?^_`{|}~-]+)*", local
        )
        or not re.fullmatch(
            r"(?:[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\.)+[a-z]{2,63}", host
        )
        or (domains and host not in domains)
    ):
        raise invalid()
    return email


def validate_registration(email, name, password, domains):
    if (
        not 2 <= len(name.strip()) <= 120
        or not 8 <= len(password) <= 128
        or "\x00" in name
    ):
        raise invalid()
    return email_address(email, domains), name.strip()
