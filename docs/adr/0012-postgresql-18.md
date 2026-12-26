# ADR-0012. Dùng PostgreSQL 18 theo dự án Neon hiện có

- Trạng thái đã chấp nhận
- Ngày 2026-12-26
- Người quyết định là chủ kho

## Bối cảnh

[ADR-0002](0002-tech-stack-react-fastapi-postgres.md) chọn PostgreSQL 16. Dự án Neon Free có sẵn của StudyFlow chạy PostgreSQL 18. [Neon xác định phiên bản chính khi tạo dự án](https://neon.com/docs/postgresql/postgres-version-support). CampusFind chưa phát hành migration nào.

## Quyết định

Thay phần phiên bản PostgreSQL trong ADR-0002 bằng 18 cho Neon, Compose và CI. Giữ SQLAlchemy 2.0 đồng bộ, psycopg 3, Alembic, kiểu dữ liệu và thứ tự khóa của R5. [Neon hỗ trợ pg_trgm](https://neon.com/docs/extensions/pg-extensions) trên cả hai phiên bản. Không cần thay đổi hợp đồng HTTP.

## Phương án đã cân nhắc

| Phương án | Ưu điểm | Hạn chế |
|---|---|---|
| Giữ phiên bản 16 ở local và CI | Dùng lại image đã có | Khác phiên bản máy chủ đích khi thử migration và khóa |
| Đồng bộ ở phiên bản 18 | Dùng lại dự án Neon và kiểm tra đúng phiên bản đích | Cần volume riêng cho PostgreSQL 18 khi chạy cục bộ |

## Hệ quả

- Khi triển khai, dùng database riêng `campusfind` trong dự án hiện có. [Neon cho phép nhiều database trên cùng một nhánh](https://neon.com/docs/manage/databases). Giữ nguyên `neondb`. Dung lượng dùng chung trong dự án.
- [Image Docker PostgreSQL 18](https://hub.docker.com/_/postgres) lưu dữ liệu ở `/var/lib/postgresql/18/docker`. Compose gắn volume mới vào `/var/lib/postgresql`. Giữ nguyên volume cũ, không dùng trực tiếp tệp dữ liệu của phiên bản 16 cho phiên bản 18.
- CI kiểm tra cấu hình Compose, phiên bản máy chủ và khả năng tạo `pg_trgm` trong một giao dịch được hoàn tác. Các lần chạy CI chỉ dùng PostgreSQL của runner.

## Phương án dự phòng

Nếu kiểm thử tương thích thất bại, dừng phát hành. Có thể chạy lại cấu hình 16 ở commit trước với volume 16 còn nguyên. Nếu cần dữ liệu cũ, sao lưu và thử khôi phục vào một database riêng trước khi chuyển đổi. Không hạ phiên bản tại chỗ.
