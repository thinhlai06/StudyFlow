from datetime import UTC
from uuid import UUID

from fastapi import FastAPI, HTTPException, Query, Request, Response

ROOT = "/api/v1/notifications"


def register_notifications(app: FastAPI):
    @app.get(ROOT)
    def inbox(
        request: Request,
        response: Response,
        page: int = Query(1, ge=1),
        pageSize: int = Query(20, ge=1, le=50),
    ):
        user = app.state.viewer(request)
        if user is None:
            raise HTTPException(401)
        with app.state.notification_session() as service:
            total, unread, rows = service.inbox(user.id, page, pageSize)
        response.headers["Cache-Control"] = "private, no-store"
        return {
            "unreadCount": unread,
            "meta": {
                "page": page,
                "pageSize": pageSize,
                "totalItems": total,
                "totalPages": (total + pageSize - 1) // pageSize,
            },
            "items": [
                {
                    "id": str(row.id),
                    "type": row.type,
                    "title": row.title,
                    "message": row.message,
                    "isRead": row.is_read,
                    "targetUrl": row.target_url,
                    "createdAt": row.created_at.astimezone(UTC)
                    .isoformat(timespec="microseconds")
                    .replace("+00:00", "Z"),
                }
                for row in rows
            ],
        }

    @app.patch(ROOT + "/{notification_id}/read", status_code=204)
    def read(notification_id: UUID, request: Request):
        actor = app.state.writer(request)
        with app.state.notification_session() as service:
            service.mark_read(actor.id, notification_id)
        return Response(status_code=204)

    @app.post(ROOT + "/read-all", status_code=204)
    def read_all(request: Request):
        actor = app.state.writer(request)
        with app.state.notification_session() as service:
            service.mark_read(actor.id)
        return Response(status_code=204)
