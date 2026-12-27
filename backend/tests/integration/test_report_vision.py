from datetime import UTC, datetime
from io import BytesIO

import pytest
from PIL import Image
from sqlalchemy import text
from test_matching_api import ROOT, path, publish

from app import composition_root
from app.config import Settings
from app.modules.reports.ports import VisionAttributes


def test_config_requires_local_free_account_and_fails_closed_in_ci(monkeypatch):
    monkeypatch.delenv("CI", raising=False)
    settings = Settings(
        _env_file=None,
        app_env="local",
        storage_backend="local",
        vision_enabled=True,
        vision_free_account_confirmed=True,
        openrouter_api_key="test-only",
    )
    assert composition_root.build_vision(settings) is not None
    for delta in (
        {"app_env": "production"},
        {"app_env": "demo"},
        {"storage_backend": "r2"},
        {"vision_enabled": False},
        {"vision_free_account_confirmed": False},
        {"openrouter_api_key": None},
        {"match_image_strategy": "onnx"},
    ):
        assert composition_root.build_vision(settings.model_copy(update=delta)) is None
    monkeypatch.setenv("CI", "true")
    assert composition_root.build_vision(settings) is None


@pytest.fixture
def enabled(monkeypatch, request):
    calls = []

    class Provider:
        def analyze(self, photo):
            calls.append(photo)
            return VisionAttributes(
                "bottle", "blue" if len(calls) == 1 else "red", "plastic", "plain"
            )

    provider = Provider()
    monkeypatch.setattr(composition_root, "build_vision", lambda config: provider)
    account, guest = request.getfixturevalue("isolated_accounts")
    return account(), account(), guest, calls, provider


def stored(client, ident):
    with client.app.state.engine.begin() as db:
        return (
            db.execute(
                text(
                    "SELECT vision_attributes FROM report_images WHERE report_id=:id ORDER BY sort_order"
                ),
                {"id": ident},
            )
            .scalars()
            .all()
        )


def test_only_public_consent_and_no_resend_on_recompute_or_edit(enabled):
    owner, finder, guest, calls, _ = enabled
    categories = guest.get("/api/v1/catalog/categories").json()
    assert {x["code"] for x in categories if x.get("visionAvailable")} == {
        "BAGS_BACKPACKS",
        "OTHER",
        "CLOTHING_ACCESSORIES",
        "BOOKS_STATIONERY",
        "KEYS",
    }
    for code in ("ELECTRONICS", "DOCUMENTS_CARDS", "WALLET_MONEY"):
        publish(owner, photo=True, categoryCode=code, visionConsent="true")
    publish(finder, False, True, categoryCode="OTHER", visionConsent="true")
    publish(owner, photo=True, categoryCode="OTHER")
    assert not calls
    lost = publish(owner, photo=True, categoryCode="OTHER", visionConsent="true")
    found = publish(
        finder,
        False,
        True,
        categoryCode="OTHER",
        blurPublicPhoto="false",
        visionConsent="true",
    )
    assert len(calls) == 2 and all(p.startswith(b"RIFF") for p in calls)
    assert stored(owner, lost)[0]["color"] == "blue"
    assert stored(finder, found)[0]["color"] == "red"
    result = owner.post(path(lost)).json()
    assert result["scorerVersion"] == "v1.0+vision"
    assert (
        result["threshold"] == 0.55
        and result["items"][0]["studentBreakdown"]["imageBandPercent"] == 70
    )
    for url in (ROOT + lost, ROOT + found, ROOT[:-1]):
        body = guest.get(url).text
        assert "vision" not in body and "bottle" not in body
    assert finder.patch(ROOT + found, json={"blurPublicPhoto": True}).status_code == 200
    assert (
        owner.patch(ROOT + lost, json={"categoryCode": "ELECTRONICS"}).status_code
        == 200
    )
    assert stored(finder, found) == stored(owner, lost) == [None]
    assert len(calls) == 2


def test_single_photo_after_commit_and_purge(enabled):
    owner, _, _, calls, provider = enabled
    original = provider.analyze
    observed = []

    def check(photo):
        with owner.app.state.engine.begin() as db:
            observed.append(db.scalar(text("SELECT count(*) FROM report_images")))
        return original(photo)

    provider.analyze = check
    files = []
    for color in ("blue", "red"):
        buf = BytesIO()
        Image.new("RGB", (40, 40), color).save(buf, "PNG")
        files.append(("images", ("personal-name.png", buf.getvalue(), "image/png")))
    data = {
        "type": "LOST",
        "title": "Bình nước",
        "occurredAt": datetime.now(UTC).isoformat(),
        "categoryCode": "OTHER",
        "visionConsent": "true",
        "privateProofNote": "private-note",
    }
    response = owner.post(ROOT[:-1], data=data, files=files)
    assert response.status_code == 201
    assert observed == [2] and len(calls) == 1
    assert b"personal-name" not in calls[0] and b"private-note" not in calls[0]
    with Image.open(BytesIO(calls[0])) as photo:
        assert photo.getpixel((0, 0))[2] > 230
    ident = response.json()["id"]
    first, second = stored(owner, ident)
    assert first is not None and second is None
    image = response.json()["images"][0]["id"]
    assert owner.delete(ROOT + ident + "/images/" + image).status_code == 200
    assert stored(owner, ident) == [None]
    assert (
        owner.post(
            ROOT + ident + "/images", files=files[:1], data={"visionConsent": "true"}
        ).status_code
        == 200
    )
    assert len(calls) == 1
    assert (
        owner.post(ROOT[:-1], data=data | {"title": "x"}, files=files).status_code
        == 422
    )
    assert len(calls) == 1


def test_failed_vision_or_late_response_never_breaks_publication(enabled):
    owner, _, _, _, provider = enabled

    def failed(photo):
        raise TimeoutError

    provider.analyze = failed
    ident = publish(owner, photo=True, categoryCode="OTHER", visionConsent="true")
    assert stored(owner, ident) == [None]

    def late(photo):
        with owner.app.state.engine.begin() as db:
            db.execute(
                text(
                    "UPDATE reports SET updated_at=updated_at+interval '1 second',category_code='ELECTRONICS'"
                )
            )
        return VisionAttributes("bottle", "blue", "plastic", "plain")

    provider.analyze = late
    later = publish(owner, photo=True, categoryCode="OTHER", visionConsent="true")
    assert stored(owner, later) == [None]
