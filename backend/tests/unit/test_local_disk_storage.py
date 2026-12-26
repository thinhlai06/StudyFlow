from datetime import UTC, datetime, timedelta
from secrets import token_hex
from urllib.parse import parse_qs, urlparse

import pytest
from fastapi.testclient import TestClient

from app.config import Settings
from app.main import create_app


class Clock:
    now = datetime(2026, 1, 1, tzinfo=UTC)

    def now_utc(self):
        return self.now


@pytest.fixture
def local(tmp_path):
    settings = Settings(
        _env_file=None, local_storage_dir=tmp_path, storage_backend="local"
    )
    app = create_app(settings)
    storage = app.state.storage
    storage.clock = Clock()
    return TestClient(app), storage


@pytest.mark.parametrize(
    "seconds,policy", [(300, "private, no-store"), (900, "public, max-age=600")]
)
def test_local_signed_url_expires(local, seconds, policy):
    client, storage = local
    key = "reports/1/orig.webp"
    storage.put_bytes(key, b"sample", "image/webp")
    url = storage.presign_get(key, seconds, policy)
    assert url.startswith("/api/v1/local-storage/")
    storage.clock.now += timedelta(seconds=seconds - 1)
    response = client.get(url)
    assert response.content == b"sample"
    assert response.headers["cache-control"] == policy
    assert response.headers["content-type"] == "image/webp"
    assert client.get(url + "a").status_code == 403
    storage.clock.now += timedelta(seconds=1)
    assert client.get(url).status_code == 403


def test_missing_image_and_invalid_token_are_distinct(local):
    client, storage = local
    key = "reports/1/blur.webp"
    storage.put_bytes(key, b"sample", "image/webp")
    url = storage.presign_get(key, 900, "public, max-age=600")
    storage.delete_objects([key])
    storage.delete_objects([key])
    assert client.get(url).status_code == 404
    for token in ("bad", "bad.signature", "đ.1"):
        response = client.get("/api/v1/local-storage/" + token)
        assert response.status_code == 403
        assert response.headers["content-type"] == "application/problem+json"


@pytest.mark.parametrize(
    "key", ["../a.webp", "/x.webp", "C:/x.webp", "a\\b.webp", "a/../b", ""]
)
def test_file_keys_stay_inside_root(local, key):
    _, storage = local
    with pytest.raises(ValueError):
        storage.put_bytes(key, b"x", "image/webp")
    with pytest.raises(ValueError):
        storage.presign_get(key, 300, "private, no-store")
    with pytest.raises(ValueError):
        storage.delete_objects([key])


def test_r2_uses_signed_get_without_registering_local_route():
    settings = Settings(
        _env_file=None,
        storage_backend="r2",
        r2_region="auto",
        r2_endpoint_url="https://demo.r2.cloudflarestorage.com",
        r2_bucket_name="campusfind",
        r2_access_key_id=token_hex(16),
        r2_secret_access_key=token_hex(32),
    )
    app = create_app(settings)
    assert not any(
        "local-storage" in getattr(route, "path", "") for route in app.routes
    )
    assert TestClient(app).get("/api/v1/local-storage/test").status_code == 404
    url = app.state.storage.presign_get("a.webp", 300, "private, no-store")
    query = parse_qs(urlparse(url).query)
    assert query["X-Amz-Expires"] == ["300"]
    assert query["response-cache-control"] == ["private, no-store"]
    assert "X-Amz-Signature" in query
