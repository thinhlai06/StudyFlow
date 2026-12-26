from decimal import ROUND_HALF_UP, Decimal
from math import exp, sqrt, sumprod

from app.modules.reports.ports import ImageFeatureVector

from .images import LightweightImageFeatureAdapter

THRESHOLD = 0.55
VERSION = "v1.0"


def pair(a: ImageFeatureVector, b: ImageFeatureVector) -> float:
    hsv = sum(map(min, a.hsv_histogram, b.hsv_histogram))
    u, v = a.edge_orientation_32, b.edge_orientation_32
    length = sqrt(sumprod(u, u) * sumprod(v, v))
    edge = sumprod(u, v) / length if length else 0
    hamming = (int(a.phash_hex, 16) ^ int(b.phash_hex, 16)).bit_count()
    calibrated = max(0.0, (1 - hamming / 64 - 0.55) / 0.45)
    return min(1.0, 0.55 * hsv + 0.35 * edge + 0.10 * calibrated)


def image_score(left, right, similarity=pair):
    best = sorted((similarity(a, b) for a in left for b in right), reverse=True)[:2]
    return 0.75 * best[0] + 0.25 * sum(best) / len(best) if best else None


class LightweightImageScorer(LightweightImageFeatureAdapter):
    def score(self, left, right):
        return image_score(left, right)


def context_score(affinity, hops, lost, found):
    days = (found - lost).total_seconds() / 86400
    if days < -14:
        return None
    location = 0.5 if hops is None else (1.0, 0.6, 0.3, 0.15)[min(3, hops)]
    time = exp(-days / 7) if days >= 0 else 0.65 * exp(days / 3)
    return 0.45 * affinity + 0.30 * location + 0.25 * time


def total_score(text, image, context):
    score = (
        0.7 * text + 0.3 * context
        if image is None
        else 0.5 * text + 0.25 * image + 0.25 * context
    )
    if text < 0.15 and (image is None or image < 0.4):
        return min(0.45, score)
    return score


def tier(value):
    if value < THRESHOLD:
        return None
    return "HIGH" if value >= 0.8 else "MEDIUM" if value >= 0.65 else "POSSIBLE"


def band(value):
    if value is None:
        return None
    return int(
        Decimal(str(value)).quantize(Decimal(".1"), rounding=ROUND_HALF_UP) * 100
    )
