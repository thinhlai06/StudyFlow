# US-02: Đăng ký, Đăng nhập JWT Cookie HttpOnly & Phân quyền RBAC

| Mục | Giá trị |
|---|---|
| Module | `auth` |
| Ưu tiên | Must |
| Story point | 3 |
| Sprint | Sprint 1 |
| Phụ trách | Thịnh |
| Phụ thuộc | `US-01` (`platform/ports.py`) |

## Bối cảnh

CampusFind cần phân định danh tính rõ ràng giữa Sinh viên/Cán bộ (`USER`) và Kiểm duyệt viên (`MODERATOR`) để bảo vệ ảnh gốc, gắn trách nhiệm nhật ký kiểm toán và chống chiếm đoạt phiên đăng nhập.

## User story

Là sinh viên hoặc kiểm duyệt viên, tôi muốn đăng ký, đăng nhập và duy trì phiên làm việc an toàn qua cookie để đăng tin, gửi yêu cầu nhận đồ hoặc kiểm duyệt đúng vai trò của mình.

## Tiêu chí chấp nhận (AC)

1. **Given** người dùng nhập email hợp lệ (khớp `ALLOWED_EMAIL_DOMAINS` nếu được cấu hình), họ tên `>= 2` ký tự và mật khẩu `>= 8` ký tự **When** gọi `POST /api/v1/auth/register` **Then** hệ thống băm mật khẩu bằng Argon2id (`19 MiB, t=2, p=1`), tạo tài khoản vai trò `USER` (bỏ qua mọi trường `role` từ client), trả `201 Created` và đặt cookie `access_token` (`HttpOnly`, 15p), `refresh_token` (`HttpOnly`, 7 ngày), `csrf_token`.
2. **Given** email đã tồn tại **When** đăng ký trùng **Then** trả `409 Conflict` (`ProblemDetails`).
3. **Given** tài khoản hợp lệ **When** gọi `POST /api/v1/auth/login` **Then** trả `200 OK` và xoay mới `csrf_token`; sai mật khẩu trả `401 Unauthorized` (không tiết lộ email có tồn tại hay không).
4. **Given** 2 tab trình duyệt đồng thời gọi `POST /api/v1/auth/refresh` với cùng một `refresh_token` trong vòng 10 giây **When** tab 1 đã xoay sang token mới **Then** tab 2 không làm thu hồi toàn bộ `family_id`; nếu token cũ bị gửi lại sau `> 10 giây`, toàn bộ `family_id` bị thu hồi (`401`).
5. **Given** tài khoản `USER` gọi endpoint chỉ dành cho `MODERATOR`, hoặc gửi request ghi thiếu/sai `X-CSRF-Token` **When** gửi request **Then** trả `403 Forbidden`.
6. **Given** vượt quá `10 req/phút/IP` vào `/auth/login` hoặc `/auth/register` **When** gửi tiếp **Then** trả `429 Too Many Requests`.
7. **Given** `APP_ENV=demo` **When** mở màn hình Đăng nhập **Then** hiện banner học thuật và chỉ có nút điền nhanh tài khoản Sinh viên mẫu (không điền nhanh mật khẩu Moderator).

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| POST | `/api/v1/auth/register` | Đăng ký `USER` |
| POST | `/api/v1/auth/login` | Đăng nhập, cấp cookie phiên |
| POST | `/api/v1/auth/refresh` | Xoay vòng Refresh Token (ân hạn 10s) |
| POST | `/api/v1/auth/logout` | Thu hồi `family_id` và xóa cookie |
| GET | `/api/v1/auth/me` | Lấy hồ sơ hiện tại |

## Dữ liệu & Luật áp dụng

- Bảng `users`, `refresh_tokens` (migration riêng, nhãn `migration`).
- Seed CLI `python -m backend.app.seed` tạo 1 Moderator + 2 Student mẫu idempotent.
- Tuân thủ `R1`, `R10`, `R12`.

## Giao diện

- Trang Đăng nhập / Đăng ký giữ tham số `?next=` để đưa Guest quay lại đúng báo cáo sau khi đăng nhập (`docs/ux/ui-ux-spec.md`).

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: Argon2id params `19 MiB`, JWT expiry `15m`, `ALLOWED_EMAIL_DOMAINS` filter, single-flight refresh logic.
- Integration test: register/login/logout, CSRF missing (`403`), RBAC (`USER` vs `MODERATOR`), refresh race trong 10s vs reuse sau 10s, rate limit `429`.
- Trình duyệt: đăng nhập giữ `?next=/reports/{id}` trên `390×844` và `1280×768`, 0 lỗi Console.

## Ngoài phạm vi

- Không làm xác thực email SMTP, quên mật khẩu hay trang quản trị phân quyền `ADMIN` trong v1.0.
