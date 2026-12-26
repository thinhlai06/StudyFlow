import logging
from uuid import uuid4

from sqlalchemy import text
from sqlalchemy.orm import Session


class LogEmailSender:
    def send(self, to_email: str, subject: str, body: str) -> None:
        logging.getLogger(__name__).info("Email delivery simulated")


class NotificationRepository:
    def __init__(self, session: Session):
        self.db = session

    def insert(self, user, kind, title, message, destination, now):
        self.db.execute(
            text("""
            INSERT INTO notifications(id, user_id, type, title, message, target_url, created_at)
            VALUES (:id,:user,:kind,:title,:message,:destination,:now)
        """),
            {
                "id": uuid4(),
                "user": user,
                "kind": kind,
                "title": title,
                "message": message,
                "destination": destination,
                "now": now,
            },
        )

    def page(self, user, page, size):
        # One snapshot includes totals even when OFFSET is past the final row.
        rows = self.db.execute(
            text("""
            SELECT totals.*, entries.* FROM (
                SELECT count(*) AS total, count(*) FILTER (WHERE NOT is_read) AS unread
                FROM notifications WHERE user_id=:user
            ) totals LEFT JOIN (
                SELECT id,type,title,message,target_url,is_read,created_at
                FROM notifications WHERE user_id=:user
                ORDER BY created_at DESC, id DESC LIMIT :size OFFSET :offset
            ) entries ON true ORDER BY created_at DESC, id DESC
        """),
            {"user": user, "size": size, "offset": min((page - 1) * size, 2**63 - 1)},
        ).all()
        return rows[0].total, rows[0].unread, [row for row in rows if row.id]

    def owner(self, notification):
        return self.db.scalar(
            text("SELECT user_id FROM notifications WHERE id=:id"), {"id": notification}
        )

    def mark(self, user, notification):
        statement = (
            "UPDATE notifications SET is_read=true WHERE user_id=:user AND NOT is_read"
        )
        args = {"user": user}
        if notification is not None:
            statement += " AND id=:id"
            args["id"] = notification
        self.db.execute(text(statement), args)
