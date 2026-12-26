import pytest
from fastapi.testclient import TestClient

from app.main import create_app


@pytest.fixture
def browser(tmp_path):
    (tmp_path / "assets").mkdir()
    (tmp_path / "assets" / "bundle.js").write_text("app()")
    (tmp_path / "index.html").write_text("<main>CampusFind</main>")
    return TestClient(create_app(dist_dir=tmp_path))


@pytest.mark.parametrize(
    "url", ["/api", "/api/unknown", "/api/v1/does-not-exist", "/api/missing/"]
)
@pytest.mark.parametrize("method", ["GET", "POST", "DELETE"])
def test_unknown_api_never_serves_html(browser, method, url):
    response = browser.request(method, url)
    assert response.status_code == 404
    assert response.headers["content-type"] == "application/problem+json"
    assert response.json()["status"] == 404


def test_spa_does_not_swallow_api(browser):
    for url in ["/", "/reports/123"]:
        response = browser.get(url)
        assert response.status_code == 200
        assert response.text == "<main>CampusFind</main>"
        assert response.headers["cache-control"] == "no-cache, no-store"
    asset = browser.get("/assets/bundle.js")
    assert asset.text == "app()"
    assert asset.headers["cache-control"] == "public, max-age=31536000, immutable"
    for path in ["/assets/missing.js", "/assets/%2E%2E/index.html", "/%2e%2e/secret"]:
        assert browser.get(path).status_code == 404
