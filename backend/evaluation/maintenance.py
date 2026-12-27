"""Fixed-threshold comparison and separate out-of-fold calibration for CR-01."""

import sys
from random import Random

from app.modules.matching.ports import MatchingScorerV10, MatchingScorerV11

from . import validation
from .benchmark import Engine, metrics, rank, ranking
from .comparison import verify_archive

THRESHOLD = 0.55
NAMES = ("lightweight_v10", "lightweight_v11")


def evaluate_versions(dataset, background, holdout, *, strategies=None):
    if strategies is None:
        strategies = (MatchingScorerV10(), MatchingScorerV11())
    frozen, corpus = validation.load_dataset(dataset, background)
    if validation.fingerprint(dataset, background) != validation.FROZEN_SHA:
        raise ValueError("Baseline changed")
    unseen = validation.load_holdout(holdout, corpus, frozen, dataset.parent)
    return tuple(
        tuple(
            Engine(pairs, corpus, folder, strategy=scorer).evaluate()
            for scorer in strategies
        )
        for pairs, folder in ((frozen, dataset.parent), (unseen, holdout.parent))
    )


def hard_fp(result):
    return sum(
        r.pair["difficulty"] == "hard_negative"
        and r.total is not None
        and r.total >= THRESHOLD
        for r in result.rows
    )


def folds(labels):
    rng = Random(42)
    parts = [[] for _ in range(5)]
    for label in (0, 1):
        indices = [i for i, value in enumerate(labels) if value == label]
        rng.shuffle(indices)
        for i, part in enumerate(parts):
            part.extend(indices[i::5])
    return parts


def choose_threshold(training):
    def quality(t):
        m = metrics(training, t)
        return m.f1, m.precision

    return max((i / 100 for i in range(35, 76, 5)), key=quality)


def cross_validate(rows):
    # IDF comes from the external background corpus. Only the threshold is fitted.
    samples = [(r.pair["label"], r.total) for r in rows]
    predictions = []
    thresholds = []
    for test in folds([label for label, _ in samples]):
        cutoff = choose_threshold(
            [row for i, row in enumerate(samples) if i not in test]
        )
        thresholds.append(f"{cutoff:.2f}")
        for i in test:
            label, score = samples[i]
            predictions.append((label, int(score is not None and score >= cutoff)))
    return ", ".join(thresholds), metrics(predictions, 1)


def outcome(row):
    predicted = row.total is not None and row.total >= THRESHOLD
    if row.pair["label"]:
        return "TP" if predicted else "FN"
    return "FP" if predicted else "TN"


def render(frozen, unseen, archived):
    lines = [
        "# Đối chứng ghép tin CampusFind v1.1",
        "",
        "## Kết quả tại ngưỡng 0,55",
        "",
        "Hai bộ chấm dùng cùng 80 văn bản nền và cùng ảnh. Phiên bản mới mở rộng từ đồng nghĩa và trừ 0,20 một lần sau cổng văn bản khi màu hoặc hãng công khai xung đột. Điểm được chặn dưới tại 0.",
        "",
        "| Tập | Bộ chấm | TP | FP | FN | TN | FP âm khó | Precision | Recall | F1 |",
        "|---|---|---:|---:|---:|---:|---:|---:|---:|---:|",
    ]
    for title, pair in (("36 gốc", frozen), ("12 giữ lại", unseen)):
        for name, result in zip(NAMES, pair, strict=True):
            m = result.group(THRESHOLD)
            lines.append(
                f"| {title} | {name} | {m.tp} | {m.fp} | {m.fn} | {m.tn} | {hard_fp(result)} | {m.precision:.4f} | {m.recall:.4f} | {m.f1:.4f} |"
            )
    lines.extend(
        [
            "",
            (
                "FP là ghép nhầm, FN là bỏ sót. Số cặp âm khó bị ghép nhầm thay đổi "
                f"từ **{hard_fp(frozen[0])} xuống {hard_fp(frozen[1])}** trên 12 cặp âm khó gốc và "
                f"từ **{hard_fp(unseen[0])} xuống {hard_fp(unseen[1])}** trên sáu cặp âm khó giữ lại."
            ),
            "",
            "### Đối chiếu trên 36 cặp gốc",
            "",
            "| Bộ chấm | Precision | Recall | F1 | Recall@5 |",
            "|---|---:|---:|---:|---:|",
        ]
    )
    for name, result in zip(NAMES, frozen, strict=True):
        m = result.group(THRESHOLD)
        recall5, _ = ranking(
            [rank(scores, key) for key, scores in result.scores.items()]
        )
        lines.append(
            f"| {name} | {m.precision:.4f} | {m.recall:.4f} | {m.f1:.4f} | {recall5:.4f} |"
        )
    onnx = next(
        line for line in archived.splitlines() if line.startswith("| onnx_v10 |")
    )
    lines.append("|".join(onnx.split("|")[:6]) + "|")
    lines.extend(
        [
            "",
            "Dòng ONNX lấy từ [phép đo US-20 đã khóa](report-v1.0.md) sau khi kiểm dấu SHA-256. Hai dòng còn lại được tính lại. Recall@5 được đo trước khi cắt ngưỡng.",
            "",
            "## Các cặp có ít nhất một dự đoán sai",
            "",
            "| Cặp | v1.0 | v1.1 | Văn bản v1.1 | Ảnh | Ngữ cảnh | Đặc điểm đối chiếu |",
            "|---|---|---|---:|---:|---:|---|",
        ]
    )

    def number(val):
        return "–" if val is None else f"{val:.4f}"

    for before, after in (frozen, unseen):
        for a, b in zip(before.rows, after.rows, strict=True):
            if outcome(a).startswith("F") or outcome(b).startswith("F"):
                lines.append(
                    f"| {a.pair['pairId']} | {outcome(a)} {number(a.total)} | {outcome(b)} {number(b.total)} | {number(b.text)} | {number(b.image)} | {number(b.context)} | {a.pair['notes']} |"
                )
    lines.extend(
        [
            "",
            "## Kiểm tra chéo phân tầng trên 48 cặp",
            "",
            "Hạt giống 42. Mỗi lượt chọn ngưỡng trên bốn phần huấn luyện từ 0,35 đến 0,75 bước 0,05, ưu tiên F1 rồi Precision rồi ngưỡng thấp nhất. Gộp dự đoán của năm phần kiểm tra, mỗi cặp đúng một lần. Kết quả này chỉ để phân tích độ nhạy, không thay đổi ngưỡng chính.",
            "",
            "| Bộ chấm | Ngưỡng từng lượt | TP | FP | FN | TN | Precision | Recall | F1 |",
            "|---|---|---:|---:|---:|---:|---:|---:|---:|",
        ]
    )
    for i, name in enumerate(NAMES):
        thresholds, m = cross_validate(frozen[i].rows + unseen[i].rows)
        lines.append(
            f"| {name} | {thresholds} | {m.tp} | {m.fp} | {m.fn} | {m.tn} | {m.precision:.4f} | {m.recall:.4f} | {m.f1:.4f} |"
        )
    lines.extend(
        [
            "",
            "## Giới hạn và tái lập",
            "",
            "Tại ngưỡng 0,55, Precision của v1.1 ở cả hai tập và F1 trên tập gốc vẫn dưới mục tiêu 0,80. Hai cặp H-07 và H-08 có mô tả gần nhau, cùng bối cảnh và điểm ảnh cao nên vẫn vượt ngưỡng sau phạt. Với sáu cặp dương giữ lại, chỉ một lần bỏ sót đã làm Recall giảm khoảng 0,167. Ba vật cho sáu cặp dương, trong khi toàn bộ cặp âm giữ lại cùng kiểu nền bàn và khác màu. Việc chia theo cặp có thể lặp vật giữa các phần. Chưa thể suy ra độ chính xác trên toàn khuôn viên hoặc hiệu quả riêng của nhận diện hãng.",
            "",
            "Tập giữ lại được chốt sau tag v1.0.0. Xem [nguồn, giấy phép và cách khóa](matching-evaluation-protocol.md).",
            "",
            f"- SHA-256 bộ gốc và kho nền `{validation.FROZEN_SHA}`",
            f"- SHA-256 bộ giữ lại `{validation.HOLDOUT_SHA}`",
            "",
            "```sh",
            "python -m evaluation.evaluate_matching --dataset backend/evaluation/dataset/pairs_v1.json --holdout backend/evaluation/dataset/pairs_cr01_holdout.json --compare-scorers lightweight_v10,lightweight_v11 --cv-folds 5 --output docs/evaluation/report-cr01-comparison.md",
            "```",
            "",
        ]
    )
    return "\n".join(lines)


def compare_versions(args, archive):
    archived = archive.read_text("utf8")
    verify_archive(archived)
    target = args.output
    if target and target.resolve() in {
        p.resolve()
        for p in (archive, args.dataset, args.holdout, args.background_corpus)
    }:
        raise ValueError("Cannot overwrite locked files")
    frozen, unseen = evaluate_versions(
        args.dataset, args.background_corpus, args.holdout
    )
    content = render(frozen, unseen, archived)
    if args.check:
        if (target or archive.with_name("report-cr01-comparison.md")).read_text(
            "utf8"
        ) != content:
            raise ValueError("Comparison changed")
    elif target:
        target.write_text(content, encoding="utf8", newline="\n")
    else:
        sys.stdout.buffer.write(content.encode())
