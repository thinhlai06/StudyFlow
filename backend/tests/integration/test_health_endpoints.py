import pytest
from fastapi.testclient import TestClient

from app.config import Settings
from app.main import create_app


def test_health_memory(tmp_path, monkeypatch, caplog):
    from app.modules.platform.infrastructure import memory

    status = tmp_path / "status"
    monkeypatch.setattr(memory, "STATUS", status)
    now = 0
    monkeypatch.setattr(memory, "monotonic", lambda: now)
    caplog.set_level("INFO", logger="uvicorn.error")
    settings = Settings(_env_file=None, app_env="demo", database_url=None)
    with TestClient(create_app(settings)) as client:
        assert client.get("/health").status_code == 200
        status.write_text("Name: private\nVmRSS: 102400 kB\nVmHWM: 307201 kB\n")
        now += 60
        for _ in range(2):
            assert client.get("/health").json() == {"status": "ok", "demoMode": True}
        now += 60
        assert client.get("/health").status_code == 200
    samples = [r for r in caplog.records if "worker_memory" in r.getMessage()]
    assert [r.levelname for r in samples] == ["WARNING", "INFO"]
    assert samples[0].getMessage() == "worker_memory rss_kib=102400 peak_kib=307201"
    assert "private" not in caplog.text


@pytest.mark.parametrize("value", ["", "VmRSS: 5 kB", "VmRSS: x kB\nVmHWM: 9 kB"])
def test_memory_sample_skips_invalid_fields(tmp_path, monkeypatch, caplog, value):
    from app.modules.platform.infrastructure import memory

    status = tmp_path / "status"
    status.write_text(value)
    monkeypatch.setattr(memory, "STATUS", status)
    caplog.set_level("INFO", logger="uvicorn.error")
    memory.MemorySampler().sample()
    assert "worker_memory" not in caplog.text


def test_local_test_settings_read_only_loopback_from_dotenv(
    tmp_path, monkeypatch, request
):
    monkeypatch.chdir(tmp_path)
    monkeypatch.delenv("DATABASE_URL", raising=False)
    (tmp_path / ".env").write_text(
        "DATABASE_URL=postgresql://127.0.0.1/campusfind\n"
        "DATABASE_DIRECT_URL=postgresql://remote.invalid/remote\n"
        "APP_ENV=production\nSTORAGE_BACKEND=r2\n"
    )
    settings = request.getfixturevalue("local_settings")
    assert settings.migration_url().host == "127.0.0.1"
    assert settings.app_env == settings.storage_backend == "local"


def test_health_ready_with_local_postgres_and_writable_storage(local_settings):
    with TestClient(create_app(local_settings)) as client:
        response = client.get("/health/ready")
        assert response.status_code == 200
        assert response.json() == {
            "status": "ok",
            "demoMode": False,
            "database": "ok",
            "storage": "local",
        }


@pytest.mark.parametrize(
    "failure", ["missing", "down", "directory", "r2", "production"]
)
def test_health_stays_live_and_readiness_fails_closed(
    local_settings, failure, tmp_path
):
    bad = tmp_path / "not-a-folder"
    bad.write_text("x")
    overrides = {
        "missing": {"database_url": None},
        "down": {"database_url": "postgresql://127.0.0.1:1/unreachable"},
        "directory": {"local_storage_dir": bad},
        "r2": {"storage_backend": "r2", "r2_endpoint_url": None},
        "production": {"app_env": "production"},
    }[failure]
    settings = Settings(_env_file=None, **(local_settings.model_dump() | overrides))
    with TestClient(create_app(settings)) as client:
        assert client.get("/health").status_code == 200
        response = client.get("/health/ready")
        assert response.status_code == 503
        assert response.headers["content-type"] == "application/problem+json"
        assert response.json()["status"] == 503
        assert "unreachable" not in response.text
        assert str(tmp_path) not in response.text
        if failure == "production":
            assert client.get("/api/v1/local-storage/test").status_code == 404
