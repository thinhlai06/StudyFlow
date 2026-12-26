import re
from collections import Counter
from itertools import pairwise
from math import log, sqrt

from app.modules.platform.ports import normalize_vietnamese_ascii as ascii_text
from app.modules.platform.ports import tokenize_vietnamese

_STOP = {
    "mất",
    "mat",
    "nhặt",
    "nhat",
    "được",
    "duoc",
    "rơi",
    "roi",
    "tìm",
    "tim",
    "bị",
    "bi",
    "báo",
    "bao",
    "đánh",
    "danh",
}
_ALIAS = {"bóp": "ví", "bop": "vi", "mssv": "thẻsv", "balô": "balo"}


_EXTENDED = {
    "máy tính xách tay": "laptop",
    "may tinh xach tay": "laptop",
    "thẻ sinh viên": "thẻ sv",
    "the sinh vien": "the sv",
    "đtdđ": "điện thoại",
    "dtdd": "dien thoai",
    "headphone": "tai nghe",
    "headphones": "tai nghe",
    "căn tin": "căng tin",
    "can tin": "cang tin",
    "ktx": "ký túc xá",
}
_PHRASES = re.compile(r"\b(?:" + "|".join(_EXTENDED) + r")\b")


def terms(value, extended=False):
    tokens = tokenize_vietnamese(value)
    if extended:
        tokens = _PHRASES.sub(lambda m: _EXTENDED[m[0]], " ".join(tokens)).split()
    words = []
    for word in tokens:
        if word in _STOP:
            continue
        if words and (words[-1], word) in {
            ("thẻ", "sv"),
            ("the", "sv"),
            ("ba", "lô"),
            ("ba", "lo"),
        }:
            first = words.pop()
            word = first + "sv" if word == "sv" else "balo"
        words.append(_ALIAS.get(word, word))
    yield from words
    for a, b in pairwise(words):
        yield a + " " + b
    joined = " ".join(words)
    for i in range(len(joined) - 2):
        yield "tri:" + joined[i : i + 3]


def folded(counts, fold=ascii_text):
    result = Counter()
    for k, n in counts.items():
        result[fold(k)] += n
    return result


class TextFeatures:
    def __init__(self, documents, *, extended=False):
        self.extended = extended
        exact, plain = Counter(), Counter()
        for title, description in documents:
            counts = self.extract_term_counts(title, description, None, None)
            exact.update(counts.keys())
            plain.update(folded(counts).keys())
        self.default = 1 + log(len(documents) + 1)
        self.idfs = [
            {t: self.default - log(n + 1) for t, n in freq.items()}
            for freq in (exact, plain)
        ]

    def extract_term_counts(
        self, title, public_description, masked_identifier, zone_name
    ):
        counts = Counter(terms(title, self.extended))
        counts.update(counts.copy())
        for value in (public_description, masked_identifier, zone_name):
            if value:
                counts.update(terms(value, self.extended))
        if len(counts) > 2000:
            return dict(
                sorted(counts.items(), key=lambda pair: (-pair[1], pair[0]))[:2000]
            )
        return dict(counts)

    def vector(self, counts, fold=ascii_text):
        def normalize(values, idf):
            weighted = {k: v * idf.get(k, self.default) for k, v in values.items()}
            norm = sqrt(sum(x * x for x in weighted.values())) or 1
            return {k: v / norm for k, v in weighted.items()}

        return normalize(counts, self.idfs[0]), normalize(
            folded(counts, fold), self.idfs[1]
        )

    def similarity(self, left, right):
        return compare(self.vector(left), self.vector(right))


def compare(left, right):
    def dot(a, b):
        return sum(v * b.get(k, 0) for k, v in a.items())

    return min(1.0, max(dot(left[0], right[0]), 0.95 * dot(left[1], right[1])))
