import secrets

import pytest


def test_hash_parameters_and_password():
    from app.modules.auth.infrastructure.security import Passwords

    password = secrets.token_hex(12)
    passwords = Passwords()
    hashed = passwords.hash(password)
    assert hashed.startswith("$argon2id$v=19$m=19456,t=2,p=1$")
    assert passwords.verify(hashed, password)
    assert not passwords.verify(hashed, password + "a")


def test_production_seed_requires_configuration():
    from app.config import Settings
    from app.seed import seed

    with pytest.raises(ValueError, match="SEED_MODERATOR"):
        seed(Settings(_env_file=None, app_env="production", seed_moderator_email=None))


def test_seed_requires_separate_demo_passwords():
    from app.config import Settings
    from app.seed import seed

    password = secrets.token_hex(16)
    config = Settings(
        _env_file=None,
        database_url=None,
        database_direct_url=None,
        app_env="demo",
        seed_moderator_email="moderator@campus.test",
        seed_moderator_password=password,
        seed_student_password=password,
    )
    with pytest.raises(ValueError, match="distinct"):
        seed(config)


def test_policy_normalizes_domain_and_rejects_short_password():
    from app.modules.auth.domain.policy import validate_registration
    from app.modules.platform.ports import DomainError

    domains = {"campus.test"}
    assert validate_registration(" Lan@Campus.Test ", " Hà ", "x" * 8, domains) == (
        "lan@campus.test",
        "Hà",
    )
    with pytest.raises(DomainError):
        validate_registration("lan@campus.test", "Hà", "x" * 7, domains)
    with pytest.raises(DomainError):
        validate_registration("lan@other.test", "Hà", "x" * 8, domains)


def test_access_lifetime_is_exactly_fifteen_minutes():
    from datetime import UTC, datetime, timedelta
    from uuid import uuid4

    from app.modules.auth.infrastructure.security import AccessTokens

    tokens = AccessTokens(secrets.token_hex(32))
    user, family = uuid4(), uuid4()
    now = datetime(2026, 1, 1, tzinfo=UTC)
    encoded = tokens.encode(user, family, now)
    assert tokens.read(encoded, now + timedelta(seconds=899)) == (user, family)
    assert tokens.read(encoded, now + timedelta(minutes=15)) is None
