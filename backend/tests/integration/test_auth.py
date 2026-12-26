from concurrent.futures import ThreadPoolExecutor
from datetime import UTC, datetime, timedelta
from secrets import token_hex
from threading import Barrier
from uuid import uuid4

import pytest
from fastapi.testclient import TestClient
from sqlalchemy import text

from app.config import Settings
from app.main import create_app

AUTH = "/api/v1/auth/"
ORIGIN = "https://campus.test"


@pytest.fixture
def account():
    return {
        "email": f"{uuid4()}@campus.test",
        "fullName": "Nguyễn Hà",
        "password": token_hex(12),
    }


@pytest.fixture
def client(local_settings, account):
    settings = Settings(
        _env_file=None,
        **(
            local_settings.model_dump()
            | {
                "allowed_origins": ORIGIN,
                "allowed_email_domains": "campus.test",
                "jwt_secret_key": token_hex(32),
                "cookie_secure": True,
            }
        ),
    )
    app = create_app(settings)
    with TestClient(app, base_url=ORIGIN, headers={"Origin": ORIGIN}) as browser:
        yield browser
        with app.state.engine.begin() as db:
            db.execute(
                text("DELETE FROM users WHERE email=:email"),
                {"email": account["email"]},
            )


def csrf(client):
    return {"X-CSRF-Token": client.cookies["csrf_token"]}


def register(client, account):
    response = client.post(AUTH + "register", json=account)
    assert response.status_code == 201
    return response


def test_register_hash_and_cookie(client, account):
    result = register(
        client,
        {**account, "role": "MODERATOR", "email": " " + account["email"].upper() + " "},
    )
    assert result.json()["role"] == "USER"
    assert result.json()["email"] == account["email"]
    assert set(result.json()) == {"id", "email", "fullName", "role", "createdAt"}
    assert result.json()["createdAt"].endswith("Z")
    headers = result.headers.get_list("set-cookie")
    assert len(headers) == 3
    for cookie in headers:
        assert "Secure" in cookie and "SameSite=lax" in cookie
        if cookie.startswith("csrf_token="):
            assert "HttpOnly" not in cookie and "Path=/" in cookie
        elif cookie.startswith("access_token="):
            assert (
                "HttpOnly" in cookie
                and "Path=/api;" in cookie
                and "Max-Age=900" in cookie
            )
        else:
            assert (
                "HttpOnly" in cookie
                and "Path=/api/v1/auth;" in cookie
                and "Max-Age=604800" in cookie
            )
    assert client.get(AUTH + "me").json() == result.json()
    duplicate = client.post(AUTH + "register", json=account)
    assert duplicate.status_code == 409
    assert duplicate.headers["content-type"] == "application/problem+json"


def test_invalid_fields(client, account):
    for extra in (
        {"password": "short"},
        {"email": "a@other.test"},
        {"email": "x..y@campus.test"},
        {"fullName": "   "},
        {"fullName": "a" * 121},
    ):
        assert client.post(AUTH + "register", json=account | extra).status_code == 400
    assert client.post(AUTH + "login", json={}).status_code == 400
    assert (
        client.post(
            AUTH + "login", json={"email": "wrong", "password": "x"}
        ).status_code
        == 400
    )


def test_login_rotates_csrf_and_hides_unknown_accounts(client, account):
    register(client, account)
    before = client.cookies["csrf_token"]
    bad = client.post(AUTH + "login", json=account | {"password": "wrong"})
    unknown = client.post(
        AUTH + "login", json=account | {"email": "missing@campus.test"}
    )
    assert bad.status_code == unknown.status_code == 401
    assert bad.json() == unknown.json()
    assert client.post(AUTH + "login", json=account).status_code == 200
    assert client.cookies["csrf_token"] != before


def test_refresh_two_tabs_and_reuse(client, account, monkeypatch):
    now = datetime.now(UTC)
    monkeypatch.setattr(client.app.state.clock, "now_utc", lambda: now)
    register(client, account)
    headers = csrf(client)
    original = dict(client.cookies)
    now += timedelta(minutes=15)
    assert client.get(AUTH + "me").status_code == 401
    start = Barrier(2)

    def rotate():
        with TestClient(
            client.app, base_url=ORIGIN, headers={"Origin": ORIGIN, **headers}
        ) as tab:
            tab.cookies.update(original)
            start.wait(timeout=10)
            return tab.post(AUTH + "refresh")

    with ThreadPoolExecutor(2) as pool:
        responses = list(pool.map(lambda _: rotate(), range(2)))
    assert [r.status_code for r in responses] == [200, 200]
    (fresh,) = [
        r.cookies["refresh_token"] for r in responses if "refresh_token" in r.cookies
    ]
    assert all("access_token" in r.cookies for r in responses)
    now += timedelta(seconds=10)
    assert client.post(AUTH + "refresh", headers=headers).status_code == 200
    now += timedelta(microseconds=1)
    assert client.post(AUTH + "refresh", headers=headers).status_code == 401
    client.cookies.clear()
    client.cookies.update(
        {"refresh_token": fresh, "csrf_token": original["csrf_token"]}
    )
    assert client.post(AUTH + "refresh", headers=headers).status_code == 401


@pytest.mark.parametrize("remove", ["access_token", "refresh_token"])
def test_logout_family_and_csrf(client, account, remove):
    assert client.get(AUTH + "me").status_code == 401
    register(client, account)
    headers = csrf(client)
    old = dict(client.cookies)
    assert client.post(AUTH + "logout").status_code == 403
    assert (
        client.post(
            AUTH + "refresh", headers={**headers, "Origin": "https://other.test"}
        ).status_code
        == 403
    )
    assert client.post(AUTH + "refresh", headers=headers).status_code == 200
    del client.cookies[remove]
    assert client.post(AUTH + "logout", headers=headers).status_code == 204
    assert not client.cookies
    client.cookies.update(old)
    assert client.post(AUTH + "refresh", headers=headers).status_code == 401
    assert client.get(AUTH + "me").status_code == 401


def test_forbidden_role(client, account):
    register(client, account)
    from app.modules.platform.ports import ForbiddenError

    with client.app.state.auth_session() as auth:
        current = auth.identity(client.cookies["access_token"])
        profile = current.require_user()
        assert profile.email == account["email"]
        assert auth.users.get_by_ids([profile.id])[profile.id] == profile
        assert profile.id not in auth.users.list_moderator_ids()
        with pytest.raises(ForbiddenError) as exc:
            current.require_moderator()
        assert exc.value.status == 403


def test_auth_rate_limit(client, account):
    register(client, account)
    for route in ("login", "register"):
        for _ in range(10 if route == "login" else 9):
            assert client.post(AUTH + route, json={}).status_code == 400
        result = client.post(AUTH + route, json={})
        assert result.status_code == 429
        assert int(result.headers["Retry-After"]) > 0
    assert client.post(AUTH + "refresh", headers=csrf(client)).status_code == 200


def test_seed_is_repeatable_and_moderator_is_authorized(local_settings, account):
    from app.seed import seed

    settings = Settings(
        _env_file=None,
        **(
            local_settings.model_dump()
            | {
                "app_env": "production",
                "seed_moderator_email": account["email"],
                "seed_moderator_password": account["password"],
                "jwt_secret_key": token_hex(32),
                "allowed_origins": ORIGIN,
            }
        ),
    )
    app = create_app(settings)
    with TestClient(app, base_url=ORIGIN, headers={"Origin": ORIGIN}) as browser:
        try:
            seed(settings)
            seed(settings)
            assert browser.post(AUTH + "login", json=account).status_code == 200
            with app.state.auth_session() as auth:
                user = auth.identity(
                    browser.cookies["access_token"]
                ).require_moderator()
                assert user.id in auth.users.list_moderator_ids()
        finally:
            with app.state.engine.begin() as db:
                db.execute(
                    text("DELETE FROM users WHERE email=:email"),
                    {"email": account["email"]},
                )


def test_login_rejects_foreign_origin_and_accepts_local_referer(client, account):
    assert (
        client.post(
            AUTH + "register", json=account, headers={"Origin": "https://other.test"}
        ).status_code
        == 403
    )
    register(client, account)
    del client.headers["Origin"]
    assert client.post(AUTH + "refresh", headers=csrf(client)).status_code == 403
    assert (
        client.post(
            AUTH + "refresh", headers={**csrf(client), "Referer": ORIGIN + "/login"}
        ).status_code
        == 200
    )
    assert (
        client.post(
            AUTH + "refresh",
            headers={"Referer": ORIGIN + "/login", "X-CSRF-Token": "wrong"},
        ).status_code
        == 403
    )


@pytest.mark.parametrize("key_size,expected", [(0, 503), (31, 503), (32, 200)])
def test_demo_readiness_requires_signing_key(local_settings, key_size, expected):
    settings = local_settings.model_copy(
        update={"app_env": "demo", "jwt_secret_key": None}
    )
    if key_size:
        from pydantic import SecretStr

        settings.jwt_secret_key = SecretStr(token_hex(32)[:key_size])
    with TestClient(create_app(settings)) as browser:
        assert browser.get("/health").json()["demoMode"] is True
        assert browser.get("/health/ready").status_code == expected
        assert browser.get(AUTH + "me").status_code == (401 if expected == 200 else 503)


def test_malformed_login_counts_toward_sliding_window(client, monkeypatch):
    now = datetime.now(UTC)
    monkeypatch.setattr(client.app.state.clock, "now_utc", lambda: now)
    for _ in range(10):
        result = client.post(
            AUTH + "login", content="{", headers={"Content-Type": "application/json"}
        )
        assert result.status_code == 400
    assert client.post(AUTH + "login", json={}).status_code == 429
    now += timedelta(seconds=60)
    assert client.post(AUTH + "login", json={}).status_code == 400


def test_refresh_expires_after_seven_days(client, account, monkeypatch):
    now = datetime.now(UTC)
    monkeypatch.setattr(client.app.state.clock, "now_utc", lambda: now)
    register(client, account)
    now += timedelta(days=7)
    assert client.post(AUTH + "refresh", headers=csrf(client)).status_code == 401


def test_logout_during_rotation_leaves_no_active_session(client, account):
    register(client, account)
    start = Barrier(2)
    cookies = dict(client.cookies)
    headers = {"Origin": ORIGIN, **csrf(client)}

    def send(action):
        with TestClient(client.app, base_url=ORIGIN, headers=headers) as tab:
            tab.cookies.update(cookies)
            start.wait(timeout=10)
            return tab.post(AUTH + action)

    with ThreadPoolExecutor(2) as pool:
        rotation, logout = pool.map(send, ["refresh", "logout"])
    assert logout.status_code == 204
    assert rotation.status_code in {200, 401}
    if rotation.status_code == 200:
        client.cookies.clear()
        client.cookies.update(dict(rotation.cookies))
    assert client.get(AUTH + "me").status_code == 401
    assert client.post(AUTH + "refresh", headers=headers).status_code == 401
