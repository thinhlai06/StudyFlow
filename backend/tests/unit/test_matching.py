from datetime import UTC, datetime, timedelta
from io import BytesIO
from math import exp, sqrt

import numpy as np
import pytest
from PIL import Image

from app.modules.reports.ports import ImageFeatureVector


def features(image):
    from app.modules.matching.domain.images import LightweightImageFeatureAdapter

    out = BytesIO()
    image.save(out, "WEBP", lossless=True)
    with Image.open(BytesIO(out.getvalue())) as decoded:
        return LightweightImageFeatureAdapter().extract_features(decoded)


def test_solid_and_vertical_edge_hash_median_ties_and_orientation():
    flat = Image.new("RGB", (32, 32), "white")
    # A constant has only DC. A left step also has positive x frequencies 1 and 5.
    white = features(flat)
    assert white.phash_hex == "8000000000000000"
    assert white.edge_orientation_32 == [0] * 32
    assert features(Image.new("RGB", (32, 32))).phash_hex == "0000000000000000"
    flat.paste("black", (16, 0, 32, 32))
    edge = features(flat)
    assert edge.phash_hex == "c400000000000000"
    assert (
        features(flat.transpose(Image.Transpose.TRANSPOSE)).phash_hex
        == "8080000000800000"
    )
    assert np.linalg.norm(edge.edge_orientation_32) == pytest.approx(1)
    assert edge.edge_orientation_32 == pytest.approx(([0.5] + [0] * 7) * 4)


def test_diagonal_edges_keep_their_bin_across_cpu_rounding(monkeypatch):
    # At exactly 45 degrees some NumPy builds return the preceding float.
    original = np.arctan2

    def rounded_down(y, x):
        angle = original(y, x)
        tie = (x == y) & (x > 0)
        angle[tie] = np.nextafter(angle[tie], -np.inf, dtype=angle.dtype)
        return angle

    monkeypatch.setattr(np, "arctan2", rounded_down)
    y, x = np.indices((100, 100))
    ramp = Image.fromarray((x + y).astype(np.uint8)).convert("RGB")
    # Border replication produces off-diagonal gradients near the frame.
    bins = np.array(features(ramp).edge_orientation_32).reshape(4, 8)
    assert np.all(bins[:, 2] > 0.49)
    assert np.all(bins[:, 1] < 0.02)


def test_center_and_full_histograms_are_normalized_separately():
    image = Image.new("RGB", (100, 100), "blue")
    image.paste("red", (20, 20, 80, 80))
    v = features(image)
    assert len(v.hsv_histogram) == 128
    assert sum(v.hsv_histogram) == pytest.approx(1)
    assert v.hsv_histogram[15] == pytest.approx(0.65 + 0.35 * 0.36)


def test_text_views_and_public_terms():
    from app.modules.matching.domain.terms import TextFeatures

    model = TextFeatures([("đồng hồ", "dây nâu"), ("bóp da", "dây nâu")])

    def encode(title, desc=""):
        return model.extract_term_counts(title, desc, None, None)

    a = encode("Mất đồng hồ")
    assert a["đồng hồ"] == 2 and a["tri:đồn"] == 2 and "mất" not in a
    assert model.similarity(a, encode("Nhat duoc dong ho")) == pytest.approx(0.95)
    assert model.similarity(encode("ví"), encode("bóp")) == pytest.approx(1)
    assert model.similarity(encode("thẻ sv"), encode("mssv")) == pytest.approx(1)
    assert model.similarity({}, {}) == 0
    assert encode("Dây", "dây")["dây"] == 3
    assert len(encode(" ".join(str(i) for i in range(3000)))) == 2000
    assert model.similarity({"a": 1, "b": 1}, {"a": 1}) == pytest.approx(1 / sqrt(2))
    assert model.similarity({"dây": 1, "b": 1}, {"b": 1}) > 1 / sqrt(2)


def test_image_intersection_cosine_hamming_and_top_two():
    from app.modules.matching.domain.scorer import image_score

    def vec(index, phash):
        return ImageFeatureVector(
            [float(i == index) for i in range(128)],
            [float(i == index) for i in range(32)],
            phash,
        )

    a = vec(0, "0" * 16)
    b = vec(1, "f" * 16)
    c = vec(0, "f" * 4 + "0" * 12)
    partial = 0.9 + 0.1 * (0.75 - 0.55) / 0.45
    assert image_score([a], [a]) == pytest.approx(1)
    assert image_score([a], [b]) == 0
    assert image_score([a], [c]) == pytest.approx(partial)
    assert image_score([a], [a, b, c]) == pytest.approx(0.75 + 0.25 * (1 + partial) / 2)
    assert image_score([a], []) is None


def test_asymmetric_delta_is_elapsed_time_and_zone_distance():
    from app.modules.matching.domain.scorer import context_score

    lost = datetime.fromisoformat("2026-01-01T23:00:00+07:00")
    found = datetime(2026, 1, 1, 18, tzinfo=UTC)
    assert context_score(1, 0, lost, found) == pytest.approx(
        0.75 + 0.25 * exp(-2 / 168)
    )
    assert context_score(1, None, found, lost) == pytest.approx(
        0.6 + 0.25 * 0.65 * exp(-2 / 72)
    )
    for hops, score in enumerate([1, 0.6, 0.3, 0.15, 0.15]):
        assert context_score(0.5, hops, lost, lost) == pytest.approx(
            0.225 + 0.3 * score + 0.25
        )
    boundary = lost - timedelta(days=14)
    assert context_score(1, 1, lost, boundary) == pytest.approx(
        0.63 + 0.25 * 0.65 * exp(-14 / 3)
    )
    assert context_score(1, 1, lost, boundary - timedelta(microseconds=1)) is None


def test_dynamic_weights_gate_and_display_boundaries():
    from app.modules.matching.domain.scorer import band, tier, total_score

    assert total_score(0.8, None, 0.5) == pytest.approx(0.71)
    assert total_score(0.8, 0, 0.5) == pytest.approx(0.525)
    assert total_score(0.149, 0.399, 1) <= 0.45
    assert total_score(0.149, None, 1) <= 0.45
    assert total_score(0.149, 0.9, 1) == pytest.approx(0.5495)
    assert [tier(x) for x in [0.549, 0.55, 0.649, 0.65, 0.799, 0.8]] == [
        None,
        "POSSIBLE",
        "POSSIBLE",
        "MEDIUM",
        "MEDIUM",
        "HIGH",
    ]
    assert [band(x) for x in [0, 0.65, 0.74, 0.75, 1]] == [0, 70, 70, 80, 100]
