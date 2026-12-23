# US-20: Chiến lược Ảnh ONNX MobileNetV3 Tùy chọn (So sánh Đối chứng A/B)

| Mục | Giá trị |
|---|---|
| Module | `matching` |
| Ưu tiên | Should |
| Story point | 2 |
| Sprint | Sprint 3 |
| Phụ trách | Thịnh |
| Phụ thuộc | `US-09`, `US-19` |

## Bối cảnh

Đề bài gợi ý *"optional pretrained image embeddings"*. Nhờ áp dụng **Strategy Pattern (`IImageScorer`)**, CampusFind bổ sung adapter `OnnxImageScorer` (MobileNetV3-Small ~10 MB) trong gói cài phụ `.[eval-onnx]` (không đưa vào image Render 512 MB) để so sánh định lượng độ chính xác và độ trễ giữa đặc trưng gọn nhẹ (`lightweight`) và pretrained image embedding (`onnx`).

## User story

Là kỹ sư phát triển, tôi muốn chạy lệnh đánh giá với công tắc `--scorer onnx_v10` để so sánh trực tiếp Precision/Recall/F1, độ trễ và mức tiêu thụ RAM giữa đặc trưng ảnh gọn nhẹ và MobileNetV3 ONNX mà không làm tăng dung lượng container production.

## Tiêu chí chấp nhận (AC)

1. **Given** `pyproject.toml` tách `onnxruntime` vào optional extra `[project.optional-dependencies] eval-onnx` **When** build `ci-cd/docker/Dockerfile` production **Then** image production **không** chứa `onnxruntime` hay file trọng số `.onnx` (giữ nguyên `< 220 MB RSS`).
2. **Given** môi trường local/CI đã cài `pip install -e "backend[eval-onnx]"` **When** khởi tạo `OnnxImageScorer` thực thi `IImageScorer` **Then** trích vector chuẩn hóa L2 từ MobileNetV3-Small (`224×224` RGB) và kết hợp `0.70 * ONNX_Cosine + 0.30 * CenterHSV`.
3. **Given** chạy `evaluate_matching.py --scorer onnx_v10` trên đúng bộ 36 cặp `pairs_v1.json` **When** hoàn tất **Then** cập nhật bảng so sánh A/B (`lightweight_v10` vs `onnx_v10`: Precision, Recall, F1, Recall@5, độ trễ ms/ảnh, RAM RSS) vào `docs/evaluation/report-v1.0.md`.
4. **Given** biến môi trường `MATCH_IMAGE_STRATEGY=onnx` được bật trên môi trường thiếu gói `onnxruntime` **When** ứng dụng khởi động **Then** báo lỗi cấu hình rõ ràng hoặc fallback an toàn về `lightweight` có ghi log cảnh báo (không crash ngầm khó hiểu).

## Hợp đồng API

Không thay đổi hợp đồng API.

## Dữ liệu & Luật áp dụng

- Không thay đổi schema DB. Tuân thủ `R8`, `R10`, [ADR-0007](../adr/0007-lightweight-matching-and-onnx-strategy.md).

## Giao diện

- Không thay đổi giao diện người dùng.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: tiền xử lý tensor `224×224`, chuẩn hóa L2 vector, kiểm tra fallback khi thiếu `onnxruntime`.
- Benchmark test (optional marker `@pytest.mark.onnx`): xác nhận `onnx_v10` chạy tái lập trên 36 cặp.

## Ngoài phạm vi

- Không chạy `onnxruntime` trực tiếp trong container Render Free 512 MB RAM.
