import json
import logging
import os
import re
from contextlib import contextmanager
from functools import lru_cache
from importlib.resources import files
from pathlib import Path

from fastapi import FastAPI, HTTPException, Request
from fastapi.exceptions import RequestValidationError
from sqlalchemy import create_engine, text
from sqlalchemy.exc import SQLAlchemyError
from sqlalchemy.orm import Session

from app.config import Settings
from app.modules.auth.application.sessions import AuthService
from app.modules.auth.domain.policy import validate_registration
from app.modules.auth.infrastructure.repository import Users
from app.modules.auth.infrastructure.security import (
    AccessTokens,
    Passwords,
    local_secret,
)
from app.modules.auth.presentation.http import check_write, register_auth
from app.modules.claims.application.handover import Handover
from app.modules.claims.application.review import ClaimReview
from app.modules.claims.application.service import Claims
from app.modules.claims.infrastructure.handover import HandoverRepository
from app.modules.claims.infrastructure.repository import ClaimRepository
from app.modules.claims.infrastructure.review import ReviewRepository
from app.modules.claims.presentation.http import register_claims
from app.modules.matching.application.service import MatchingService
from app.modules.matching.infrastructure.repository import MatchRepository
from app.modules.matching.infrastructure.vision import OpenRouterVision
from app.modules.matching.ports import (
    IImageScorer,
    LightweightImageScorer,
    MatchingScorerV10,
    MatchingScorerV11,
    OnnxImageScorer,
    VisionImageScorer,
)
from app.modules.matching.presentation.http import register_matching
from app.modules.moderation.application.expiry import Expiry
from app.modules.moderation.application.removal import Removal
from app.modules.moderation.application.workbench import Workbench
from app.modules.moderation.presentation.router import (
    register_expiry,
    register_moderation,
)
from app.modules.notifications.application.service import Notifications
from app.modules.notifications.infrastructure.batch import NotificationBatch
from app.modules.notifications.infrastructure.repository import (
    LogEmailSender,
    NotificationRepository,
)
from app.modules.notifications.presentation.http import register_notifications
from app.modules.platform.events import (
    DomainEventBus,
    LostReportResolvedEvent,
    ReportPublishedEvent,
)
from app.modules.platform.infrastructure.database import (
    AuditRepo,
    SqlAlchemyUnitOfWork,
    StorageCleanupQueue,
    SystemClock,
)
from app.modules.platform.infrastructure.memory import MemorySampler
from app.modules.platform.infrastructure.storage import LocalDiskStorage, R2FileStorage
from app.modules.platform.ports import DomainError
from app.modules.platform.presentation.http import (
    problem,
    register_errors,
    register_frontend,
    register_local_images,
)
from app.modules.reports.application.reports import Reports, UploadLimits
from app.modules.reports.domain.lost import LimitReached
from app.modules.reports.infrastructure.catalog import load_catalog
from app.modules.reports.infrastructure.images import prepare_image, webp
from app.modules.reports.infrastructure.matching import MatchingReports
from app.modules.reports.infrastructure.reports import ReportRepository
from app.modules.reports.ports import ICampusCatalogPort
from app.modules.reports.presentation.catalog import register_catalog
from app.modules.reports.presentation.reports import (
    ImageRoute,
    preview,
    public_fields,
    register_reports,
)


@lru_cache(maxsize=2)
def text_model(version="v1.0"):
    scorer = MatchingScorerV11() if version == "v1.1" else MatchingScorerV10()
    corpus = files("evaluation").joinpath("dataset/background_corpus.json")
    docs = json.loads(corpus.read_text(encoding="utf-8"))["documents"]
    return scorer.text_model([(doc["title"], doc["publicDescription"]) for doc in docs])


def public_card(service, row):
    return {
        **public_fields(service, row),
        "matchSnippet": None,
        "thumbnail": preview(service, row, row) if row.image_id else None,
    }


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


def build_vision(config: Settings):
    if (
        config.app_env == "local"
        and config.storage_backend == "local"
        and config.match_image_strategy.lower() == "lightweight"
        and config.vision_enabled
        and config.vision_free_account_confirmed
        and config.openrouter_api_key
        and not os.getenv("CI")
        and not os.getenv("RENDER")
    ):
        key = config.openrouter_api_key.get_secret_value().strip()
        if key and key.isascii() and key.isprintable():
            return OpenRouterVision(key)
    return None


def build_image_scorer(config: Settings) -> IImageScorer:
    if config.match_image_strategy.lower() == "onnx":
        if config.app_env != "local":
            reason = "ONNX is disabled in production and demo"
        else:
            try:
                return OnnxImageScorer.load(config.onnx_model_path)
            except ValueError as exc:
                reason = str(exc)
        logging.getLogger(__name__).warning("%s. Using LightweightImageScorer.", reason)
    return LightweightImageScorer()


def configure(app: FastAPI, config: Settings, dist: Path) -> None:
    register_errors(app)
    standard_validation = app.exception_handlers[RequestValidationError]

    @app.exception_handler(RequestValidationError)
    def validation(request: Request, error: RequestValidationError):
        if request.url.path in {"/api/v1/auth/register", "/api/v1/auth/login"}:
            return problem(400, code="INVALID_REQUEST")
        return standard_validation(request, error)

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
    key = config.jwt_secret_key.get_secret_value() if config.jwt_secret_key else ""
    if not key and config.app_env == "local":
        key = local_secret()
    tokens = AccessTokens(key) if len(key.encode()) >= 32 else None

    sampler = MemorySampler() if config.app_env != "local" else None

    @app.get("/health")
    def health() -> dict[str, str | bool]:
        if sampler is not None:
            sampler.sample()
        return {"status": "ok", "demoMode": config.app_env == "demo"}

    @app.get("/health/ready")
    def ready():
        if engine is None or storage is None or tokens is None:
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

    app.state.allowed_origins = {
        url.strip().rstrip("/")
        for url in config.allowed_origins.split(",")
        if url.strip()
    }
    app.state.secure_cookies = config.cookie_secure or config.app_env != "local"
    app.state.auth_session = auth_factory(engine, app.state.clock, config, tokens)
    register_auth(app)

    def catalog() -> ICampusCatalogPort:
        if engine is None:
            raise HTTPException(503)
        with Session(engine) as session:
            return load_catalog(session)

    app.state.catalog = catalog
    register_catalog(app)

    def viewer(request):
        with app.state.auth_session() as service:
            return service.identity(request.cookies.get("access_token")).get_optional()

    def writer(request):
        with app.state.auth_session() as service:
            user = service.current(request.cookies.get("access_token"))
        check_write(request)
        return user

    @app.exception_handler(LimitReached)
    def limited(request: Request, error: LimitReached):
        response = problem(429, code=error.code, detail=str(error))
        if error.wait:
            response.headers["Retry-After"] = str(error.wait)
        return response

    app.state.viewer, app.state.writer = viewer, writer

    def notifications(db):
        return Notifications(
            NotificationRepository(db),
            Users(db),
            app.state.clock,
            LogEmailSender(),
            SqlAlchemyUnitOfWork(db),
        )

    @contextmanager
    def notification_session():
        if engine is None:
            raise HTTPException(503)
        with Session(engine) as db:
            yield notifications(db)

    app.state.notifications = notifications
    app.state.notification_session = notification_session
    register_notifications(app)

    app.state.upload_limits = UploadLimits()
    app.state.vision = build_vision(config)
    app.state.image_scorer = (
        VisionImageScorer() if app.state.vision else build_image_scorer(config)
    )
    # Only offline comparisons consume embeddings. Stored reports always use R8 vectors.
    app.state.image_features = (
        app.state.image_scorer
        if isinstance(app.state.image_scorer, LightweightImageScorer)
        else LightweightImageScorer()
    )
    # Persist v1.0 counts even when v1.1 is active so rollback never needs a migration.
    app.state.text_features = text_model()
    scorer = (
        MatchingScorerV11()
        if config.match_scorer_version == "v1.1"
        else MatchingScorerV10()
    )
    match_model = text_model(scorer.version)
    if app.state.vision:
        scorer.version += "+vision"

    def delete_objects(keys):
        from botocore.exceptions import BotoCoreError, ClientError

        try:
            storage.delete_objects(keys)
        except (BotoCoreError, ClientError) as exc:
            raise OSError("Object deletion incomplete") from exc

    @contextmanager
    def report_session():
        if engine is None or storage is None:
            raise HTTPException(503)
        snapshot = catalog()
        with Session(engine) as db:
            yield Reports(
                ReportRepository(db),
                SqlAlchemyUnitOfWork(db),
                storage,
                StorageCleanupQueue(db, app.state.clock),
                app.state.clock,
                app.state.events,
                app.state.upload_limits,
                snapshot,
                prepare_image,
                app.state.image_features,
                app.state.text_features,
                delete_objects,
                (OSError, SQLAlchemyError),
                notifications(db),
                ClaimRepository(db),
                vision=app.state.vision,
            )

    app.state.report_session = report_session
    register_reports(app)

    @contextmanager
    def claim_session():
        if engine is None or storage is None:
            raise HTTPException(503)
        snapshot = catalog()
        with Session(engine) as db:
            yield Claims(
                ClaimRepository(db),
                SqlAlchemyUnitOfWork(db),
                ReportRepository(db),
                MatchingReports(
                    db, text_model(), snapshot, storage, public_card, app.state.clock
                ),
                Users(db),
                notifications(db),
                app.state.clock,
                storage,
                StorageCleanupQueue(db, app.state.clock),
                app.state.upload_limits,
                webp,
                delete_objects,
                (OSError, SQLAlchemyError),
            )

    @contextmanager
    def handover_session():
        if engine is None:
            raise HTTPException(503)
        with Session(engine) as db:
            clock = app.state.clock
            yield Handover(
                HandoverRepository(db),
                SqlAlchemyUnitOfWork(db),
                ReportRepository(db),
                AuditRepo(db, clock),
                notifications(db),
                clock,
            )

    def lost_resolved(event):
        with handover_session() as service:
            service.on_lost_resolved(event)

    app.state.events.subscribe(LostReportResolvedEvent, lost_resolved)
    app.state.handover_session = handover_session
    app.state.claim_session = claim_session
    register_claims(app, ImageRoute)

    @contextmanager
    def matching_session():
        if engine is None or storage is None:
            raise HTTPException(503)
        with Session(engine) as db:
            snapshot = load_catalog(db)
            yield MatchingService(
                MatchingReports(
                    db,
                    match_model,
                    snapshot,
                    storage,
                    public_card,
                    app.state.clock,
                    refresh_terms=config.match_scorer_version != "v1.0",
                ),
                snapshot,
                match_model,
                scorer,
                MatchRepository(db, scorer.version),
                NotificationBatch(db, Users(db), app.state.clock, LogEmailSender()),
                app.state.clock,
                SqlAlchemyUnitOfWork(db),
                image_scorer=app.state.image_features,
            )

    def published(event):
        try:
            with app.state.matching_session() as matching:
                matching.compute_matches_for_report(event.report_id)
        except (
            DomainError,
            HTTPException,
            SQLAlchemyError,
            RuntimeError,
            ValueError,
            OSError,
        ) as error:
            # Publication is already committed. Recompute can retry independently.
            logging.getLogger(__name__).warning(
                "Matching deferred (%s)", type(error).__name__
            )

    app.state.matching_session = matching_session
    app.state.events.subscribe(ReportPublishedEvent, published)
    register_matching(app)

    @contextmanager
    def moderation_session(actor):
        if engine is None or storage is None:
            raise HTTPException(503)
        snapshot = catalog()
        clock = app.state.clock
        with Session(engine) as db:
            users = Users(db)
            work = SqlAlchemyUnitOfWork(db)
            audit = AuditRepo(db, clock)
            queries = ReviewRepository(db, actor)
            reports = MatchingReports(
                db,
                match_model,
                snapshot,
                storage,
                public_card,
                app.state.clock,
                refresh_terms=config.match_scorer_version != "v1.0",
            )
            decisions = ClaimReview(
                queries, ReportRepository(db), audit, notifications(db), clock
            )
            matches = MatchingService(
                reports,
                snapshot,
                match_model,
                scorer,
                MatchRepository(db, scorer.version),
                NotificationBatch(db, users, clock, LogEmailSender()),
                clock,
                work,
                image_scorer=app.state.image_features,
            )
            removal = Removal(
                reports,
                ReportRepository(db),
                queries,
                decisions,
                notifications(db),
                audit,
                StorageCleanupQueue(db, clock),
                delete_objects,
                clock,
                work,
            )
            yield Workbench(
                actor,
                queries,
                decisions,
                reports,
                users,
                matches,
                audit,
                storage,
                clock,
                work,
                removal,
            )

    @contextmanager
    def expiry_session():
        if engine is None or storage is None:
            raise HTTPException(503)
        with Session(engine) as db:
            clock = app.state.clock
            yield Expiry(
                ReportRepository(db),
                ClaimRepository(db),
                notifications(db),
                AuditRepo(db, clock),
                StorageCleanupQueue(db, clock),
                delete_objects,
                clock,
                SqlAlchemyUnitOfWork(db),
            )

    register_expiry(app, config.cron_secret, expiry_session)
    app.state.moderation_session = moderation_session
    register_moderation(app)
    register_frontend(app, dist)


def auth_factory(engine, clock, config, tokens):
    domains = {
        d.strip().lower() for d in config.allowed_email_domains.split(",") if d.strip()
    }
    passwords = Passwords()

    @contextmanager
    def factory():
        if engine is None or tokens is None:
            raise HTTPException(503)
        with Session(engine) as session:
            yield AuthService(
                Users(session),
                SqlAlchemyUnitOfWork(session),
                passwords,
                tokens,
                clock,
                domains,
            )

    return factory


def seed_accounts(config: Settings):
    if not config.seed_moderator_email or not config.seed_moderator_password:
        raise ValueError("Missing SEED_MODERATOR configuration")
    accounts = [
        (
            config.seed_moderator_email,
            "Kiểm duyệt viên",
            config.seed_moderator_password,
            "MODERATOR",
        )
    ]
    if config.app_env != "production":
        if not config.seed_student_password:
            raise ValueError("Missing SEED_STUDENT_PASSWORD")
        if config.seed_student_password == config.seed_moderator_password:
            raise ValueError("Seed roles require distinct passwords")
        accounts.extend(
            (
                f"student{i}@campusfind.local",
                f"Sinh viên mẫu {i}",
                config.seed_student_password,
                "USER",
            )
            for i in (1, 2)
        )
    engine = create_engine(
        config.migration_url(),
        hide_parameters=True,
        connect_args={"prepare_threshold": None},
    )
    try:
        with Session(engine) as session, SqlAlchemyUnitOfWork(session) as work:
            users = Users(session)
            for email, name, secret, role in accounts:
                raw = secret.get_secret_value()
                email, name = validate_registration(email, name, raw, set())
                existing = users.credentials(email)
                if existing:
                    if existing.role != role:
                        raise ValueError("Seed account role mismatch")
                    continue
                users.create(
                    email, name, Passwords().hash(raw), role, SystemClock().now_utc()
                )
            work.commit()
    finally:
        engine.dispose()
