"""Classification, retrieval and timing against the same v1.0 scoring functions."""

from dataclasses import dataclass, replace
from datetime import datetime
from functools import lru_cache
from math import ceil
from time import perf_counter_ns

from PIL import Image

from app.modules.matching.ports import (
    IImageScorer,
    IMatchScorer,
    LightweightImageScorer,
    MatchingScorerV10,
    compare,
    context_score,
)
from app.modules.platform.ports import normalize_vietnamese_ascii
from app.modules.reports.ports import (
    LocationGraph,
    category_affinity,
)

from .validation import NEIGHBORS, ZONES


@dataclass(frozen=True)
class Metrics:
    tp: int
    fp: int
    fn: int
    tn: int
    precision: float
    recall: float
    f1: float


def metrics(rows, threshold: float) -> Metrics:
    tp = fp = fn = tn = 0
    for label, score in rows:
        predicted = score is not None and score >= threshold
        if label:
            tp += predicted
            fn += not predicted
        else:
            fp += predicted
            tn += not predicted
    return Metrics(
        tp,
        fp,
        fn,
        tn,
        tp / (tp + fp or 1),
        tp / (tp + fn or 1),
        2 * tp / (2 * tp + fp + fn or 1),
    )


def rank(scores: dict[str, float | None], target: str) -> int | None:
    ordered = sorted((-s, k) for k, s in scores.items() if s is not None)
    return next((i for i, (_, k) in enumerate(ordered, 1) if k == target), None)


def ranking(ranks):
    observed = [r for r in ranks if r is not None]
    n = len(ranks) or 1
    return sum(r <= 5 for r in observed) / n, sum(1 / r for r in observed) / n


def percentile(values, quantile):
    return sorted(values)[ceil(quantile * len(values)) - 1]


@dataclass(frozen=True)
class Features:
    category: str
    zone: str
    occurred: datetime
    counts: dict[str, int]
    images: tuple
    public_text: str


@dataclass(frozen=True)
class Row:
    pair: dict
    text: float
    image: float | None
    context: float | None
    total: float | None


@dataclass(frozen=True)
class Result:
    rows: list[Row]
    scores: dict[str, dict[str, float | None]]

    def group(self, threshold: float, images: bool | None = None):
        return metrics(
            (
                (r.pair["label"], r.total)
                for r in self.rows
                if images is None or r.pair["hasImagesBothSides"] == images
            ),
            threshold,
        )


class Engine:
    def __init__(
        self,
        pairs,
        corpus,
        directory,
        scorer: IImageScorer | None = None,
        *,
        strategy: IMatchScorer | None = None,
        vision_by_name=None,
    ):
        self.pairs = pairs
        self.graph = LocationGraph(NEIGHBORS)
        self.strategy = strategy or MatchingScorerV10()
        self.text = self.strategy.text_model(
            [(doc["title"], doc["publicDescription"]) for doc in corpus]
        )
        self.scorer = scorer or LightweightImageScorer()

        @lru_cache(maxsize=24)
        def extract(name):
            with Image.open(directory / name) as raw, raw.convert("RGB") as rgb:
                features = self.scorer.extract_features(rgb)
                if vision_by_name and name in vision_by_name:
                    return replace(features, vision=vision_by_name[name])
                return features

        def prepare(report):
            zone = report["zoneCode"]
            counts = self.text.extract_term_counts(
                report["title"], report["publicDescription"], None, ZONES[zone]
            )
            return Features(
                report["categoryCode"],
                zone,
                datetime.fromisoformat(report["occurredAt"]),
                counts,
                tuple(extract(name) for name in report["imagePaths"]),
                report["title"] + " " + report["publicDescription"],
            )

        self.lost = {p["pairId"]: prepare(p["lost"]) for p in pairs}
        self.found = {p["pairId"]: prepare(p["found"]) for p in pairs}

    def _score(self, lost: Features, found: Features, text: float, retrieval: bool):
        affinity = category_affinity(lost.category, found.category)
        hops = self.graph.distance(lost.zone, found.zone)
        context = context_score(affinity, hops, lost.occurred, found.occurred)
        image = self.scorer.score(lost.images, found.images)
        total = None
        if context is not None and (retrieval or affinity > 0):
            total = self.strategy.score(
                text, image, context, lost.public_text, found.public_text
            )
        return image, context, total

    def evaluate(self) -> Result:
        vectors = {k: self.text.vector(f.counts) for k, f in self.found.items()}
        rows = []
        scores = {}
        for p in self.pairs:
            key = p["pairId"]
            lost = self.lost[key]
            base = self.text.vector(lost.counts)
            text = compare(base, vectors[key])
            rows.append(Row(p, text, *self._score(lost, self.found[key], text, False)))
            if p["label"]:
                scores[key] = {
                    k: self._score(lost, found, compare(base, vectors[k]), True)[2]
                    for k, found in self.found.items()
                }
        return Result(rows, scores)

    def measure(self) -> list[int]:
        """One warm-up and 21 batches. Rebuild TF-IDF vectors, as in the service."""
        samples = []
        candidates = list(self.found.values())
        queries = [self.lost[p["pairId"]] for p in self.pairs if p["label"]]
        for i in range(-1, 21):
            lost = queries[i % len(queries)]
            batch = [candidates[(j + i) % len(candidates)] for j in range(200)]
            start = perf_counter_ns()
            fold = lru_cache(maxsize=4096)(normalize_vietnamese_ascii)
            base = self.text.vector(lost.counts, fold)
            for found in batch:
                text = compare(base, self.text.vector(found.counts, fold))
                self._score(lost, found, text, False)
            elapsed = perf_counter_ns() - start
            if i >= 0:
                samples.append(elapsed)
        return samples
