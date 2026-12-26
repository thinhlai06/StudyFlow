from http import HTTPStatus
from pathlib import Path

from fastapi import FastAPI, Request
from fastapi.exceptions import RequestValidationError
from fastapi.responses import FileResponse, JSONResponse
from starlette.exceptions import HTTPException
from starlette.staticfiles import StaticFiles

from ..errors import DomainError, NotFoundError
from ..infrastructure.storage import LocalDiskStorage


def problem(status: int, **fields) -> JSONResponse:
    return JSONResponse(
        {
            "type": "about:blank",
            "title": HTTPStatus(status).phrase,
            "status": status,
            **fields,
        },
        status_code=status,
        media_type="application/problem+json",
        headers={"Cache-Control": "no-store"},
    )


def register_errors(app: FastAPI) -> None:
    @app.exception_handler(DomainError)
    def domain_error(request: Request, error: DomainError):
        extra = {}
        if error.remaining_attempts is not None:
            extra["remainingAttempts"] = error.remaining_attempts
        response = problem(error.status, detail=str(error), code=error.code, **extra)
        if error.retry_after is not None:
            response.headers["Retry-After"] = str(error.retry_after)
        return response

    @app.exception_handler(HTTPException)
    def http_error(request: Request, error: HTTPException):
        response = problem(error.status_code)
        if error.headers:
            response.headers.update(error.headers)
        return response

    @app.exception_handler(RequestValidationError)
    def invalid_request(request: Request, error: RequestValidationError):
        return problem(422, code="INVALID_REQUEST")

    @app.exception_handler(Exception)
    def unexpected_error(request: Request, error: Exception):
        return problem(500, code="INTERNAL_ERROR")


def register_local_images(app: FastAPI, storage: LocalDiskStorage) -> None:
    @app.get("/api/v1/local-storage/{signed_token}", include_in_schema=False)
    def local_image(signed_token: str):
        path, policy = storage.resolve_token(signed_token)
        if not path.is_file():
            raise NotFoundError("Không tìm thấy ảnh.", code="IMAGE_NOT_FOUND")
        return FileResponse(
            path, media_type="image/webp", headers={"Cache-Control": policy}
        )


class ImmutableAssets(StaticFiles):
    async def get_response(self, path, scope):
        response = await super().get_response(path, scope)
        response.headers["Cache-Control"] = "public, max-age=31536000, immutable"
        return response


def register_frontend(app: FastAPI, dist: Path) -> None:
    assets = dist / "assets"
    if assets.is_dir():
        app.mount("/assets", ImmutableAssets(directory=assets))

    index = dist / "index.html"
    built = index.is_file()

    # Handle unmatched requests only. A GET catch-all would turn unknown POSTs into 405s.
    async def fallback(scope, receive, send):
        path = scope["path"]
        if scope["type"] != "http":
            await send({"type": "websocket.close", "code": 1000})
            return
        if (
            not built
            or scope["method"] not in {"GET", "HEAD"}
            or path.split("/")[1] in {"api", "assets", "health"}
            or ".." in path.split("/")
            or "\\" in path
        ):
            response = problem(404)
        else:
            response = FileResponse(
                index, headers={"Cache-Control": "no-cache, no-store"}
            )
        await response(scope, receive, send)

    app.router.default = fallback
