# US-05: Đăng & Quản lý Tin Nhặt được (`FOUND`) kèm Che mờ R2 & Bảo vệ PII

| Mục | Giá trị |
|---|---|
| Module | `reports` |
| Ưu tiên | Must |
| Story point | 4 |
| Sprint | Sprint 1 |
| Phụ trách | Hiếu |
| Phụ thuộc | `US-03`, `US-04` |

## Bối cảnh

Người nhặt đồ thường rất bận (<45 giây thao tác trên điện thoại) nhưng đây lại là nguồn dữ liệu nhạy cảm nhất cần bảo vệ khỏi nạn nhận vơ (làm mờ ảnh `FOUND`, ẩn ghi chú bí mật, ẩn số tủ/liên hệ, che MSSV trên thẻ sinh viên).

## User story

Là sinh viên hoặc nhân viên quầy nhặt được đồ, tôi muốn đăng tin `FOUND` trong 2 bước gọn nhẹ để hệ thống tự bảo vệ ảnh gốc, ẩn thông tin liên hệ và chỉ cho Kiểm duyệt viên đối chiếu.

## Tiêu chí chấp nhận (AC)

1. **Given** người nhặt chọn một trong 3 danh mục nhạy cảm (`ELECTRONICS`, `WALLET_MONEY`, `DOCUMENTS_CARDS`) **When** gửi `POST /api/v1/reports` với `type=FOUND` (kể cả client truyền `blurPublicPhoto=false`) **Then** server **bắt buộc** `blur_public_photo = true`, sinh cả `orig.webp` (đã xóa EXIF) lẫn `blur.webp` (thu nhỏ `<= 400px` rồi `GaussianBlur(radius=28)`, không nướng chữ vào ảnh) và lưu lên R2 Private.
2. **Given** người nhặt chọn 1 trong 5 danh mục còn lại **When** đăng tin `FOUND` **Then** `blur_public_photo` mặc định `true` và cho phép người nhặt chọn `false` nếu muốn hiện rõ ảnh công khai.
3. **Given** danh mục là `DOCUMENTS_CARDS` **When** người nhặt nhập tên trên thẻ trong tiêu đề và nhập `maskedIdentifier` (VD `***044`) **Then** bảng tin công khai hiển thị tên trên thẻ và badge `MSSV ***044`, đồng thời form cảnh báo nếu người nhặt lỡ gõ chuỗi 8–12 số đầy đủ vào tiêu đề/mô tả công khai.
4. **Given** người nhặt chọn `handoverMode=DROPPED_AT_DESK` **When** gửi form **Then** bắt buộc có `deskName` (và tùy chọn `deskLockerDetail` chỉ Moderator xem); nếu chọn `HELD_BY_FINDER` thì bắt buộc có `finderContactInfo` (và tùy chọn `preferredMeetupNote`), đồng thời `secretVerificationNote` bắt buộc khi danh mục nhạy cảm + `HELD_BY_FINDER`.
5. **Given** tin `FOUND` đã rời `OPEN` (sang `UNDER_VERIFICATION` hoặc `AWAITING_HANDOVER`) **When** người nhặt gọi `PATCH` sửa `secretVerificationNote`/`blurPublicPhoto` hoặc gọi `POST /close` **Then** trả `409 Conflict` (`R7`).
6. **Given** người nhặt tạo `FOUND` có kèm `hintLostReportId` (từ nút *"Tôi nhặt được món này"*) **When** lưu thành công **Then** hệ thống gửi thông báo In-App `LOST_HINT_FOUND` cho chủ tin `LOST` đó (không mở liên hệ trực tiếp).

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| POST | `/api/v1/reports` | Tạo tin `FOUND` (multipart/form-data) |
| PATCH | `/api/v1/reports/{reportId}` | Cập nhật khi `status=OPEN` |
| POST | `/api/v1/reports/{reportId}/close` | Tự đóng khi `status=OPEN` |

## Dữ liệu & Luật áp dụng

- Bảng `reports`, `report_images`; thực thi `R2`, `R3`, `R7`, `R9`, `R10`, `R12`.

## Giao diện

- Form 2 bước (`docs/ux/ui-ux-spec.md` mục 4.2): Bước 1 đặt **1. Danh mục** trước **2. Ảnh & khóa che mờ** (đổi danh mục không nhảy cuộn, cập nhật placeholder theo danh mục, chặn chuyển bước khi thiếu tiêu đề hoặc còn cảnh báo PII nội tuyến); Bước 2 chọn nơi gửi đồ & Két xác minh kèm chip gợi ý theo danh mục.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: ép `blur_public_photo=true` cho 3 nhóm nhạy cảm, kiểm kích thước `blur.webp <= 400px`, chặn sửa/đóng khi `status != OPEN`, ràng buộc trường theo `handoverMode`.
- Integration test: tạo `FOUND` đầy đủ 2 chế độ lưu giữ, kiểm DTO công khai không lộ `secretVerificationNote`, `deskLockerDetail`, `finderContactInfo`; kiểm tra `hintLostReportId` sinh thông báo.
- Trình duyệt: hoàn tất quy trình 2 bước trên Mobile `390×844` trong `< 45 giây`, test PII warning.

## Ngoài phạm vi

- Chưa trả danh sách gợi ý khớp ra UI (thuộc `US-09`, `US-10`).
