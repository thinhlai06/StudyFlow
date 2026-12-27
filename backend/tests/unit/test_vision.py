import base64
import json
from io import BytesIO

import pytest
from PIL import Image

from app.modules.matching.ports import LightweightImageScorer
from app.modules.reports.ports import ImageFeatureVector

MODEL = "google/gemma-4-31b-it:free"
ATTRS = {"kind": "bottle", "color": "blue", "material": "plastic", "pattern": "plain"}


def test_blend_uses_only_mutually_known_fields_and_leaves_baseline_intact():
    from app.modules.matching.ports import VisionImageScorer
    from app.modules.reports.ports import VisionAttributes

    def vector(**values):
        return ImageFeatureVector(
            [1.0], [1.0], "0", VisionAttributes(**(ATTRS | values))
        )

    left = [vector()]
    right = [vector(color="green", pattern="unknown")]
    assert LightweightImageScorer().score(left, right) == pytest.approx(1)
    scorer = VisionImageScorer()
    assert scorer.score(left, right) == pytest.approx(0.5 + 0.5 * 6 / 9)
    assert scorer.score(
        left,
        [vector(kind="unknown", material="unknown", pattern="unknown", color="green")],
    ) == pytest.approx(1)
    assert scorer.score(left, [ImageFeatureVector([1.0], [1.0], "0")]) == pytest.approx(
        1
    )
    assert scorer.score(left, []) is None


@pytest.fixture
def wire(monkeypatch):
    from app.modules.matching.infrastructure import vision

    key = {
        "is_free_tier": True,
        "usage": 0,
        "byok_usage": 0,
        "free_model_daily_requests": {"remaining": 42},
    }
    prices = {"prompt": "0", "completion": "0", "discount": 0}
    endpoint = {
        "model_id": MODEL,
        "tag": "google-ai-studio",
        "pricing": prices,
        "supported_parameters": ["response_format"],
    }
    catalog = {
        "id": MODEL,
        "architecture": {"input_modalities": ["image", "text"]},
        "endpoints": [endpoint],
    }
    result = {
        "model": MODEL,
        "usage": {"cost": 0, "is_byok": False},
        "choices": [
            {"finish_reason": "stop", "message": {"content": json.dumps(ATTRS)}}
        ],
    }
    calls = []

    def request(path, token, payload=None):
        calls.append((path, payload))
        return {
            "/key": {"data": key},
            f"/models/{MODEL}/endpoints": {"data": catalog},
            "/chat/completions": result,
        }[path]

    monkeypatch.setattr(vision, "_request", request)
    buf = BytesIO()
    Image.new("RGB", (800, 500), "blue").save(
        buf, "WEBP", exif=b"Exif\\x00\\x00private-note"
    )
    return (
        vision.OpenRouterVision("test-only"),
        buf.getvalue(),
        calls,
        key,
        endpoint,
        result,
    )


def test_only_one_scrubbed_thumbnail_and_fixed_free_route(wire):
    client, photo, calls, *_ = wire
    assert client.analyze(photo).kind == "bottle"
    assert client.analyze(photo) is None
    assert [path for path, _ in calls] == [
        "/key",
        f"/models/{MODEL}/endpoints",
        "/chat/completions",
    ]
    payload = calls[-1][1]
    assert payload["model"] == MODEL
    assert {"models", "tools", "plugins"}.isdisjoint(payload)
    assert payload["provider"] == {
        "only": ["google-ai-studio"],
        "allow_fallbacks": False,
        "max_price": {"prompt": 0, "completion": 0, "image": 0, "request": 0},
    }
    content = payload["messages"][0]["content"]
    url = content[1]["image_url"]["url"]
    assert url.startswith("data:image/jpeg;base64,")
    raw = base64.b64decode(url.split(",")[1])
    assert b"private-note" not in raw
    with Image.open(BytesIO(raw)) as img:
        assert img.size == (384, 240) and not img.getexif()


@pytest.mark.parametrize(
    "change",
    [
        {"is_free_tier": False},
        {"is_free_tier": 1},
        {"byok_usage": 1},
        {"usage": 0.01},
        {"free_model_daily_requests": {}},
        {"free_model_daily_requests": {"remaining": 0}},
    ],
)
def test_uncertain_or_paid_account_never_posts(wire, change):
    client, photo, calls, key, *_ = wire
    key.update(change)
    assert client.analyze(photo) is None
    assert len(calls) == 1 and calls[0][0] == "/key"


@pytest.mark.parametrize(
    "change",
    [
        {"model_id": MODEL[:-5]},
        {"tag": "other"},
        {"pricing": {"prompt": "0"}},
        {"pricing": {"prompt": "0", "completion": "0", "image": "0.00000001"}},
        {"pricing": {"prompt": "0", "completion": "0", "request": False}},
    ],
)
def test_changed_route_or_price_never_posts(wire, change):
    client, photo, calls, _, endpoint, _ = wire
    endpoint.update(change)
    assert client.analyze(photo) is None
    assert len(calls) == 2 and not any(body for _, body in calls)


@pytest.mark.parametrize(
    "value",
    [
        "bad",
        "{}",
        json.dumps(ATTRS | {"note": "private"}),
        json.dumps(ATTRS | {"color": "unrestricted"}),
    ],
)
def test_rejects_arbitrary_text(wire, value):
    client, photo, _, _, _, response = wire
    response["choices"][0]["message"]["content"] = value
    assert client.analyze(photo) is None


@pytest.mark.parametrize("status", [302, 402, 429, 503])
def test_failed_http_stops_without_redirect_retry_or_disclosure(
    monkeypatch, status, caplog
):
    from app.modules.matching.infrastructure import vision

    calls = []

    class Connection:
        def __init__(self, host, *, timeout):
            assert host == "openrouter.ai" and 0 < timeout <= 15

        def request(self, method, path, **kwargs):
            calls.append((method, path))

        def getresponse(self):
            return self

        def close(self):
            pass

    Connection.status = status
    monkeypatch.setattr(vision, "HTTPSConnection", Connection)
    client = vision.OpenRouterVision("private-test-value")
    assert client.analyze(b"") is None
    assert client.analyze(b"") is None
    assert calls == [("GET", "/api/v1/key")]
    assert "private-test-value" not in caplog.text
