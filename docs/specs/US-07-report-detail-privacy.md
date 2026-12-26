# US-07: Xem Chi tiết Báo cáo Phân tầng Riêng tư & Nút "Tôi nhặt được món này"

| Mục | Giá trị |
|---|---|
| Module | `reports` |
| Ưu tiên | Must |
| Story point | 2 |
| Sprint | Sprint 1 |
| Phụ trách | Quang Anh *(sub-task module `reports`)* |
| Phụ thuộc | `US-05`, `US-06`, `US-08` |

## Bối cảnh

Khi người dùng bấm vào một báo cáo trên bảng tin, hệ thống phải phân định chặt dữ liệu và URL ảnh trả về theo đúng vai trò (Guest, User khác, chủ tin, Moderator) để ngăn tuyệt đối rò rỉ `orig.webp` hay thông tin cá nhân, đồng thời tạo lối tắt an toàn khi người nhặt thấy một tin báo mất `LOST` trùng khớp.

## User story

Là khách hoặc sinh viên, tôi muốn xem chi tiết báo cáo công khai an toàn và bấm *"Tôi nhặt được món này"* trên tin báo mất để chuyển nhanh sang biểu mẫu báo nhặt liên kết qua Kiểm duyệt viên.

## Tiêu chí chấp nhận (AC)

1. **Given** gọi `GET /api/v1/reports/{reportId}` (xác thực tùy chọn `accessCookie`) **When** người gọi là Guest hoặc User khác (`isOwner=false`) **Then** trả `200 OK` theo schema **`PublicReportDetail`** (hoàn toàn không có `ownerDetails`, `secretVerificationNote`, `privateProofNote`, `deskName`, `deskLockerDetail`, `finderContactInfo`, `claimCount`; với tin `CLOSED`/`REMOVED` trả `404 Not Found` cho người không phải chủ tin/Moderator); khi người gọi là chính chủ tin (`isOwner=true`) **Then** trả **`OwnerReportDetail`** kèm `ownerDetails` (chứa ghi chú bí mật/cấu hình bàn giao để xem lại và nạp form sửa). Trường `canSubmitClaim` được tính chính xác: `isAuthenticated && type == FOUND && status IN ('OPEN', 'UNDER_VERIFICATION') && !isOwner`.
2. **Given** gọi `GET /api/v1/reports/{reportId}/images/{imageId}/url?variant=public` **When** báo cáo đang hiển thị hợp lệ (`404` nếu `CLOSED`/`REMOVED` với người ngoài) **Then** trả `200 OK` Presigned GET hạn **15 phút** (`public, max-age=600`): với `LOST` trả ảnh công khai đã xóa EXIF; với `FOUND` có `blur_public_photo=true` trả `blur.webp`; với `FOUND` thuộc 5 danh mục không nhạy cảm có `blur_public_photo=false` trả ảnh công khai không mờ.
3. **Given** gọi `GET /api/v1/reports/{reportId}/images/{imageId}/url?variant=orig` trên tin `FOUND` đang `blur_public_photo=true` **When** người gọi là Guest **Then** trả `401 Unauthorized`; khi người gọi là User khác hoặc Claimant (kể cả đã `APPROVED`) **Then** trả `403 Forbidden`; khi người gọi là chính `found_report.reporter_id` hoặc `MODERATOR` **Then** trả `200 OK` Presigned GET hạn **5 phút** kèm `Cache-Control: private, no-store`. *(Với `LOST` hoặc `FOUND` đã tắt che mờ `blur_public_photo=false`, `variant=orig` trả cùng ảnh công khai đã xóa EXIF miễn báo cáo chưa `CLOSED`/`REMOVED` với người ngoài.)*
4. **Given** người dùng bấm *"Tôi nhặt được món này"* trên trang chi tiết tin `LOST` đang `OPEN` **When** đang là Guest **Then** chuyển sang Đăng nhập giữ `?next=` rồi mở form tạo `FOUND` điền sẵn `categoryCode`, `zoneCode` và `hintLostReportId` (không hiển thị liên hệ của người mất).
5. **Given** tin `FOUND` đang `UNDER_VERIFICATION` **When** mở trang chi tiết **Then** hiển thị `NoticeBanner` Indigo trấn an *"Món đồ đang có yêu cầu chờ duyệt. Nếu đây là đồ của bạn, bạn vẫn có thể gửi bằng chứng để Kiểm duyệt viên đối chiếu."* và giữ nút gửi Claim hoạt động (nếu `canSubmitClaim=true`).

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/v1/reports/{reportId}` | Chi tiết báo cáo (`PublicReportDetail` hoặc `OwnerReportDetail`) |
| GET | `/api/v1/reports/{reportId}/images/{imageId}/url` | Ký Presigned URL (`public` 15m / `orig` 5m `private, no-store`) |

## Dữ liệu & Luật áp dụng

- Tuân thủ `R1`–`R4`, `R7`, `R11`. Dùng lại dữ liệu và chính sách ảnh của US-04/05. `backend/app/modules/reports/presentation/reports.py` trả `Cache-Control: private, no-store` và `Vary: Cookie` cho JSON chi tiết và JSON chứa URL, phân biệt với chính sách bộ nhớ đệm của chính tệp ảnh. Không đổi bảng.

## Giao diện

- `frontend/src/app/App.tsx` mở `features/reports/ReportDetail.tsx` cho `/reports/:id`, dùng `reportClient.ts` và `detail.css`. Kiểm tra phiên trước khi tải tin, bỏ ảnh gốc khi chuyển ảnh hoặc ẩn. Chỉ hiển thị trường riêng của chính chủ sau khi họ mở phần thông tin riêng. Khi tin đang mở, chủ tin có thể sửa, đóng hoặc xác nhận đã tìm thấy đồ với tin mất.
- Tin mất đang mở của người khác dẫn tới `/reports/new?type=FOUND` kèm mã tin gợi ý, danh mục và khu vực nếu có. Khách qua đăng nhập giữ đường dẫn đích. Với tin nhặt được, nút xác minh mở hướng dẫn chuẩn bị bằng chứng riêng tư. Biểu mẫu và thao tác gửi thuộc US-12. Tin đã kết thúc chỉ cho xem.
- Hiển thị `ChainOfCustodyStrip` tương ứng loại/trạng thái hồ sơ, `BlurredPrivacyImage` có fallback `ImageOff` + nút `Tải lại` khi Presigned URL hết hạn, nút bật/tắt `Xem ảnh gốc của tôi` (`Eye`/`EyeOff`) riêng cho chính chủ tin `FOUND`, và CTA rõ ràng theo loại tin (`Gửi xác minh` cho `FOUND`, `Tôi nhặt được món này` cho `LOST`).

## Kiểm thử (TDD — Viết trước khi code)

- Tệp kiểm thử `backend/tests/integration/test_report_detail.py` và `frontend/src/features/reports/ReportDetail.test.tsx`.
- Integration test (bắt buộc bảo mật): kiểm đủ ma trận 4 vai trò (Guest, User khác, Chủ tin/Finder, Moderator) trên cả `GET /reports/{reportId}` (`PublicReportDetail` vs `OwnerReportDetail`, `canSubmitClaim`) và `variant=public|orig` (`401`/`403`/`404`/`200`), kiểm tra `CLOSED`/`REMOVED` trả `404` cho người ngoài.
- Trình duyệt: bấm từ Guest → Login → quay đúng form `FOUND` có sẵn `hintLostReportId`.

## Ngoài phạm vi

- Màn hình nộp Claim chi tiết cài đặt ở `US-12`.
