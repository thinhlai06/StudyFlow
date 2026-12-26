from collections import defaultdict
from datetime import timedelta
from math import ceil
from threading import Lock
from uuid import UUID

from fastapi import FastAPI, HTTPException, Request, Response


class RecomputeLimit:
    def __init__(self):
        self.entries = defaultdict(list)
        self.lock = Lock()

    def check(self, user, now):
        with self.lock:
            cutoff = now - timedelta(minutes=1)
            for key in list(self.entries):
                if self.entries[key][-1] <= cutoff:
                    del self.entries[key]
            times = self.entries[user]
            times[:] = [t for t in times if t > cutoff]
            if len(times) >= 5:
                wait = ceil((times[0] - cutoff).total_seconds())
                raise HTTPException(429, headers={"Retry-After": str(wait)})
            times.append(now)


def register_matching(app: FastAPI):
    limit = RecomputeLimit()

    @app.get("/api/v1/reports/{report_id}/matches")
    def matches(report_id: UUID, request: Request, response: Response):
        user = app.state.viewer(request)
        if user is None:
            raise HTTPException(401)
        response.headers["Cache-Control"] = "private, no-store"
        response.headers.add_vary_header("Cookie")
        with app.state.matching_session() as service:
            return service.list_matches(report_id, user)

    @app.post("/api/v1/matches/{match_id}/dismiss", status_code=204)
    def dismiss(match_id: UUID, request: Request):
        user = app.state.writer(request)
        with app.state.matching_session() as service:
            service.dismiss(match_id, user)
        return Response(status_code=204)

    @app.post("/api/v1/reports/{report_id}/matches/recompute")
    def recompute(report_id: UUID, request: Request, response: Response):
        user = app.state.writer(request)
        limit.check(user.id, app.state.clock.now_utc())
        response.headers["Cache-Control"] = "private, no-store"
        response.headers.add_vary_header("Cookie")
        with app.state.matching_session() as service:
            return service.recompute(report_id, user)
