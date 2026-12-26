import pytest
from pydantic import ValidationError

from app.config import Settings


def test_migrations_prefer_direct_and_hide_connection_details():
    settings = Settings(
        _env_file=None,
        database_url="postgresql://pooled/local",
        database_direct_url="postgresql://direct/local?sslmode=require",
    )
    url = settings.migration_url()
    assert (url.drivername, url.host) == ("postgresql+psycopg", "direct")
    assert url.query["sslmode"] == "require"
    assert "postgresql://" not in repr(settings)


@pytest.mark.parametrize("direct", [None, ""])
def test_empty_direct_falls_back_to_runtime_url(direct):
    settings = Settings(
        _env_file=None,
        database_url="postgresql+psycopg://pooled/local",
        database_direct_url=direct,
    )
    assert settings.migration_url().host == "pooled"


def test_no_database_url_fails_only_when_migrating():
    settings = Settings(_env_file=None, database_url=None, database_direct_url=None)
    with pytest.raises(ValueError, match="DATABASE_URL"):
        settings.migration_url()


def test_reject_unsupported_environment():
    with pytest.raises(ValidationError):
        Settings(_env_file=None, app_env="staging")
