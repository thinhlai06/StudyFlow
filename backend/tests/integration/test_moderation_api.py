from datetime import UTC, datetime
from uuid import uuid4

import pytest
from sqlalchemy import text
from sqlalchemy.orm import Session
from test_claims_api import CLAIMS, PROOF, mod, notices, photo, post, publish

from app import composition_root

ROOT = "/api/v1/moderation/"
QUEUE = ROOT + "queue"
REPORT = ROOT + "reports/"
ACTION = ROOT + "claims/"
QUESTION = "Trên chìa có khắc chữ gì?"
REASON = "Mô tả khác với đồ đã nhận."


@pytest.fixture
def board(accounts, clients, monkeypatch):
    owner, finder, guest = clients
    staff, other = mod(accounts[0]), accounts[0]()
    # Keep immutable audit records and their actors inside one real outer transaction.
    with owner.app.state.engine.connect() as db:
        outer = db.begin()
        with monkeypatch.context() as patch:
            patch.setattr(
                composition_root,
                "Session",
                lambda engine: Session(db, join_transaction_mode="create_savepoint"),
            )
            yield owner, finder, staff, guest, other, db
        outer.rollback()


def test_moderation_rbac_and_empty_queue(board):
    owner, finder, staff, guest, _, _ = board
    ident = str(uuid4())
    for client, status in [(guest, 401), (owner, 403)]:
        for path in (QUEUE, REPORT + ident, REPORT + ident + "/audit-logs"):
            assert client.get(path).status_code == status
        for action in ("request-info", "reject"):
            assert (
                client.post(
                    ACTION + ident + "/" + action, json={"reason": QUESTION}
                ).status_code
                == status
            )
    assert staff.get(REPORT + ident).status_code == 404
    assert staff.get(REPORT + ident + "/audit-logs").status_code == 404
    assert (
        staff.post(ACTION + ident + "/reject", json={"reason": REASON}).status_code
        == 404
    )
    assert staff.get(QUEUE + "?tab=UNKNOWN").status_code == 422
    assert staff.get(QUEUE + "?pageSize=51").status_code == 422
    assert staff.get(QUEUE).json()["items"] == []
    lost = publish(finder, "LOST")
    assert staff.get(REPORT + lost).status_code == 404


def test_competing_claims_queue_history_notifications_and_audit(board):
    owner, finder, staff, _, other, db = board
    lost = publish(owner, "LOST")
    found = publish(finder)
    first = post(owner, found, lost=lost, files=[photo()]).json()["id"]
    second = post(other, found).json()["id"]
    path = REPORT + found
    ask = ACTION + first + "/request-info"
    reject = ACTION + second + "/reject"
    db.execute(
        text("UPDATE claims SET updated_at=now()-interval '25 hours' WHERE id=:id"),
        {"id": first},
    )
    response = staff.get(QUEUE)
    assert response.status_code == 200
    (row,) = response.json()["items"]
    assert row["pendingClaimCount"] == row["totalClaimCount"] == 2 and row["isOverdue"]
    for reason in ["ngắn", " 123456789 ", "a" * 1001, None]:
        assert staff.post(ask, json={"reason": reason}).status_code == 400
    assert (
        staff.post(
            ask, json={"reason": QUESTION}, headers={"X-CSRF-Token": "bad"}
        ).status_code
        == 403
    )
    result = staff.post(ask, json={"reason": QUESTION})
    assert result.status_code == 200 and result.json()["auditLogCount"] == 1
    assert staff.post(ask, json={"reason": QUESTION}).status_code == 409
    assert staff.get(QUEUE + "?tab=NEED_MORE_INFO").json()["items"] == []
    notice = notices(owner)[0]
    assert (
        notice["type"] == "CLAIM_NEED_MORE_INFO"
        and notice["targetUrl"] == "/reports/" + found + "?claimId=" + first
    )
    assert QUESTION not in str(notice)
    assert (
        staff.post(reject, json={"reason": REASON}).json()["status"]
        == "UNDER_VERIFICATION"
    )
    assert notices(other)[0]["type"] == "CLAIM_REJECTED"
    assert staff.get(QUEUE).json()["items"] == []
    db.execute(
        text("UPDATE claims SET updated_at=now()-interval '49 hours' WHERE id=:id"),
        {"id": first},
    )
    (waiting,) = staff.get(QUEUE + "?tab=NEED_MORE_INFO").json()["items"]
    assert waiting["isOverdue"] and waiting["pendingClaimCount"] == 0
    extra = "Có hai chữ N và C"
    assert (
        owner.post(
            CLAIMS + first + "/supplement", data={"additionalProof": extra}
        ).status_code
        == 200
    )
    assert not staff.get(QUEUE).json()["items"][0]["isOverdue"]
    case = staff.get(path)
    assert case.headers["cache-control"] == "private, no-store"
    a, b = case.json()["claims"]
    assert [i["content"] for i in a["qaHistory"]] == [PROOF, QUESTION, extra]
    assert b["claimantPastRejections"] == 1
    assert (
        staff.get(a["evidencePhotos"][0]["presignedUrl"]).headers["cache-control"]
        == "private, no-store"
    )
    assert staff.post(ask, json={"reason": QUESTION}).status_code == 200
    result = staff.post(ACTION + first + "/reject", json={"reason": REASON})
    assert result.json()["status"] == "OPEN"
    assert staff.post(reject, json={"reason": REASON}).status_code == 409
    db.execute(
        text("""INSERT INTO audit_logs (id,actor_role,action,entity_type,entity_id,report_id,created_at)
        VALUES(gen_random_uuid(),'SYSTEM','REMOVE_REPORT','REPORT',:id,:id,clock_timestamp())"""),
        {"id": found},
    )
    logs = staff.get(path + "/audit-logs")
    assert logs.headers["cache-control"] == "private, no-store"
    items = logs.json()["items"]
    assert (
        len(items) == 5
        and items[0]["entityType"] == "REPORT"
        and items[0]["targetSummary"] == row["caseCode"]
    )
    assert (
        items[1]["action"] == "REJECT_CLAIM"
        and items[1]["targetSummary"] == a["claimantName"]
    )
    assert items[-1]["action"] == "REQUEST_MORE_INFO" and items[-1]["entityId"] == first
    assert "metadata" not in logs.text and PROOF not in logs.text


def test_private_dossier_current_matches_ownership_and_queue_tabs(board):
    owner, finder, staff, _, other, db = board
    lost = publish(owner, "LOST")
    db.execute(
        text("UPDATE reports SET private_proof_note='Dấu khắc cũ' WHERE id=:id"),
        {"id": lost},
    )
    upload = photo()[1]
    response = finder.post(
        "/api/v1/reports",
        data={
            "type": "FOUND",
            "title": "Chiếc điện thoại đen",
            "categoryCode": "ELECTRONICS",
            "zoneCode": "LIBRARY",
            "occurredAt": datetime.now(UTC).isoformat(),
            "handoverMode": "DROPPED_AT_DESK",
            "deskName": "Thư viện",
            "deskLockerDetail": "Tủ số ba",
            "secretVerificationNote": "Ốp có hình một con voi",
        },
        files=[("images", upload)],
    )
    assert response.status_code == 201
    found = response.json()["id"]
    first = post(owner, found, lost=lost).json()["id"]
    second = post(other, found).json()["id"]
    db.execute(
        text("""INSERT INTO match_candidates(id,lost_report_id,found_report_id,text_score,
        image_score,context_score,total_score,confidence_tier,used_image_weight,public_reasons,computed_at)
        VALUES(gen_random_uuid(),:lost,:found,0.87,NULL,0.91,0.882,'HIGH',false,'[]',now())
        ON CONFLICT(lost_report_id,found_report_id) DO UPDATE SET total_score=0.882,confidence_tier='HIGH'"""),
        {"lost": lost, "found": found},
    )
    plain = publish(finder)
    post(owner, plain)
    q = staff.get(QUEUE + "?pageSize=1")
    assert q.status_code == 200
    assert q.json()["meta"]["totalPages"] == 2
    assert q.json()["items"][0]["foundReportId"] == found
    assert (
        staff.get(QUEUE + "?pageSize=1&page=2").json()["items"][0]["foundReportId"]
        == plain
    )
    case = staff.get(REPORT + found).json()
    assert (
        case["secretVerificationNote"] == "Ốp có hình một con voi"
        and case["deskLockerDetail"] == "Tủ số ba"
    )
    assert (
        staff.get(case["images"][0]["origUrl"]).headers["cache-control"]
        == "private, no-store"
    )
    a, b = case["claims"]
    assert (
        a["linkedLostCreatedBeforeFound"]
        and a["linkedLostPrivateProofNote"] == "Dấu khắc cũ"
    )
    assert (
        a["linkedMatchBreakdown"]["totalScore"] == 0.882 and a["poachingAlert"] is None
    )
    assert (
        b["poachingAlert"]["conflictingLostReportId"] == lost
        and b["poachingAlert"]["matchScore"] == 0.882
    )
    db.execute(
        text("UPDATE match_candidates SET is_current=false WHERE found_report_id=:id"),
        {"id": found},
    )
    assert staff.get(REPORT + found).json()["claims"][1]["poachingAlert"] is None
    db.execute(
        text("UPDATE reports SET status='AWAITING_HANDOVER' WHERE id=:id"),
        {"id": found},
    )
    db.execute(
        text("""UPDATE claims SET status='APPROVED',handover_code='YES234',
        handover_expires_at=now()-interval '1 hour' WHERE id=:id"""),
        {"id": first},
    )
    db.execute(
        text(
            "UPDATE claims SET status='ON_HOLD',pre_hold_status='PENDING' WHERE id=:id"
        ),
        {"id": second},
    )
    (waiting,) = staff.get(QUEUE + "?tab=AWAITING_HANDOVER").json()["items"]
    assert waiting["isOverdue"] and waiting["approvedClaimantName"] == a["claimantName"]
    response = staff.get(REPORT + found)
    assert "handoverCode" not in response.text and "YES234" not in response.text
    for ident in [first, second]:
        for action in ("request-info", "reject"):
            assert (
                staff.post(
                    ACTION + ident + "/" + action, json={"reason": REASON}
                ).status_code
                == 409
            )
    db.execute(text("UPDATE reports SET status='RESOLVED' WHERE id=:id"), {"id": found})
    (completed,) = staff.get(QUEUE + "?tab=COMPLETED").json()["items"]
    assert completed["oldestWaitingAt"] is None and not completed["isOverdue"]


def test_moderator_who_claims_cannot_request_private_original(board):
    _, finder, staff, _, _, _ = board
    report = finder.post(
        "/api/v1/reports",
        data={
            "type": "FOUND",
            "title": "Đồng hồ điện tử",
            "categoryCode": "ELECTRONICS",
            "zoneCode": "LIBRARY",
            "occurredAt": datetime.now(UTC).isoformat(),
            "handoverMode": "DROPPED_AT_DESK",
            "deskName": "Quầy một",
            "secretVerificationNote": "Dây có vết xước bên trong",
        },
        files=[("images", photo()[1])],
    ).json()
    found = report["id"]
    image = report["images"][0]["id"]
    path = f"/api/v1/reports/{found}/images/{image}/url?variant="
    assert staff.get(path + "orig").status_code == 200
    assert post(staff, found).status_code == 201
    assert staff.get(path + "orig").status_code == 403
    assert staff.get(path + "public").status_code == 200
    assert finder.get(path + "orig").status_code == 200


def test_no_reviewing_own_case_or_competing_evidence(board):
    _owner, finder, staff, _, other, _ = board
    for found in (publish(finder), publish(staff)):
        if staff.get("/api/v1/reports/" + found).json()["isOwner"] is False:
            assert post(staff, found).status_code == 201
        submitted = post(other, found, files=[photo()]).json()
        ident = submitted["id"]
        url = (
            CLAIMS
            + ident
            + "/evidence/"
            + submitted["evidencePhotos"][0]["id"]
            + "/url"
        )
        assert staff.get(url).status_code == 403
        assert staff.get(REPORT + found).status_code == 403
        assert staff.get(REPORT + found + "/audit-logs").status_code == 403
        assert (
            staff.post(ACTION + ident + "/reject", json={"reason": REASON}).status_code
            == 403
        )
    assert not staff.get(QUEUE).json()["items"]


def test_audit_insert_failure_rolls_back_decision(board, monkeypatch):
    from app.modules.platform.infrastructure.database import AuditRepo

    owner, finder, staff, _, _, _ = board
    found = publish(finder)
    ident = post(owner, found).json()["id"]

    def fail(*args):
        raise RuntimeError("audit failure")

    monkeypatch.setattr(AuditRepo, "record", fail)
    with pytest.raises(RuntimeError, match="audit failure"):
        staff.post(ACTION + ident + "/reject", json={"reason": REASON})
    assert owner.get(CLAIMS + ident).json()["status"] == "PENDING"
    assert (
        finder.get("/api/v1/reports/" + found).json()["status"] == "UNDER_VERIFICATION"
    )
    assert not notices(owner)
