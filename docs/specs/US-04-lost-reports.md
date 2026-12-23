# US-04: Đăng, Sửa và Đóng Tin Báo Mất (`LOST`) kèm Ghi chú Chứng minh Riêng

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

Là sinh viên bị mất đồ, tôi muốn đăng, chỉnh sửa và tự đóng báo cáo `LOST` kèm tối đa 3 ảnh và ghi chú chứng minh riêng để hệ thống tìm đồ giúp tôi mà không lộ thông tin nhạy cảm công khai.

## Tiêu chí chấp nhận (AC)

1. **Given** người dùng đã đăng nhập **When** gửi `POST /api/v1/reports` với `type=LOST`, `categoryCode`, `title`, `occurredAt` (không vượt quá `now + 15 phút`), tùy chọn `zoneCode` (cho phép `null` = *"Không nhớ rõ khu vực"*), `privateProofNote` và `0..3` ảnh `<= 5 MB` **Then** hệ thống kiểm magic bytes, xóa EXIF/GPS, nén WebP lên R2 (ngoài DB tx), lưu `reports` (`status=OPEN`, `case_code=LST-xxxx`), phát `ReportPublishedEvent` và trả `201 Created`.
2. **Given** tin `LOST` đã đăng **When** người dùng khác hoặc Guest xem tin **Then** `privateProofNote` và email/SĐT của người đăng **không có** trong phản hồi; chỉ chủ tin thấy `ownerPrivateProofNote`.
3. **Given** chủ tin `LOST` đang `OPEN` **When** gọi `PATCH /api/v1/reports/{id}` hoặc `POST /api/v1/reports/{id}/close` **Then** cập nhật thành công (`200 OK`) hoặc chuyển sang `CLOSED`; người dùng khác gọi trả `403 Forbidden`.
4. **Given** người dùng đã có 10 tin `OPEN` hoặc gửi quá `5 tin/giờ` **When** tạo thêm tin mới **Then** trả `429 Too Many Requests` (`R12`).
5. **Given** người dùng gõ chuỗi giống SĐT/MSSV/CCCD vào mô tả công khai trên form **When** bấm gửi **Then** giao diện hiện cảnh báo nội tuyến rõ ràng (khuyến nghị chuyển sang ô Ghi chú chứng minh riêng).

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| POST | `/api/v1/reports` | Tạo tin `LOST` (multipart/form-data) |
| PATCH | `/api/v1/reports/{reportId}` | Sửa tin `LOST` của chính mình |
| POST | `/api/v1/reports/{reportId}/close` | Chủ tin tự đóng tin `LOST` (`OPEN -> CLOSED`) |

## Dữ liệu & Luật áp dụng

- Bảng `reports`, `report_images`.
- Tuân thủ `R1`, `R2`, `R3`, `R4`, `R9`, `R10`, `R12`.

## Giao diện

- Nén/resize ảnh qua `<canvas>` trước khi upload (`<= 1400px`), hiển thị `PiiGuardTextarea`, hỗ trợ chọn *"Không nhớ rõ khu vực"* và mốc ngày gợi ý *"chọn ngày gần nhất bạn còn thấy đồ"*.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: kiểm tra `occurredAt` tương lai (`> now + 15m`), xóa EXIF/GPS, cắt stream `> 5 MB`, sai magic bytes, trích `text_term_counts` không chứa `private_proof_note`.
- Integration test: tạo/sửa/đóng `LOST`, người khác sửa bị `403`, DTO công khai không chứa `privateProofNote`, kiểm tra rollback xóa object R2 khi DB lỗi.
- Trình duyệt: đăng tin `LOST` trên Mobile `390×844` kèm ảnh nén, 0 lỗi Console.

## Ngoài phạm vi

- Chưa xử lý nghiệp vụ ảnh làm mờ và nơi giữ đồ của tin `FOUND` (thuộc `US-05`).
