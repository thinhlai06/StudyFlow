"""Offline CR-04 comparison. Both datasets use their existing integrity checks."""

from app.modules.matching.ports import MatchingScorerV11, MatchingScorerV12

from . import validation
from .maintenance import THRESHOLD, evaluate_versions, outcome


def compare_versions():
    return evaluate_versions(
        validation.DATASET,
        validation.CORPUS,
        validation.HOLDOUT,
        strategies=(MatchingScorerV11(), MatchingScorerV12()),
    )


def render(results):
    lines = [
        "# CR-04 · Đối chứng màu và hãng công khai",
        "",
        (
            "Chạy `python -m evaluation.conflicts` từ gốc kho. Hai phiên bản dùng cùng ảnh, "
            "văn bản nền và ngưỡng 0,55. Không gọi dịch vụ bên ngoài."
        ),
        "",
        "| Tập | Bản | TP | FP | FN | TN | Precision | Recall | F1 | Accuracy |",
        "|---|---|---:|---:|---:|---:|---:|---:|---:|---:|",
    ]
    eligible = True
    changes = []
    for name, pair in zip(("36 gốc", "12 giữ lại"), results, strict=True):
        before, after = (result.group(THRESHOLD) for result in pair)
        eligible &= after.fp < before.fp and after.fn <= before.fn
        for version, m in (("v1.1", before), ("v1.2", after)):
            accuracy = (m.tp + m.tn) / (m.tp + m.tn + m.fp + m.fn)
            lines.append(
                f"| {name} | {version} | {m.tp} | {m.fp} | {m.fn} | {m.tn} | "
                f"{m.precision:.2%} | {m.recall:.2%} | {m.f1:.2%} | {accuracy:.2%} |"
            )
        old, new = pair
        for a, b in zip(old.rows, new.rows, strict=True):
            if outcome(a) != outcome(b):
                changes.append(f"| {a.pair['pairId']} | {outcome(a)} | {outcome(b)} |")
    decision = "Đạt" if eligible else "Chưa đạt"
    lines.extend(
        [
            "",
            (
                f"**{decision} điều kiện chọn cho demo** theo [đặc tả](../specs/CR-04-matching.md). "
                "Mỗi tập phải giảm số ghép nhầm (FP) và không tăng bỏ sót (FN)."
            ),
            "",
            "| Cặp đổi dự đoán | v1.1 | v1.2 |",
            "|---|---|---|",
            *changes,
            "",
            (
                "Bộ 12 cặp từng dùng cho CR-01, nên đây là kiểm thử hồi quy. "
                "Hai tập nhỏ có ảnh lặp. Chưa đánh giá trên tập độc lập mới. "
                "Người dùng có thể nhớ sai màu hoặc nêu hãng của phụ kiện. "
                "Các trường hợp đó có nguy cơ mất gợi ý."
            ),
        ]
    )
    return "\n".join(lines) + "\n"


if __name__ == "__main__":
    print(render(compare_versions()), end="")
