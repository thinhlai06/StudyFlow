# ADR-0002: PostgreSQL ở mọi môi trường, Neon khi deploy

- Trạng thái: Đã chấp nhận
- Ngày: 2026-12-07
- Người quyết định: Thịnh (SM)

## Bối cảnh

Bản kế hoạch v4 dùng SQL Server. Host Docker miễn phí không cung cấp SQL Server, và nhóm cần một cơ sở dữ liệu miễn phí có thể dùng cho link demo. Quyết định được đổi trước khi có migration đầu tiên nên không tốn công chuyển.

## Quyết định

Dùng **PostgreSQL** với EF Core 10 và Npgsql ở cả phát triển (Docker local), CI (service container) và triển khai (**Neon**, Free plan). Dùng một database, tách dữ liệu bằng `OwnerId` (Global Query Filter).

## Phương án đã cân nhắc

| Phương án | Ưu điểm | Nhược điểm |
|---|---|---|
| SQL Server (v4) | Quen với EF | Không có host miễn phí dùng Docker; image nặng cho máy cá nhân |
| SQLite | Không cần server | Đĩa của Render là tạm thời, mất dữ liệu; không khớp môi trường deploy |
| PostgreSQL trên Neon (chọn) | Miễn phí, chuẩn, giống dev và CI, tự ngủ khi rảnh | Giới hạn 1 GB, 100 CU-giờ mỗi tháng, kết nối lại sau khi tự tạm dừng |
| Supabase Postgres | Miễn phí, chuẩn | Dự phòng, dự án nhiều tính năng không dùng |

## Hệ quả

- Tốt: một loại DB ở mọi nơi nên ít lệch hành vi. Kiểu dữ liệu rõ ràng (`uuid`, `timestamptz`, `date`): xem [data-dictionary.md](../data/data-dictionary.md).
- Đánh đổi: Neon tự tạm dừng sau 5 phút không hoạt động nên request đầu chậm thêm vài trăm ms. 1 GB đủ cho trần R9 nhưng phải theo dõi dung lượng ([deployment.md](../architecture/deployment.md)).
- Việc tiếp theo: tên bảng và cột PascalCase theo mặc định EF; SQL thô phải bọc dấu ngoặc kép.

## Phương án dự phòng

Supabase Postgres free (cùng Npgsql, chỉ đổi chuỗi kết nối).
