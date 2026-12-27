from pathlib import Path

import pytest


@pytest.mark.parametrize(
    ("left", "right", "block"),
    [
        ("Bình màu tím", "bình màu cam", True),
        ("Tai nghe Sony", "tai nghe AirPods", True),
        ("den mau xanh duong", "đèn xanh lá", True),
        ("xanh", "màu xanh rêu", False),
        ("xám", "bạc", False),
        ("trắng đen", "đỏ trắng", False),
        ("bình đỏ", "bình nước", False),
        ("Apple", "iPhone", False),
        ("màu đỏ", "có thể màu xanh", False),
        ("Sony", "không phải Samsung", False),
        ("sổ ghi chú", "sổ đỏ", False),
        ("giấy cam kết", "giấy trắng", False),
        ("den thu vien", "màu trắng", False),
        ("mau den", "mau trang", True),
    ],
)
def test_v12_preserves_uncertain_and_compatible_descriptions(left, right, block):
    from app.modules.matching.ports import MatchingScorerV11, MatchingScorerV12

    old = MatchingScorerV11()
    new = MatchingScorerV12()
    for a, b in ((left, right), (right, left)):
        for image in (1, None):
            before = old.score(1, image, 1, a, b)
            assert before >= 0.55
            assert new.score(1, image, 1, a, b) == (0.45 if block else before)
            if block:
                assert new.score(0.56, None, 1, a, b) == 0.45
            assert new.score(0.1, None, 0.1, a, b) == old.score(0.1, None, 0.1, a, b)


def test_v12_reproduces_report_and_checks_both_cohorts():
    from evaluation.conflicts import compare_versions, render

    results = compare_versions()
    assert [len(a.rows) for a, b in results] == [36, 12]
    for old, new in results:
        assert new.group(0.55).fp < old.group(0.55).fp
        assert new.group(0.55).fn <= old.group(0.55).fn
    report = Path(__file__).resolve().parents[4] / "docs/evaluation/report-cr04.md"
    assert render(results) == report.read_text(encoding="utf8")
