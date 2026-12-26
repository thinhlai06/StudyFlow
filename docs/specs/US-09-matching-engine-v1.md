# US-09: Trích xuất Đặc trưng Ảnh & Matching Engine Đa tín hiệu v1.0

| Mục | Giá trị |
|---|---|
| Module | `matching` |
| Ưu tiên | Must |
| Story point | 5 |
| Sprint | Sprint 2 |
| Phụ trách | Thịnh |
| Phụ thuộc | `US-03`, `US-04`, `US-05`, `US-11` |

## Bối cảnh

Lõi thông minh của CampusFind phải tự động ghép cặp `LOST` ↔ `FOUND` chính xác trên tiếng Việt (có dấu và không dấu), kết hợp đặc trưng ảnh gọn nhẹ trong giới hạn 512 MB RAM và ngữ cảnh khu vực/thời gian khuôn viên, đồng thời chống tuyệt đối rò rỉ `secret_verification_note`.

## User story

Là hệ thống CampusFind, tôi muốn trích xuất đặc trưng ảnh khi tải lên và tính điểm xếp hạng khớp đa tín hiệu mỗi khi có báo cáo mới (hoặc khi người dùng/Moderator yêu cầu tính lại) để thông báo kịp thời cho chủ đồ.

## Tiêu chí chấp nhận (AC)

1. **Given** báo cáo tải ảnh lên qua `IImageFeaturePort` (nối `LightweightImageFeatureAdapter` thay cho `NoOpImageFeatureAdapter` của S1 tại `composition_root.py`) **When** trích xuất bằng `Pillow + numpy` (0 OpenCV) **Then** sinh ra và lưu vào `report_images`: `hsv_histogram` (Center-Weighted `0.65 * center_60% + 0.35 * full` trên lưới `8×4×4 = 128` bin), `edge_orientation_32` (Sobel 2×2×8 chuẩn hóa L2) và `phash_hex` (64-bit) trong `< 50 ms/ảnh`. *(Nếu gặp ảnh cũ từ S1 có cột vector `NULL`, bộ chấm coi ảnh đó chưa có vector và tự chuyển sang trọng số thiếu ảnh.)*
2. **Given** 2 văn bản tiếng Việt khác dấu hoặc có từ đồng nghĩa (`"đồng hồ"`, `"dong ho"`, `"ví"`, `"bóp"`) **When** tính `S_text` (dùng hàm chuẩn hóa chung `platform/domain/text_norm.py` & `ITextFeaturePort`) **Then** đổi `đ -> d` trước NFD, bỏ stop-words báo mất/nhặt, tính `max(sim(accented), 0.95 * sim(ascii))` trên Word(1,2)-gram + Char 3-gram (`title` trọng số ×2, tối đa 2.000 term); thay đổi `secret_verification_note` hoặc `private_proof_note` **không làm đổi `S_text` hay `public_reasons`** (`R3`).
3. **Given** cặp `LOST` ↔ `FOUND` **When** tính `S_image` và `S_context` **Then**:
   - `S_image = 0.55*CenterHSV(Histogram Intersection 8×4×4) + 0.35*EdgeOrientation32(Cosine) + 0.10*CalibratedPHash` với `CalibratedPHash = max(0.0, (1 - hamming/64 - 0.55) / 0.45)`; nhiều ảnh: `0.75*max_pair + 0.25*mean_top2` (khi `n_pairs == 1`, `mean_top2 = max_pair`).
   - Đặt **`Δ = (found.occurred_at - lost.occurred_at)` tính theo ngày**. `S_context = 0.45*C_cat(8x8) + 0.30*C_loc(8-zone graph, NULL=0.50) + 0.25*C_time(Δ>=0: exp(-Δ/7); -14<=Δ<0: 0.65*exp(Δ/3))`, loại bỏ tuyệt đối cặp `Δ < -14 ngày`.
4. **Given** cặp đủ ảnh 2 phía vs thiếu ảnh ít nhất 1 phía **When** tổng hợp `S_total` **Then** áp dụng Dynamic Weighting (`0.50/0.25/0.25` vs `0.70/0.30`) và **Low-Text Gate** (nếu `S_text < 0.15` và thiếu ảnh hoặc `S_image < 0.40` → đóng trần `S_total <= 0.45`).
5. **Given** sự kiện `ReportPublishedEvent` **When** `IMatchingService` chạy (best-effort sau khi `reports` đã commit) trên tối đa 200 ứng viên mở trong `±60 ngày` (khác `reporter_id`, danh mục tương hợp; trạng thái hợp lệ: `LOST` đang `OPEN` và `FOUND` đang `OPEN` hoặc `UNDER_VERIFICATION`) **Then** upsert các cặp `>= 0.55` vào `match_candidates` (`scorer_version='v1.0'`), phát thông báo In-App `MATCH_FOUND` cho chủ tin `LOST` (chỉ với cặp mới vượt ngưỡng, không gửi trùng), và thời gian P95 `< 250 ms`.
6. **Given** chủ báo cáo (`LOST` hoặc `FOUND`) hoặc `MODERATOR` gọi `POST /api/v1/reports/{reportId}/matches/recompute` **When** báo cáo còn hoạt động (`OPEN` hoặc `UNDER_VERIFICATION`) **Then** tính lại và upsert `match_candidates` (bảo toàn cờ `is_dismissed_by_loser`, không gửi trùng thông báo `MATCH_FOUND` cho cặp cũ), trả `200 OK` (`MatchListResponse` chiếu đúng vai trò `USER` vs `MODERATOR`). Người ngoài gọi trả `403`, không tồn tại trả `404`, báo cáo đã kết thúc (`RESOLVED`/`CLOSED`/`REMOVED`) trả `409`, vượt `5 req/phút/user` trả `429`.

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| POST | `/api/v1/reports/{reportId}/matches/recompute` | Tính lại gợi ý khớp cho báo cáo (`5 req/phút/user`) |

## Dữ liệu & Luật áp dụng

- **Migration sở hữu:** Tạo bảng `match_candidates` kèm `CHECK (lost_report_id <> found_report_id)`, `CHECK` biên điểm `[0.0, 1.0]`, `UNIQUE (lost_report_id, found_report_id)` và 2 chỉ mục `idx_match_lost_score`, `idx_match_found_score`.
- Nối `IImageFeaturePort`, `ITextFeaturePort` và lắng nghe `ReportPublishedEvent` tại `composition_root.py` (0 import từ `reports` sang `matching`; `matching` được phép import `auth.ports`, `reports.ports`, `notifications.ports`, `platform`).
- Tuân thủ `R3`, `R4`, `R8`, `R10`, `R12`.

## Chi tiết triển khai và kiểm chứng

- `reports/infrastructure/images.py` giải mã một lần, xoay theo EXIF, giới hạn cạnh 1280 px và xóa siêu dữ liệu. Trong cùng giới hạn hai lượt xử lý đồng thời, `reports/application/reports.py` dùng bộ chuẩn bị ảnh để truyền ảnh RGB sạch qua `IImageFeaturePort` trước khi nén WebP. Bản gốc và bản mờ đều sinh từ ảnh này. Đo riêng thời gian gọi cổng trích xuất, ghi riêng thời gian xử lý toàn bộ ảnh gồm giải mã và nén.
- Bộ chuyển đổi trong `matching/domain/images.py` chuẩn hóa ảnh màu về 100×100 để chia chính xác vùng giữa 60×60. Hướng biên vô hướng chia 8 khoảng trên nửa vòng tròn, trọng số theo độ lớn gradient. Ảnh phẳng có véc-tơ biên bằng không. Tính pHash từ ảnh xám gốc thu về 32×32 theo ADR-0011.
- `matching/domain/terms.py` lưu số lần xuất hiện của từ, cặp từ và cụm ba ký tự từ trường công khai. Tiêu đề tính hai lần, không ghép qua biên trường. Dùng tối đa 2.000 đặc trưng theo tần suất rồi thứ tự từ điển. Tính riêng cosine có dấu và không dấu, dùng IDF làm trơn `1 + ln((N+1)/(df+1))` trên 80 mô tả tổng hợp cố định trong `backend/evaluation/dataset/background_corpus.json` theo giao thức đánh giá. Với tin cũ, tái tạo đặc trưng từ trường công khai khi đọc. Không dùng mã hồ sơ hoặc ghi chú riêng.
- `matching/domain/scorer.py` quy đổi khoảng cách theo US-03 AC3. Lần lượt 0, 1, 2 và từ 3 bước nhận 1,00, 0,60, 0,30 và 0,15. Không rõ khu vực nhận 0,50.
- `reports/infrastructure/matching.py` cung cấp dữ liệu cho cổng đọc của báo cáo. Lọc trước khi giới hạn theo khoảng cách thời gian đến tin nguồn, gần nhất trước, phá hòa bằng mã định danh. Lấy ảnh và chính sách làm mờ cùng phiên đọc. Không truy vấn kho ảnh để chấm lại.
- `matching/application/service.py` và `matching/infrastructure/repository.py` lưu cặp qua `0007_match_candidates.py`. Nếu sau khi sửa tin, cặp không còn trong kết quả đạt ngưỡng thì đặt `is_current=false`. Khi khớp lại, dùng cùng định danh và giữ cờ ẩn. Thông báo khớp chỉ phát lần đầu, độc lập với thông báo liên kết thủ công của US-05. Lỗi xử lý sự kiện không đảo ngược tin đã lưu.
- `matching/presentation/http.py` trả cùng cấu trúc với US-10, tối đa 10 gợi ý còn hiệu lực, ưu tiên điểm cao. Kiểm thử tại `backend/tests/unit/test_matching.py` và `backend/tests/integration/test_matching_api.py`.

## Giao diện

- Không có màn hình riêng (hiển thị và nút `"Tính lại gợi ý"` nằm ở `US-10`).

## Kiểm thử (TDD — Viết trước khi code)

- Đối chiếu pHash theo [ADR-0011](../adr/0011-production-phash.md), cùng ảnh đầu vào và cùng thứ tự bit.

- Unit test (`matching/domain/`): `đ -> d`, không tụt trần `0.707`, Center-HSV `8×4×4` Histogram Intersection, HOG-lite 32d, `CalibratedPHash`, `n_pairs == 1`, dấu `Δ = found - lost` qua ranh giới ngày `UTC+7` & biên `-14 ngày`, Low-Text Gate, Dynamic Weighting, vector `NULL` từ S1, bất biến không dùng `secret_verification_note`.
- Integration test: đăng `LOST` rồi đăng `FOUND` khớp (cả `OPEN` và `UNDER_VERIFICATION`) → tự tạo `match_candidates` và `notifications` `MATCH_FOUND`; 2 tin cùng `reporter_id` không tự ghép; `POST /recompute` kiểm đủ `200`/`403`/`404`/`409`/`429` và bảo toàn `is_dismissed_by_loser`.

## Ngoài phạm vi

- Không chạy ONNX (thuộc `US-20`) và không áp phạt xung đột hãng/màu `v1.1` (thuộc `CR-01` / `US-21`).
