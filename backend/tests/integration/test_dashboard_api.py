from datetime import timedelta
from types import SimpleNamespace

from sqlalchemy import text
from test_approval_api import approve
from test_claims_api import mod, post, publish, update
from test_handover_api import confirm, held, read, slip
from test_moderation_api import ACTION, QUESTION
from test_revoke_remove_api import remove

URL = "/api/v1/moderation/dashboard"


def test_dashboard_requires_staff(isolated_accounts):
    create, guest = isolated_accounts
    assert guest.get(URL).status_code == 401
    assert create().get(URL + "?role=MODERATOR").status_code == 403


def test_dashboard(isolated_accounts):
    create, _ = isolated_accounts
    staff, finder, owner, other = mod(create), create(), create(), create()
    with staff.app.state.engine.connect() as db:
        categories = db.execute(
            text("SELECT code,name FROM item_categories ORDER BY sort_order")
        ).all()
        zones = db.execute(
            text("SELECT code,name FROM campus_zones ORDER BY sort_order")
        ).all()

    def check(
        opened=0,
        pending=0,
        waiting=0,
        overdue=0,
        resolved=0,
        rate=0.0,
        count=0,
        known=0,
    ):
        result = staff.get(URL)
        assert result.status_code == 200
        assert result.headers["cache-control"] == "private, no-store"
        assert len(categories) == len(zones) == 8
        assert result.json() == {
            "openReportsCount": opened,
            "pendingClaimsCount": pending,
            "awaitingHandoverCount": waiting,
            "overdueHandoverCount": overdue,
            "resolvedReportsCount": resolved,
            "recoveryRatePercent": rate,
            "byCategory": [
                {"code": c, "name": n, "count": count if c == "KEYS" else 0}
                for c, n in categories
            ],
            "byZone": [
                {"code": c, "name": n, "count": known if c == "LIBRARY" else 0}
                for c, n in zones
            ],
        }

    check()
    lost = publish(owner, "LOST")
    update(staff, "UPDATE reports SET zone_code=NULL WHERE id=:id", id=lost)
    found, extra = held(finder), publish(finder)
    check(opened=3, count=3, known=2)
    winner = post(owner, found, lost=lost).json()["id"]
    rival = post(other, found).json()["id"]
    assert (
        staff.post(
            ACTION + rival + "/request-info", json={"reason": QUESTION}
        ).status_code
        == 200
    )
    check(opened=3, pending=2, count=3, known=2)
    assert approve(staff, winner).status_code == 200
    deadline = read(staff, winner).handover_expires_at
    # Only advance the dashboard clock, not the authentication session clock.
    original = staff.app.state.clock
    try:
        current = deadline
        staff.app.state.clock = SimpleNamespace(now_utc=lambda: current)
        check(opened=2, waiting=1, count=3, known=2)
        current += timedelta(microseconds=1)
        check(opened=2, waiting=1, overdue=1, count=3, known=2)
    finally:
        staff.app.state.clock = original
    assert confirm(finder, winner, handoverCode=slip(owner, winner)).status_code == 200
    check(opened=1, resolved=1, rate=50.0, count=3, known=2)
    assert remove(staff, extra).status_code == 200
    check(resolved=1, rate=100.0, count=2, known=1)
