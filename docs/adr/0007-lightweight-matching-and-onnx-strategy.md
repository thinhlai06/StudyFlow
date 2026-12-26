# ADR-0007: Chiến lược Matching Gọn nhẹ (Pure Python + NumPy) & ONNX Đối chứng

- Trạng thái: Đã chấp nhận
- Ngày: 2026-12-23
- Người quyết định: Thịnh

## Bối cảnh

Đề bài yêu cầu kết hợp Text similarity, Image features, Context và khuyến nghị TF-IDF / embeddings (tùy chọn pretrained image embeddings). Tuy nhiên, chạy `PyTorch`, `opencv-python-headless` và `scikit-learn` trực tiếp trong container Render Free 512 MB RAM sẽ đẩy RSS lên `~300–650 MB` và gây OOM crash.

## Quyết định

1. **Production (`lightweight`, 0 OpenCV, 0 scikit-learn):**
   - **Text (`S_text`):** Dùng chung hàm chuẩn hóa tiếng Việt (`đ -> d` trước NFD) đặt tại `platform/domain/text_norm.py` (Tầng 0, tránh `reports` import `matching`) cùng outbound port `ITextFeaturePort`; tự cài đặt TF-IDF (bỏ stop-words báo mất/nhặt, từ điển đồng nghĩa khuôn viên, `max(sim(accented), 0.95 * sim(ascii))` trên Word (1,2)-gram + Char 3-gram) bằng ~60 dòng Python thuần + `numpy` trong `matching/domain/`.
   - **Image (`S_image`):** Trích xuất 1 lần khi upload (~1 KB JSONB, nullable ở Sprint 1 qua `NoOpImageFeatureAdapter` trước khi bật từ `US-09` Sprint 2): **Center-Weighted HSV Histogram (`0.55`, `8×4×4` Histogram Intersection) + 32-dim Sobel Edge-Orientation Histogram HOG-lite (`0.35`) + Floor-Calibrated pHash (`0.10`, `max(0.0, (1 - hamming/64 - 0.55)/0.45)`)** bằng `Pillow + numpy`.
   - **Context (`S_context`):** Bảng tương hợp danh mục 8×8 (`0.45`) + Đồ thị khoảng cách 8 khu vực (`0.30`, không rõ = `0.50`) + Suy giảm thời gian bất đối xứng (`0.25`, lọc `< -14 ngày`).
   - **Tổng hợp:** Dynamic Weighting (`0.50/0.25/0.25` khi đủ ảnh; `0.70/0.30` khi thiếu ảnh) + **Low-Text Gate** chặn trần `<= 0.45` khi `S_text < 0.15` và ảnh yếu; ngưỡng v1.0 cố định `0.55`.
2. **Đối chứng tùy chọn (`onnx`):** Cài `onnxruntime` + MobileNetV3-Small (~10 MB) trong optional extra `pip install -e ".[eval-onnx]"` (không đóng vào Docker Render 512 MB) để so sánh A/B trên cùng bộ dữ liệu đánh giá (`US-20`).
3. **Chống Oracle Attack:** Hiển thị cho sinh viên **3 phân tầng tin cậy + thanh phân rã làm tròn bậc 10%**; giữ điểm thực cho Moderator và báo cáo đánh giá.

## Phương án đã cân nhắc

| Phương án | Ưu điểm | Nhược điểm |
|---|---|---|
| Pure Python/NumPy TF-IDF + Center-HSV/HOG-lite + optional ONNX extra | ~165–190 MB RSS production, <250 ms/200 ứng viên, giải thích từng phần, vẫn có đối chứng pretrained embedding | Không hiểu ngữ nghĩa sâu như LLM đa phương thức |
| Cài `sentence-transformers` + `CLIP` PyTorch trong container web | Hiểu ngữ nghĩa ảnh/chữ tốt | Vượt 600 MB RAM → OOM ngay trên Render Free |
| Dùng `opencv-python-headless` + `ORB` | Có keypoint matching | Tốn ~60 MB RSS, lưu descriptor nặng và chậm khi so cặp 200×9 ảnh trên 0.1 vCPU |

## Hệ quả

- Loại hoàn toàn sai lệch giữa lúc huấn luyện/đánh giá và lúc chạy thật vì `evaluate_matching.py` gọi trực tiếp các lớp trong `matching/domain/`.
- Tiết kiệm ~155 MB RAM so với dùng `opencv` + `scikit-learn`.

## Phương án dự phòng

Khi nâng cấp máy chủ lên `>= 1 GB RAM`, bật `MATCH_IMAGE_STRATEGY=onnx` bằng 1 biến môi trường để dùng MobileNetV3-Small ngay ở production qua Strategy Pattern.

Cách tính pHash trong container được cập nhật theo [ADR-0011](0011-production-phash.md).
