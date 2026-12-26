from concurrent.futures import ThreadPoolExecutor
from datetime import UTC, datetime, timedelta
from io import BytesIO
from uuid import uuid4

import pytest
from PIL import Image
from sqlalchemy import event, text

ROOT = "/api/v1/reports/"
TITLE = "Đồng hồ điện tử màu xanh"


def publish(client, lost=True, photo=False, **changes):
    data = {
        "type": "LOST" if lost else "FOUND",
        "title": TITLE,
        "categoryCode": "ELECTRONICS",
        "zoneCode": "LIBRARY",
        "occurredAt": datetime.now(UTC).isoformat(),
    }
    if lost:
        data.update(privateProofNote="DauKiemRieng")
    else:
        data.update(
            handoverMode="DROPPED_AT_DESK",
            deskName="QuayRieng",
            secretVerificationNote="BiMatRiengTu",
        )
    buf = BytesIO()
    Image.new("RGB", (100, 100), "green").save(buf, "PNG")
    result = client.post(
        ROOT[:-1],
        data=data | changes,
        files=[("images", ("a.png", buf.getvalue(), "image/png"))] if photo else [],
    )
    assert result.status_code == 201
    return result.json()["id"]


def path(ident):
    return ROOT + str(ident) + "/matches/recompute"


def notices(client):
    return [
        n
        for n in client.get("/api/v1/notifications").json()["items"]
        if n["type"] == "MATCH_FOUND"
    ]


def recalc(client, ident):
    result = client.post(path(ident))
    assert result.status_code == 200
    assert "no-store" in result.headers["cache-control"]
    for private in (
        "BiMatRiengTu",
        "QuayRieng",
        "DauKiemRieng",
        "reporterId",
        "ownerDetails",
        "privateProofNote",
        "secretVerificationNote",
        "orig.webp",
    ):
        assert private not in result.text
    data = result.json()
    assert (
        data["reportId"] == ident
        and data["threshold"] == 0.55
        and data["scorerVersion"] == "v1.0"
    )
    return data["items"]


def test_publish_vectors_event_and_recompute_by_role(clients):
    owner, finder, guest = clients
    lost = publish(owner, photo=True)
    found = publish(finder, False, True, title="Nhat duoc dong ho dien tu mau xanh")
    assert len(notices(owner)) == 1 and not notices(finder)
    with owner.app.state.engine.begin() as db:
        rows = db.execute(
            text(
                "SELECT phash_hex,hsv_histogram,edge_orientation_32 FROM report_images WHERE report_id IN (:a,:b)"
            ),
            {"a": lost, "b": found},
        ).all()
        assert len(rows) == 2
        for phash, hsv, hog in rows:
            assert len(phash) == 16 and len(hsv) == 128 and len(hog) == 32
        db.execute(
            text("UPDATE reports SET status='UNDER_VERIFICATION' WHERE id=:id"),
            {"id": found},
        )
    (item,) = recalc(owner, lost)
    assert (
        item["candidateReport"]["id"] == found
        and item["candidateReport"]["thumbnail"]["isBlurred"]
    )
    assert item["moderatorBreakdown"] is None and "totalScore" not in str(item)
    assert item["studentBreakdown"]["usedImageWeight"]
    assert 2 <= len(item["publicReasons"]) <= 4
    assert recalc(finder, found)[0]["candidateReport"]["id"] == lost
    assert finder.post(path(lost)).status_code == 403
    assert guest.post(path(lost)).status_code == 401
    assert owner.post(path(uuid4())).status_code == 404
    assert owner.post(path(lost), headers={"X-CSRF-Token": "wrong"}).status_code == 403
    with owner.app.state.engine.begin() as db:
        db.execute(
            text(
                "UPDATE users SET role='MODERATOR' WHERE id=(SELECT reporter_id FROM reports WHERE id=:id)"
            ),
            {"id": found},
        )
    (m,) = recalc(finder, lost)
    assert m["moderatorBreakdown"]["textScore"] == pytest.approx(0.95)
    assert m["moderatorBreakdown"]["totalScore"] >= 0.8
    assert (
        owner.patch(ROOT + lost, json={"privateProofNote": "LoiNhanKhac"}).status_code
        == 200
    )
    (m2,) = recalc(finder, lost)
    assert m2["moderatorBreakdown"] == m["moderatorBreakdown"]
    assert m2["publicReasons"] == m["publicReasons"]
    assert len(notices(owner)) == 1


def test_status_window_same_owner_category_and_old_vectors(clients):
    owner, finder, _ = clients
    now = datetime.now(UTC)
    found = publish(
        finder, False, True, occurredAt=(now - timedelta(days=15)).isoformat()
    )
    publish(finder, occurredAt=(now - timedelta(days=15)).isoformat())
    publish(owner, categoryCode="KEYS")
    publish(owner)
    publish(owner, occurredAt=(now - timedelta(days=76)).isoformat())
    assert not notices(owner) and not notices(finder)
    with finder.app.state.engine.begin() as db:
        db.execute(
            text("UPDATE reports SET status='UNDER_VERIFICATION' WHERE id=:id"),
            {"id": found},
        )
        db.execute(
            text(
                "UPDATE report_images SET phash_hex=NULL,hsv_histogram=NULL,edge_orientation_32=NULL WHERE report_id=:id"
            ),
            {"id": found},
        )
    lost = publish(owner, photo=True, occurredAt=(now - timedelta(days=1)).isoformat())
    assert len(notices(owner)) == 1
    (item,) = recalc(finder, found)
    assert item["candidateReport"]["id"] == lost
    assert item["studentBreakdown"]["imageBandPercent"] is None
    assert not item["studentBreakdown"]["usedImageWeight"]


def test_recompute_limit_and_closed_status(clients):
    owner, finder, _ = clients
    lost = publish(owner)
    other = publish(owner)
    found = publish(finder, False)
    for i in range(5):
        assert owner.post(path(lost if i % 2 else other)).status_code == 200
    result = owner.post(path(other))
    assert result.status_code == 429 and int(result.headers["Retry-After"]) > 0
    for status in ["CLOSED", "RESOLVED", "REMOVED", "AWAITING_HANDOVER"]:
        with finder.app.state.engine.begin() as db:
            db.execute(
                text("UPDATE reports SET status=:s WHERE id=:id"),
                {"s": status, "id": found},
            )
        assert finder.post(path(found)).status_code == 409


def test_dismissal_survives_change_below_threshold_and_back(clients):
    owner, finder, _ = clients
    lost = publish(owner)
    found = publish(finder, False)
    (item,) = recalc(owner, lost)
    with owner.app.state.engine.begin() as db:
        db.execute(
            text("UPDATE match_candidates SET is_dismissed_by_loser=true WHERE id=:id"),
            {"id": item["id"]},
        )
    for title, active in [("Máy ảnh", False), (TITLE, True)]:
        assert finder.patch(ROOT + found, json={"title": title}).status_code == 200
        assert not recalc(owner, lost)
        with owner.app.state.engine.connect() as db:
            assert db.execute(
                text(
                    "SELECT is_current,is_dismissed_by_loser FROM match_candidates WHERE id=:id"
                ),
                {"id": item["id"]},
            ).one() == (active, True)
    assert len(notices(owner)) == 1


def test_failed_event_rolls_back_match_only_and_parallel_retry_notifies_once(
    clients, monkeypatch
):
    owner, finder, _ = clients
    lost = publish(owner)
    state = owner.app.state

    with state.matching_session() as service:
        cls = type(service.repo)
        replace = cls.replace

    def fail(self, *args):
        replace(self, *args)
        raise RuntimeError("test failure")

    with monkeypatch.context() as m:
        m.setattr(cls, "replace", fail)
        found = publish(finder, False)
    assert not notices(owner)
    with state.engine.connect() as db:
        assert not db.scalar(
            text("SELECT count(*) FROM match_candidates WHERE lost_report_id=:id"),
            {"id": lost},
        )
    with ThreadPoolExecutor(2) as pool:
        a = pool.submit(recalc, owner, lost)
        b = pool.submit(recalc, finder, found)
        assert a.result()[0]["id"] == b.result()[0]["id"]
    assert len(notices(owner)) == 1


def seed_candidates(finder):
    original = publish(finder, False, True)
    with finder.app.state.engine.begin() as db:
        db.execute(
            text("""
            WITH copies AS (
                INSERT INTO reports(id,case_code,reporter_id,type,status,category_code,zone_code,
                    title,occurred_at,handover_mode,desk_name,text_term_counts,created_at,updated_at)
                SELECT gen_random_uuid(),'FND-SAMPLE-'||n,reporter_id,type,status,category_code,zone_code,
                    title,occurred_at - n * interval '1 minute',handover_mode,desk_name,text_term_counts,created_at,updated_at
                FROM reports CROSS JOIN generate_series(1,200) n WHERE id=:original
                RETURNING id
            )
            INSERT INTO report_images(id,report_id,orig_r2_key,blur_r2_key,byte_size,
                    hsv_histogram,edge_orientation_32,phash_hex,created_at)
            SELECT gen_random_uuid(),copies.id,i.orig_r2_key,i.blur_r2_key,i.byte_size,
                    i.hsv_histogram,i.edge_orientation_32,i.phash_hex,i.created_at
            FROM copies CROSS JOIN report_images i WHERE i.report_id=:original
        """),
            {"original": original},
        )


def test_two_hundred_nearest_survive_and_ten_are_returned(clients):
    owner, finder, _ = clients
    seed_candidates(finder)
    engine = owner.app.state.engine
    inserts = []

    def count(conn, cursor, sql, params, ctx, many):
        if "INSERT INTO notifications" in sql:
            inserts.append(1)

    event.listen(engine, "before_cursor_execute", count)
    try:
        lost = publish(owner, photo=True)
    finally:
        event.remove(engine, "before_cursor_execute", count)
    assert len(inserts) == 1
    with owner.app.state.engine.connect() as db:
        codes = db.scalars(
            text("""
            SELECT r.case_code FROM match_candidates m JOIN reports r ON m.found_report_id=r.id
            WHERE m.lost_report_id=:id AND m.is_current AND m.used_image_weight
        """),
            {"id": lost},
        ).all()
        assert len(codes) == 200 and "FND-SAMPLE-200" not in codes
        assert (
            db.scalar(
                text(
                    "SELECT count(*) FROM notifications WHERE target_url=:target AND type='MATCH_FOUND'"
                ),
                {"target": f"/matches?reportId={lost}"},
            )
            == 200
        )
    assert len(recalc(owner, lost)) == 10


def test_found_upload_decodes_once_and_scores_clean_oriented_pixels(
    clients, monkeypatch
):
    owner, _, _ = clients
    src = Image.new("RGB", (1600, 800), "blue")
    src.paste("red", (0, 0, 800, 800))
    exif = Image.Exif()
    exif[274] = 6
    exif[270] = "remove"
    raw = BytesIO()
    src.save(raw, "JPEG", exif=exif)
    opened, inputs = [], []
    original = Image.open
    adapter = owner.app.state.image_features
    extract = adapter.extract_features

    def track(*args, **kwargs):
        image = original(*args, **kwargs)
        opened.append(image.format)
        return image

    def observe(image):
        if isinstance(image, Image.Image):
            inputs.append(
                (
                    image.size,
                    image.mode,
                    bool(image.getexif()),
                    image.getpixel((10, 10))[0],
                )
            )
        return extract(image)

    monkeypatch.setattr(Image, "open", track)
    monkeypatch.setattr(adapter, "extract_features", observe)
    found = publish(owner, False)
    response = owner.post(
        ROOT + found + "/images",
        files=[("images", ("a.jpg", raw.getvalue(), "image/jpeg"))],
    )
    assert response.status_code == 200
    assert opened == ["JPEG"]
    assert (
        len(inputs) == 1
        and inputs[0][:3] == ((640, 1280), "RGB", False)
        and inputs[0][3] > 200
    )
    preview = response.json()["images"][0]
    assert preview["isBlurred"]
    with original(BytesIO(owner.get(preview["previewUrl"]).content)) as blurred:
        assert blurred.size == (200, 400) and not blurred.getexif()
