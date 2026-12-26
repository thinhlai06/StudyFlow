import re

from app.modules.platform.ports import ConflictError, DomainError, ForbiddenError

from .catalog import Category


class InvalidFound(DomainError):
    status = 422

    def __init__(self):
        super().__init__(
            "Kiểm tra mã đã che và thông tin nhặt được.", code="INVALID_FOUND"
        )


def check_hint(row, actor):
    if row["type"] != "LOST" or row["status"] != "OPEN":
        raise ConflictError("Tin báo mất không còn mở.", code="INVALID_LOST_HINT")
    if row["reporter_id"] == actor:
        raise ForbiddenError("Không thể gợi ý cho tin của chính bạn.", code="SELF_HINT")


def check_public(title, description):
    if any(re.search(r"\d{8}", value) for value in (title, description)):
        raise InvalidFound()


def found_fields(data, old, category: Category):
    def value(field, column, limit):
        raw = data.get(field, old.get(column))
        if raw is None or raw == "":
            return None
        if not isinstance(raw, str) or len(raw) > limit or "\x00" in raw:
            raise InvalidFound()
        return raw.strip() or None

    mask = data.get(
        "maskedIdentifier",
        old.get("masked_identifier") if category.code == "DOCUMENTS_CARDS" else None,
    )
    if mask == "":
        mask = None
    if mask is not None and (
        category.code != "DOCUMENTS_CARDS"
        or not isinstance(mask, str)
        or len(mask) > 40
        or not re.fullmatch(r"\*{2,}[0-9A-Za-z]{2,4}", mask)
    ):
        raise InvalidFound()
    blur = data.get("blurPublicPhoto", old.get("blur_public_photo", True))
    if not isinstance(blur, bool) or data.get("privateProofNote") is not None:
        raise InvalidFound()
    mode = data.get("handoverMode", old.get("handover_mode"))
    secret = value("secretVerificationNote", "secret_verification_note", 1000)
    desk = locker = contact = meetup = None
    if mode == "DROPPED_AT_DESK":
        desk = value("deskName", "desk_name", 120)
        locker = value("deskLockerDetail", "desk_locker_detail", 120)
        if not desk:
            raise DomainError("Hãy nhập tên quầy nhận đồ.", code="DESK_REQUIRED")
    elif mode == "HELD_BY_FINDER":
        contact = value("finderContactInfo", "finder_contact_info", 160)
        meetup = value("preferredMeetupNote", "preferred_meetup_note", 200)
        if not contact:
            raise DomainError("Hãy nhập thông tin liên hệ.", code="CONTACT_REQUIRED")
        if category.force_blur_found and len(secret or "") < 10:
            raise InvalidFound()
    else:
        raise DomainError("Hãy chọn nơi giữ đồ.", code="HANDOVER_REQUIRED")
    return {
        "masked_identifier": mask,
        "secret_verification_note": secret,
        "handover_mode": mode,
        "desk_name": desk,
        "desk_locker_detail": locker,
        "finder_contact_info": contact,
        "preferred_meetup_note": meetup,
        "blur_public_photo": category.force_blur_found or blur,
    }
