import pytest
from sqlalchemy import create_engine
from sqlalchemy.orm import Session

from app.config import Settings


@pytest.fixture
def local_settings(tmp_path):
    settings = Settings(
        app_env="local",
        r2_access_key_id=None,
        r2_secret_access_key=None,
        local_storage_dir=tmp_path,
        storage_backend="local",
        database_direct_url=None,
    )
    url = settings.migration_url()
    if url.host not in {"localhost", "127.0.0.1", "::1"} or url.query:
        pytest.fail("Integration tests require a local PostgreSQL database")
    return settings


@pytest.fixture
def session(local_settings):
    engine = create_engine(local_settings.migration_url())
    try:
        with engine.connect() as connection:
            transaction = connection.begin()
            with Session(connection, join_transaction_mode="create_savepoint") as db:
                yield db
            transaction.rollback()
    finally:
        engine.dispose()
