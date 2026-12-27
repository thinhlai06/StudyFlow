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

from ..domain.feed import snippet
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


def sign_photo(service, report, photo, user, variant="public"):
    private = variant == "orig" and report["blur_public_photo"]
    if private:
        if user is None:
            raise HTTPException(401)
        if not service.can_view_original(report, user):
            raise HTTPException(403)
    key = (
        photo.blur_r2_key
        if report["blur_public_photo"] and not private
        else photo.orig_r2_key
    )
    if not key:
        raise HTTPException(404)
    ttl, cache = (300, "private, no-store") if private else (900, "public, max-age=600")
    return {
        "url": service.storage.presign_get(key, ttl, cache),
        "expiresInSeconds": ttl,
    }


def preview(service, report, photo):
    return {
        "id": str(photo.image_id),
        "sortOrder": photo.sort_order,
        "isBlurred": report["blur_public_photo"],
        "previewUrl": sign_photo(service, report, photo, None)["url"],
    }


def public_fields(service, report):
    category = service.catalog.get_category(report["category_code"])
    zones = {z.code: z.name for z in service.catalog.zones}
    return {
        "id": str(report["id"]),
        "caseCode": report["case_code"],
        "type": report["type"],
        "status": report["status"],
        "categoryCode": category.code,
        "categoryName": category.name,
        "zoneCode": report["zone_code"],
        "zoneName": zones.get(report["zone_code"]),
        "title": report["title"],
        "occurredAt": iso(report["occurred_at"]),
        "createdAt": iso(report["created_at"]),
        "maskedIdentifier": report["masked_identifier"],
        "handoverMode": report["handover_mode"],
    }


def private_response(response):
    response.headers["Cache-Control"] = "private, no-store"
    response.headers.add_vary_header("Cookie")


def detail(service, ident, user, response):
    report, photos = service.detail(ident, user)
    owner = bool(user and report["reporter_id"] == user.id)
    private_response(response)
    images = [preview(service, report, p) for p in photos]
    result = {
        **public_fields(service, report),
        "publicDescription": report["public_description"],
        "images": images,
        "isOwner": owner,
        "canSubmitClaim": bool(
            user
            and not owner
            and report["type"] == "FOUND"
            and report["status"] in ("OPEN", "UNDER_VERIFICATION")
        ),
    }
    if owner:
        result["ownerDetails"] = {
            "privateProofNote": report["private_proof_note"],
            "blurPublicPhoto": report["blur_public_photo"],
            "secretVerificationNote": report["secret_verification_note"],
            "deskName": report["desk_name"],
            "deskLockerDetail": report["desk_locker_detail"],
            "finderContactInfo": report["finder_contact_info"],
            "preferredMeetupNote": report["preferred_meetup_note"],
        }
        result["updatedAt"] = iso(report["updated_at"])
    return result


def writer(request: Request):
    return request.app.state.writer(request)


authenticated = Depends(writer)


def register_reports(app: FastAPI):
    uploads = APIRouter(route_class=ImageRoute)

    @app.get(ROOT)
    def feed(request: Request, response: Response):
        response.headers["Cache-Control"] = "no-store"
        return page(request.query_params)

    @app.get("/api/v1/me/reports")
    def my_reports(request: Request, response: Response):
        user = app.state.viewer(request)
        if user is None:
            raise HTTPException(401)
        private_response(response)
        params = {
            k: v for k, v in request.query_params.items() if k in {"page", "pageSize"}
        }
        return page(params, owner=user.id)

    def page(params, *, owner=None):
        with app.state.report_session() as service:
            rows, terms, meta = service.feed(params, owner=owner)
            items = [
                {
                    **public_fields(service, row),
                    "matchSnippet": snippet(row.title, row.public_description, terms),
                    "thumbnail": preview(service, row, row)
                    if row.image_id and row.status != "REMOVED"
                    else None,
                }
                for row in rows
            ]
            return {"items": items, "meta": meta}

    @app.get(ROOT + "/{report_id}")
    def get(report_id: UUID, request: Request, response: Response):
        user = app.state.viewer(request)
        with app.state.report_session() as service:
            return detail(service, report_id, user, response)

    @app.get(ROOT + "/{report_id}/images/{image_id}/url")
    def image_url(
        report_id: UUID,
        image_id: UUID,
        variant: Literal["public", "orig"],
        request: Request,
        response: Response,
    ):
        user = app.state.viewer(request)
        with app.state.report_session() as service:
            report, photos = service.detail(report_id, user)
            photo = next((p for p in photos if p.image_id == image_id), None)
            if not photo:
                raise HTTPException(404)
            private_response(response)
            return sign_photo(service, report, photo, user, variant)

    @uploads.post(ROOT, status_code=201)
    def create(
        response: Response,
        type: Annotated[Literal["LOST", "FOUND"], Form()],
        categoryCode: Annotated[str, Form()],
        title: Annotated[str, Form()],
        occurredAt: Annotated[str, Form()],
        user=authenticated,
        zoneCode: Annotated[str | None, Form()] = None,
        publicDescription: Annotated[str, Form()] = "",
        privateProofNote: Annotated[str | None, Form()] = None,
        maskedIdentifier: Annotated[str | None, Form()] = None,
        secretVerificationNote: Annotated[str | None, Form()] = None,
        handoverMode: Annotated[str | None, Form()] = None,
        deskName: Annotated[str | None, Form()] = None,
        deskLockerDetail: Annotated[str | None, Form()] = None,
        finderContactInfo: Annotated[str | None, Form()] = None,
        preferredMeetupNote: Annotated[str | None, Form()] = None,
        blurPublicPhoto: Annotated[bool, Form()] = True,
        visionConsent: Annotated[bool, Form()] = False,
        hintLostReportId: Annotated[UUID | None, Form()] = None,
        images: list[UploadFile] | None = None,
    ):
        fields = {
            "type": type,
            "maskedIdentifier": maskedIdentifier,
            "secretVerificationNote": secretVerificationNote,
            "handoverMode": handoverMode,
            "deskName": deskName,
            "deskLockerDetail": deskLockerDetail,
            "finderContactInfo": finderContactInfo,
            "preferredMeetupNote": preferredMeetupNote,
            "blurPublicPhoto": blurPublicPhoto,
            "visionConsent": visionConsent,
            "hintLostReportId": hintLostReportId,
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
            "maskedIdentifier",
            "secretVerificationNote",
            "handoverMode",
            "deskName",
            "deskLockerDetail",
            "finderContactInfo",
            "preferredMeetupNote",
            "blurPublicPhoto",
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
