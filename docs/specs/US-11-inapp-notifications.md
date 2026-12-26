# US-11: Trung tâm Thông báo In-App & Cổng `IEmailSender`

| Mục | Giá trị |
|---|---|
| Module | `notifications` |
| Ưu tiên | Must |
| Story point | 3 |
| Sprint | Sprint 1 *(đưa lên Sprint 1 để mở khóa trực tiếp `US-05` AC#6)* |
| Phụ trách | Dũng |
| Phụ thuộc | `US-01`, `US-02`, `US-08` |

## Bối cảnh

Người dùng cần được thông báo ngay trong ứng dụng mỗi khi hệ thống tìm thấy gợi ý khớp mới, có người bấm *"Tôi nhặt được món này"*, hoặc Kiểm duyệt viên hỏi thêm bằng chứng / phê duyệt / từ chối / thu hồi duyệt Claim.

## User story

Là sinh viên hoặc kiểm duyệt viên, tôi muốn nhận và quản lý thông báo In-App kèm số lượng chưa đọc để không bỏ lỡ gợi ý khớp hay yêu cầu bổ sung bằng chứng.

## Tiêu chí chấp nhận (AC)

1. **Given** các sự kiện nghiệp vụ phát sinh v1.0 (`MATCH_FOUND`, `LOST_HINT_FOUND`, `CLAIM_SUBMITTED`, `CLAIM_SUPPLEMENTED`, `CLAIM_NEED_MORE_INFO`, `CLAIM_APPROVED`, `CLAIM_REJECTED`, `CLAIM_REVOKED`, `HANDOVER_COMPLETED`, `REPORT_REMOVED`) **When** gọi `INotificationService.notify(...)` **Then** ghi đúng 1 bản ghi vào `notifications` cho đúng `user_id` đích, đồng thời gọi `IEmailSender` (`LogEmailSender` ở v1.0). *(Loại `REPORT_EXPIRED` được bổ sung ở `CR-01` / `US-21`.)*
2. **Given** người dùng đã đăng nhập **When** gọi `GET /api/v1/notifications?page=1&pageSize=20` (`pageSize <= 50`) **Then** trả `200 OK` gồm danh sách thông báo của riêng người dùng đó (sắp `created_at DESC`) kèm `unreadCount` chính xác; Guest gọi trả `401 Unauthorized`.
3. **Given** người dùng bấm vào một thông báo hoặc bấm *"Đánh dấu đã đọc tất cả"* **When** gọi `PATCH /api/v1/notifications/{notificationId}/read` hoặc `POST /api/v1/notifications/read-all` (kèm `X-CSRF-Token`) **Then** trả `204 No Content` (idempotent nếu thông báo đã đọc sẵn), giảm `unreadCount` chính xác; thiếu CSRF hoặc người dùng khác đánh dấu thông báo không thuộc mình trả **`403 Forbidden`**; ID không tồn tại trả **`404 Not Found`**; Guest trả **`401 Unauthorized`**.
4. **Given** trình duyệt đang mở ở tab hiển thị (`document.visibilityState === 'visible'`) **When** người dùng đang đăng nhập **Then** frontend cập nhật `unreadCount` theo chu kỳ `60 giây` và khi focus lại cửa sổ (không gọi polling khi tab ẩn hoặc khi Guest để không làm Neon thức liên tục).

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/v1/notifications` | Danh sách thông báo & số chưa đọc |
| PATCH | `/api/v1/notifications/{notificationId}/read` | Đánh dấu 1 thông báo đã đọc |
| POST | `/api/v1/notifications/read-all` | Đánh dấu tất cả đã đọc |

## Dữ liệu & Luật áp dụng

- `0005_notifications.py` và `backend/app/modules/notifications/` gồm `domain/policy.py`, `application/service.py`, `infrastructure/repository.py`, `presentation/http.py` và `ports.py`. Khởi tạo dịch vụ trong `composition_root.py`. Bên gọi quyết định commit. Bộ gửi phiên bản đầu chỉ ghi nhật ký chung, không ghi địa chỉ, tiêu đề hay nội dung.
- Phân trang mặc định 20 dòng, tối đa 50, trang tính từ 1. Sắp xếp giảm dần theo thời gian rồi mã. Trang vượt phạm vi vẫn trả tổng toàn hộp thư. Không nhận mã người dùng từ trình duyệt.

- **Migration sở hữu:** Tạo bảng `notifications` (kèm `FK -> users.id ON DELETE CASCADE`, `CHECK` trên `type`, và chỉ mục `idx_notifications_user_unread (user_id, is_read, created_at DESC)`).
- Công bố `INotificationService` và `IEmailSender` trong `notifications/ports.py` (`notifications -> auth.ports` là cạnh cùng tầng T1 duy nhất được phép). Tuân thủ `R1`, `R10`, `R11`.

## Giao diện

- `frontend/src/features/notifications/NotificationPopover.tsx`, `notifications.css` và `NotificationPopover.test.tsx` kết nối với `shared/AppShell.tsx`. Lần đầu tải khi đã đăng nhập và tab hiển thị. Không gọi chồng khi lấy lại tiêu điểm. Dừng lịch và hủy yêu cầu đọc khi tab ẩn. Dùng phím Esc để đóng và trả tiêu điểm về chuông. Chỉ chuyển đến đường dẫn nội bộ sau khi đánh dấu thành công.

- `NotificationPopover` (`docs/ux/components.md` & `ui-ux-spec.md` §4.5): biểu tượng chuông `Bell` trên vỏ Postal Indigo + badge đỏ (`1..9`, `9+`); desktop dropdown `360px`, mobile `375px–390px` sheet toàn chiều rộng; bấm 1 mục đánh dấu đọc và điều hướng thẳng tới `targetUrl`.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: `LogEmailSender`, kiểm tra quyền sở hữu thông báo.
- Integration test: Guest (`401`), không CSRF (`403`), người khác đánh dấu đọc nhận `403`, ID không tồn tại nhận `404`, gọi lại `read` trả `204` idempotent, kiểm `unreadCount` trước/sau `read-all`.
- Trình duyệt: kiểm tra chuông + sheet/dropdown + đánh dấu đã đọc ở `390×844` và `1280×768`.

## Ngoài phạm vi

- Không tích hợp WebSocket real-time và không gửi email SMTP/HTTP thật trong v1.0 (chỉ giữ cổng `IEmailSender` sạch để mở rộng ở v1.2).
