import re
from decimal import ROUND_HALF_UP, Decimal
from math import exp, sqrt, sumprod
from typing import Protocol

from app.modules.platform.ports import normalize_vietnamese_ascii, tokenize_vietnamese
from app.modules.reports.ports import ImageFeatureVector

from .images import LightweightImageFeatureAdapter
from .terms import TextFeatures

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


def vision_similarity(a, b):
    if a is None or b is None:
        return None
    known = []
    for name, weight in (("kind", 4), ("color", 3), ("material", 2), ("pattern", 1)):
        x, y = getattr(a, name), getattr(b, name)
        if "unknown" not in (x, y):
            known.append((weight, x == y))
    if len(known) < 2:
        return None
    return sum(w for w, same in known if same) / sum(w for w, _ in known)


def vision_pair(a: ImageFeatureVector, b: ImageFeatureVector) -> float:
    local = pair(a, b)
    semantic = vision_similarity(a.vision, b.vision)
    return local if semantic is None else (local + semantic) / 2


class VisionImageScorer(LightweightImageScorer):
    def score(self, left, right):
        return image_score(left, right, vision_pair)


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


class IMatchScorer(Protocol):
    version: str

    def text_model(self, documents) -> TextFeatures: ...
    def score(
        self, text: float, image: float | None, context: float, left: str, right: str
    ) -> float: ...


class MatchingScorerV10:
    version = VERSION

    def text_model(self, documents):
        return TextFeatures(documents)

    def score(self, text, image, context, left, right):
        return total_score(text, image, context)


_BRANDS = {
    "apple",
    "samsung",
    "sony",
    "dell",
    "asus",
    "casio",
    "honda",
    "yamaha",
    "locklock",
}
_COLORS = {
    "đỏ": "red",
    "đen": "black",
    "trắng": "white",
    "vàng": "yellow",
    "cam": "orange",
    "hồng": "pink",
    "tím": "purple",
    "nâu": "brown",
    "xám": "grey",
    "bạc": "grey",
    "ghi": "grey",
    "rêu": "green",
}
_PLAIN = {normalize_vietnamese_ascii(k): v for k, v in _COLORS.items()}


def attributes(value: str):
    words = tokenize_vietnamese(value)
    plain = [normalize_vietnamese_ascii(word) for word in words]
    colors, brands = set(), set()
    for i, word in enumerate(plain):
        previous = plain[i - 1] if i else ""
        following = plain[i + 1] if i + 1 < len(plain) else ""
        if word in _BRANDS:
            brands.add(word)
        elif word in {"iphone", "airpods", "airpod"}:
            brands.add("apple")
        elif word == following == "lock":
            brands.add("locklock")
        if word == "xanh":
            if following in {"duong", "bien", "da", "navy"}:
                colors.add("blue")
            elif following in {"la", "reu", "luc", "ngoc", "bac"}:
                colors.add("green")
            else:
                colors.update(("blue", "green"))
        elif word == "bac" and previous == "xanh" and following == "ha":
            continue
        elif words[i] in _COLORS:
            colors.add(_COLORS[words[i]])
        elif words[i] == word and word in _PLAIN:
            # Avoid interpreting Vietnamese homographs like "trái tim" as purple.
            if word in {"tim", "do", "ghi"} and previous != "mau":
                continue
            colors.add(_PLAIN[word])
    return colors, brands


class MatchingScorerV11:
    version = "v1.1"

    def text_model(self, documents):
        return TextFeatures(documents, extended=True)

    def score(self, text, image, context, left, right):
        base = total_score(text, image, context)
        colors, brands = attributes(left)
        other_colors, other_brands = attributes(right)
        if brands and other_brands and brands.isdisjoint(other_brands):
            return self._conflict(base, left, right, brand=True)
        if colors and other_colors and colors.isdisjoint(other_colors):
            return self._conflict(base, left, right, brand=False)
        return base

    def _conflict(self, base, left, right, *, brand):
        return max(0.0, base - 0.20)


_UNCERTAIN = re.compile(
    r"\b(?:co the|co le|hinh nhu|khong (?:ro|chac|phai|nho|biet)|"
    r"khong dung|khong co mau|hoac|hay la|uoc chung)\b"
)
_AMBIGUOUS_COLOR = re.compile(
    r"\b(?:ghi (?:chu|am|chep|hinh)|cam (?:ket|tay|sac|ung)|qua cam|"
    r"den (?:truong|lop|thu vien)|bac (?:ha|lieu))\b"
)


def _uncertain(value: str, *, brand: bool) -> bool:
    words = tokenize_vietnamese(value)
    plain = normalize_vietnamese_ascii(" ".join(words))
    if "?" in value or _UNCERTAIN.search(plain):
        return True
    if brand:
        return False
    if _AMBIGUOUS_COLOR.search(plain):
        return True
    # Unaccented 'den' may mean lamp or arrive, 'bac' may be a direction.
    unambiguous = [
        word
        for i, word in enumerate(words)
        if word not in {"den", "bac", "ghi"} or (i and words[i - 1] in {"màu", "mau"})
    ]
    return len(unambiguous) != len(words) and not attributes(" ".join(unambiguous))[0]


class MatchingScorerV12(MatchingScorerV11):
    version = "v1.2"

    def _conflict(self, base, left, right, *, brand):
        adjusted = super()._conflict(base, left, right, brand=brand)
        if adjusted <= 0.45 or any(
            _uncertain(value, brand=brand) for value in (left, right)
        ):
            return adjusted
        return min(0.45, adjusted)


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
