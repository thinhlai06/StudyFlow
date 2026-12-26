# US-05: Đăng & Quản lý Tin Nhặt được (`FOUND`) kèm Che mờ R2 & Bảo vệ PII

| Mục | Giá trị |
|---|---|
| Module | `reports` |
| Ưu tiên | Must |
| Story point | 4 |
| Sprint | Sprint 1 |
| Phụ trách | Hiếu |
| Phụ thuộc | `US-03`, `US-04`, `US-11` (`notifications/ports.py`) |

## Bối cảnh

Người nhặt đồ thường rất bận khi thao tác trên điện thoại nhưng đây lại là nguồn dữ liệu nhạy cảm nhất cần bảo vệ khỏi nạn nhận vơ (làm mờ ảnh `FOUND`, ẩn ghi chú bí mật, ẩn số tủ/liên hệ, che MSSV trên thẻ sinh viên).

## User story

Là sinh viên hoặc nhân viên quầy nhặt được đồ, tôi muốn đăng tin `FOUND` trong 2 bước gọn nhẹ để hệ thống tự bảo vệ ảnh gốc, ẩn thông tin liên hệ và chỉ cho Kiểm duyệt viên đối chiếu.

## Tiêu chí chấp nhận (AC)

1. **Given** người nhặt chọn một trong 3 danh mục nhạy cảm (`ELECTRONICS`, `WALLET_MONEY`, `DOCUMENTS_CARDS`) **When** gửi `POST /api/v1/reports` với `type=FOUND` và `0..3` ảnh `<= 5 MB` (kể cả client truyền `blurPublicPhoto=false`) **Then** server **bắt buộc** `blur_public_photo = true`, sinh cả `orig.webp` (đã xóa EXIF, cạnh dài `<= 1280px`) lẫn `blur.webp` (thu nhỏ `<= 400px` rồi `GaussianBlur(radius=28)`, không nướng chữ vào ảnh) và lưu lên R2 Private ngoài DB tx (`case_code = FND-xxxx` từ `found_case_code_seq`, trả `201 Created` `OwnerReportDetail`).
2. **Given** người nhặt chọn 1 trong 5 danh mục còn lại **When** đăng tin `FOUND` **Then** `blur_public_photo` mặc định `true` và cho phép người nhặt chọn `false` (khi `false`, `variant=public` phục vụ ảnh công khai không mờ đã xóa EXIF).
3. **Given** danh mục là `DOCUMENTS_CARDS` **When** người nhặt nhập tên trên thẻ trong tiêu đề và tùy chọn nhập `maskedIdentifier` (VD `***044`) **Then** backend kiểm định cứng `maskedIdentifier` phải khớp `^\*{2,}[0-9A-Za-z]{2,4}$` và cấm chuỗi `>= 5` chữ số liên tiếp (trả `422 Unprocessable Entity` nếu truyền MSSV/CCCD trần như `"22520044"`; bỏ qua/từ chối `maskedIdentifier` nếu danh mục không phải `DOCUMENTS_CARDS`), bảng tin công khai hiển thị tên trên thẻ + badge `MSSV ***044`, và `PiiGuardTextarea` chặn chuyển bước 2 nếu gõ chuỗi 8–12 số vào tiêu đề/mô tả công khai.
4. **Given** `type=FOUND` **When** thiếu `handoverMode` (`400`), hoặc `DROPPED_AT_DESK` thiếu `deskName` (`400`), hoặc `HELD_BY_FINDER` thiếu `finderContactInfo` (`400`), hoặc danh mục nhạy cảm + `HELD_BY_FINDER` thiếu `secretVerificationNote >= 10` ký tự (`400`/`422`), hoặc vượt `20 ảnh/giờ/user` (`429`) **Then** server từ chối rõ ràng theo chuẩn `ProblemDetails`.
5. **Given** tin `FOUND` đã rời trạng thái `OPEN` (`UNDER_VERIFICATION`, `AWAITING_HANDOVER`, `RESOLVED`, `CLOSED`, `REMOVED`) **When** người nhặt gọi `PATCH /api/v1/reports/{reportId}`, `POST/DELETE /reports/{reportId}/images`, hoặc `POST /api/v1/reports/{reportId}/close` (kể cả truyền `resolution=RESOLVED` lên tin `FOUND`) **Then** server từ chối toàn bộ với **`409 Conflict`** (`R7`).
6. **Given** người nhặt tạo `FOUND` có kèm `hintLostReportId` (từ nút *"Tôi nhặt được món này"*) **When** `hintLostReportId` hợp lệ (tồn tại, là `LOST`, đang `OPEN` và không phải của chính người nhặt; nếu không tồn tại trả `404`, là `FOUND`/không `OPEN` trả `409`, tự gợi ý tin mình trả `403`) **Then** hệ thống lưu liên kết và gửi thông báo In-App `LOST_HINT_FOUND` qua `INotificationService` cho chủ tin `LOST` đó (không mở liên hệ trực tiếp).

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| POST | `/api/v1/reports` | Tạo tin `FOUND` (multipart/form-data → `OwnerReportDetail`) |
| PATCH | `/api/v1/reports/{reportId}` | Cập nhật khi `status=OPEN` (khóa hoàn toàn `409` khi rời `OPEN`) |
| POST | `/api/v1/reports/{reportId}/images` | Bổ sung ảnh khi `status=OPEN` (tổng `<= 3`) |
| DELETE | `/api/v1/reports/{reportId}/images/{imageId}` | Xóa ảnh khi `status=OPEN` (xếp `storage_cleanup_queue`) |
| POST | `/api/v1/reports/{reportId}/close` | Tự đóng `CLOSED` khi `status=OPEN` (`RESOLVED` bị `409`) |

## Dữ liệu & Luật áp dụng

- Dùng lại cấu trúc của US-04. Trong `backend/app/modules/reports/`, thêm chính sách `domain/found.py`, dùng chung `domain/lost.py`, `application/reports.py`, `infrastructure/reports.py`, `infrastructure/images.py` và `presentation/reports.py`. Nối dịch vụ thông báo và tạo ảnh mờ tại `composition_root.py`.
- Kiểm tra cả khi sửa. Không cho dãy từ 8 chữ số trong tiêu đề hoặc mô tả công khai tin nhặt được. Nếu chuyển khỏi nhóm thẻ, tự bỏ mã đã che. Xóa trường riêng không còn phù hợp khi đổi cách giữ. Chỉ trường công khai vào chỉ mục. Thông báo chỉ dẫn đến `/reports/{reportId}`, không chứa thông tin liên hệ.
- Cả hai bản ảnh đều được tạo trước giao dịch. Dùng `GET /api/v1/reports/{reportId}/images/{imageId}/url` theo R2 và US-07. Khi bật che mờ, ngừng cấp liên kết công khai mới cho bản gốc. Liên kết công khai đã cấp trước đó có thể còn hiệu lực tối đa 15 phút.

- Đọc cấu hình che mờ và danh sách ảnh bằng một truy vấn nhất quán. Không dùng quyền công khai cũ để ký ảnh mới khi có người sửa tin đồng thời.
- Bảng `reports`, `report_images`; thực thi `R2`, `R3`, `R7`, `R9`, `R10`, `R12`.

## Giao diện

- `frontend/src/features/reports/FoundReport.tsx`, `found.css` và `FoundReport.test.tsx` dùng chung `LostReport.tsx`, `CatalogFields.tsx`, `reportClient.ts` tại `/reports/new` và `/reports/:id/edit`. Chọn loại tin, hoặc nhận sẵn `type`, `categoryCode`, `zoneCode`, `hintLostReportId` từ đường dẫn. Đặt huy hiệu mã đã che trong phần xem trước để dùng lại trên bảng tin US-06. Chỉnh ảnh lưu ngay khi sửa. Cảnh báo khi tắt che mờ.

- Form 2 bước (`docs/ux/ui-ux-spec.md` mục 4.2): Bước 1 đặt **1. Danh mục** trước **2. Ảnh & khóa che mờ** (đổi danh mục không nhảy cuộn, tự nén ảnh `<canvas>` `<= 1280px` `< 600 KB`, cập nhật placeholder theo danh mục, `PiiGuardTextarea` chặn chuyển bước khi còn cảnh báo PII); Bước 2 chọn nơi gửi đồ & Két xác minh kèm chip gợi ý theo danh mục.

## Kiểm thử (TDD — Viết trước khi code)

- Dùng chung bộ dữ liệu kiểm thử trong `backend/tests/integration/conftest.py` cho `test_lost_reports.py` và `test_found_reports.py`. Chính sách ở `backend/tests/unit/test_found_policy.py`.

- Unit test: ép `blur_public_photo=true` cho 3 nhóm nhạy cảm, kiểm kích thước `blur.webp <= 400px` không EXIF, regex backend `maskedIdentifier` từ chối MSSV trần (`422`), chặn mọi `PATCH`/ảnh/`close` khi `FOUND != OPEN` (`409`), ràng buộc `handoverMode` & `secretVerificationNote`.
- Integration test: tạo `FOUND` đủ 2 chế độ lưu giữ, kiểm DTO công khai không lộ `secretVerificationNote`/`deskLockerDetail`/`finderContactInfo`, kiểm `hintLostReportId` sinh bản ghi `LOST_HINT_FOUND` trong `notifications` (`US-11`), kiểm `DELETE image` đưa key vào `storage_cleanup_queue`.
- Trình duyệt: kiểm tra luồng 2 bước trên Mobile `390×844` (đổi danh mục không nhảy cuộn trang, cảnh báo PII chặn bước 2, hoàn tất đăng tin 0 lỗi Console).

## Ngoài phạm vi

- Chưa trả danh sách gợi ý khớp ra UI (thuộc `US-09`, `US-10`).
