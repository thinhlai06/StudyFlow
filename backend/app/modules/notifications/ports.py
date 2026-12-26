from typing import Protocol
from uuid import UUID


class INotificationService(Protocol):
    def notify(
        self, user_id: UUID, notif_type: str, title: str, message: str, target_url: str
    ) -> None: ...


class INotificationBatch(Protocol):
    def notify_many(
        self,
        deliveries: list[tuple[UUID, str]],
        notif_type: str,
        title: str,
        message: str,
    ) -> None: ...


class IEmailSender(Protocol):
    def send(self, to_email: str, subject: str, body: str) -> None: ...
