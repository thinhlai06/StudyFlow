"""CR-02: offline by default. Never send labels, identifiers or unreviewed files."""

import argparse
import json
import os
from dataclasses import asdict
from hashlib import sha256
from pathlib import Path
from time import sleep

from app.modules.matching.ports import (
    VISION_MODEL,
    VISION_PROMPT,
    MatchingScorerV10,
    MatchingScorerV11,
    VisionImageScorer,
    vision_similarity,
)
from app.modules.reports.ports import PUBLIC_CATEGORIES, VisionAttributes

from . import validation as v
from .benchmark import Engine
from .maintenance import THRESHOLD

ROOT = Path(__file__).resolve().parents[2]
CACHE = ROOT / ".worktrees" / "cr02-vision-cache.json"
REVIEWED_SHA = "6db27283e33acdc2419e85be89e7eaf4c014a484b84c0fa4ae433da5bba67f45"


def _reviewed(pairs):
    # Both manifests + every image have already been fingerprinted.
    # OCTScenes is NC and the free provider may retain inputs for training.
    return {
        report["imagePaths"][0]
        for pair in pairs
        for report in (pair["lost"], pair["found"])
        if report["imagePaths"]
        and report["categoryCode"] in PUBLIC_CATEGORIES
        and not Path(report["imagePaths"][0]).name.startswith("oct_")
    }


def _collect(names, provider, cache_path, pause, model, interval):
    # Send the exact bytes checked here, even if a file changes during the run.
    photos = {n: (v.DATASET.parent / n).read_bytes() for n in sorted(names)}
    digest = sha256(b"".join(sha256(p).digest() for p in photos.values()))
    if digest.hexdigest() != REVIEWED_SHA:
        raise ValueError("Unexpected set of reviewed photos")
    cache = (
        json.loads(cache_path.read_text("utf8"))
        if cache_path and cache_path.exists()
        else {}
    )
    result = {}
    called = False
    for name, photo in photos.items():
        key = sha256(
            (model + VISION_PROMPT + "jpeg384-v1").encode() + photo
        ).hexdigest()
        if key in cache:
            result[name] = VisionAttributes(**cache[key])
        elif provider and provider.remaining > 0:
            if called:
                pause(interval)
            called = True
            attrs = provider.analyze(photo)
            if attrs is not None:
                result[name] = attrs
                cache[key] = asdict(attrs)
                if cache_path:
                    cache_path.parent.mkdir(parents=True, exist_ok=True)
                    tmp = cache_path.with_suffix(".tmp")
                    tmp.write_text(json.dumps(cache, sort_keys=True), "utf8")
                    tmp.replace(cache_path)
    return result


def _metrics(result):
    m = result.group(THRESHOLD)
    return {**asdict(m), "accuracy": (m.tp + m.tn) / len(result.rows)}


def _compare(pairs, corpus, strategy, attributes):
    eligible = _reviewed(pairs)
    base = Engine(pairs, corpus, v.DATASET.parent, strategy=strategy)
    original = base.evaluate()
    baseline = _metrics(original)
    applied = 0
    covered = described = 0
    sensitive = []
    for row in original.rows:
        p = row.pair
        paths = [p[side]["imagePaths"] for side in ("lost", "found")]
        if not all(names and names[0] in eligible for names in paths):
            continue
        covered += 1
        a, b = (attributes.get(names[0]) for names in paths)
        usable = vision_similarity(a, b) is not None
        described += usable
        if row.total is None:
            continue
        applied += usable
        # Monotonic in image similarity, including the low-text gate.
        key = p["pairId"]
        lo, hi = (
            strategy.score(
                row.text,
                (row.image + x) / 2,
                row.context,
                base.lost[key].public_text,
                base.found[key].public_text,
            )
            for x in (0, 1)
        )
        if lo < THRESHOLD <= hi:
            sensitive.append(key)
    hybrid = delta = None
    if applied:
        hybrid = _metrics(
            Engine(
                pairs,
                corpus,
                v.DATASET.parent,
                VisionImageScorer(),
                strategy=strategy,
                vision_by_name=attributes,
            ).evaluate()
        )
        delta = {
            k: 100 * (hybrid[k] - baseline[k])
            for k in ("precision", "recall", "f1", "accuracy")
        }
    return {
        "total": len(pairs),
        "version": strategy.version,
        "threshold": THRESHOLD,
        "eligible_images": len(eligible),
        "analyzed_images": len(eligible & attributes.keys()),
        "eligible": covered,
        "described": described,
        "applied": applied,
        "threshold_sensitive": sensitive,
        "baseline": baseline,
        "hybrid": hybrid,
        "delta_pp": delta,
    }


def evaluate(
    provider=None, cache_path=None, *, pause=sleep, model=VISION_MODEL, interval=3.2
):
    frozen, corpus = v.load_dataset(v.DATASET, v.CORPUS)
    if v.fingerprint(v.DATASET, v.CORPUS) != v.FROZEN_SHA:
        raise ValueError("Frozen dataset changed")
    holdout = v.load_holdout(v.HOLDOUT, corpus, frozen, v.DATASET.parent)
    attributes = _collect(
        _reviewed(frozen + holdout), provider, cache_path, pause, model, interval
    )
    return [
        _compare(pairs, corpus, strategy, attributes)
        for pairs in (frozen, holdout)
        for strategy in (MatchingScorerV10(), MatchingScorerV11())
    ]


def _provider():
    from dotenv import dotenv_values

    from app.composition_root import build_vision
    from app.config import Settings

    if (
        os.getenv("CI")
        or os.getenv("RENDER")
        or os.getenv("APP_ENV", "local") != "local"
    ):
        return None
    path = ROOT / ".env.vision.local"
    if not path.is_file() or path.is_symlink():
        return None
    config = dotenv_values(path, interpolate=False, encoding="utf-8-sig")
    return build_vision(
        Settings(
            _env_file=None,
            vision_enabled=True,
            openrouter_api_key=config.get("OPENROUTER_API_KEY"),
            vision_free_account_confirmed=config.get("VISION_FREE_ACCOUNT_CONFIRMED")
            == "true",
        )
    )


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    modes = parser.add_mutually_exclusive_group()
    modes.add_argument(
        "--live",
        action="store_true",
        help="Use the confirmed free account for reviewed photos",
    )
    modes.add_argument(
        "--replay",
        action="store_true",
        help="Read cached attributes without network access",
    )
    args = parser.parse_args()
    provider = _provider() if args.live else None
    if args.live and provider is None:
        parser.error("Local confirmed free account required")
    print(
        json.dumps(
            evaluate(provider, CACHE if args.live or args.replay else None), indent=2
        )
    )


if __name__ == "__main__":
    main()
