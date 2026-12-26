from datetime import UTC
from typing import Annotated, Literal
from uuid import UUID

from fastapi import (
    APIRouter,
    Depends,
    FastAPI,
    Form,
    HTTPException,
    Request,
    Response,
    UploadFile,
)
from fastapi.routing import APIRoute
from pydantic import BaseModel
from starlette.formparsers import MultiPartException, MultiPartParser

from ..domain.lost import InvalidReport

ROOT = "/api/v1/reports"


class ImageParser(MultiPartParser):
    """Starlette's max_part_size only covers non-file fields."""

    def on_part_begin(self):
        super().on_part_begin()
        self.part_size = 0

    def on_part_data(self, data, start, end):
        self.part_size += end - start
        if self.part_size > 5 * 1024 * 1024:
            raise MultiPartException("Image exceeds 5 MiB")
        super().on_part_data(data, start, end)


class ImageRoute(APIRoute):
    def get_route_handler(self):
        handler = super().get_route_handler()

        async def bounded(request: Request):
            content_type = request.headers.get("content-type", "").split(";")[0]
            if content_type.strip().lower() == "multipart/form-data":
                parser = ImageParser(
                    request.headers,
                    request.stream(),
                    max_files=3,
                    max_fields=24,
                    max_part_size=16384,
                )
                try:
                    # Populate the same form cache FastAPI validates and closes.
                    request._form = await parser.parse()
                except MultiPartException:
                    raise HTTPException(400) from None
            return await handler(request)

        return bounded


class Close(BaseModel):
    resolution: Literal["CLOSED", "RESOLVED"] = "CLOSED"


def iso(value):
    return value.astimezone(UTC).isoformat().replace("+00:00", "Z")


def detail(service, ident, user, response):
    report, photos = service.detail(ident, user)
    owner = bool(user and report["reporter_id"] == user.id)
    response.headers["Cache-Control"] = "private, no-store"
    images = [
        {
            "id": str(p.id),
            "sortOrder": p.sort_order,
            "isBlurred": False,
            "previewUrl": service.storage.presign_get(
                p.orig_r2_key, 900, "public, max-age=600"
            ),
        }
        for p in photos
    ]
    category = service.catalog.get_category(report["category_code"])
    zones = {z.code: z.name for z in service.catalog.zones}
    result = {
        "id": str(ident),
        "caseCode": report["case_code"],
        "type": report["type"],
        "status": report["status"],
        "categoryCode": category.code,
        "categoryName": category.name,
        "zoneCode": report["zone_code"],
        "zoneName": zones.get(report["zone_code"]),
        "title": report["title"],
        "publicDescription": report["public_description"],
        "occurredAt": iso(report["occurred_at"]),
        "createdAt": iso(report["created_at"]),
        "images": images,
        "isOwner": owner,
        "canSubmitClaim": False,
    }
    if owner:
        result["ownerDetails"] = {
            "privateProofNote": report["private_proof_note"],
            "blurPublicPhoto": False,
        }
        result["updatedAt"] = iso(report["updated_at"])
    return result


def writer(request: Request):
    return request.app.state.writer(request)


authenticated = Depends(writer)


def register_reports(app: FastAPI):
    uploads = APIRouter(route_class=ImageRoute)

    @app.get(ROOT + "/{report_id}")
    def get(report_id: UUID, request: Request, response: Response):
        user = app.state.viewer(request)
        with app.state.report_session() as service:
            return detail(service, report_id, user, response)

    @uploads.post(ROOT, status_code=201)
    def create(
        response: Response,
        type: Annotated[Literal["LOST"], Form()],
        categoryCode: Annotated[str, Form()],
        title: Annotated[str, Form()],
        occurredAt: Annotated[str, Form()],
        user=authenticated,
        zoneCode: Annotated[str | None, Form()] = None,
        publicDescription: Annotated[str, Form()] = "",
        privateProofNote: Annotated[str | None, Form()] = None,
        images: list[UploadFile] | None = None,
    ):
        fields = {
            "categoryCode": categoryCode,
            "title": title,
            "occurredAt": occurredAt,
            "zoneCode": zoneCode,
            "publicDescription": publicDescription,
            "privateProofNote": privateProofNote,
        }
        with app.state.report_session() as service:
            ident = service.create(user.id, fields, [f.file for f in images or []])
            return detail(service, ident, user, response)

    @app.patch(ROOT + "/{report_id}")
    def update(report_id: UUID, data: dict, response: Response, user=authenticated):
        if not data or data.keys() - {
            "categoryCode",
            "title",
            "occurredAt",
            "zoneCode",
            "publicDescription",
            "privateProofNote",
        }:
            raise InvalidReport()
        with app.state.report_session() as service:
            service.patch(report_id, user.id, data)
            return detail(service, report_id, user, response)

    @uploads.post(ROOT + "/{report_id}/images")
    def add_images(
        report_id: UUID,
        response: Response,
        user=authenticated,
        images: list[UploadFile] | None = None,
    ):
        with app.state.report_session() as service:
            service.add(report_id, user.id, [f.file for f in images or []])
            return detail(service, report_id, user, response)

    @app.delete(ROOT + "/{report_id}/images/{image_id}")
    def remove_image(
        report_id: UUID, image_id: UUID, response: Response, user=authenticated
    ):
        with app.state.report_session() as service:
            service.delete(report_id, user.id, image_id)
            return detail(service, report_id, user, response)

    @app.post(ROOT + "/{report_id}/close")
    def close(
        report_id: UUID,
        response: Response,
        data: Close | None = None,
        user=authenticated,
    ):
        with app.state.report_session() as service:
            service.close(report_id, user.id, data.resolution if data else "CLOSED")
            return detail(service, report_id, user, response)

    app.include_router(uploads)
