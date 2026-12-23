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

Là sinh viên hoặc kiểm duyệt viên, tôi muốn đăng ký, đăng nhập, duy trì phiên làm việc an toàn qua cookie và đăng xuất sạch để sử dụng hệ thống đúng vai trò của mình.

## Tiêu chí chấp nhận (AC)

1. **Given** người dùng nhập email hợp lệ (`<= 255` ký tự, tự chuẩn hóa lowercase/trim, khớp `ALLOWED_EMAIL_DOMAINS` nếu được cấu hình), họ tên `2..120` ký tự và mật khẩu `8..128` ký tự **When** gọi `POST /api/v1/auth/register` **Then** hệ thống băm mật khẩu bằng Argon2id (`19 MiB, t=2, p=1`) chạy sau `BoundedSemaphore(2)`, tạo tài khoản vai trò `USER` (bỏ qua mọi trường `role` từ client), trả `201 Created` và đặt cookie `access_token` (`HttpOnly`, `SameSite=Lax`, `Path=/api`, 15p), `refresh_token` (`HttpOnly`, `SameSite=Lax`, `Path=/api/v1/auth`, 7 ngày), `csrf_token` (`HttpOnly=False`, `Path=/`), kèm `Secure=True` khi `COOKIE_SECURE=true`. Dữ liệu sai định dạng/domain hoặc mật khẩu `< 8` ký tự trả `400 Bad Request`.
2. **Given** email đã tồn tại (không phân biệt chữ hoa/thường) **When** đăng ký trùng **Then** trả `409 Conflict` (`ProblemDetails`).
3. **Given** tài khoản hợp lệ **When** gọi `POST /api/v1/auth/login` **Then** trả `200 OK` và xoay mới `csrf_token`; sai email/mật khẩu trả `401 Unauthorized` (không tiết lộ email có tồn tại hay không); thiếu/sai định dạng trường trả `400 Bad Request`.
4. **Given** `access_token` đã hết hạn hoặc vắng mặt và 2 tab trình duyệt đồng thời gọi `POST /api/v1/auth/refresh` xác thực bằng `refresh_token` cookie + header `X-CSRF-Token` **When** tab 1 đã xoay sang token mới trong vòng `<= 10 giây` **Then** tab 2 nhận `200 OK` cùng cookie `access_token` mới (giữ nguyên `refresh_token` đã xoay của trình duyệt và **không** thu hồi `family_id`); nếu token cũ bị gửi lại sau `> 10 giây`, toàn bộ `family_id` bị thu hồi và trả `401 Unauthorized`.
5. **Given** người dùng đã đăng nhập **When** gọi `GET /api/v1/auth/me` **Then** trả `200 OK` (`UserProfileResponse`); khi chưa đăng nhập hoặc token hết hạn trả `401 Unauthorized`. **When** gọi `POST /api/v1/auth/logout` (chấp nhận `refresh_token` cookie hoặc `access_token` cookie kèm `X-CSRF-Token`) **Then** thu hồi `family_id`, xóa các cookie phiên và trả `204 No Content` (thiếu/sai CSRF trả `403`).
6. **Given** tài khoản `USER` gọi endpoint chỉ dành cho `MODERATOR`, hoặc gửi request ghi đã đăng nhập thiếu/sai `X-CSRF-Token` / `Origin` ngoài `ALLOWED_ORIGINS` **When** gửi request **Then** trả `403 Forbidden`.
7. **Given** vượt quá `10 req/phút/IP` vào `/api/v1/auth/login` hoặc `/api/v1/auth/register` **When** gửi tiếp **Then** trả `429 Too Many Requests` (không áp giới hạn này lên `/auth/refresh`).
8. **Given** `GET /health` trả `demoMode: true` (`APP_ENV=demo`) **When** mở màn hình Đăng nhập **Then** hiện banner học thuật và chỉ có nút điền nhanh tài khoản Sinh viên mẫu (không điền nhanh mật khẩu Moderator).

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| POST | `/api/v1/auth/register` | Đăng ký `USER` |
| POST | `/api/v1/auth/login` | Đăng nhập, cấp cookie phiên |
| POST | `/api/v1/auth/refresh` | Xoay vòng Refresh Token (`refreshCookie` + `csrfHeader`, ân hạn 10s) |
| POST | `/api/v1/auth/logout` | Thu hồi `family_id` và xóa cookie |
| GET | `/api/v1/auth/me` | Lấy hồ sơ hiện tại |

## Dữ liệu & Luật áp dụng

- Bảng `users`, `refresh_tokens` (migration riêng, nhãn `migration`, `replaced_by_id FK -> refresh_tokens.id ON DELETE SET NULL`).
- Công bố `ICurrentUser` và `IUserLookup` (`get_by_id`, `get_by_ids`, `list_moderator_ids`) trong `auth/ports.py`.
- Seed CLI `python -m app.seed` đọc `SEED_MODERATOR_EMAIL`/`SEED_MODERATOR_PASSWORD` (fail-closed ở `APP_ENV=production` nếu thiếu; chỉ tạo thêm 2 tài khoản Sinh viên mẫu khi `APP_ENV IN ('local', 'demo')`).
- Tuân thủ `R1`, `R10`, `R12`.

## Giao diện

- Trang Đăng nhập / Đăng ký giữ tham số `?next=` để đưa Guest quay lại đúng báo cáo sau khi đăng nhập (`docs/ux/ui-ux-spec.md` mục 4.5).

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: Argon2id params `19 MiB` + `BoundedSemaphore(2)`, JWT expiry `15m`, validation `ALLOWED_EMAIL_DOMAINS` & password `< 8`, chuẩn hóa email lowercase.
- Integration test: register/login/me/logout, cookie flags (`HttpOnly`, `SameSite=Lax`, `Path`, `Secure`), CSRF missing (`403`), RBAC (`USER` vs `MODERATOR`), refresh khi `access_token` hết hạn, refresh race trong `<= 10s` (`200` không thu hồi family) vs reuse sau `> 10s` (`401` thu hồi family), rate limit `429`.
- Trình duyệt: đăng nhập giữ `?next=/reports/{id}` trên `390×844` và `1280×768`, 0 lỗi Console.

## Ngoài phạm vi

- Không làm xác thực email SMTP, quên mật khẩu hay trang quản trị phân quyền `ADMIN` trong v1.0.
