import pytest

from app.modules.reports.ports import VisionAttributes


def test_no_provider_reports_only_baselines_and_theoretical_sensitivity():
    from evaluation.vision import evaluate

    rows = evaluate()
    assert [(r["total"], r["eligible"], r["applied"]) for r in rows] == [
        (36, 11, 0)
    ] * 2 + [(12, 6, 0)] * 2
    assert [r["baseline"]["fp"] for r in rows] == [11, 8, 6, 2]
    assert [r["baseline"]["tp"] for r in rows] == [13, 13, 6, 6]
    assert all(r["hybrid"] is None and r["delta_pp"] is None for r in rows)
    assert [r["threshold_sensitive"] for r in rows] == [["P-07"], ["P-07"], [], []]


def test_frozen_images_only_once_no_labels_and_replay(tmp_path):
    from evaluation.vision import evaluate

    class Fixture:
        remaining = 48

        def __init__(self):
            self.photos = []

        def analyze(self, photo):
            assert isinstance(photo, bytes) and photo.startswith(b"RIFF")
            self.photos.append(photo)
            return VisionAttributes("bottle", "blue", "plastic", "plain")

    adapter = Fixture()
    path = tmp_path / "cache.json"
    rows = evaluate(adapter, path, pause=lambda _: None)
    assert len(adapter.photos) == len(set(adapter.photos)) == 26
    assert [r["described"] for r in rows] == [11, 11, 6, 6]
    # EN-05 has two images but is excluded by the time gate before classification.
    assert [r["applied"] for r in rows] == [10, 10, 6, 6]
    assert rows[0]["hybrid"]["tp"] == 14
    assert rows[0]["delta_pp"]["accuracy"] == pytest.approx(100 / 36)
    assert rows[3]["delta_pp"]["f1"] == 0
    assert evaluate(None, path) == rows


def test_halt_early_and_retain_all_samples(tmp_path):
    from evaluation.vision import evaluate

    class Interrupted:
        remaining = 1

        def analyze(self, photo):
            self.remaining -= 1

    api = Interrupted()
    result = evaluate(api, tmp_path / "local.json", pause=lambda _: None)
    assert api.remaining == 0
    assert [row["total"] for row in result] == [36, 36, 12, 12]
    assert all(row["applied"] == 0 for row in result)


def test_no_network_before_both_integrity_checks(monkeypatch):
    from evaluation import validation, vision

    monkeypatch.setattr(validation, "HOLDOUT_SHA", "not-the-holdout")
    with pytest.raises(ValueError):
        vision.evaluate(object())
