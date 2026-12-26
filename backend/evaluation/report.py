"""Render the academic report from scored rows and recorded timing samples."""

import json

from pydantic import BaseModel, ConfigDict, Field, PositiveInt

from .benchmark import Result, percentile, rank, ranking


class Measurements(BaseModel):
    model_config = ConfigDict(strict=True, extra="forbid")
    environment: str = Field(min_length=1, max_length=250)
    peak_bytes: PositiveInt
    samples_ns: list[PositiveInt] = Field(min_length=21, max_length=21)


def _table_row(name, m):
    return (
        f"| {name} | {m.tp} | {m.fp} | {m.fn} | {m.tn} | "
        f"{m.precision:.4f} | {m.recall:.4f} | {m.f1:.4f} |"
    )


def _explain(row):
    p = row.pair
    descriptions = {
        "P-07": "Hai bên gọi cùng món là con lười và gấu bông. Khác nền, lệch khu vực và hơn hai ngày làm giảm điểm.",
        "HN-01": "Cụm “nhỏ” và “trên bàn” cùng phông gỗ lấn át khác biệt giữa hộp và miếng tròn.",
        "HN-02": "Tên đĩa sứ gần trùng và phông gỗ giống nhau. Hình tròn và hình tim vẫn được ghép.",
        "HN-04": "Hai tiêu đề cùng nhắc mô hình và màu. Đĩa tim khác trụ cao dù nằm trên cùng nền.",
        "HN-05": "Hai đĩa gia vị trùng công dụng và bối cảnh. Hình tim và hình vuông chưa đủ tách biệt.",
        "HN-06": "Cụm “cốc cao không quai” và phông gỗ trùng nhau dù một vật là trụ đỏ.",
        "HN-07": "Cùng mô tả thú nhồi bông. Điểm ngữ cảnh cao bù cho khác biệt giữa khăn đỏ và mũ xanh.",
        "HN-08": "Hai tiêu đề cùng nhắc gấu nâu mặt trắng dù một vật là con lười và một vật đội mũ.",
        "HN-09": "Tên đồ chơi và màu sắc trùng nhau. Điểm ảnh thấp của xe và búp bê chỉ chiếm một phần tư.",
        "HN-10": "Tiêu đề cùng nhắc búp bê thú bông. Ngữ cảnh gần trùng bù cho hình dáng và màu khác nhau.",
        "HN-11": "Cùng chuột không dây màu đen. Thiếu ảnh nên tiêu đề giống nhau lấn át khác biệt pin liền và pin rời.",
        "HN-12": "Cùng sổ bìa xanh dây chun. Khi thiếu ảnh, khác biệt về khổ sổ và ruột giấy chưa đủ giảm điểm.",
    }
    return descriptions.get(p["pairId"], p["notes"])


def _number(value):
    return "–" if value is None else f"{value:.4f}"


def render(
    result: Result,
    measurements: Measurements,
    digest: str,
    threshold: float,
    sweep: bool,
    version: str = "v1.0",
) -> str:
    overall = result.group(threshold)
    ranks = {k: rank(m, k) for k, m in result.scores.items()}
    recall5, mrr = ranking(list(ranks.values()))
    p50, p95 = [
        percentile(measurements.samples_ns, q) / 1_000_000 for q in (0.50, 0.95)
    ]
    table = [
        "| Tập | TP | FP | FN | TN | Precision | Recall | F1 |",
        "|---|---:|---:|---:|---:|---:|---:|---:|",
    ]

    def target(ok):
        return "đạt" if ok else "chưa đạt"

    lines = [
        f"# Đánh giá ghép tin CampusFind {version}",
        "",
        (
            f"Tại ngưỡng **{threshold:.2f}**, bộ chấm phát hiện **{overall.tp}/14** cặp đúng, "
            f"gợi ý nhầm **{overall.fp}** lần và bỏ sót **{overall.fn}** cặp."
        ),
        "",
        "## Phân loại 36 cặp",
        "",
        *table,
        _table_row("Toàn bộ", overall),
        _table_row("Đủ ảnh hai phía (24)", result.group(threshold, True)),
        _table_row("Thiếu ảnh (12)", result.group(threshold, False)),
        "",
        (
            "TP là ghép đúng, FP là ghép nhầm, FN là bỏ sót và TN là loại đúng. "
            "Tính trên điểm chưa làm tròn sau cổng thời gian và danh mục. "
            "Khi đủ ảnh, văn bản, ảnh và ngữ cảnh lần lượt chiếm 50%, 25% và 25%. "
            "Khi thiếu ảnh, văn bản chiếm 70% và ngữ cảnh 30%. Hai nhóm có thành phần khác nhau nên không thể suy ra tác dụng riêng của ảnh."
        ),
        "",
        (
            f"Với mục tiêu ít nhất 0.80 cho từng chỉ số, Precision {target(overall.precision >= 0.8)}, "
            f"Recall {target(overall.recall >= 0.8)} và F1 {target(overall.f1 >= 0.8)}."
        ),
        "",
    ]
    if sweep:
        lines.extend(
            [
                "## Quét ngưỡng",
                "",
                "Ngưỡng chính 0.55 được chọn trước khi đo. Bảng này chỉ dùng để phân tích độ nhạy.",
                "",
                table[0].replace("Tập", "Ngưỡng"),
                table[1],
            ]
        )
        lines.extend(
            _table_row(f"{i / 100:.2f}", result.group(i / 100))
            for i in range(35, 76, 5)
        )
        lines.append("")
    lines.extend(
        [
            "## Xếp hạng trước khi cắt ngưỡng",
            "",
            (
                f"**Recall@5 = {recall5:.4f}** và **MRR = {mrr:.4f}**. Mỗi tin mất dương đối chiếu 36 tin nhặt riêng biệt. "
                "Chỉ loại tin nhặt sớm hơn 14 ngày, ưu tiên mã cặp theo thứ tự từ điển khi hòa điểm."
            ),
            "",
            "| Truy vấn | Ứng viên qua cổng thời gian | Hạng tin đúng |",
            "|---|---:|---:|",
            *(
                f"| {k} | {sum(v is not None for v in result.scores[k].values())} | {r or '–'} |"
                for k, r in ranks.items()
            ),
            "",
            (
                "Hạng cao cho biết tin đúng đứng trước các ứng viên khác. Điểm của tin đó vẫn có thể dưới ngưỡng gợi ý. "
                "Các cặp âm khó thử khả năng từ chối ghép nhầm trong phân loại, không phải mỗi truy vấn dương đều có một vật gần giống trong kho."
            ),
            "",
            "## Phân tích từng lỗi",
            "",
            "| Cặp | Lỗi | Văn bản | Ảnh | Ngữ cảnh | Tổng | Đối chiếu mô tả và ảnh |",
            "|---|---|---:|---:|---:|---:|---|",
        ]
    )
    for row in result.rows:
        p = row.pair
        if (row.total is not None and row.total >= threshold) != bool(p["label"]):
            error = "FN" if p["label"] else "FP"
            lines.append(
                f"| {p['pairId']} | {error} | {row.text:.4f} | {_number(row.image)} | "
                f"{_number(row.context)} | {_number(row.total)} | {_explain(row)} |"
            )
    lines.extend(
        [
            "",
            (
                "Các giải thích trên là nhận xét từ dữ liệu và điểm thành phần. "
                "CR-01 cần kiểm tra các mô tả mâu thuẫn và đo lại trên tập độc lập sau mốc v1.0.0."
                if version == "v1.0"
                else "Xem báo cáo CR-01 để đối chiếu với 12 cặp giữ lại."
            ),
            "",
            "## Độ trễ và bộ nhớ",
            "",
            (
                f"**P50 = {p50:.2f} ms** và **P95 = {p95:.2f} ms** cho 200 ứng viên, {target(p95 < 250)} mục tiêu P95 dưới 250 ms. "
                f"RSS đỉnh của tiến trình đánh giá là **{measurements.peak_bytes / 1048576:.2f} MiB**."
            ),
            "",
            (
                "Một luồng CPU, một lượt làm nóng và 21 lượt đo, phân vị theo hạng gần nhất. "
                "Luân phiên 14 truy vấn và lặp các tin nhặt cho đủ 200 ứng viên mỗi lượt. "
                "Tính cả dựng vector từ tần suất từ đã lưu. Loại thời gian đọc dữ liệu, trích xuất ảnh, SQL và mạng. "
                "Kết quả này không đo độ trễ HTTP hay RSS của dịch vụ Render."
            ),
            "",
            "## Phạm vi và tái lập",
            "",
            (
                "24 ảnh thật từ [bảng nguồn và giấy phép](labelled-pairs-schema.md) được dùng trong các tình huống giả lập. "
                "Bảy cặp dương có ảnh chụp cùng vật khác nền. Sáu cặp âm khó dùng cùng mặt bàn, một số ảnh có nhiều vật. "
                "Ảnh được dùng lại giữa một số tình huống âm. Mẫu nhỏ, các cặp không độc lập và chưa đại diện cho tần suất mất đồ thực tế. "
                "Chỉ dùng kho mô tả nền để tính IDF."
            ),
            "",
            (
                "Chạy `python -m evaluation.evaluate_matching --check` từ gốc kho để kiểm tra. "
                "Dùng `python -m evaluation.evaluate_matching --sweep` để đo mới ra đầu ra chuẩn. "
                "Xem [giao thức](matching-evaluation-protocol.md) để đối chiếu cách đo."
                if version == "v1.0"
                else "Chạy `python -m evaluation.evaluate_matching --scorer lightweight_v11 --sweep` để đo lại."
            ),
            "",
            f"SHA-256 đầu vào của `lightweight_{version.replace('.', '')}` là `{digest}`. Môi trường và mẫu đo gốc theo byte và nano giây được lưu dưới đây.",
            "",
            "```json",
            json.dumps(measurements.model_dump(), ensure_ascii=False, indent=2),
            "```",
            "",
        ]
    )
    return "\n".join(lines)
