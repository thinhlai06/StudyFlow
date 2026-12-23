# US-07: Xem Chi tiết Báo cáo Phân tầng Riêng tư & Nút "Tôi nhặt được món này"

| Mục | Giá trị |
|---|---|
| Module | `reports` |
| Ưu tiên | Must |
| Story point | 2 |
| Sprint | Sprint 1 |
| Phụ trách | Quang Anh |
| Phụ thuộc | `US-05`, `US-06` |

## Bối cảnh

Khi người dùng bấm vào một báo cáo trên bảng tin, hệ thống phải phân định chặt dữ liệu và URL ảnh trả về theo đúng vai trò (Guest, User khác, chủ tin, Moderator) để ngăn tuyệt đối rò rỉ `orig.webp` hay thông tin cá nhân, đồng thời tạo lối tắt an toàn khi người nhặt thấy một tin báo mất `LOST` trùng khớp.

## User story

Là khách hoặc sinh viên, tôi muốn xem chi tiết báo cáo công khai an toàn và bấm *"Tôi nhặt được món này"* trên tin báo mất để chuyển nhanh sang biểu mẫu báo nhặt liên kết qua Kiểm duyệt viên.

## Tiêu chí chấp nhận (AC)

1. **Given** Guest hoặc User khác gọi `GET /api/v1/reports/{id}` trên một tin `FOUND` nhạy cảm **When** phản hồi trả về **Then** chỉ trả ảnh `blur.webp` (Presigned URL 15 phút), ẩn `secretVerificationNote`, ẩn `deskName`/`deskLockerDetail`/`finderContactInfo`; với tin `CLOSED`/`REMOVED` trả `404` cho người ngoài.
2. **Given** Guest, User khác hoặc Claimant gọi `GET /api/v1/reports/{id}/images/{imgId}/url?variant=orig` trên tin `FOUND` **When** gửi request **Then** trả `401` (nếu Guest) hoặc `403 Forbidden` (nếu không phải Finder của tin đó và không phải Moderator).
3. **Given** Finder của chính tin `FOUND` hoặc Moderator gọi `variant=orig` **When** gửi request **Then** trả `200 OK` kèm Presigned URL hạn **5 phút** gắn `ResponseCacheControl="private, no-store"`.
4. **Given** người dùng bấm *"Tôi nhặt được món này"* trên trang chi tiết tin `LOST` **When** đang là Guest **Then** chuyển sang Đăng nhập giữ `?next=` rồi mở form tạo `FOUND` điền sẵn `categoryCode`, `zoneCode` và `hintLostReportId` (không hiển thị liên hệ của người mất).
5. **Given** tin `FOUND` đang `UNDER_VERIFICATION` **When** mở trang chi tiết **Then** hiển thị thông điệp trấn an *"Món đồ đang có yêu cầu chờ duyệt. Nếu đây là đồ của bạn, bạn vẫn có thể gửi bằng chứng để Kiểm duyệt viên đối chiếu."* và giữ nút gửi Claim hoạt động.

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/v1/reports/{reportId}` | Chi tiết báo cáo theo tầng quyền |
| GET | `/api/v1/reports/{reportId}/images/{imageId}/url` | Ký Presigned URL (`public` 15m / `orig` 5m private) |

## Dữ liệu & Luật áp dụng

- Tuân thủ `R2`, `R3`, `R11`.

## Giao diện

- Hiển thị `ChainOfCustodyStrip` tương ứng trạng thái hồ sơ, `BlurredPrivacyImage` có fallback khi Presigned URL hết hạn, và CTA rõ ràng theo loại tin (`Gửi xác minh` cho `FOUND`, `Tôi nhặt được món này` cho `LOST`).

## Kiểm thử (TDD — Viết trước khi code)

- Integration test (bắt buộc bảo mật): kiểm đủ 4 vai trò (Guest, User khác, Finder, Moderator) trên cả `GET /reports/{id}` và `variant=orig` (`401`/`403`/`200`).
- Trình duyệt: bấm từ Guest → Login → quay đúng form `FOUND` có sẵn `hintLostReportId`.

## Ngoài phạm vi

- Màn hình nộp Claim chi tiết cài đặt ở `US-12`.
