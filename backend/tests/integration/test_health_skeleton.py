import inspect

import pytest
from httpx import ASGITransport, AsyncClient

from app.config import Settings
from app.main import create_app


@pytest.fixture
def anyio_backend():
    return "asyncio"


@pytest.mark.anyio
@pytest.mark.parametrize("environment", ["local", "demo", "production"])
async def test_health_is_sync_and_does_not_need_a_database(environment, monkeypatch):
    monkeypatch.delenv("DATABASE_URL", raising=False)
    monkeypatch.delenv("DATABASE_DIRECT_URL", raising=False)
    app = create_app(Settings(app_env=environment, _env_file=None))
    route = next(route for route in app.routes if route.path == "/health")
    assert not inspect.iscoroutinefunction(route.endpoint)
    async with AsyncClient(
        transport=ASGITransport(app), base_url="http://test"
    ) as client:
        response = await client.get("/health")
    assert response.status_code == 200
    assert response.json() == {"status": "ok", "demoMode": environment == "demo"}


@pytest.mark.anyio
async def test_demo_flag_is_read_from_environment(monkeypatch):
    monkeypatch.setenv("APP_ENV", "demo")
    transport = ASGITransport(create_app())
    async with AsyncClient(transport=transport, base_url="http://test") as client:
        assert (await client.get("/health")).json()["demoMode"] is True
