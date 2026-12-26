import hmac
from threading import Lock
from typing import Annotated, Literal
from uuid import UUID

from fastapi import APIRouter, Body, FastAPI, HTTPException, Query, Request, Response

Tab = Literal["PENDING_REVIEW", "NEED_MORE_INFO", "AWAITING_HANDOVER", "COMPLETED"]
Payload = Annotated[dict | None, Body()]


def register_expiry(app: FastAPI, secret, session):
    # One worker per deployment. Serialize overlapping retries through post-commit I/O.
    running = Lock()

    @app.post("/api/v1/internal/cron/expire-reports")
    def expire_reports(request: Request):
        if not secret or not secret.get_secret_value().strip():
            raise HTTPException(503)
        headers = request.headers.getlist("X-Cron-Secret")
        if len(headers) != 1 or not hmac.compare_digest(
            headers[0].encode(), secret.get_secret_value().encode()
        ):
            raise HTTPException(403)
        with running, session() as service:
            return service.run()


def register_moderation(app: FastAPI):
    router = APIRouter(prefix="/api/v1/moderation")

    def open_board(request, response):
        user = (
            app.state.writer(request)
            if request.method == "POST"
            else app.state.viewer(request)
        )
        if user is None:
            raise HTTPException(401)
        if user.role != "MODERATOR":
            raise HTTPException(403)
        response.headers["Cache-Control"] = "private, no-store"
        response.headers.add_vary_header("Cookie")
        return app.state.moderation_session(user.id)

    @router.get("/dashboard")
    def dashboard(request: Request, response: Response):
        with open_board(request, response) as service:
            return service.dashboard()

    @router.get("/queue")
    def queue(
        request: Request,
        response: Response,
        tab: Tab = "PENDING_REVIEW",
        page: Annotated[int, Query(ge=1)] = 1,
        pageSize: Annotated[int, Query(ge=1, le=50)] = 20,
    ):
        with open_board(request, response) as service:
            return service.queue(tab, page, pageSize)

    @router.get("/reports/{report_id}")
    def case(report_id: UUID, request: Request, response: Response):
        with open_board(request, response) as service:
            return service.case(report_id)

    @router.get("/reports/{report_id}/audit-logs")
    def audit(report_id: UUID, request: Request, response: Response):
        with open_board(request, response) as service:
            return service.audit_logs(report_id)

    @router.post("/claims/{claim_id}/approve")
    def approve(
        claim_id: UUID, request: Request, response: Response, payload: Payload = None
    ):
        with open_board(request, response) as service:
            return service.approve(claim_id, (payload or {}).get("note"))

    @router.post("/claims/{claim_id}/request-info")
    def ask(
        claim_id: UUID, request: Request, response: Response, payload: Payload = None
    ):
        with open_board(request, response) as service:
            return service.decide(claim_id, (payload or {}).get("reason"), ask=True)

    @router.post("/claims/{claim_id}/reject")
    def reject(
        claim_id: UUID, request: Request, response: Response, payload: Payload = None
    ):
        with open_board(request, response) as service:
            return service.decide(claim_id, (payload or {}).get("reason"), ask=False)

    @router.post("/claims/{claim_id}/revoke")
    def revoke(
        claim_id: UUID, request: Request, response: Response, payload: Payload = None
    ):
        with open_board(request, response) as service:
            return service.revoke(claim_id, (payload or {}).get("reason"))

    @router.post("/reports/{report_id}/remove")
    def remove(
        report_id: UUID, request: Request, response: Response, payload: Payload = None
    ):
        with open_board(request, response) as service:
            return service.remove(report_id, (payload or {}).get("reason"))

    app.include_router(router)
