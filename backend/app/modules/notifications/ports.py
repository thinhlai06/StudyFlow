from typing import Protocol
from uuid import UUID


class INotificationService(Protocol):
    def notify(
        self, user_id: UUID, notif_type: str, title: str, message: str, target_url: str
    ) -> None: ...


class IEmailSender(Protocol):
    def send(self, to_email: str, subject: str, body: str) -> None: ...
