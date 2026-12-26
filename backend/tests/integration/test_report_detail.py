from datetime import UTC, datetime
from io import BytesIO

import pytest
from PIL import Image
from sqlalchemy import text

ROOT = "/api/v1/reports"


def make_report(owner, kind, blur):
    image = BytesIO()
    Image.new("RGB", (720, 360), "blue").save(image, "JPEG", exif=b"Exif\0\0test")
    fields = {
        "type": kind,
        "categoryCode": "KEYS",
        "title": "Chùm chìa khóa",
        "occurredAt": datetime.now(UTC).isoformat(),
    }
    if kind == "FOUND":
        fields.update(
            handoverMode="HELD_BY_FINDER",
            finderContactInfo="PrivateContact",
            secretVerificationNote="PrivateSecret",
            blurPublicPhoto=str(blur).lower(),
        )
    else:
        fields["privateProofNote"] = "PrivateProof"
    result = owner.post(
        ROOT,
        data=fields,
        files={"images": ("keys.jpg", image.getvalue(), "image/jpeg")},
    )
    assert result.status_code == 201
    item = result.json()
    path = ROOT + "/" + item["id"]
    return (
        item["id"],
        path,
        path + "/images/" + item["images"][0]["id"] + "/url?variant=",
    )


def check_headers(response):
    assert response.headers["cache-control"] == "private, no-store"
    assert "cookie" in response.headers.get("vary", "").lower()


@pytest.mark.parametrize(
    ("kind", "blur"), [("LOST", False), ("FOUND", False), ("FOUND", True)]
)
def test_detail_and_photo_policy_by_role_and_status(clients, kind, blur):
    owner, other, guest = clients
    ident, path, image = make_report(owner, kind, blur)
    other_id = other.get("/api/v1/auth/me").json()["id"]
    states = ["OPEN", "RESOLVED", "CLOSED", "REMOVED"]
    if kind == "FOUND":
        states += ["UNDER_VERIFICATION", "AWAITING_HANDOVER"]
    for viewer, role in [
        (guest, "guest"),
        (owner, "owner"),
        (other, "user"),
        (other, "moderator"),
    ]:
        if role == "moderator":
            with owner.app.state.engine.begin() as db:
                db.execute(
                    text("UPDATE users SET role='MODERATOR' WHERE id=:id"),
                    {"id": other_id},
                )
        for status in states:
            with owner.app.state.engine.begin() as db:
                db.execute(
                    text("UPDATE reports SET status=:status WHERE id=:id"),
                    {"status": status, "id": ident},
                )
            detail = viewer.get(path)
            public = viewer.get(image + "public")
            original = viewer.get(image + "orig")
            if status in {"CLOSED", "REMOVED"} and role in {"guest", "user"}:
                assert (
                    detail.status_code,
                    public.status_code,
                    original.status_code,
                ) == (404, 404, 404)
                continue
            assert detail.status_code == public.status_code == 200
            body = detail.json()
            assert body["isOwner"] == (role == "owner")
            assert body["canSubmitClaim"] == (
                kind == "FOUND"
                and role in {"user", "moderator"}
                and status in {"OPEN", "UNDER_VERIFICATION"}
            )
            assert body["images"][0]["isBlurred"] is blur
            assert "claimCount" not in body
            if role == "owner":
                details = body["ownerDetails"]
                assert details["blurPublicPhoto"] is blur
                if kind == "FOUND":
                    assert details["finderContactInfo"] == "PrivateContact"
                    assert details["secretVerificationNote"] == "PrivateSecret"
                else:
                    assert details["privateProofNote"] == "PrivateProof"
            else:
                for key in (
                    "ownerDetails",
                    "privateProofNote",
                    "secretVerificationNote",
                    "deskName",
                    "finderContactInfo",
                    "deskLockerDetail",
                    "PrivateContact",
                    "PrivateProof",
                    "PrivateSecret",
                ):
                    assert key not in detail.text
            assert public.json()["expiresInSeconds"] == 900
            if blur and role in {"guest", "user"}:
                assert original.status_code == (401 if role == "guest" else 403)
            else:
                assert original.status_code == 200
                assert original.json()["expiresInSeconds"] == (300 if blur else 900)
                check_headers(original)
                file = viewer.get(original.json()["url"])
                assert file.headers["cache-control"] == (
                    "private, no-store" if blur else "public, max-age=600"
                )
                with Image.open(BytesIO(file.content)) as photo:
                    assert photo.width == 720 and not photo.getexif()
            file = viewer.get(public.json()["url"])
            assert file.headers["cache-control"] == "public, max-age=600"
            with Image.open(BytesIO(file.content)) as photo:
                assert photo.width == (400 if blur else 720) and not photo.getexif()
            check_headers(detail)
            check_headers(public)
