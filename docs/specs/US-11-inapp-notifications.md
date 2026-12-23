# US-11: Trung tâm Thông báo In-App & Cổng `IEmailSender`

| Mục | Giá trị |
|---|---|
| Module | `notifications` |
| Ưu tiên | Must |
| Story point | 3 |
| Sprint | Sprint 2 |
| Phụ trách | Dũng |
| Phụ thuộc | `US-01`, `US-02` |

## Bối cảnh

Người dùng cần được thông báo ngay trong ứng dụng mỗi khi hệ thống tìm thấy gợi ý khớp mới, có người bấm *"Tôi nhặt được món này"*, hoặc Kiểm duyệt viên hỏi thêm bằng chứng / phê duyệt / từ chối / thu hồi duyệt Claim.

## User story

Là sinh viên hoặc kiểm duyệt viên, tôi muốn nhận và quản lý thông báo In-App kèm số lượng chưa đọc để không bỏ lỡ gợi ý khớp hay yêu cầu bổ sung bằng chứng.

## Tiêu chí chấp nhận (AC)

1. **Given** các sự kiện nghiệp vụ phát sinh (`MATCH_FOUND`, `LOST_HINT_FOUND`, `CLAIM_SUBMITTED`, `CLAIM_NEED_MORE_INFO`, `CLAIM_APPROVED`, `CLAIM_REJECTED`, `CLAIM_REVOKED`, `HANDOVER_COMPLETED`, `REPORT_REMOVED`) **When** gọi `INotificationService.notify(...)` **Then** ghi đúng 1 bản ghi vào `notifications` cho đúng `user_id` đích, đồng thời gọi `IEmailSender` (`LogEmailSender` ở v1.0).
2. **Given** người dùng đã đăng nhập **When** gọi `GET /api/v1/notifications` **Then** trả danh sách thông báo của riêng người dùng đó (sắp mới nhất trước, phân trang) kèm `unreadCount`.
3. **Given** người dùng bấm vào một thông báo hoặc bấm *"Đánh dấu đã đọc tất cả"* **When** gọi `PATCH /api/v1/notifications/{id}/read` hoặc `POST /api/v1/notifications/read-all` **Then** trả `204 No Content`, giảm `unreadCount` chính xác; người dùng khác gọi đánh dấu thông báo không thuộc mình nhận `403`/`404`.
4. **Given** trình duyệt đang mở ở tab hiển thị (`document.visibilityState === 'visible'`) **When** người dùng đang đăng nhập **Then** frontend cập nhật `unreadCount` theo chu kỳ `60 giây` và khi focus lại cửa sổ (không gọi polling khi tab ẩn hoặc khi Guest để không làm Neon thức liên tục).

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/v1/notifications` | Danh sách thông báo & số chưa đọc |
| PATCH | `/api/v1/notifications/{notificationId}/read` | Đánh dấu 1 thông báo đã đọc |
| POST | `/api/v1/notifications/read-all` | Đánh dấu tất cả đã đọc |

## Dữ liệu & Luật áp dụng

- Bảng `notifications` (index `idx_notifications_user_unread`).
- Công bố `INotificationService` và `IEmailSender` trong `notifications/ports.py`. Tuân thủ `R1`, `R10`, `R11`.

## Giao diện

- Biểu tượng chuông trên vỏ Postal Indigo + badge đỏ đếm số chưa đọc; popover danh sách gọn bấm là điều hướng thẳng tới `targetUrl`.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: `LogEmailSender`, tách biệt quyền sở hữu thông báo.
- Integration test: 2 người dùng không xem hay đánh dấu đọc được thông báo của nhau; kiểm tra `unreadCount` trước/sau `read-all`.
- Trình duyệt: kiểm tra chuông + đánh dấu đã đọc ở `390×844` và `1280×768`.

## Ngoài phạm vi

- Không tích hợp WebSocket real-time và không gửi email SMTP/HTTP thật trong v1.0 (chỉ giữ cổng `IEmailSender` sạch để mở rộng).
