from uuid import uuid4

from sqlalchemy import text
from test_approval_api import approve
from test_claims_api import mod, photo, post, publish
from test_handover_api import confirm, held, slip
from test_moderation_api import ACTION, QUESTION
from test_revoke_remove_api import remove, revoke

CLAIMS = "/api/v1/me/claims"
REPORTS = "/api/v1/me/reports"
EXCHANGES = "/api/v1/me/finder-handovers"


def test_personal_pages_scoped_private_and_stable(isolated_accounts):
    create, guest = isolated_accounts
    staff, finder, owner, other = mod(create), create(), create(), create()
    for path in (CLAIMS, REPORTS, EXCHANGES):
        assert guest.get(path).status_code == 401
    found = held(finder)
    lost = publish(owner, "LOST")
    ident = post(owner, found, lost=lost, files=[photo()]).json()["id"]
    staff.post(ACTION + ident + "/request-info", json={"reason": QUESTION})
    result = owner.get(CLAIMS + "?pageSize=1")
    assert (
        result.status_code == 200
        and result.headers["cache-control"] == "private, no-store"
    )
    assert result.json()["meta"] == {
        "page": 1,
        "pageSize": 1,
        "totalItems": 1,
        "totalPages": 1,
    }
    (row,) = result.json()["items"]
    assert row["id"] == ident and row["lostReportId"] == lost
    assert row["moderatorNote"] == QUESTION and row["status"] == "NEED_MORE_INFO"
    assert set(row["evidencePhotos"][0]) == {"id", "sortOrder"}
    assert row["pickupSlip"] is None and row["foundReport"]["id"] == found
    for client in (staff, finder, other):
        assert not client.get(CLAIMS + "?claimantId=" + ident).json()["items"]
    assert not other.get(REPORTS).json()["items"]
    assert [r["id"] for r in owner.get(REPORTS).json()["items"]] == [lost]
    for query in (
        "page=0",
        "pageSize=51",
        "page=abc",
        "pageSize=0",
        "page=" + "9" * 30,
    ):
        assert owner.get(CLAIMS + "?" + query).status_code == 400
    assert approve(staff, ident).status_code == 200
    assert not owner.get(EXCHANGES).json()["items"]
    exchange = finder.get(EXCHANGES)
    assert exchange.json()["items"][0]["claimId"] == ident
    assert "proofText" not in exchange.text and "handoverCode" not in exchange.text
    assert remove(staff, found).status_code == 200
    assert finder.get(REPORTS).json()["items"][0]["status"] == "REMOVED"
    (removed,) = owner.get(CLAIMS).json()["items"]
    assert removed["status"] == "CANCELLED" and removed["pickupSlip"] is None
    assert not removed["evidencePhotos"]


def test_priority_before_pagination_and_revocation(isolated_accounts):
    create, _ = isolated_accounts
    staff, owner, finder = mod(create), create(), create()
    found = publish(finder)
    winner = post(owner, found).json()["id"]
    approve(staff, winner)
    code = slip(owner, winner)
    with owner.app.state.engine.begin() as db:
        db.execute(
            text("""
            INSERT INTO claims (id,found_report_id,claimant_id,status,proof_text,created_at,updated_at)
            SELECT :id,found_report_id,claimant_id,'WITHDRAWN','Đã rút yêu cầu do nhầm đồ',now(),now()
            FROM claims WHERE id=:winner
        """),
            [{"id": uuid4(), "winner": winner} for _ in range(21)],
        )
    first = owner.get(CLAIMS)
    assert first.status_code == 200
    assert first.json()["meta"] == {
        "page": 1,
        "pageSize": 20,
        "totalPages": 2,
        "totalItems": 22,
    }
    items = first.json()["items"]
    assert items[0]["id"] == winner and items[0]["pickupSlip"]["handoverCode"] == code
    assert items[0]["pickupSlip"]["deskName"] == "Quầy một"
    assert (
        "deskLockerDetail" not in first.text
        and "secretVerificationNote" not in first.text
    )
    second = owner.get(CLAIMS + "?page=2").json()["items"]
    assert len(second) == 2 and len({x["id"] for x in items + second}) == 22
    assert not owner.get(CLAIMS + "?page=3").json()["items"]
    assert revoke(staff, winner).status_code == 200
    after = owner.get(CLAIMS + "?pageSize=50")
    assert code not in after.text and all(
        r["pickupSlip"] is None for r in after.json()["items"]
    )


def test_only_student_sees_direct_pickup_before_completion(isolated_accounts):
    create, _ = isolated_accounts
    staff, owner, finder = mod(create), create(), create()
    found = held(finder)
    ident = post(owner, found).json()["id"]
    approve(staff, ident)
    before = owner.get(CLAIMS)
    assert before.status_code == 200
    ticket = before.json()["items"][0]["pickupSlip"]
    assert ticket["finderContactInfo"] == "Gặp tại sảnh thư viện"
    assert (
        confirm(finder, ident, handoverCode=ticket["handoverCode"]).status_code == 200
    )
    (row,) = owner.get(CLAIMS).json()["items"]
    assert row["status"] == "HANDED_OVER" and row["pickupSlip"] is None
    moderator = mod(create)
    another = post(moderator, held(finder)).json()["id"]
    approve(staff, another)
    result = moderator.get(CLAIMS)
    assert result.json()["items"][0]["status"] == "APPROVED"
    assert "handoverCode" not in result.text and "finderContactInfo" not in result.text
