from typing import Annotated
from uuid import UUID

from fastapi import (
    APIRouter,
    FastAPI,
    Form,
    HTTPException,
    Request,
    Response,
    UploadFile,
)

ROOT = "/api/v1/claims/{claim_id}"


def private(response):
    response.headers["Cache-Control"] = "private, no-store"
    response.headers.add_vary_header("Cookie")


def register_claims(app: FastAPI, image_route):
    uploads = APIRouter(route_class=image_route)

    def viewer(request):
        user = app.state.viewer(request)
        if user is None:
            raise HTTPException(401)
        return user

    @uploads.post("/api/v1/reports/{found_id}/claims", status_code=201)
    def submit(
        found_id: UUID,
        request: Request,
        response: Response,
        proofText: Annotated[str, Form()] = "",
        lostReportId: Annotated[str | None, Form()] = None,
        evidenceImages: list[UploadFile] | None = None,
    ):
        user = app.state.writer(request)
        private(response)
        try:
            lost = UUID(lostReportId) if lostReportId else None
        except ValueError:
            raise HTTPException(400) from None
        with app.state.claim_session() as service:
            return service.submit(
                user.id,
                found_id,
                lost,
                proofText,
                [i.file for i in evidenceImages or []],
            )

    @uploads.post(ROOT + "/supplement")
    def supplement(
        claim_id: UUID,
        request: Request,
        response: Response,
        additionalProof: Annotated[str, Form()] = "",
        evidenceImages: list[UploadFile] | None = None,
    ):
        user = app.state.writer(request)
        private(response)
        with app.state.claim_session() as service:
            return service.supplement(
                user.id,
                claim_id,
                additionalProof,
                [i.file for i in evidenceImages or []],
            )

    @app.get("/api/v1/me/claims")
    def personal(
        request: Request, response: Response, page: str = "1", pageSize: str = "20"
    ):
        user = viewer(request)
        if not (
            page.isascii()
            and page.isdecimal()
            and len(page) <= 19
            and pageSize.isascii()
            and pageSize.isdecimal()
            and len(pageSize) <= 2
            and 1 <= int(pageSize) <= 50
            and 0 < int(page)
            and (int(page) - 1) * int(pageSize) <= 2**63 - 1
        ):
            raise HTTPException(400)
        private(response)
        with app.state.claim_session() as service:
            return service.personal(user, int(page), int(pageSize))

    @app.get("/api/v1/me/finder-handovers")
    def finder_handovers(request: Request, response: Response):
        user = viewer(request)
        private(response)
        with app.state.handover_session() as service:
            return service.list_finder_handovers(user.id)

    @app.post(ROOT + "/confirm-handover")
    def confirm_handover(
        claim_id: UUID, request: Request, response: Response, data: dict | None = None
    ):
        user = app.state.writer(request)
        private(response)
        with app.state.handover_session() as service:
            return service.confirm(user, claim_id, data or {})

    @app.post(ROOT + "/withdraw")
    def withdraw(claim_id: UUID, request: Request, response: Response):
        user = app.state.writer(request)
        private(response)
        with app.state.claim_session() as service:
            return service.withdraw(user.id, claim_id)

    @app.get(ROOT)
    def detail(claim_id: UUID, request: Request, response: Response):
        user = viewer(request)
        private(response)
        with app.state.claim_session() as service:
            return service.detail(user.id, claim_id, include_slip=user.role == "USER")

    @app.get(ROOT + "/evidence/{image_id}/url")
    def evidence(claim_id: UUID, image_id: UUID, request: Request, response: Response):
        user = viewer(request)
        private(response)
        with app.state.claim_session() as service:
            return service.evidence(user, claim_id, image_id)

    app.include_router(uploads)
