from uuid import UUID

from app.modules.auth.ports import IUserLookup
from app.modules.platform.ports import IClock, IUnitOfWork, NotFoundError

from ..domain.policy import check_target, require_owner
from ..ports import IEmailSender


class Notifications:
    def __init__(
        self,
        repo,
        users: IUserLookup,
        clock: IClock,
        sender: IEmailSender,
        work: IUnitOfWork,
    ):
        self.repo, self.users, self.clock = repo, users, clock
        self.sender, self.work = sender, work

    def notify(
        self, user_id: UUID, notif_type: str, title: str, message: str, target_url: str
    ) -> None:
        """The triggering use case owns the transaction."""
        check_target(target_url)
        recipient = self.users.get_by_id(user_id)
        if recipient is None:
            raise NotFoundError("Người nhận không tồn tại.", code="RECIPIENT_NOT_FOUND")
        self.repo.insert(
            user_id, notif_type, title, message, target_url, self.clock.now_utc()
        )
        self.sender.send(recipient.email, title, message)

    def inbox(self, user: UUID, page: int, size: int):
        return self.repo.page(user, page, size)

    def mark_read(self, user: UUID, notification: UUID | None = None) -> None:
        with self.work:
            if notification is not None:
                require_owner(self.repo.owner(notification), user)
            self.repo.mark(user, notification)
            self.work.commit()
