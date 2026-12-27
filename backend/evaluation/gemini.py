"""Optional Gemini benchmark for the reviewed CR-02 images. Offline by default."""

import argparse
import json
import os
import re
import sys
from base64 import b64encode
from http.client import HTTPException, HTTPSConnection
from time import sleep

from PIL import Image

from app.modules.matching.ports import VISION_PROMPT, vision_jpeg
from app.modules.reports.ports import VOCABULARY, VisionAttributes

from .vision import ROOT, evaluate

MODEL = "gemini-3.5-flash-lite"


def _payload(photo: bytes) -> bytes:
    parts = [
        {"text": VISION_PROMPT},
        {
            "inlineData": {
                "mimeType": "image/jpeg",
                "data": b64encode(vision_jpeg(photo)).decode("ascii"),
            }
        },
    ]
    schema = {
        "type": "object",
        "additionalProperties": False,
        "required": list(VOCABULARY),
        "properties": {
            k: {"type": "string", "enum": values + ["unknown"]}
            for k, values in VOCABULARY.items()
        },
    }
    return json.dumps(
        {
            "contents": [{"role": "user", "parts": parts}],
            "serviceTier": "standard",
            "store": False,
            "generationConfig": {
                "maxOutputTokens": 256,
                "responseMimeType": "application/json",
                "responseJsonSchema": schema,
            },
        }
    ).encode()


def _local() -> bool:
    return (
        "CI" not in os.environ
        and "RENDER" not in os.environ
        and os.getenv("APP_ENV", "local") == "local"
        and os.getenv("STORAGE_BACKEND", "local") == "local"
    )


def _key():
    from dotenv import dotenv_values

    path = ROOT / ".env.vision.local"
    if not _local() or path.is_symlink() or not path.is_file():
        return None
    config = dotenv_values(path, interpolate=False, encoding="utf-8-sig")
    value = config.get("GEMINI_API_KEY") or ""
    return value if re.fullmatch(r"[A-Za-z0-9_-]{12,256}", value) else None


class GeminiVision:
    """Single-use, sequential provider for the benchmark CLI only."""

    def __init__(self, token: str):
        self._token = token
        self.remaining = 26 if token else 0
        self.error = None

    def analyze(self, photo: bytes) -> VisionAttributes | None:
        if self.remaining <= 0 or not _local():
            return None
        self.remaining -= 1
        conn = HTTPSConnection("generativelanguage.googleapis.com", timeout=25)
        try:
            conn.request(
                "POST",
                f"/v1beta/models/{MODEL}:generateContent",
                body=_payload(photo),
                headers={
                    "x-goog-api-key": self._token,
                    "Content-Type": "application/json",
                },
            )
            response = conn.getresponse()
            if response.status != 200:
                self.error = f"HTTP {response.status}"
                self.remaining = 0
                return None
            raw = response.read(65537)
            if len(raw) > 65536:
                raise ValueError
            data = json.loads(raw)
            (candidate,) = data["candidates"]
            if data["modelVersion"] != MODEL or candidate["finishReason"] != "STOP":
                raise ValueError
            (part,) = candidate["content"]["parts"]
            if part.get("thought"):
                raise ValueError
            return VisionAttributes(**json.loads(part["text"]))
        except (
            HTTPException,
            OSError,
            TypeError,
            ValueError,
            KeyError,
            AttributeError,
            RecursionError,
            Image.DecompressionBombError,
        ) as exc:
            self.remaining = 0
            self.error = type(exc).__name__
            return None
        finally:
            conn.close()


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__, allow_abbrev=False)
    modes = parser.add_mutually_exclusive_group()
    modes.add_argument("--live", action="store_true")
    modes.add_argument("--replay", action="store_true")
    parser.add_argument(
        "--confirm-free-tier",
        action="store_true",
        help="I verified this key's unbilled free project, zero prices and permission to send the reviewed photos to Google for this run.",
    )
    args = parser.parse_args(argv)
    provider = None
    if args.live:
        if not args.confirm_free_tier or not (key := _key()):
            parser.error("Local key and explicit Free Tier confirmation required")
        provider = GeminiVision(key)
    cache = ROOT / ".worktrees/cr03-gemini-cache.json"
    rows = evaluate(
        provider,
        cache if args.live or args.replay else None,
        model=MODEL,
        interval=4.2,
        pause=sleep,
    )
    if provider and provider.error:
        print(f"Gemini stopped: {provider.error}", file=sys.stderr)
    print(json.dumps([{"model": MODEL, **row} for row in rows], indent=2))


if __name__ == "__main__":
    main()
