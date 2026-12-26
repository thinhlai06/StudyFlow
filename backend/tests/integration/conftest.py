from pathlib import Path
from secrets import token_hex
from uuid import UUID, uuid4

import pytest
from alembic.migration import MigrationContext
from alembic.operations import Operations
from alembic.script import ScriptDirectory
from fastapi.testclient import TestClient
from sqlalchemy import create_engine, event, text
from sqlalchemy.orm import Session

from app.config import Settings
from app.main import create_app

ORIGIN = "http://localhost:8000"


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


@pytest.fixture
def accounts(local_settings):
    settings = local_settings.model_copy(
        update={
            "allowed_origins": ORIGIN,
            "allowed_email_domains": "",
            "cookie_secure": False,
            "jwt_secret_key": None,
        }
    )
    app = create_app(settings)
    users = []

    def account():
        client = TestClient(app, base_url=ORIGIN, headers={"Origin": ORIGIN})
        email = f"{uuid4()}@example.test"
        response = client.post(
            "/api/v1/auth/register",
            json={
                "email": email,
                "password": token_hex(12),
                "fullName": "Hà Nguyễn",
            },
        )
        assert response.status_code == 201
        users.append(UUID(response.json()["id"]))
        client.headers.update({"X-CSRF-Token": client.cookies["csrf_token"]})
        return client

    try:
        yield account, TestClient(app, base_url=ORIGIN)
    finally:
        with app.state.engine.begin() as db:
            if db.scalar(text("SELECT to_regclass('reports')")):
                if db.scalar(text("SELECT to_regclass('claims')")):
                    db.execute(
                        text(
                            "DELETE FROM claims WHERE claimant_id=ANY(:users) OR found_report_id IN (SELECT id FROM reports WHERE reporter_id=ANY(:users))"
                        ),
                        {"users": users},
                    )
                db.execute(
                    text("""
                    DELETE FROM storage_cleanup_queue WHERE split_part(r2_key,'/',2) IN (
                        SELECT id::text FROM reports WHERE reporter_id=ANY(:users))
                """),
                    {"users": users},
                )
                db.execute(
                    text("DELETE FROM reports WHERE reporter_id=ANY(:users)"),
                    {"users": users},
                )
            db.execute(text("DELETE FROM users WHERE id=ANY(:users)"), {"users": users})
        app.state.engine.dispose()


@pytest.fixture
def clients(accounts):
    account, guest = accounts
    return account(), account(), guest


@pytest.fixture
def isolated_accounts(accounts):
    # Real commits from independent connections need an isolated, append-only audit log.
    engine = accounts[1].app.state.engine
    schema = "approval_" + uuid4().hex
    scripts = ScriptDirectory(str(Path(__file__).resolve().parents[2] / "alembic"))

    def use_schema(connection):
        connection.exec_driver_sql(f"SET LOCAL search_path TO {schema}, public")

    with engine.begin() as db:
        db.exec_driver_sql(f"CREATE SCHEMA {schema}")
        use_schema(db)
        with Operations.context(MigrationContext.configure(db)):
            for revision in reversed(list(scripts.walk_revisions())):
                revision.module.upgrade()

    event.listen(engine, "begin", use_schema)
    try:
        yield accounts
    finally:
        event.remove(engine, "begin", use_schema)
        with engine.begin() as db:
            db.exec_driver_sql(f"DROP SCHEMA {schema} CASCADE")
