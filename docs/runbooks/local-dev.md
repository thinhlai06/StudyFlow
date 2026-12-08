# Chạy StudyFlow trên máy của bạn

Hai cách: bằng Docker (một lệnh, có sẵn PostgreSQL) hoặc bằng `dotnet run`. Chỉ cần PostgreSQL cục bộ; không cần tài khoản hay khóa của dịch vụ đám mây nào. **Không** ghi chuỗi kết nối hay mật khẩu vào file trong repo (repo công khai): dùng biến môi trường.

## Cần có

- .NET SDK 10 (xem `global.json`)
- Docker Desktop (cách 1, và để chạy integration test nhanh nhất)
- Công cụ cục bộ của repo: `dotnet tool restore` (cài `dotnet-ef` và `libman` đúng phiên bản, không cài global)

## Cách 1: Docker (khuyên dùng)

Từ thư mục gốc repo:

```bash
docker compose -f ci-cd/docker/docker-compose.yml up --build
```

- Web: http://localhost:5080 (kiểm tra sống: http://localhost:5080/health)
- PostgreSQL: `127.0.0.1:5432`, database `studyflow`, người dùng `postgres`. Mật khẩu mặc định chỉ dùng cục bộ; muốn đổi, đặt biến `POSTGRES_PASSWORD` trước khi chạy.
- Dữ liệu nằm trong volume `studyflow-pgdata` nên **còn nguyên sau khi tắt và bật lại** container.

Tắt: `docker compose -f ci-cd/docker/docker-compose.yml down`. Xóa luôn dữ liệu (không hoàn tác): thêm `-v`.

Container chạy bằng người dùng không phải root và có `HEALTHCHECK` gọi `/health`. Xem trạng thái: `docker ps` (cột STATUS ghi `healthy`).

### Tạo bảng trong database

Ứng dụng **tự migrate khi khởi động** ([US-02](../specs/US-02-anonymous-space.md)): bảng được tạo hoặc cập nhật trước khi nhận request, và hai bản chạy cùng lúc trên một database là an toàn (khóa migration của EF Core). Tắt bằng cấu hình `Database:MigrateOnStartup=false` (biến môi trường `Database__MigrateOnStartup=false`). Migrate lỗi, kể cả thiếu `ConnectionStrings__Default`, thì tiến trình dừng và log nêu lý do (không in chuỗi kết nối). Không cần chạy `dotnet ef database update` bằng tay nữa.

## Cách 2: `dotnet run`

Cần một PostgreSQL đang chạy (ví dụ chỉ bật `db` của compose: `docker compose -f ci-cd/docker/docker-compose.yml up -d db`), rồi đặt `ConnectionStrings__Default` như trên và:

```bash
dotnet run --project src/StudyFlow.Web
```

Mở http://localhost:5080. Cần đặt `ConnectionStrings__Default`: ứng dụng migrate khi khởi động và mọi trang đều tìm hoặc tạo không gian ẩn danh trong database, nên thiếu chuỗi kết nối thì ứng dụng dừng ngay lúc khởi động. Cookie `studyflow_owner` có cờ `Secure` ngoài môi trường `Development`; Chrome, Edge, Firefox vẫn nhận trên `http://localhost`, còn Safari thì không (dùng `dotnet run` ở `Development`).

## Chạy test

```bash
dotnet build
ConnectionStrings__Default="Host=localhost;Port=5432;Database=studyflow;Username=postgres;Password=<mật khẩu>" dotnet test
```

Integration test tự tạo một database riêng cho mỗi lớp test (tên `studyflow_it_...`), chạy migration thật rồi xóa; không đụng dữ liệu trong database `studyflow` của bạn. Chưa đặt `ConnectionStrings__Default` thì các test cần database sẽ báo lỗi rõ ràng; Domain.Tests, Application.Tests và Architecture.Tests không cần database.

## Thêm migration (khi bạn thêm hoặc đổi bảng)

```bash
dotnet ef migrations add <TenMigration> --project src/StudyFlow.Infrastructure --startup-project src/StudyFlow.Web --output-dir Persistence/Migrations
```

Một PR một migration, dán nhãn `migration`, **không sửa migration đã merge**. Quy ước đầy đủ: [hexagonal-guide.md](../architecture/hexagonal-guide.md), mục "Phần nền dùng chung".

## Sự cố thường gặp

| Triệu chứng | Cách xử lý |
|---|---|
| `port is already allocated` ở 5432 hoặc 5080 | Máy đang chạy PostgreSQL hoặc web khác. Tắt nó, hoặc đổi cổng bên trái trong `ports:` của compose |
| Ứng dụng dừng ngay khi khởi động | Thiếu hoặc sai `ConnectionStrings__Default`, hoặc migrate lỗi: đọc log (không chứa chuỗi kết nối) |
| Integration test báo thiếu `ConnectionStrings__Default` | Đặt biến môi trường như mục "Chạy test" |
| `docker compose` không kết nối được Docker | Mở Docker Desktop và đợi nó khởi động xong |
