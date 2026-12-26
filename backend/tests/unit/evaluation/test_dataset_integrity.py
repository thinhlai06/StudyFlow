import json
import re
import shutil
from collections import Counter
from hashlib import sha256
from pathlib import Path

import pytest
from PIL import Image

from evaluation import benchmark
from evaluation import evaluate_matching as cli
from evaluation.validation import CORPUS, DATASET, load_dataset

REPORT = Path(__file__).resolve().parents[4] / "docs/evaluation/report-v1.0.md"


def test_frozen_pairs_and_sources():
    pairs, corpus = load_dataset(DATASET, CORPUS)
    assert len(pairs) == 36 and 80 <= len(corpus) <= 100
    assert Counter(p["difficulty"] for p in pairs) == {
        "positive": 14,
        "hard_negative": 12,
        "easy_negative": 10,
    }
    assert sum(p["hasImagesBothSides"] for p in pairs) == 24
    assert len({p["found"]["title"] for p in pairs}) == 36
    sources = REPORT.with_name("labelled-pairs-schema.md").read_text("utf8")
    assert (
        sha256(sources.split("## 4.")[1].encode()).hexdigest()
        == "1a8b8d499169dd87f16ddeb92e0bb82d8cc67247491108e2c3911c6b5e3583ec"
    )
    assert (
        cli.validation.fingerprint(DATASET, CORPUS)
        == "2831879e3047e693f1d1a7c8b76b6e3cdc720be3aacc214581afe9cce93f4b70"
    )
    target_images = {
        i
        for p in pairs
        if p["label"]
        for k in ("lost", "found")
        for i in p[k]["imagePaths"]
    }
    assert len(target_images) == 14
    assert all(
        target_images.isdisjoint(p["found"]["imagePaths"])
        for p in pairs
        if not p["label"]
    )
    images = list((DATASET.parent / "images").glob("*.webp"))
    assert len(images) == 24
    for path in images:
        assert path.name in sources and path.stat().st_size < 80000
        with Image.open(path) as im:
            assert im.format == "WEBP" and not im.getexif()
    assert (
        sum(
            p["difficulty"] == "hard_negative"
            and all(
                p[k]["imagePaths"] and p[k]["imagePaths"][0].startswith("images/oct_")
                for k in ("lost", "found")
            )
            for p in pairs
        )
        >= 6
    )


@pytest.mark.parametrize(
    "key,value",
    [
        ("privateProofNote", "hidden"),
        ("secret_verification_note", "hidden"),
        ("notes", "0901234567"),
        ("imagePaths", ["../secret.webp"]),
        ("imagePaths", ["/outside.webp"]),
        ("title", "Số 0901234567"),
        ("imagePaths", ["images/../outside.webp"]),
        ("publicDescription", "Mã 12345678"),
        ("imagePaths", ["C:/absolute.webp"]),
        ("secretVerificationNote", "secret"),
        ("private_proof_note", "secret"),
        ("imagePaths", []),
        ("zoneCode", "INVALID"),
        ("occurredAt", "2026-01-01"),
    ],
)
def test_rejects_contaminated_data(tmp_path, key, value):
    root = json.loads(DATASET.read_text("utf8"))
    root["pairs"][0]["lost"][key] = value
    with pytest.raises(ValueError):
        cli.validation.validate_pairs(root)


def test_metrics_gate_ranking_and_zero_denominators():
    result = benchmark.metrics(
        [(1, 0.55), (1, 0.8), (1, 0.52), (0, 0.72), (0, None), (0, 0.1)], 0.55
    )
    assert (result.tp, result.fp, result.fn, result.tn) == (2, 1, 1, 2)
    assert (result.precision, result.recall, result.f1) == pytest.approx(
        (2 / 3, 2 / 3, 2 / 3)
    )
    assert benchmark.metrics([(0, None)], 0).f1 == 0
    assert benchmark.ranking([1, 5, 6, None]) == pytest.approx(
        (0.5, (1 + 0.2 + 1 / 6) / 4)
    )
    scores = {"B": 0.20, "A": 0.20, "C": None}
    assert benchmark.rank(scores, "B") == 2 and benchmark.rank(scores, "C") is None
    assert benchmark.percentile(list(range(21, 0, -1)), 0.95) == 20


def test_exif_and_oversized_images_fail_before_scoring(tmp_path):
    path = tmp_path / "bad.webp"
    exif = Image.Exif()
    exif[270] = "metadata"
    Image.new("RGB", (32, 32)).save(path, exif=exif)
    with pytest.raises(ValueError, match="EXIF"):
        cli.validation.check_image(path)
    path.write_bytes(b"x" * 100001)
    with pytest.raises(ValueError, match="100"):
        cli.validation.check_image(path)


def test_corpus_excludes_cases_and_private_fields(tmp_path):
    for addition in (
        {"secretVerificationNote": "secret"},
        {"publicDescription": "0123456789"},
        {
            "title": "Mất ba lô hình cún màu xám",
            "publicDescription": "Quai xanh, mặt chó thè lưỡi hồng, quên cạnh cửa sổ",
        },
    ):
        data = json.loads(CORPUS.read_bytes())
        data["documents"][0].update(addition)
        temp = tmp_path / "corpus.json"
        temp.write_text(json.dumps(data), "utf8")
        with pytest.raises(ValueError):
            load_dataset(DATASET, temp)


def test_frozen_data_rejects_even_valid_relabelling(tmp_path):
    shutil.copytree(DATASET.parent, tmp_path / "data")
    path = tmp_path / "data" / DATASET.name
    path.write_text(path.read_text("utf8").replace("Cùng ba lô", "Cùng túi"), "utf8")
    assert cli.main(["--check", "--dataset", str(path)]) != 0


def test_ranking_scores_all_candidates_and_only_gates_by_time():
    pairs, corpus = load_dataset(DATASET, CORPUS)
    engine = benchmark.Engine(pairs, corpus, DATASET.parent)
    result = engine.evaluate()
    assert len(result.rows) == 36
    assert len(result.scores) == 14 and all(
        len(m) == 36 for m in result.scores.values()
    )
    assert all(
        row.pair["hasImagesBothSides"] == (row.image is not None)
        for row in result.rows
        if row.total is not None
    )
    # A bag and a card have zero affinity, but the card remains in retrieval.
    assert result.scores["P-01"]["P-09"] is not None
    assert result.scores["P-01"]["EN-05"] is not None
    assert result.scores["P-07"]["EN-05"] is None
    found = pairs[8]["found"]
    found["occurredAt"] = "2026-11-18T02:00:00Z"
    boundary = benchmark.Engine(pairs, corpus, DATASET.parent).evaluate()
    assert boundary.scores["P-01"]["P-09"] is not None
    assert boundary.scores["P-02"]["P-09"] is None
    assert all(
        row.total is None
        for row in result.rows
        if row.pair["pairId"] in {"EN-05", "EN-06", "EN-08", "EN-09", "EN-10"}
    )


def test_check_is_read_only_and_rejects_wrong_report(tmp_path, capsys):
    output = tmp_path / "copy.md"
    expected = REPORT.read_bytes()
    output.write_bytes(expected)
    args = ["--check", "--output", str(output)]
    before = output.stat().st_mtime_ns
    assert cli.main(args) == 0 and output.stat().st_mtime_ns == before
    changed = expected.replace(b"0.55", b"0.51", 1)
    output.write_bytes(changed)
    assert cli.main(args) != 0 and output.read_bytes() == changed
    diagnostic = capsys.readouterr().err
    assert "line 3" in diagnostic and "0.51" not in diagnostic
    assert sha256(REPORT.read_bytes()).hexdigest() == sha256(expected).hexdigest()
    assert (
        sha256(expected).hexdigest()
        == "e3eafb359d74365e63c2c4397371acc6a19f94cac91ab97002a7e8640673cf93"
    )
    # US-20 appends a section. Keep the exact original US-19 bytes pinned as well.
    assert (
        sha256(expected.partition(b"\n## US-20")[0]).hexdigest()
        == "b9cc6c29a592b927c16810a684941efb565b4fa9efb988bdccdf86db13650534"
    )
    assert len(re.findall(rb"(?m)^\| 0\.\d\d \|", expected)) == 9
    tampered = re.sub(rb'"peak_bytes":\s*\d+', b'"peak_bytes": 1', expected)
    assert tampered != expected
    output.write_bytes(tampered)
    assert cli.main(args) != 0 and output.read_bytes() == tampered
    # One nanosecond does not change any rounded percentile.
    adjusted = expected.replace(b"39764700", b"39764701", 1)
    assert adjusted != expected
    output.write_bytes(adjusted)
    assert cli.main(args) != 0 and output.read_bytes() == adjusted
