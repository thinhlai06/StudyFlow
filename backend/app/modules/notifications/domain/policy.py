from uuid import UUID

from app.modules.platform.ports import ForbiddenError, NotFoundError


def require_owner(owner: UUID | None, user: UUID) -> None:
    if owner is None:
        raise NotFoundError("Không tìm thấy thông báo.", code="NOTIFICATION_NOT_FOUND")
    if owner != user:
        raise ForbiddenError(
            "Bạn không có quyền sửa thông báo này.", code="NOT_RECIPIENT"
        )


def check_target(path: str) -> None:
    if (
        not path.startswith("/")
        or path.startswith(("//", "/api/", "/login", "/register"))
        or "\\" in path
        or len(path) > 255
        or any(c.isspace() or ord(c) < 32 for c in path)
    ):
        raise ValueError("Invalid notification destination")
