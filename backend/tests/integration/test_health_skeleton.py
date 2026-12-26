import inspect

import pytest
from fastapi.testclient import TestClient

from app.config import Settings
from app.main import create_app


@pytest.mark.parametrize("environment", ["local", "demo", "production"])
def test_health_is_sync_and_does_not_need_a_database(environment, monkeypatch):
    monkeypatch.delenv("DATABASE_URL", raising=False)
    monkeypatch.delenv("DATABASE_DIRECT_URL", raising=False)
    app = create_app(Settings(app_env=environment, _env_file=None))
    route = next(route for route in app.routes if route.path == "/health")
    assert not inspect.iscoroutinefunction(route.endpoint)
    with TestClient(app) as client:
        response = client.get("/health")
    assert response.status_code == 200
    assert response.json() == {"status": "ok", "demoMode": environment == "demo"}


def test_demo_flag_is_read_from_environment(monkeypatch):
    monkeypatch.setenv("APP_ENV", "demo")
    with TestClient(create_app()) as client:
        assert client.get("/health").json()["demoMode"] is True
