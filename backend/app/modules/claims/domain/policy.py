from datetime import timedelta, timezone

from app.modules.platform.ports import (
    ConflictError,
    DomainError,
    ForbiddenError,
    NotFoundError,
)

ICT = timezone(timedelta(hours=7))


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
