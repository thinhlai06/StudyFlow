from concurrent.futures import ThreadPoolExecutor
from datetime import UTC, datetime
from io import BytesIO
from uuid import UUID, uuid4

import pytest
from PIL import Image
from sqlalchemy import event, text
from sqlalchemy.exc import IntegrityError

REPORTS = "/api/v1/reports/"
CLAIMS = "/api/v1/claims/"
PROOF = "Trong hộp có khắc tên con mèo nhỏ"


def publish(client, kind="FOUND"):
    values = {
        "type": kind,
        "title": "Chùm chìa khóa xanh",
        "categoryCode": "KEYS",
        "zoneCode": "LIBRARY",
        "occurredAt": datetime.now(UTC).isoformat(),
    }
    if kind == "FOUND":
        values.update(
            handoverMode="DROPPED_AT_DESK",
            deskName="Quầy một",
            secretVerificationNote="Chi tiết của người nhặt",
        )
    response = client.post(REPORTS[:-1], data=values)
    assert response.status_code == 201
    return response.json()["id"]


def photo():
    out = BytesIO()
    exif = Image.Exif()
    exif[270] = "remove"
    Image.new("RGB", (1600, 800), "blue").save(out, "JPEG", exif=exif)
    return ("evidenceImages", ("old.jpg", out.getvalue(), "image/jpeg"))


def post(client, found, proof=PROOF, lost=None, files=()):
    data = {"proofText": proof}
    if lost:
        data["lostReportId"] = lost
    return client.post(REPORTS + found + "/claims", data=data, files=list(files))


def mod(account):
    client = account()
    with client.app.state.engine.begin() as db:
        db.execute(
            text("UPDATE users SET role='MODERATOR' WHERE id=:id"),
            {"id": client.get("/api/v1/auth/me").json()["id"]},
        )
    return client


def notices(client):
    return [
        n
        for n in client.get("/api/v1/notifications").json()["items"]
        if n["type"].startswith("CLAIM_")
    ]


def update(client, sql, **args):
    with client.app.state.engine.begin() as db:
        db.execute(text(sql), args)


def test_submit_claim_transaction_and_evidence_photo_acl(clients, accounts):
    owner, finder, guest = clients
    account, _ = accounts
    other, staff, second = account(), mod(account), mod(account)
    lost, found = publish(owner, "LOST"), publish(finder)
    assert post(guest, found).status_code == 401
    assert (
        owner.post(
            REPORTS + found + "/claims",
            data={"proofText": PROOF},
            headers={"X-CSRF-Token": "wrong"},
        ).status_code
        == 403
    )
    result = post(owner, found, lost=lost, files=[photo()])
    assert result.status_code == 201 and "no-store" in result.headers["cache-control"]
    item = result.json()
    assert (
        item["status"] == "PENDING"
        and item["proofText"] == PROOF
        and item["lostReportId"] == lost
    )
    assert (
        item["foundReport"]["status"] == "UNDER_VERIFICATION"
        and item["pickupSlip"] is None
    )
    assert "Chi tiết của người nhặt" not in result.text and "r2_key" not in result.text
    for reviewer in [staff, second]:
        (notice,) = notices(reviewer)
        assert notice["type"] == "CLAIM_SUBMITTED" and PROOF not in str(notice)
        assert notice["targetUrl"] == "/moderation/reports/" + found
    assert not notices(finder)
    assert PROOF not in finder.get(REPORTS + found).text
    path = CLAIMS + item["id"]
    assert owner.get(path).json()["proofText"] == PROOF
    assert finder.get(path).status_code == staff.get(path).status_code == 403
    (image,) = item["evidencePhotos"]
    assert set(image) == {"id", "sortOrder"} and image["sortOrder"] == 0
    url = path + "/evidence/" + image["id"] + "/url"
    for client, status in [
        (guest, 401),
        (finder, 403),
        (other, 403),
        (owner, 200),
        (staff, 200),
    ]:
        response = client.get(url)
        assert response.status_code == status
        if status == 200:
            assert response.headers["cache-control"] == "private, no-store"
            assert response.json()["expiresInSeconds"] == 300
            media = client.get(response.json()["url"])
            assert media.headers["cache-control"] == "private, no-store"
            with Image.open(BytesIO(media.content)) as im:
                assert im.format == "WEBP" and not im.getexif() and max(im.size) <= 1280
    assert owner.get(url.replace(image["id"], str(uuid4()))).status_code == 404


def test_finder_with_moderation_role_still_cannot_view_evidence(clients, accounts):
    owner, _, _ = clients
    finder = mod(accounts[0])
    item = post(owner, publish(finder), files=[photo()]).json()
    assert not notices(finder)
    path = CLAIMS + item["id"] + "/evidence/" + item["evidencePhotos"][0]["id"]
    assert finder.get(path + "/url").status_code == 403


def test_invalid_claim_matrix(clients):
    owner, finder, _ = clients
    found, lost, foreign = (
        publish(finder),
        publish(owner, "LOST"),
        publish(finder, "LOST"),
    )
    assert post(owner, found, "a" * 14).status_code == 400
    assert post(owner, found, " " * 16).status_code == 400
    assert post(owner, found, files=[photo()] * 3).status_code == 400
    for payload in [b"bad", b"x" * (5242880 + 1)]:
        assert (
            post(
                owner,
                found,
                files=[("evidenceImages", ("a.jpg", payload, "image/jpeg"))],
            ).status_code
            == 400
        )
    assert post(owner, foreign).status_code == 400
    assert post(finder, found).status_code == 403
    assert post(owner, found, lost=foreign).status_code == 403
    assert post(owner, found, lost=str(uuid4())).status_code == 404
    assert post(owner, str(uuid4())).status_code == 404
    assert owner.post(REPORTS + lost + "/close").status_code == 200
    assert post(owner, found, lost=lost).status_code == 409
    for status, expected in [
        ("CLOSED", 404),
        ("REMOVED", 404),
        ("AWAITING_HANDOVER", 409),
        ("RESOLVED", 409),
    ]:
        update(owner, "UPDATE reports SET status=:s WHERE id=:id", s=status, id=found)
        assert post(owner, found).status_code == expected


def test_submit_races_and_partial_indexes(clients):
    owner, finder, _ = clients
    found = publish(finder)
    with ThreadPoolExecutor(2) as pool:
        responses = list(pool.map(lambda _: post(owner, found), range(2)))
    assert sorted(r.status_code for r in responses) == [201, 409]
    with pytest.raises(IntegrityError) as error:
        update(
            owner,
            """INSERT INTO claims(id,found_report_id,claimant_id,proof_text,status,created_at,updated_at)
            SELECT gen_random_uuid(),found_report_id,claimant_id,proof_text,'PENDING',now(),now() FROM claims WHERE found_report_id=:id""",
            id=found,
        )
    assert error.value.orig.diag.constraint_name == "uq_claims_one_open_per_user_report"
    another = publish(finder)
    with ThreadPoolExecutor(2) as pool:
        submit = pool.submit(post, owner, another)
        close = pool.submit(finder.post, REPORTS + another + "/close")
        assert (submit.result().status_code, close.result().status_code) in [
            (201, 409),
            (404, 200),
        ]


def test_supplement_evidence_limit_and_reviewer(clients, accounts):
    owner, finder, guest = clients
    reviewer, other = mod(accounts[0]), mod(accounts[0])
    found = publish(finder)
    result = post(owner, found, files=[photo()])
    assert result.status_code == 201
    ident = result.json()["id"]
    url = CLAIMS + ident + "/supplement"
    data = {"additionalProof": "Nút màu xanh có vết xước"}
    assert owner.post(url, data=data).status_code == 409
    assert guest.post(url, data=data).status_code == 401
    assert finder.post(url, data=data).status_code == 403
    assert (
        owner.post(CLAIMS + str(uuid4()) + "/supplement", data=data).status_code == 404
    )
    update(
        owner,
        "UPDATE claims SET status='NEED_MORE_INFO',reviewed_by_id=:staff,moderator_note='Màu gì?' WHERE id=:id",
        id=ident,
        staff=reviewer.get("/api/v1/auth/me").json()["id"],
    )
    assert owner.post(url, data={"additionalProof": "short"}).status_code == 400
    assert owner.post(url, data=data, files=[photo(), photo()]).status_code == 400
    with ThreadPoolExecutor(2) as pool:
        responses = list(
            pool.map(lambda _: owner.post(url, data=data, files=[photo()]), range(2))
        )
    assert sorted(r.status_code for r in responses) == [200, 409]
    item = next(r.json() for r in responses if r.status_code == 200)
    assert item["status"] == "PENDING" and [
        i["sortOrder"] for i in item["evidencePhotos"]
    ] == [0, 1]
    assert item["proofText"].startswith(PROOF + "\n\n--- Bổ sung (") and item[
        "proofText"
    ].endswith(" ICT) ---\n" + data["additionalProof"])
    assert sorted(n["type"] for n in notices(reviewer)) == [
        "CLAIM_SUBMITTED",
        "CLAIM_SUPPLEMENTED",
    ]
    assert [n["type"] for n in notices(other)] == ["CLAIM_SUBMITTED"]
    update(
        owner,
        "UPDATE claims SET status='NEED_MORE_INFO',reviewed_by_id=NULL WHERE id=:id",
        id=ident,
    )
    assert owner.post(url, data=data).status_code == 200
    assert len(notices(other)) == 2
    assert len(list(owner.app.state.storage.root.rglob("*.webp"))) == 2


def test_withdraw_reopens_last_and_preserves_handover(clients, accounts):
    owner, finder, _ = clients
    other = accounts[0]()
    found = publish(finder)
    first = post(owner, found)
    assert first.status_code == 201
    path = CLAIMS + first.json()["id"] + "/withdraw"
    assert finder.post(path).status_code == 403
    assert owner.post(CLAIMS + str(uuid4()) + "/withdraw").status_code == 404
    second = post(other, found).json()["id"]
    assert owner.post(path).json()["foundReport"]["status"] == "UNDER_VERIFICATION"
    assert owner.post(path).status_code == 409
    update(owner, "UPDATE claims SET status='NEED_MORE_INFO' WHERE id=:id", id=second)
    assert (
        other.post(CLAIMS + second + "/withdraw").json()["foundReport"]["status"]
        == "OPEN"
    )
    # CR-01: repeat the original handover flow after both cooldowns expire.
    assert post(owner, found).status_code == 429
    assert post(other, found).status_code == 429
    update(
        owner,
        "UPDATE claims SET created_at=created_at-interval '15 minutes' WHERE found_report_id=:id",
        id=found,
    )
    ident = post(owner, found).json()["id"]
    approved = post(other, found).json()["id"]
    update(
        owner, "UPDATE reports SET status='AWAITING_HANDOVER' WHERE id=:id", id=found
    )
    update(owner, "UPDATE claims SET status='APPROVED' WHERE id=:id", id=approved)
    update(
        owner,
        "UPDATE claims SET status='ON_HOLD',pre_hold_status='PENDING' WHERE id=:id",
        id=ident,
    )
    with pytest.raises(IntegrityError) as error:
        update(
            owner,
            "UPDATE claims SET status='APPROVED',pre_hold_status=NULL WHERE id=:id",
            id=ident,
        )
    assert error.value.orig.diag.constraint_name == "uq_claims_one_approved_per_report"
    assert other.post(CLAIMS + approved + "/withdraw").status_code == 409
    item = owner.post(CLAIMS + ident + "/withdraw").json()
    assert (
        item["status"] == "WITHDRAWN"
        and item["foundReport"]["status"] == "AWAITING_HANDOVER"
    )


def test_shared_upload_limit_and_cleanup_on_failure(clients, monkeypatch):
    owner, finder, _ = clients
    state = owner.app.state
    found = publish(finder)

    def fail(*args):
        raise RuntimeError("simulated DB failure")

    with monkeypatch.context() as patch:
        uploaded = []
        put = state.storage.put_bytes

        def save(key, data, mime):
            put(key, data, mime)
            uploaded.append(key)

        patch.setattr(state.storage, "put_bytes", save)

        # Force a failure after storage by rejecting the INSERT at the database boundary.
        def reject(conn, cursor, statement, params, ctx, many):
            if "INSERT INTO claims" in statement:
                fail()

        event.listen(state.engine, "before_cursor_execute", reject)
        try:
            with pytest.raises(RuntimeError, match="simulated DB failure"):
                post(owner, found, files=[photo()])
        finally:
            event.remove(state.engine, "before_cursor_execute", reject)
    assert len(uploaded) == 1 and not list(state.storage.root.rglob("*.webp"))
    assert finder.get(REPORTS + found).json()["status"] == "OPEN"
    actor = owner.get("/api/v1/auth/me").json()["id"]
    state.upload_limits.reserve(UUID(actor), state.clock.now_utc(), 19)
    result = post(owner, found, files=[photo()])
    assert result.status_code == 429 and int(result.headers["retry-after"]) > 0
    assert post(owner, found).status_code == 201


def test_partial_upload_with_failed_cleanup_is_queued(clients, monkeypatch):
    owner, finder, _ = clients
    state = owner.app.state
    found = publish(finder)
    pending = []

    def fail_delete(keys):
        pending.extend(keys)
        raise OSError("unavailable")

    monkeypatch.setattr(state.storage, "delete_objects", fail_delete)
    bad = ("evidenceImages", ("bad.jpg", b"bad", "image/jpeg"))
    assert post(owner, found, files=[photo(), bad]).status_code == 400
    assert len(pending) == 1
    with state.engine.begin() as db:
        reason = db.scalar(
            text(
                "DELETE FROM storage_cleanup_queue WHERE r2_key=:key RETURNING reason"
            ),
            {"key": pending[0]},
        )
        assert reason == "IMAGE_DELETED"
    assert finder.get(REPORTS + found).json()["status"] == "OPEN"
