# ADR-0004: Không gian ẩn danh bằng cookie, không đăng nhập

- Trạng thái: Đã chấp nhận
- Ngày: 2026-12-07
- Người quyết định: Thịnh (SM)

## Bối cảnh

Học sinh ngại đăng ký và lo lộ thông tin cá nhân ([02-personas-pain-points.md](../ba/02-personas-pain-points.md), giả định chưa kiểm chứng). Nhóm cần demo nhanh, không có thời gian làm hệ thống tài khoản, quên mật khẩu, xác thực email. Nhưng dữ liệu của mỗi người vẫn phải tách biệt hoàn toàn.

## Quyết định

Không có tài khoản. Lần đầu truy cập, server sinh mã 128-bit ngẫu nhiên (`OwnerId`), tạo bản ghi `Owners` và đặt cookie `HttpOnly`, `Secure`, `SameSite=Lax`, hạn 1 năm. `OwnerId` chỉ đến từ cookie phía server qua port `ICurrentOwner`, không bao giờ từ client. Mọi bảng (trừ `Owners`) có `OwnerId` và chịu Global Query Filter của EF Core (R1). Sao lưu và khôi phục JSON (US-06) và mã chuyển máy (US-10, Could) thay cho đồng bộ tài khoản.

## Phương án đã cân nhắc

| Phương án | Ưu điểm | Nhược điểm |
|---|---|---|
| Tài khoản email và mật khẩu | Đồng bộ nhiều máy, khôi phục được | Tốn công; thu thập dữ liệu cá nhân; người dùng ngại đăng ký |
| Đăng nhập Google/OAuth | Ít việc về mật khẩu | Cần cấu hình OAuth; vẫn là đăng nhập |
| Chỉ lưu `localStorage` | Không cần server | Không dùng chung giữa các module qua DB, khó thống kê, dễ mất |
| Cookie ẩn danh + DB (chọn) | Mở link là dùng; vẫn có dữ liệu phía server | Mất cookie thì mất không gian; ai có cookie là có toàn quyền |

## Hệ quả

- Tốt: không thu thập danh tính; vào dùng ngay.
- Đánh đổi: xóa cookie hoặc đổi máy thì mất không gian, giảm nhẹ bằng US-06 và US-10. Cách duy nhất bảo vệ dữ liệu là cô lập theo `OwnerId` nên mọi US có dữ liệu mới phải có test hai không gian ([security.md](../architecture/security.md)).
- Rủi ro: không gian bỏ hoang làm đầy 1 GB của Neon; giảm bằng trần R9 và dọn sau 180 ngày (US-07).
