from dataclasses import dataclass
from datetime import datetime
from typing import Protocol
from uuid import UUID


@dataclass(frozen=True)
class UserSummary:
    id: UUID
    email: str
    full_name: str
    role: str
    created_at: datetime


AuthenticatedUser = UserSummary


class ICurrentUser(Protocol):
    def get_optional(self) -> AuthenticatedUser | None: ...
    def require_user(self) -> AuthenticatedUser: ...
    def require_moderator(self) -> AuthenticatedUser: ...


class IUserLookup(Protocol):
    def get_by_id(self, user_id: UUID) -> UserSummary | None: ...
    def get_by_ids(self, user_ids: list[UUID]) -> dict[UUID, UserSummary]: ...
    def list_moderator_ids(self) -> list[UUID]: ...
