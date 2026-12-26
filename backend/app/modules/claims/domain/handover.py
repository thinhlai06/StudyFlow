import hmac
import re

from app.modules.platform.ports import ConflictError, DomainError, ForbiddenError

from .policy import approval_note

MAX_ATTEMPTS = 5


class Locked(DomainError):
    status = 423

    def __init__(self):
        super().__init__(
            "Mã đã bị khóa. Hãy liên hệ kiểm duyệt viên.",
            code="HANDOVER_LOCKED",
            remaining_attempts=0,
        )


def incorrect_code(attempts: int) -> DomainError:
    if attempts >= MAX_ATTEMPTS:
        return Locked()
    return DomainError(
        "Mã bàn giao chưa đúng.",
        code="INCORRECT_HANDOVER_CODE",
        remaining_attempts=MAX_ATTEMPTS - attempts,
    )


def check_confirmation(actor, found, claim, now, verified):
    desk = found.handover_mode == "DROPPED_AT_DESK"
    finder = found.handover_mode == "HELD_BY_FINDER" and actor.id == found.reporter_id
    if actor.id == claim.claimant_id or (actor.role != "MODERATOR" and not finder):
        raise ForbiddenError("Bạn không có quyền bàn giao.", code="HANDOVER_FORBIDDEN")
    if claim.status != "APPROVED" or found.status != "AWAITING_HANDOVER":
        raise ConflictError("Hồ sơ không còn chờ bàn giao.", code="CLAIM_STATE")
    if claim.handover_attempts >= MAX_ATTEMPTS:
        raise Locked()
    if not claim.handover_expires_at or now > claim.handover_expires_at:
        raise ConflictError(
            "Mã đã hết hạn. Kiểm duyệt viên cần xem xét thu hồi phê duyệt.",
            code="HANDOVER_EXPIRED",
        )
    if desk and verified is not True:
        raise DomainError(
            "Hãy đối chiếu thẻ sinh viên trước khi bàn giao.", code="VERIFY_STUDENT_ID"
        )


def matches(value, expected: str | None) -> bool:
    compact = re.sub(r"[\s-]", "", value) if isinstance(value, str) else ""
    if not expected or not re.fullmatch("[a-zA-Z0-9]{6}", compact):
        return False
    return hmac.compare_digest(compact.upper(), expected)


def handover_note(value, code: str) -> str | None:
    note = approval_note(value)
    if note and code in re.sub("[^A-Z0-9]", "", note.upper()):
        raise DomainError("Không ghi mã bàn giao vào ghi chú.", code="INVALID_NOTE")
    return note
