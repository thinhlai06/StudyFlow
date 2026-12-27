from pathlib import Path
from typing import Literal

from pydantic import SecretStr
from pydantic_settings import BaseSettings, SettingsConfigDict
from sqlalchemy import URL, make_url


class Settings(BaseSettings):
    model_config = SettingsConfigDict(
        env_file=".env",
        env_file_encoding="utf-8",
        extra="ignore",
        hide_input_in_errors=True,
    )

    app_env: Literal["local", "demo", "production"] = "local"
    match_scorer_version: Literal["v1.0", "v1.1", "v1.2"] = "v1.0"
    match_image_strategy: str = "lightweight"
    vision_enabled: bool = False
    vision_free_account_confirmed: bool = False
    openrouter_api_key: SecretStr | None = None
    onnx_model_path: Path | None = None
    allowed_origins: str = (
        "http://localhost:5173,http://localhost:8000,http://127.0.0.1:8000"
    )
    allowed_email_domains: str = ""
    cookie_secure: bool = False
    cron_secret: SecretStr | None = None
    jwt_secret_key: SecretStr | None = None
    seed_moderator_email: str | None = None
    seed_moderator_password: SecretStr | None = None
    seed_student_password: SecretStr | None = None
    database_url: SecretStr | None = None
    database_direct_url: SecretStr | None = None
    storage_backend: Literal["local", "r2"] = "local"
    local_storage_dir: Path = Path("backend/.local_storage")
    r2_endpoint_url: str | None = None
    r2_bucket_name: str = "campusfind"
    r2_region: str = "auto"
    r2_access_key_id: SecretStr | None = None
    r2_secret_access_key: SecretStr | None = None

    def migration_url(self) -> URL:
        value = self.database_direct_url or self.database_url
        if not value:
            raise ValueError(
                "Set DATABASE_DIRECT_URL or DATABASE_URL before running migrations."
            )
        return self._postgres_url(value)

    def runtime_url(self) -> URL:
        if not self.database_url:
            raise ValueError("Missing DATABASE_URL")
        return self._postgres_url(self.database_url)

    @staticmethod
    def _postgres_url(value: SecretStr) -> URL:
        url = make_url(value.get_secret_value())
        if url.drivername == "postgresql":
            return url.set(drivername="postgresql+psycopg")
        if url.drivername != "postgresql+psycopg":
            raise ValueError("Migrations require PostgreSQL with psycopg.")
        return url
