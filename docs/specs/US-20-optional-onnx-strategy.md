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

Là kỹ sư phát triển, tôi muốn chạy lệnh đánh giá đối chứng `--compare-scorers lightweight_v10,onnx_v10` để so sánh trực tiếp Precision/Recall/F1, độ trễ và mức tiêu thụ RAM giữa đặc trưng ảnh gọn nhẹ và MobileNetV3 ONNX mà không làm tăng dung lượng container production.

## Tiêu chí chấp nhận (AC)

1. **Given** `backend/pyproject.toml` tách `onnxruntime` vào optional extra `[project.optional-dependencies] eval-onnx` và `.dockerignore` loại trừ tệp trọng số `*.onnx` **When** build `ci-cd/docker/Dockerfile` production **Then** image production **không** chứa `onnxruntime` hay file trọng số `.onnx` (giữ nguyên ổn định `<= 220 MB RSS`).
2. **Given** môi trường local/CI đã cài `pip install -e "backend[eval-onnx]"` và trỏ `ONNX_MODEL_PATH` tới tệp MobileNetV3-Small `.onnx` **When** khởi tạo `OnnxImageScorer` thực thi `IImageScorer` **Then** tiền xử lý ảnh thành tensor `RGB 224×224 NCHW float32` chuẩn hóa ImageNet (`mean=[0.485, 0.456, 0.406]`, `std=[0.229, 0.224, 0.225]`), chuẩn hóa L2 vector embedding, cắt ngưỡng `ONNX_Cosine = max(0.0, cosine_sim)` trong `[0.0, 1.0]` và kết hợp `S_image = 0.70 * ONNX_Cosine + 0.30 * CenterHSV`.
3. **Given** chạy `python -m evaluation.evaluate_matching --dataset backend/evaluation/dataset/pairs_v1.json --compare-scorers lightweight_v10,onnx_v10 --threshold 0.55 --output docs/evaluation/report-v1.0.md` **When** hoàn tất **Then** xuất trọn vẹn báo cáo `lightweight_v10` kèm mục bảng đối chiếu A/B (`lightweight_v10` vs `onnx_v10`: Precision, Recall, F1, Recall@5, độ trễ ms/ảnh, RAM RSS) mà không ghi đè mất số liệu `US-19`.
4. **Given** biến môi trường `MATCH_IMAGE_STRATEGY=onnx` được bật trên môi trường thiếu gói `onnxruntime` hoặc thiếu tệp `ONNX_MODEL_PATH` **When** `composition_root.py` khởi tạo chiến lược ảnh **Then** hệ thống **luôn fallback an toàn sang `LightweightImageScorer` và ghi log mức `WARNING`** nêu rõ lý do (không crash tiến trình khởi động).

## Hợp đồng API

Không thay đổi hợp đồng API.

## Dữ liệu & Luật áp dụng

- Không thay đổi schema DB. Tuân thủ `R8`, `R10`, [ADR-0007](../adr/0007-lightweight-matching-and-onnx-strategy.md).

## Giao diện

- Không thay đổi giao diện người dùng.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: tiền xử lý tensor `224×224 NCHW float32` chuẩn ImageNet, chuẩn hóa L2 vector, cắt ngưỡng `[0.0, 1.0]`, và kiểm tra xác định việc fallback về `LightweightImageScorer` + ghi log `WARNING` khi thiếu `onnxruntime` hoặc thiếu file `.onnx`.
- Benchmark test (optional marker `@pytest.mark.onnx`): xác nhận `--compare-scorers lightweight_v10,onnx_v10` chạy tái lập trên 36 cặp.

## Ngoài phạm vi

- Không chạy `onnxruntime` trực tiếp trong container Render Free 512 MB RAM.
