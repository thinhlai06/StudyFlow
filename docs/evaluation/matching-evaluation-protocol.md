# Giao thức Đánh giá Thuật toán Matching (Evaluation Protocol — 36 + 12 Cặp)

Tài liệu quy định phương pháp đo lường khoa học, tái lập được và **chống rò rỉ dữ liệu (zero data leakage)** cho bộ máy xếp hạng khớp của CampusFind — đáp ứng yêu cầu đề bài *"evaluate matching on at least 30 labelled report pairs using precision and recall at a documented threshold"*.

## 1. Cấu trúc Tập dữ liệu Đánh giá

### A. Tập chuẩn khóa cứng cho `v1.0` (`pairs_v1.json` — 36 cặp)
Phân bổ bắt buộc nhằm kiểm tra đồng thời độ nhạy (Recall) và khả năng lọc dương tính giả khó (Hard Negatives):
- **14 cặp Positive (`label = 1`):** Cùng một món đồ thật (khác cách diễn đạt tự nhiên giữa người mất và người nhặt, có trường hợp dùng từ đồng nghĩa như `ví ↔ bóp`, `thẻ sv ↔ mssv`, viết thiếu dấu, nhớ lệch khu vực liền kề hoặc lệch thời gian 1–5 ngày).
- **12 cặp Hard-Negative (`label = 0`, `difficulty = "hard"`):** **Cùng danh mục**, cùng khu vực hoặc cùng ngày nhưng **khác món đồ** (khác màu, khác hãng, khác kích thước hoặc cùng đặt trên một phông nền mặt bàn!).
- **10 cặp True-Negative (`label = 0`, `difficulty = "easy"`):** Khác loại đồ, khác màu/khu vực hoặc vi phạm trật tự thời gian (`found_at < lost_at - 14 ngày`).
- **Tỷ lệ ảnh thật vs thiếu ảnh:**
  - **24 cặp đa phương thức (có ảnh ở cả 2 phía):** Nhóm tự chụp **20–25 ảnh đồ vật hàng ngày** (tai nghe, bình nước, chìa khóa, balo, ví rỗng, thẻ mẫu không chứa PII thật), xóa EXIF, nén WebP `< 80 KB/ảnh` (tổng `< 2 MB` trong `backend/evaluation/dataset/images/`).
  - **12 cặp thiếu ảnh** (tin `LOST` không có ảnh hoặc tin `FOUND` không có ảnh) để kiểm chứng **Dynamic Weighting (`0.70 Text + 0.30 Context`)**.

### B. Tập kiểm chứng khái quát hóa cho `CR-01` (`pairs_cr01_holdout.json` — 12 cặp mới)
- Gồm **6 cặp Positive** (dùng biến thể đồng nghĩa và diễn đạt mới) và **6 cặp Hard-Negative** (xung đột rõ thương hiệu/màu sắc) được tạo **độc lập sau mốc `v1.0.0`** và tuyệt đối không dùng để chỉnh tham số v1.0.
- Khi đánh giá **`CR-01` (`Matching v1.1`)**, báo cáo bắt buộc xuất kết quả tách riêng trên:
  1. Tập 36 cặp khóa cứng (`v1.0` vs `v1.1` vs `onnx`),
  2. Tập 12 cặp unseen holdout (`v1.0` vs `v1.1`), và
  3. 5-fold out-of-fold cross-validation trên toàn bộ 48 cặp khi hiệu chỉnh ngưỡng.

## 2. Quy tắc Chụp ảnh Chống Rò rỉ Phông nền (Cross-Background Rule)

Để tránh lỗi `Center-HSV` chỉ nhận diện màu mặt bàn thay vì vật thể:
1. Hai ảnh của một **cặp Positive** bắt buộc chụp ở **2 bối cảnh/phông nền và góc sáng khác nhau** (ví dụ: ảnh `LOST` chụp trên bàn gỗ sáng, ảnh `FOUND` chụp trên nền gạch xám hoặc mặt ghế nhựa).
2. Ít nhất 6 cặp **Hard-Negative** phải chụp **2 đồ vật khác nhau trên cùng một mặt bàn** để thử thách bộ lọc màu và biên cạnh.
3. **Tuyệt đối không chụp giấy tờ thật** (CCCD, thẻ ngân hàng, thẻ SV thật có MSSV rõ); dùng thẻ mô phỏng hoặc che mờ số thật trước khi đưa vào repo.

## 3. Quy tắc Chạy Tái lập & Không Rò rỉ IDF

- Script CLI: `python -m backend.evaluation.evaluate_matching --dataset backend/evaluation/dataset/pairs_v1.json --scorer lightweight_v10 --threshold 0.55`
- **Tập IDF nền cố định (`background_corpus.json`):** Gồm 80–100 mô tả báo cáo khuôn viên tổng hợp cố định dùng để tính trọng số IDF ổn định (không fit IDF chỉ trên 2 văn bản của 1 cặp, cũng không fit chỉ trên 36 cặp test).
- Tham số `v1.0` (`0.50/0.25/0.25`, `0.70/0.30`, `Low-Text Gate = 0.15/0.45`, `threshold = 0.55`) được **khóa trước khi chạy trên 36 cặp** (không tinh chỉnh đè lên v1.0).

## 4. Chỉ số Báo cáo Bắt buộc (`docs/evaluation/report-v1.0.md` sinh ở `US-19`)

1. **Ma trận nhầm lẫn (Confusion Matrix):** `TP`, `FP`, `FN`, `TN` tại ngưỡng tài liệu hóa (`0.55`).
2. **Chỉ số phân loại cặp:** `Precision`, `Recall`, `F1-Score` — kèm bảng quét ngưỡng từ `0.35` đến `0.75` (bước `0.05`) để chứng minh lý do chọn ngưỡng.
3. **Phân tách nhóm:** Báo cáo riêng cho 24 cặp đa phương thức vs 12 cặp thiếu ảnh (chứng minh Dynamic Weighting hoạt động).
4. **Chỉ số xếp hạng truy hồi (Retrieval Ranking):** `Recall@5` và `MRR` khi mỗi tin `LOST` được truy vấn trên toàn bộ kho tin `FOUND` (bao gồm cả nhiễu).
5. **Độ trễ & RAM:** Thời gian P50/P95 tính điểm trên 200 ứng viên ở 1 luồng CPU và mức RSS đỉnh.
6. **So sánh A/B (`US-20` & `CR-01`):** Bảng đối chiếu trực tiếp `lightweight_v10` vs `onnx_v10` vs `lightweight_v11` (kèm phân tích từng ca False Positive / False Negative cụ thể).

> **Mục tiêu chất lượng nội bộ (DoD):** Precision `>= 0.80`, Recall `>= 0.80`, F1 `>= 0.80`, độ trễ P95 `< 250 ms`. Mọi con số trong báo cáo phải là **kết quả thực xuất ra từ script**, nghiêm cấm sửa tay (AG5).
