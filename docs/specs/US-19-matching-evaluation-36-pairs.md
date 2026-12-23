# US-19: Bộ Dữ liệu 36 Cặp Ảnh Thật & Báo cáo Đánh giá Precision/Recall/F1

| Mục | Giá trị |
|---|---|
| Module | `evaluation` |
| Ưu tiên | Must |
| Story point | 4 |
| Sprint | Sprint 3 |
| Phụ trách | Thịnh (Runner & Báo cáo — 2 SP) + Hiếu (Ảnh thật & Gán nhãn 36 cặp — 2 SP) |
| Phụ thuộc | `US-09` |

## Bối cảnh

Đề bài bắt buộc *"evaluate matching on at least 30 labelled report pairs using precision and recall at a documented threshold"* và nộp *"matching evaluation report"*. Hệ thống cần bộ dữ liệu trung thực có ảnh thật chụp đa phông nền và script CLI tái lập hoàn toàn trong CI.

## User story

Là nhóm phát triển và giảng viên chấm đồ án, tôi muốn chạy một lệnh CLI duy nhất trên bộ 36 cặp gán nhãn có ảnh thật để xuất báo cáo Precision, Recall, F1, Recall@5, MRR và độ trễ tại ngưỡng `0.55` nhằm kiểm chứng khoa học hiệu quả của Matching Engine v1.0.

## Tiêu chí chấp nhận (AC)

1. **Given** thư mục `backend/evaluation/dataset/` **When** chạy `pytest backend/tests/unit/evaluation/test_dataset_integrity.py` **Then** xác nhận đủ `36` cặp trong `pairs_v1.json` (`14` Positive, `12` Hard-Negative, `10` Easy-Negative; `>= 24` cặp có ảnh thật ở cả 2 phía và `12` cặp thiếu ảnh), mọi ảnh là WebP `<= 100 KB`, **0 EXIF GPS**, **0 PII thật**, và có `background_corpus.json` (`80–100` tin nền cố định).
2. **Given** chạy `python -m backend.evaluation.evaluate_matching --dataset backend/evaluation/dataset/pairs_v1.json --scorer lightweight_v10 --threshold 0.55` **When** hoàn tất **Then** xuất báo cáo tái lập được (`docs/evaluation/report-v1.0.md`) chứa:
   - Confusion Matrix (`TP, FP, FN, TN`), `Precision`, `Recall`, `F1` tại ngưỡng `0.55`.
   - Bảng quét ngưỡng `0.35..0.75` (bước `0.05`).
   - Kết quả tách riêng 24 cặp đa phương thức vs 12 cặp thiếu ảnh (chứng minh Dynamic Weighting).
   - `Recall@5`, `MRR` truy hồi và độ trễ `P50 / P95` trên 200 ứng viên ở 1 luồng CPU.
   - Phân tích lỗi cụ thể trên các ca False Positive / False Negative (làm cơ sở kích hoạt `CR-01` sau tag `v1.0.0`).
3. **Given** kết quả đo thực tế trên 36 cặp **When** đối chiếu mã nguồn **Then** mọi số liệu trong `report-v1.0.md` khớp 100% đầu ra của script (không sửa tay — AG5); mục tiêu nội bộ DoD đạt Precision `>= 0.80`, Recall `>= 0.80`, F1 `>= 0.80`, P95 `< 250 ms`.

## Hợp đồng API

Không tạo HTTP endpoint; chạy bằng CLI Python trong `backend/evaluation/` và kiểm định tự động trong CI.

## Dữ liệu & Luật áp dụng

- Khớp `docs/evaluation/matching-evaluation-protocol.md` và `docs/evaluation/labelled-pairs-schema.md`. Tuân thủ `R3`, `R8`.

## Giao diện

- Báo cáo Markdown kèm bảng số liệu rõ ràng tại `docs/evaluation/report-v1.0.md`.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: tính chính xác `Precision`, `Recall`, `F1`, `Recall@5`, `MRR` trên dữ liệu tổng hợp biết trước kết quả; kiểm định tính toàn vẹn dataset (số lượng 14/12/10, 0 EXIF, 0 PII).
- CI check: chạy `evaluate_matching.py` thành công trên GitHub Actions runner không cần GPU.

## Ngoài phạm vi

- Không tinh chỉnh ngược trọng số `v1.0` theo nhãn của 36 cặp (phần cải tiến thuật toán thuộc `CR-01` / `US-21` đánh giá thêm trên 12 cặp unseen holdout).
