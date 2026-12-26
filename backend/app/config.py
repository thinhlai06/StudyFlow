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
    database_url: SecretStr | None = None
    database_direct_url: SecretStr | None = None

    def migration_url(self) -> URL:
        value = self.database_direct_url or self.database_url
        if not value:
            raise ValueError(
                "Set DATABASE_DIRECT_URL or DATABASE_URL before running migrations."
            )
        url = make_url(value.get_secret_value())
        if url.drivername == "postgresql":
            return url.set(drivername="postgresql+psycopg")
        if url.drivername != "postgresql+psycopg":
            raise ValueError("Migrations require PostgreSQL with psycopg.")
        return url
