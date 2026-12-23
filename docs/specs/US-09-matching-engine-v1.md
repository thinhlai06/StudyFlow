# US-09: Trích xuất Đặc trưng Ảnh & Matching Engine Đa tín hiệu v1.0

| Mục | Giá trị |
|---|---|
| Module | `matching` |
| Ưu tiên | Must |
| Story point | 5 |
| Sprint | Sprint 2 |
| Phụ trách | Thịnh |
| Phụ thuộc | `US-03`, `US-04`, `US-05` |

## Bối cảnh

Lõi thông minh của CampusFind phải tự động ghép cặp `LOST` ↔ `FOUND` chính xác trên tiếng Việt (có dấu và không dấu), kết hợp đặc trưng ảnh gọn nhẹ trong giới hạn 512 MB RAM và ngữ cảnh khu vực/thời gian khuôn viên, đồng thời chống tuyệt đối rò rỉ `secret_verification_note`.

## User story

Là hệ thống CampusFind, tôi muốn trích xuất đặc trưng ảnh khi tải lên và tính điểm xếp hạng khớp đa tín hiệu mỗi khi có báo cáo mới để thông báo kịp thời cho chủ đồ.

## Tiêu chí chấp nhận (AC)

1. **Given** báo cáo tải ảnh lên qua `IImageFeaturePort` **When** trích xuất bằng `Pillow + numpy + imagehash` (0 OpenCV) **Then** sinh ra và lưu vào `report_images`: `hsv_histogram` (Center-Weighted `0.65 * center_60% + 0.35 * full`), `edge_orientation_32` (Sobel 2×2×8 chuẩn hóa L2) và `phash_hex` trong `< 50 ms/ảnh`.
2. **Given** 2 văn bản tiếng Việt khác dấu hoặc có từ đồng nghĩa (`"đồng hồ"`, `"dong ho"`, `"ví"`, `"bóp"`) **When** tính `S_text` **Then** đổi `đ -> d` trước NFD, bỏ stop-words báo mất/nhặt, tính `max(sim(accented), 0.95 * sim(ascii))` trên Word(1,2)-gram + Char 3-gram; thay đổi `secret_verification_note` hoặc `private_proof_note` **không làm đổi `S_text` hay `public_reasons`** (`R3`).
3. **Given** cặp `LOST` ↔ `FOUND` **When** tính `S_image` và `S_context` **Then** `S_image = 0.55*CenterHSV + 0.35*EdgeOrientation32 + 0.10*CalibratedPHash` (nhiều ảnh: `0.75*max + 0.25*mean_top2`); `S_context = 0.45*C_cat(8x8) + 0.30*C_loc(graph, NULL=0.50) + 0.25*C_time` (bất đối xứng, loại cặp `Δ < -14 ngày`).
4. **Given** cặp đủ ảnh 2 phía vs thiếu ảnh ít nhất 1 phía **When** tổng hợp `S_total` **Then** áp dụng Dynamic Weighting (`0.50/0.25/0.25` vs `0.70/0.30`) và **Low-Text Gate** (nếu `S_text < 0.15` và thiếu ảnh hoặc `S_image < 0.40` → đóng trần `S_total <= 0.45`).
5. **Given** sự kiện `ReportPublishedEvent` **When** `IMatchingService` chạy trên tối đa 200 ứng viên mở trong `±60 ngày` (khác `reporter_id`) **Then** lưu các cặp `>= 0.55` vào `match_candidates`, phát thông báo In-App `MATCH_FOUND` cho chủ tin `LOST`, và thời gian P95 `< 250 ms`.

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| POST | `/api/v1/reports/{reportId}/matches/recompute` | Tính lại gợi ý khớp cho báo cáo |

## Dữ liệu & Luật áp dụng

- Bảng `match_candidates`, nối `IImageFeaturePort` và lắng nghe `ReportPublishedEvent` ở `composition_root.py` (0 import từ `reports` sang `matching`).
- Tuân thủ `R3`, `R4`, `R8`, `R10`.

## Giao diện

- Không có màn hình riêng (hiển thị ở `US-10`).

## Kiểm thử (TDD — Viết trước khi code)

- Unit test (`matching/domain/`): `đ -> d`, không tụt trần `0.707`, Center-HSV, HOG-lite 32d, floor-calibrated pHash, `C_time` qua ranh giới ngày `UTC+7` & biên `-14 ngày`, Low-Text Gate, Dynamic Weighting, bất biến không dùng `secret_verification_note`.
- Integration test: đăng `LOST` rồi đăng `FOUND` khớp → tự tạo bản ghi `match_candidates` và bản ghi `notifications` `MATCH_FOUND`; 2 tin cùng `reporter_id` không tự ghép.

## Ngoài phạm vi

- Không chạy ONNX (thuộc `US-20`) và không áp phạt xung đột hãng/màu `v1.1` (thuộc `CR-01` / `US-21`).
