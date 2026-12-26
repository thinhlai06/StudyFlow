# US-19: Bộ Dữ liệu 36 Cặp Ảnh Thật & Báo cáo Đánh giá Precision/Recall/F1

| Mục | Giá trị |
|---|---|
| Module | `evaluation` |
| Ưu tiên | Must |
| Story point | 4 |
| Sprint | Sprint 2–3 *(Phần 1 dữ liệu 2.0 SP ở Sprint 2; Phần 2 runner & báo cáo 2.0 SP ở Sprint 3)* |
| Phụ trách | **Thịnh (DRI — Runner & Báo cáo, 2.0 SP S3)** + **Hiếu (24 ảnh thật & gán nhãn 36 cặp, 2.0 SP S2)** |
| Phụ thuộc | `US-09` |

## Bối cảnh

Đề bài bắt buộc *"evaluate matching on at least 30 labelled report pairs using precision and recall at a documented threshold"* và nộp *"matching evaluation report"*. Hệ thống cần bộ dữ liệu trung thực có ảnh thật chụp đa phông nền và script CLI tái lập hoàn toàn trong CI.

## User story

Là nhóm phát triển và giảng viên chấm đồ án, tôi muốn chạy một lệnh CLI duy nhất trên bộ 36 cặp gán nhãn có ảnh thật để xuất báo cáo Precision, Recall, F1, Recall@5, MRR và độ trễ tại ngưỡng `0.55` nhằm kiểm chứng khoa học hiệu quả của Matching Engine v1.0.

## Tiêu chí chấp nhận (AC)

1. **Given** thư mục `backend/evaluation/dataset/` **When** chạy `pytest backend/tests/unit/evaluation/test_dataset_integrity.py` **Then** xác nhận cấu trúc chuẩn theo `docs/evaluation/labelled-pairs-schema.md`:
   - `pairs_v1.json` có **đúng `36` cặp** (`14` `difficulty="positive"` [`label=1`], `12` `difficulty="hard_negative"` [`label=0`], `10` `difficulty="easy_negative"` [`label=0`]).
   - **Đúng `24` cặp** `hasImagesBothSides=true` và **đúng `12` cặp** `hasImagesBothSides=false`.
   - Mọi ảnh trong `images/` là WebP mục tiêu `< 80 KB` (CI chặn cứng `<= 100 KB`), **0 EXIF GPS**, **0 PII thật**, cặp Positive chụp khác phông nền.
   - Không có khóa bí mật (`secretVerificationNote`, `secret_verification_note`, `privateProofNote`, `private_proof_note`) trong JSON; `background_corpus.json` có `80..100` bản ghi nền hợp lệ.
2. **Given** chạy `python -m evaluation.evaluate_matching --dataset backend/evaluation/dataset/pairs_v1.json --background-corpus backend/evaluation/dataset/background_corpus.json --scorer lightweight_v10 --threshold 0.55 --sweep --output docs/evaluation/report-v1.0.md` (và chế độ CI không ghi đè tệp `--check`) **When** hoàn tất **Then** xuất báo cáo tái lập được chứa:
   - Confusion Matrix (`TP, FP, FN, TN`), `Precision`, `Recall`, `F1` tại ngưỡng khóa trước `0.55`.
   - Bảng quét ngưỡng `0.35..0.75` (bước `0.05`).
   - Kết quả tách riêng đúng 24 cặp đa phương thức vs đúng 12 cặp thiếu ảnh (chứng minh Dynamic Weighting).
   - `Recall@5` và `MRR` trên đúng tập truy vấn **14 tin `LOST` Positive** đối chiếu toàn bộ **36 tin `FOUND` phân biệt** (xếp hạng **trước khi cắt ngưỡng `0.55`**, chỉ áp cổng thời gian `Δ >= -14 ngày`).
   - Độ trễ `P50 / P95` trên 200 ứng viên ở 1 luồng CPU và phân tích lỗi từng ca False Positive / False Negative (làm cơ sở kích hoạt `CR-01` sau tag `v1.0.0`).
3. **Given** kiểm tra tính trung thực thực nghiệm (AG5) **When** CI chạy `--check` **Then** khẳng định bộ kiểm tra cứng xanh 100% (schema hợp lệ, script chạy không lỗi, số liệu trong `report-v1.0.md` khớp 100% đầu ra script không sửa tay). *(Mục tiêu chất lượng nội bộ DoD hướng tới Precision `>= 0.80`, Recall `>= 0.80`, F1 `>= 0.80`, P95 `< 250 ms` được ghi nhận trung thực trong báo cáo và **không** dùng làm lý do tinh chỉnh ngược nhãn hay chỉnh sửa số đo.)*

## Hợp đồng API

Tệp `backend/evaluation/evaluate_matching.py` gọi `validation.py` để kiểm dữ liệu, `benchmark.py` để chấm và `report.py` để xuất Markdown. Kiểm thử `backend/tests/integration/test_evaluation_catalog.py` đối chiếu danh mục ngoại tuyến với seed. Chỉ đưa kho IDF nền vào container sản phẩm.

Không tạo HTTP endpoint; chạy bằng CLI Python `python -m evaluation.evaluate_matching` và kiểm định tự động trong CI.

## Dữ liệu & Luật áp dụng

- Theo quyết định dùng ảnh thật có sẵn, chọn 24 ảnh đã công bố có quyền phân phối cho bài tập. Ghi tác giả, giấy phép và bối cảnh trong [bảng nguồn](../evaluation/labelled-pairs-schema.md). Không nhận là ảnh nhóm tự chụp. Chỉ dùng trong đánh giá ngoại tuyến.

- Khớp `docs/evaluation/matching-evaluation-protocol.md` và `docs/evaluation/labelled-pairs-schema.md`. Tuân thủ `R3`, `R8`.

## Giao diện

- Báo cáo Markdown kèm bảng số liệu rõ ràng tại `docs/evaluation/report-v1.0.md`.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: tính chính xác `Precision`, `Recall`, `F1`, `Recall@5`, `MRR` trên dữ liệu tổng hợp biết trước kết quả; `test_dataset_integrity.py` kiểm định đúng 14/12/10, 24/12, `<= 100 KB`, 0 EXIF, 0 PII, 0 trường bí mật.
- CI check: chạy `python -m evaluation.evaluate_matching --check` thành công trên GitHub Actions runner không cần GPU và không làm bẩn git working tree.

## Ngoài phạm vi

- Không tinh chỉnh ngược trọng số `v1.0` theo nhãn của 36 cặp (phần cải tiến thuật toán thuộc `CR-01` / `US-21` đánh giá thêm trên 12 cặp unseen holdout tạo sau tag `v1.0.0`).
