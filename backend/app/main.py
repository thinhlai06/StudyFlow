from fastapi import FastAPI

from app.config import Settings


def create_app(settings: Settings | None = None) -> FastAPI:
    config = settings or Settings()
    application = FastAPI(title="CampusFind")

    @application.get("/health")
    def health() -> dict[str, str | bool]:
        return {"status": "ok", "demoMode": config.app_env == "demo"}

    return application


app = create_app()
