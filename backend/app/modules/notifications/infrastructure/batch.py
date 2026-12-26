from sqlalchemy import text

from app.modules.auth.ports import IUserLookup
from app.modules.platform.ports import IClock, NotFoundError

from ..domain.policy import check_target
from ..ports import IEmailSender


class NotificationBatch:
    """Deliver a set of related notifications in the caller's unit of work."""

    def __init__(self, db, users: IUserLookup, clock: IClock, sender: IEmailSender):
        self.db, self.users, self.clock, self.sender = db, users, clock, sender

    def notify_many(self, deliveries, notif_type, title, message):
        if not deliveries:
            return
        for _, path in deliveries:
            check_target(path)
        ids = [user for user, _ in deliveries]
        recipients = self.users.get_by_ids(list(set(ids)))
        if any(user not in recipients for user in ids):
            raise NotFoundError("Người nhận không tồn tại.", code="RECIPIENT_NOT_FOUND")
        self.db.execute(
            text("""
                INSERT INTO notifications(id,user_id,type,title,message,target_url,created_at)
                SELECT gen_random_uuid(),recipient,:kind,:title,:message,path,:now
                FROM unnest(CAST(:users AS uuid[]), CAST(:paths AS text[])) AS d(recipient,path)
            """),
            {
                "users": ids,
                "paths": [url for _, url in deliveries],
                "kind": notif_type,
                "title": title,
                "message": message,
                "now": self.clock.now_utc(),
            },
        )
        for user in ids:
            self.sender.send(recipients[user].email, title, message)
