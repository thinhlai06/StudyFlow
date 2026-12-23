# ADR-0005: Xác thực JWT Cookie HttpOnly, Argon2id 19 MiB & Phân quyền 2 Vai trò

- Trạng thái: Đã chấp nhận
- Ngày: 2026-12-23
- Người quyết định: Thịnh

## Bối cảnh

CampusFind có dữ liệu nhạy cảm (ảnh gốc đồ nhặt, ghi chú bí mật, thông tin liên hệ và hàng đợi kiểm duyệt). Lưu JWT trong `localStorage` dễ bị đánh cắp qua XSS; cấu hình mặc định `64 MiB/hash` của `argon2-cffi` dễ gây OOM trên Render 512 MB RAM; xoay vòng Refresh Token thiếu xử lý song song sẽ đá người dùng khi mở nhiều tab.

## Quyết định

1. Phân quyền **2 vai trò** trong v1.0: `USER` (đăng ký tự do; mật khẩu `>= 8` ký tự; hỗ trợ whitelist `ALLOWED_EMAIL_DOMAINS`) và `MODERATOR` (seed qua `python -m app.seed` dùng biến `SEED_MODERATOR_*`, fail-closed ở `production`).
2. Mật khẩu băm bằng **Argon2id** cấu hình chuẩn OWASP tiết kiệm RAM (`memory_cost=19456`, `time_cost=2`, `parallelism=1`, ~19 MiB/hash) chạy sau `BoundedSemaphore(2)`.
3. Phát hành **Access Token (15 phút)** và **Refresh Token xoay vòng (7 ngày, lưu hash trong `refresh_tokens`)** qua cookie `HttpOnly`, `SameSite=Lax`, `Secure` (bật theo `COOKIE_SECURE`), kết hợp `csrf_token` double-submit header `X-CSRF-Token` và kiểm `Origin`/`Referer` (`ALLOWED_ORIGINS`). Riêng `/api/v1/auth/refresh` xác thực bằng `refreshCookie` + `csrfHeader` (không đòi `access_token` còn hạn).
4. Chống race đa tab bằng **single-flight mutex** ở React và **cửa sổ ân hạn 10 giây** trên dòng `refresh_tokens` khóa `SELECT ... FOR UPDATE`.

## Phương án đã cân nhắc

| Phương án | Ưu điểm | Nhược điểm |
|---|---|---|
| JWT trong `HttpOnly` Cookie + CSRF + 10s grace | An toàn trước XSS và CSRF; tương thích hoàn hảo mô hình 1 origin Render | Cần cấu hình `COOKIE_SECURE=false` khi chạy HTTP local |
| JWT trong `localStorage` + Bearer header | Dễ gọi bằng Postman | Dễ bị đánh cắp nếu có lỗ hổng XSS |
| 3 vai trò (`USER`, `MODERATOR`, `ADMIN`) kèm UI quản trị | Đầy đủ cho doanh nghiệp lớn | Tốn thêm SP không nằm trong yêu cầu tối thiểu 21 ngày |

## Hệ quả

- Màn hình đăng nhập hỗ trợ `?next=` để giữ ngữ cảnh cho Guest chuyển sang User.
- Ở `APP_ENV=demo`, chỉ cung cấp nút điền nhanh tài khoản Sinh viên; tài khoản Moderator dùng mật khẩu seed để tránh phá hoại hàng đợi kiểm duyệt trên link demo công khai.

## Phương án dự phòng

Có thể mở rộng thêm vai trò `ADMIN` và xác thực email qua cổng `IEmailSender` ở phiên bản sau mà không phá cấu trúc bảng `users`.
