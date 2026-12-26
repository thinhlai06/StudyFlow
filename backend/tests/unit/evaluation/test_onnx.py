import logging
import os
import sys
import tomllib
from hashlib import sha256
from pathlib import Path
from types import SimpleNamespace

import numpy as np
import pytest
from PIL import Image

from app import composition_root
from app.modules.matching import ports
from evaluation import evaluate_matching as cli

ROOT = Path(__file__).resolve().parents[4]
COMPARE = ["--compare-scorers", "lightweight_v10,onnx_v10", "--threshold", "0.55"]
ORIGINAL = "b9cc6c29a592b927c16810a684941efb565b4fa9efb988bdccdf86db13650534"


def test_production_image_excludes_weights_and_runtime():
    project = tomllib.loads((ROOT / "backend/pyproject.toml").read_text())["project"]
    assert not any(dep.startswith("onnx") for dep in project["dependencies"])
    assert any(
        dep.startswith("onnxruntime")
        for dep in project["optional-dependencies"]["eval-onnx"]
    )
    assert "**/*.onnx" in (ROOT / ".dockerignore").read_text().splitlines()
    assert 'assert not any(Path("/srv").rglob("*.onnx"))' in (
        ROOT / ".github/workflows/ci.yml"
    ).read_text("utf8")


class Session:
    vector = (3, 4)

    def run(self, names, inputs):
        (tensor,) = inputs.values()
        assert tensor.dtype == np.float32 and tensor.shape == (1, 3, 224, 224)
        np.testing.assert_allclose(
            tensor[0, :, 0, 0],
            (np.array([1, 128 / 255, 0]) - [0.485, 0.456, 0.406])
            / [0.229, 0.224, 0.225],
            rtol=1e-6,
        )
        return [np.array([self.vector], dtype=np.float32)]


def test_embedding_and_color_mixture():
    session = Session()
    scorer = ports.OnnxImageScorer(session, "image")
    image = Image.new("RGBA", (31, 12), (255, 128, 0, 255))
    a = scorer.extract_features(image)
    np.testing.assert_allclose(a.embedding, [0.6, 0.8])
    assert scorer.score([a], [a]) == pytest.approx(1)
    session.vector = [-3, -4]
    b = scorer.extract_features(image)
    assert scorer.score([a], [b]) == pytest.approx(0.30)
    assert scorer.score([a], [a, b, b]) == pytest.approx(0.75 + 0.25 * 0.65)
    assert scorer.score([a], []) is None
    for bad in ([0, 0], [np.nan, 1]):
        session.vector = bad
        with pytest.raises(ValueError):
            scorer.extract_features(image)


@pytest.mark.parametrize("reason", ["ONNX_MODEL_PATH", "onnxruntime", "production"])
def test_fallback(tmp_path, monkeypatch, caplog, reason):
    path = tmp_path / "private.onnx"
    if reason != "ONNX_MODEL_PATH":
        path.touch()
    monkeypatch.setitem(sys.modules, "onnxruntime", None)
    settings = SimpleNamespace(
        match_image_strategy="onnx",
        onnx_model_path=path,
        app_env="production" if reason == "production" else "local",
    )
    with caplog.at_level(logging.WARNING):
        scorer = composition_root.build_image_scorer(settings)
    assert isinstance(scorer, ports.LightweightImageScorer)
    assert any(
        r.levelno == logging.WARNING and reason in r.message for r in caplog.records
    )
    assert str(path) not in caplog.text


def test_no_false_comparison_or_partial_report(tmp_path, monkeypatch):
    path = tmp_path / "report.md"
    path.write_bytes(b"prior data")
    monkeypatch.delenv("ONNX_MODEL_PATH", raising=False)
    assert cli.main([*COMPARE, "--output", str(path)]) == 1
    assert path.read_bytes() == b"prior data"


def test_check_rejects_modified_appendix(tmp_path):
    path = tmp_path / "edited.md"
    path.write_bytes(cli.REPORT.read_bytes() + b"\n## US-20\nchanged\n")
    assert cli.main(["--check", "--output", str(path)]) == 1


@pytest.mark.onnx
@pytest.mark.skipif(not os.getenv("ONNX_MODEL_PATH"), reason="Requires optional model")
def test_compare_real_features(tmp_path):
    settings = SimpleNamespace(
        match_image_strategy="onnx",
        onnx_model_path=Path(os.environ["ONNX_MODEL_PATH"]),
        app_env="local",
    )
    assert isinstance(
        composition_root.build_image_scorer(settings), ports.OnnxImageScorer
    )
    reports = []
    for i in range(2):
        path = tmp_path / f"report-{i}.md"
        assert cli.main([*COMPARE, "--output", str(path)]) == 0
        original, marker, extra = path.read_bytes().partition(b"\n## US-20")
        assert marker and sha256(original).hexdigest() == ORIGINAL
        assert b"Recall@5" in extra and b"ms/" in extra and b"RSS" in extra
        metrics = [
            r.split(b"|")[1:6]
            for r in extra.splitlines()
            if r.startswith((b"| lightweight_v10 ", b"| onnx_v10 "))
        ]
        assert len(metrics) == 2
        assert metrics[0][1:] == [b" 0.5417 ", b" 0.9286 ", b" 0.6842 ", b" 1.0000 "]
        assert b"1.0000" in metrics[1][-1]
        reports.append(metrics)
    assert reports[0] == reports[1]
