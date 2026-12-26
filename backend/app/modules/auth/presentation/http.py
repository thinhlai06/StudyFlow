import hmac
from collections import deque
from math import ceil
from secrets import token_urlsafe
from threading import Lock
from urllib.parse import urlsplit

from fastapi import APIRouter, Depends, FastAPI, HTTPException, Request, Response
from fastapi.routing import APIRoute
from pydantic import BaseModel, ConfigDict, SecretStr

from ..domain.policy import ACCESS, REFRESH

ROOT = "/api/v1/auth"


class Login(BaseModel):
    model_config = ConfigDict(strict=True, hide_input_in_errors=True)
    email: str
    password: SecretStr


class Registration(Login):
    fullName: str


def profile(user):
    return {
        "id": str(user.id),
        "email": user.email,
        "fullName": user.full_name,
        "role": user.role,
        "createdAt": user.created_at.isoformat().replace("+00:00", "Z"),
    }


class LoginLimits:
    def __init__(self):
        self.hits = {}
        self.lock = Lock()
        self.sweep = 0

    def check(self, key, now):
        with self.lock:
            if now >= self.sweep:
                self.hits = {k: q for k, q in self.hits.items() if q[-1] > now - 60}
                self.sweep = now + 60
            queue = self.hits.setdefault(key, deque())
            while queue and queue[0] <= now - 60:
                queue.popleft()
            if len(queue) >= 10:
                raise HTTPException(
                    429, headers={"Retry-After": str(ceil(60 - now + queue[0]))}
                )
            queue.append(now)


def check_origin(request, origins, required):
    source = request.headers.get("origin")
    if not source and request.headers.get("referer"):
        try:
            url = urlsplit(request.headers["referer"])
            source = f"{url.scheme}://{url.netloc}"
        except ValueError:
            raise HTTPException(403) from None
    if (required or source is not None) and source not in origins:
        raise HTTPException(403)


def check_write(request: Request):
    check_origin(request, request.app.state.allowed_origins, True)
    csrf = request.cookies.get("csrf_token", "")
    header = request.headers.get("X-CSRF-Token", "")
    if not csrf or not hmac.compare_digest(csrf.encode(), header.encode()):
        raise HTTPException(403)


def issue(request, response, grant, login=False):
    secure = request.app.state.secure_cookies or request.url.scheme == "https"
    response.headers["Cache-Control"] = "no-store"
    response.set_cookie(
        "access_token",
        grant.access,
        max_age=int(ACCESS.total_seconds()),
        httponly=True,
        secure=secure,
        path="/api",
    )
    if grant.refresh:
        response.set_cookie(
            "refresh_token",
            grant.refresh,
            max_age=int(REFRESH.total_seconds()),
            httponly=True,
            secure=secure,
            path=ROOT,
        )
        response.set_cookie(
            "csrf_token",
            token_urlsafe(32) if login else request.cookies["csrf_token"],
            max_age=int(REFRESH.total_seconds()),
            secure=secure,
            path="/",
        )
    return profile(grant.user)


def register_auth(app: FastAPI):
    limits = LoginLimits()

    class CredentialsRoute(APIRoute):
        def get_route_handler(self):
            handler = super().get_route_handler()

            async def limited(request: Request):
                # Count the request before FastAPI parses the JSON body.
                check_origin(request, app.state.allowed_origins, False)
                ip = request.client.host if request.client else "unknown"
                limits.check((ip, self.path), app.state.clock.now_utc().timestamp())
                return await handler(request)

            return limited

    credentials = APIRouter(route_class=CredentialsRoute)

    @credentials.post(ROOT + "/register", status_code=201)
    def register(data: Registration, request: Request, response: Response):
        with app.state.auth_session() as service:
            grant = service.register(
                data.email, data.fullName, data.password.get_secret_value()
            )
        return issue(request, response, grant, True)

    @credentials.post(ROOT + "/login")
    def login(data: Login, request: Request, response: Response):
        with app.state.auth_session() as service:
            grant = service.login(data.email, data.password.get_secret_value())
        return issue(request, response, grant, True)

    app.include_router(credentials)

    @app.get(ROOT + "/me")
    def me(request: Request, response: Response):
        response.headers["Cache-Control"] = "no-store"
        with app.state.auth_session() as service:
            return profile(service.current(request.cookies.get("access_token")))

    @app.post(ROOT + "/refresh", dependencies=[Depends(check_write)])
    def refresh(request: Request, response: Response):
        with app.state.auth_session() as service:
            grant = service.refresh(request.cookies.get("refresh_token"))
        return issue(request, response, grant)

    @app.post(ROOT + "/logout", status_code=204, dependencies=[Depends(check_write)])
    def logout(request: Request, response: Response):
        with app.state.auth_session() as service:
            service.logout(
                request.cookies.get("refresh_token"),
                request.cookies.get("access_token"),
            )
        for name, path in (
            ("access_token", "/api"),
            ("refresh_token", ROOT),
            ("csrf_token", "/"),
        ):
            response.delete_cookie(
                name,
                path=path,
                secure=app.state.secure_cookies or request.url.scheme == "https",
                httponly=name != "csrf_token",
            )
