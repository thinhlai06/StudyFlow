import secrets
from datetime import timedelta, timezone
from math import ceil

from app.modules.platform.ports import (
    ConflictError,
    DomainError,
    ForbiddenError,
    NotFoundError,
)

ICT = timezone(timedelta(hours=7))
ALPHABET = "ABCDEFGHJKMNPQRSTUVWXYZ23456789"


def approval(found_status, claim_status, now):
    if found_status != "UNDER_VERIFICATION" or claim_status not in (
        "PENDING",
        "NEED_MORE_INFO",
    ):
        raise ConflictError("Hồ sơ đã thay đổi.", code="CLAIM_STATE")
    return "".join(secrets.choice(ALPHABET) for _ in range(6)), now + timedelta(
        hours=72
    )


def require_approval(found_status, claim_status):
    if found_status != "AWAITING_HANDOVER" or claim_status != "APPROVED":
        raise ConflictError("Hồ sơ không còn chờ bàn giao.", code="CLAIM_STATE")


def approval_note(note):
    if note is None:
        return None
    if not isinstance(note, str) or len(note) > 500 or "\x00" in note:
        raise DomainError("Ghi chú tối đa 500 ký tự.", code="INVALID_NOTE")
    return note.strip() or None


def validate(value: str, count: int, extra: bool = False) -> str:
    proof = value.strip()
    if not (10 if extra else 15) <= len(proof) <= 2000 or "\x00" in value:
        raise DomainError("Hãy kiểm tra độ dài bằng chứng.", code="INVALID_PROOF")
    if count > 2:
        raise DomainError("Mỗi yêu cầu có tối đa 2 ảnh.", code="EVIDENCE_LIMIT")
    return proof


def check_target(actor, found, lost):
    if found["type"] != "FOUND":
        raise DomainError("Chỉ nhận đồ trên tin nhặt được.", code="NOT_FOUND_REPORT")
    if found["status"] in ("CLOSED", "REMOVED"):
        raise NotFoundError("Không tìm thấy tin.", code="REPORT_NOT_FOUND")
    if found["reporter_id"] == actor:
        raise ForbiddenError("Bạn không thể nhận đồ mình đăng.", code="SELF_CLAIM")
    if found["status"] not in ("OPEN", "UNDER_VERIFICATION"):
        raise ConflictError("Tin đã ngừng nhận yêu cầu.", code="INACTIVE_FOUND")
    if lost:
        if lost["reporter_id"] != actor:
            raise ForbiddenError("Tin báo mất không thuộc về bạn.", code="NOT_OWNER")
        if lost["type"] != "LOST":
            raise DomainError("Hãy chọn một tin báo mất.", code="INVALID_LOST")
        if lost["status"] != "OPEN":
            raise ConflictError("Tin báo mất đã đóng.", code="INACTIVE_LOST")


class SubmissionLimit(DomainError):
    status = 429


def check_history(active, attempts, latest, now):
    if active:
        raise ConflictError("Bạn đã gửi yêu cầu cho món đồ này.", code="ACTIVE_CLAIM")
    if attempts >= 3:
        raise SubmissionLimit(
            "Bạn đã gửi đủ 3 yêu cầu cho món đồ này.", code="CLAIM_MAX_ATTEMPTS_REACHED"
        )
    if latest is not None:
        wait = ceil((latest + timedelta(minutes=15) - now).total_seconds())
        if wait > 0:
            raise SubmissionLimit(
                "Vui lòng chờ trước khi gửi lại yêu cầu.",
                code="CLAIM_COOLDOWN_ACTIVE",
                retry_after=wait,
            )


def require_owner(row, actor):
    if row.claimant_id != actor:
        raise ForbiddenError("Bạn không sở hữu yêu cầu này.", code="NOT_CLAIMANT")


def check_state(row, *, supplement):
    allowed = (
        ("NEED_MORE_INFO",) if supplement else ("PENDING", "NEED_MORE_INFO", "ON_HOLD")
    )
    if row.status not in allowed:
        raise ConflictError("Trạng thái yêu cầu đã thay đổi.", code="CLAIM_STATE")


def append_proof(original, extra, now):
    stamp = now.astimezone(ICT).strftime("%d/%m/%Y %H:%M")
    return f"{original}\n\n--- Bổ sung ({stamp} ICT) ---\n{extra}"


def reopen(status, has_active):
    return status == "UNDER_VERIFICATION" and not has_active


def review_decision(status, ask, reason):
    reason = reason.strip() if isinstance(reason, str) else ""
    if not 10 <= len(reason) <= 1000 or "\x00" in reason:
        raise DomainError("Cần nhập lý do từ 10 đến 1000 ký tự.", code="INVALID_REASON")
    if status != "PENDING" and (ask or status != "NEED_MORE_INFO"):
        raise ConflictError("Yêu cầu đã thay đổi.", code="CLAIM_STATE")
    return reason


def independent(reporter_id, moderator_id, has_claim):
    if reporter_id == moderator_id or has_claim:
        raise ForbiddenError("Hồ sơ cần người khác kiểm duyệt.", code="REVIEW_CONFLICT")
