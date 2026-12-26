import re
from pathlib import Path

from fastapi import FastAPI
from sqlalchemy import create_engine, text
from sqlalchemy.exc import SQLAlchemyError

from app.config import Settings
from app.modules.platform.events import DomainEventBus
from app.modules.platform.infrastructure.database import SystemClock
from app.modules.platform.infrastructure.storage import LocalDiskStorage, R2FileStorage
from app.modules.platform.presentation.http import (
    problem,
    register_errors,
    register_frontend,
    register_local_images,
)


def build_storage(config: Settings, clock: SystemClock):
    if config.storage_backend == "local":
        if config.app_env == "production":
            return None
        return LocalDiskStorage(config.local_storage_dir, clock)
    if not (
        config.r2_bucket_name == "campusfind"
        and config.r2_region == "auto"
        and re.fullmatch(
            r"https://[a-z0-9-]+\.r2\.cloudflarestorage\.com/?",
            config.r2_endpoint_url or "",
        )
        and config.r2_access_key_id
        and config.r2_secret_access_key
    ):
        return None

    import boto3
    from botocore.config import Config

    client = boto3.client(
        "s3",
        endpoint_url=config.r2_endpoint_url,
        region_name=config.r2_region,
        aws_access_key_id=config.r2_access_key_id.get_secret_value(),
        aws_secret_access_key=config.r2_secret_access_key.get_secret_value(),
        config=Config(signature_version="s3v4", s3={"addressing_style": "path"}),
    )
    return R2FileStorage(client, config.r2_bucket_name)


def configure(app: FastAPI, config: Settings, dist: Path) -> None:
    register_errors(app)
    app.state.clock = SystemClock()
    app.state.events = DomainEventBus()
    storage = app.state.storage = build_storage(config, app.state.clock)
    if isinstance(storage, LocalDiskStorage):
        register_local_images(app, storage)
    try:
        engine = create_engine(
            config.runtime_url(),
            pool_pre_ping=True,
            pool_recycle=240,
            pool_size=5,
            max_overflow=5,
            pool_timeout=5,
            hide_parameters=True,
            connect_args={"prepare_threshold": None, "connect_timeout": 5},
        )
    except (ValueError, SQLAlchemyError):
        engine = None
    app.state.engine = engine

    @app.get("/health/ready")
    def ready():
        if engine is None or storage is None:
            return problem(503, code="NOT_READY")
        try:
            with engine.connect() as db:
                db.execute(text("SELECT 1"))
            if isinstance(storage, LocalDiskStorage):
                storage.check_ready()
        except (SQLAlchemyError, OSError):
            return problem(503, code="NOT_READY")
        return {
            "status": "ok",
            "demoMode": config.app_env == "demo",
            "database": "ok",
            "storage": config.storage_backend,
        }

    register_frontend(app, dist)
