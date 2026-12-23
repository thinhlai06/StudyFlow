# US-04: Đăng, Sửa và Đóng/Hoàn tất Tin Báo Mất (`LOST`) kèm Ghi chú Chứng minh Riêng

| Mục | Giá trị |
|---|---|
| Module | `reports` |
| Ưu tiên | Must |
| Story point | 3 |
| Sprint | Sprint 1 |
| Phụ trách | Hiếu |
| Phụ thuộc | `US-02`, `US-03` |

## Bối cảnh

Sinh viên bị mất đồ cần đăng tin nhanh với mô tả chung để nhận gợi ý khớp tự động, nhưng phải tách riêng đặc điểm bí mật (`private_proof_note`) để tránh kẻ gian đọc tin `LOST` công khai rồi mạo danh đi nhận đồ thay.

## User story

Là sinh viên bị mất đồ, tôi muốn đăng, chỉnh sửa, bổ sung/xóa ảnh và tự đóng hoặc đánh dấu đã tìm thấy báo cáo `LOST` kèm ghi chú chứng minh riêng để hệ thống tìm đồ giúp tôi mà không lộ thông tin nhạy cảm công khai.

## Tiêu chí chấp nhận (AC)

1. **Given** người dùng đã đăng nhập **When** gửi `POST /api/v1/reports` với `type=LOST`, `categoryCode` hợp lệ, `title` (`5..160` ký tự), `publicDescription` (`<= 2000`), `occurredAt` nằm trong `[now_utc - 365 ngày, now_utc + 15 phút]` (ngoài biên trả `422`), tùy chọn `zoneCode` (`null` = *"Không nhớ rõ khu vực"*), `privateProofNote` (`<= 1000`) và `0..3` ảnh `<= 5 MB` **Then** hệ thống kiểm magic bytes (`JPEG`/`PNG`/`WEBP`), xóa EXIF/GPS, nén WebP (`<= 1280px`) upload lên Storage ngoài DB tx, sinh `case_code` từ `lost_case_code_seq` (`LST-xxxx`), tạo `search_text_ascii` từ trường công khai (qua `platform/domain/text_norm.py`), lưu `reports` (`status=OPEN`) + `report_images` (cột vector ảnh nullable qua `NoOpImageFeatureAdapter` ở S1), phát `ReportPublishedEvent` và trả `201 Created` (`OwnerReportDetail`).
2. **Given** tin `LOST` đã đăng **When** người dùng khác hoặc Guest xem tin **Then** trả `PublicReportDetail` **không chứa** `ownerDetails`, `privateProofNote`, hay email/SĐT; chỉ chính chủ tin nhận `OwnerReportDetail` chứa `ownerDetails.privateProofNote`.
3. **Given** chủ tin `LOST` đang `OPEN` **When** gọi `PATCH /api/v1/reports/{reportId}` **Then** cập nhật thành công (`200 OK`, cập nhật lại `search_text_ascii`/`text_term_counts` và phát `ReportPublishedEvent`), và khi gọi `POST /api/v1/reports/{reportId}/images` hoặc `DELETE /api/v1/reports/{reportId}/images/{imageId}` thì thêm (tổng `<= 3`) hoặc xóa ảnh (đưa R2 key vào `storage_cleanup_queue`). **When** gọi `POST /api/v1/reports/{reportId}/close` với thân mặc định `{ "resolution": "CLOSED" }` hoặc `{ "resolution": "RESOLVED" }` (*"Tôi đã tìm thấy đồ rồi"*) **Then** chuyển sang `CLOSED` hoặc `RESOLVED` (đặt `resolved_at = now_utc` và phát `LostReportResolvedEvent` để `claims` tự rút các Claim mở gắn `lost_report_id` này). Người dùng khác gọi trả `403 Forbidden`; gọi khi `status != OPEN` trả `409 Conflict`.
4. **Given** người dùng đã có 10 tin `OPEN`, gửi quá `5 tin/giờ`, hoặc vượt `20 ảnh/giờ/user` **When** tạo tin/tải ảnh mới **Then** trả `429 Too Many Requests` (`R12`).
5. **Given** người dùng gõ chuỗi 8–12 số (SĐT/MSSV/CCCD) vào mô tả công khai trên form **When** bấm gửi **Then** `PiiGuardTextarea` hiện cảnh báo đỏ nội tuyến và **chặn gửi** cho đến khi người dùng xóa chuỗi nhạy cảm hoặc tích xác nhận ngoại lệ.

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| POST | `/api/v1/reports` | Tạo tin `LOST` (multipart/form-data → `OwnerReportDetail`) |
| PATCH | `/api/v1/reports/{reportId}` | Sửa tin `LOST` đang `OPEN` |
| POST | `/api/v1/reports/{reportId}/images` | Thêm ảnh cho tin đang `OPEN` (tổng `<= 3`) |
| DELETE | `/api/v1/reports/{reportId}/images/{imageId}` | Xóa ảnh của tin đang `OPEN` (xếp hàng dọn R2) |
| POST | `/api/v1/reports/{reportId}/close` | Chủ tin đóng (`CLOSED`) hoặc xác nhận đã tìm thấy (`RESOLVED`) |

## Dữ liệu & Luật áp dụng

- **Migration sở hữu:** Tạo bảng `reports`, `report_images`, 2 sequence `found_case_code_seq`/`lost_case_code_seq`, các `CHECK` bất biến và chỉ mục `idx_reports_public_created`, `idx_reports_search_trgm` (`pg_trgm`), `idx_reports_feed`, `idx_reports_reporter`, `idx_reports_category_zone`. Các cột đặc trưng ảnh (`hsv_histogram`, `edge_orientation_32`, `phash_hex`) đặt **`NULL` cho phép** để chạy trơn tru ở Sprint 1 trước `US-09`.
- Công bố `IImageFeaturePort`, `ITextFeaturePort`, `IReportReadPort`, `IReportStatusPort` trong `reports/ports.py`.
- Tuân thủ `R1`, `R2`, `R3`, `R4`, `R7`, `R9`, `R10`, `R12`.

## Giao diện

- Nén/resize ảnh qua `<canvas>` trước khi upload (`<= 1280px`, `< 600 KB`), hiển thị `PiiGuardTextarea`, hỗ trợ chọn *"Không nhớ rõ khu vực"* và mốc ngày gợi ý *"chọn ngày gần nhất bạn còn thấy đồ"*.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: biên `occurredAt` (`-365d .. +15m` → `422`), xóa EXIF/GPS, cắt stream `> 5 MB`, sai magic bytes, `search_text_ascii` & `text_term_counts` không chứa `private_proof_note`, chặn `PATCH`/`close` khi `status != OPEN`.
- Integration test: tạo/sửa/thêm-xóa ảnh/đóng & tự đánh dấu `RESOLVED` cho `LOST`, người khác sửa bị `403`, DTO công khai không chứa `ownerDetails`, kiểm tra rollback xóa object R2 khi DB lỗi, rate limit `429`.
- Trình duyệt: đăng tin `LOST` trên Mobile `390×844` kèm ảnh nén, kiểm `PiiGuardTextarea` chặn gửi, 0 lỗi Console.

## Ngoài phạm vi

- Nghiệp vụ ảnh làm mờ, che MSSV và nơi giữ đồ của tin `FOUND` thuộc `US-05`.
