import pytest

from evaluation import validation
from evaluation.evaluate_matching import main


@pytest.mark.parametrize(
    ("a", "b", "penalty"),
    [
        ("ốp xanh rêu", "ốp silicon màu xanh", 0),
        ("xanh dương", "xanh lá", 0.20),
        ("xanh", "xanh duong", 0),
        ("xám", "bac", 0),
        ("tím trắng", "đen trắng", 0),
        ("đỏ", "không rõ màu", 0),
        ("Tai nghe AirPods trắng", "SONY đen", 0.2),
        ("iPhone", "Apple", 0),
        ("Dell", "Asus", 0.2),
        ("CASIO", "dây vải", 0),
        ("Lock&Lock", "Samsung", 0.2),
        ("Honda Yamaha", "Yamaha", 0),
        ("hình trái tim màu đỏ", "màu tím", 0.2),
        ("đồ điện", "đen", 0),
    ],
)
def test_attributes_after_gate(a, b, penalty):
    from app.modules.matching.ports import MatchingScorerV10, MatchingScorerV11

    for text, image, context in ((1, 1, 1), (0.14, 0.39, 1), (0, None, 0.1)):
        base = MatchingScorerV10().score(text, image, context, a, b)
        assert MatchingScorerV11().score(text, image, context, a, b) == pytest.approx(
            max(0, base - penalty)
        )


def test_extended_terms():
    from app.modules.matching.ports import MatchingScorerV11

    model = MatchingScorerV11().text_model([])

    def counts(value):
        return model.extract_term_counts(value, None, None, None)

    assert counts("máy tính xách tay") == counts("laptop")
    assert counts("thẻ sinh viên") == counts("thẻ SV")


def test_cv_each_index_once_and_equal_positive_counts():
    from evaluation.maintenance import choose_threshold, folds

    parts = folds([1] * 20 + [0] * 28)
    assert parts == folds([1] * 20 + [0] * 28)
    assert sorted(k for part in parts for k in part) == list(range(48))
    assert all(
        len(part) in {9, 10} and sum(i < 20 for i in part) == 4 for part in parts
    )
    assert choose_threshold([(1, 0.7), (1, 0.4), (0, 0.45), (0, 0.45)]) == 0.5


def test_compare_replay_and_drift(tmp_path):
    output = tmp_path / "new.md"
    args = [
        "--holdout",
        str(validation.DATASET.with_name("pairs_cr01_holdout.json")),
        "--compare-scorers",
        "lightweight_v10,lightweight_v11",
        "--cv-folds",
        "5",
        "--output",
        str(output),
    ]
    assert main(args) == 0
    assert main(args + ["--check"]) == 0
    output.write_text("changed", encoding="utf8")
    assert main(args + ["--check"]) == 1
    assert output.read_text("utf8") == "changed"
    assert (
        main(
            args[:-2]
            + [
                "--output",
                str(validation.DATASET.parents[3] / "docs/evaluation/report-v1.0.md"),
            ]
        )
        == 1
    )
