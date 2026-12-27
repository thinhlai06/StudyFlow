import json
from base64 import b64decode
from io import BytesIO

import pytest
from PIL import Image

from evaluation import vision

MODEL = "gemini-3.5-flash-lite"
TOKEN = "local-test-value"
ATTRS = {"kind": "bottle", "color": "blue", "material": "metal", "pattern": "plain"}


@pytest.fixture
def run(tmp_path, monkeypatch, capsys):
    from evaluation import gemini

    for name in ("CI", "RENDER", "APP_ENV", "STORAGE_BACKEND"):
        monkeypatch.delenv(name, raising=False)
    monkeypatch.setattr(gemini, "ROOT", tmp_path)
    monkeypatch.setattr(gemini, "sleep", lambda delay: delays.append(delay))
    config = tmp_path / ".env.vision.local"
    config.write_text(f"VISION_FREE_ACCOUNT_CONFIRMED=true\nGEMINI_API_KEY={TOKEN}\n")
    posts, delays = [], []
    reply = {"status": 200, "attrs": ATTRS, "model": MODEL}

    class Connection:
        def __init__(self, host, timeout):
            assert host == "generativelanguage.googleapis.com"
            assert 0 < timeout <= 30

        def request(self, method, path, body, headers):
            assert (method, path) == ("POST", f"/v1beta/models/{MODEL}:generateContent")
            assert headers["x-goog-api-key"] == TOKEN
            assert TOKEN.encode() not in body
            posts.append(json.loads(body))

        def getresponse(self):
            self.status = reply["status"]
            return self

        def read(self, size):
            assert size <= 65537
            if reply.get("timeout"):
                raise TimeoutError(TOKEN)
            if reply.get("oversize"):
                return b"x" * size
            part = {"text": json.dumps(reply["attrs"])}
            candidate = {"finishReason": "STOP", "content": {"parts": [part]}}
            return json.dumps(
                {"modelVersion": reply["model"], "candidates": [candidate]}
            ).encode()

        def close(self):
            pass

    monkeypatch.setattr(gemini, "HTTPSConnection", Connection)

    def invoke(*args):
        gemini.main(list(args))
        out, err = capsys.readouterr()
        assert TOKEN not in out + err
        return json.loads(out), err

    return invoke, config, posts, delays, reply


LIVE = ("--live", "--confirm-free-tier")


def test_only_explicit_local_free_project_can_upload(run, monkeypatch):
    invoke, config, posts, _, _ = run
    for args in [("--live",), ("--live", "--confirm"), ("--replay", *LIVE)]:
        with pytest.raises(SystemExit):
            invoke(*args)
    for name, value in [
        ("CI", "true"),
        ("RENDER", "true"),
        ("APP_ENV", "demo"),
        ("APP_ENV", "production"),
        ("STORAGE_BACKEND", "r2"),
    ]:
        monkeypatch.setenv(name, value)
        with pytest.raises(SystemExit):
            invoke(*LIVE)
        monkeypatch.delenv(name)
    config.write_text("VISION_FREE_ACCOUNT_CONFIRMED=true\n")
    monkeypatch.setenv("GEMINI_API_KEY", TOKEN)
    with pytest.raises(SystemExit):
        invoke(*LIVE)
    assert not posts


def test_reject_changed_photo_before_any_post(run, monkeypatch):
    invoke, _, posts, _, _ = run
    monkeypatch.setattr(
        vision, "_reviewed", lambda pairs: {"images/backpack_dog02.webp"}
    )
    with pytest.raises(ValueError, match="reviewed"):
        invoke(*LIVE)
    assert not posts


@pytest.mark.parametrize(
    "failure",
    [
        {"status": 302},
        {"status": 402},
        {"status": 429},
        {"timeout": True},
        {"oversize": True},
        {"model": "other"},
        {"attrs": ATTRS | {"kind": "secret"}},
    ],
)
def test_first_error_stops_without_leaking_or_claiming_improvement(run, failure):
    invoke, _, posts, delays, reply = run
    reply.update(failure)
    rows, err = invoke(*LIVE)
    assert len(posts) == 1 and not delays and "stopped" in err
    assert [row["total"] for row in rows] == [36, 36, 12, 12]
    assert all(r["hybrid"] is None and r["delta_pp"] is None for r in rows)


def test_reviewed_thumbnails_only_and_model_specific_replay(run):
    invoke, config, posts, delays, _ = run
    rows, err = invoke(*LIVE)
    assert not err and len(posts) == 26 and delays == [4.2] * 25
    for post in posts:
        assert set(post) == {"contents", "generationConfig", "store", "serviceTier"}
        assert post["serviceTier"] == "standard" and post["store"] is False
        (content,) = post["contents"]
        prompt, photo = content["parts"]
        assert prompt == {"text": vision.VISION_PROMPT}
        assert set(photo) == {"inlineData"}
        image = photo["inlineData"]
        assert set(image) == {"data", "mimeType"} and image["mimeType"] == "image/jpeg"
        with Image.open(BytesIO(b64decode(image["data"]))) as im:
            assert im.format == "JPEG" and max(im.size) <= 384 and not im.getexif()
    assert [r["applied"] for r in rows] == [10, 10, 6, 6]
    assert rows[1]["delta_pp"]["accuracy"] == pytest.approx(100 / 36)
    assert rows[3]["delta_pp"]["accuracy"] == 0
    config.unlink()
    assert invoke("--replay")[0] == rows
    assert len(posts) == 26
    cache = config.parent / ".worktrees/cr03-gemini-cache.json"
    assert TOKEN not in cache.read_text()
    assert all(r["applied"] == 0 for r in vision.evaluate(None, cache))
    assert all(r["applied"] == 0 for r in invoke()[0])
