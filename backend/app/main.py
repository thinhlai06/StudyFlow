from contextlib import asynccontextmanager

from anyio.to_thread import current_default_thread_limiter
from fastapi import FastAPI

from app.config import Settings


@asynccontextmanager
async def lifespan(app: FastAPI):
    limiter = current_default_thread_limiter()
    previous = limiter.total_tokens
    limiter.total_tokens = 8
    try:
        yield
    finally:
        limiter.total_tokens = previous


def create_app(settings: Settings | None = None) -> FastAPI:
    config = settings or Settings()
    application = FastAPI(title="CampusFind", lifespan=lifespan)

    @application.get("/health")
    def health() -> dict[str, str | bool]:
        return {"status": "ok", "demoMode": config.app_env == "demo"}

    return application


app = create_app()
