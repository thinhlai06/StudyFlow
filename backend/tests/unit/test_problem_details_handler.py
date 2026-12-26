import pytest
from fastapi.testclient import TestClient

from app.main import create_app


@pytest.mark.parametrize(
    ("error", "status"),
    [("NotFoundError", 404), ("ConflictError", 409), ("ForbiddenError", 403)],
)
def test_domain_errors_have_problem_details(error, status):
    from app.modules.platform import errors

    app = create_app()

    @app.get("/test-error")
    def fail():
        raise getattr(errors, error)("Lỗi thử nghiệm", code="EXAMPLE")

    response = TestClient(app).get("/test-error")
    assert response.status_code == status
    assert response.headers["content-type"] == "application/problem+json"
    assert response.json()["code"] == "EXAMPLE"
    assert response.json()["status"] == status
    assert response.json()["type"] and response.json()["title"]


def test_validation_does_not_echo_input_or_internal_errors():
    app = create_app()

    @app.get("/test-input")
    def validate(value: int):
        raise RuntimeError("internal details")

    client = TestClient(app, raise_server_exceptions=False)
    for value, status in [("private-value", 422), ("1", 500)]:
        response = client.get("/test-input", params={"value": value})
        assert response.status_code == status
        assert response.headers["content-type"] == "application/problem+json"
        assert "private-value" not in response.text
        assert "internal details" not in response.text
