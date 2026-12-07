# Triển khai

Docker image chạy trên **Render** (Free Web Service), cơ sở dữ liệu **PostgreSQL trên Neon** (Free plan), CI/CD bằng **GitHub Actions**. Quyết định gốc: [ADR-0002](../adr/0002-postgresql-neon.md), [ADR-0003](../adr/0003-docker-render.md).

> **Trạng thái.** Dockerfile và `docker-compose` (S0-13), nối Render và Neon (US-03) **chưa có**. Tài liệu này mô tả đích đến và các giới hạn đã kiểm tra ở S0-01 (ngày 2026-12-06). Các mục ghi "chưa kiểm chứng" cần thử thật ở US-03. Điều khoản free tier thay đổi theo thời gian: kiểm tra lại trên trang chính thức trước khi dựa vào con số.

## Sơ đồ

```mermaid
flowchart LR
    DEV["Thành viên"] -- "PR" --> GH["GitHub main"]
    GH -- "CI xanh rồi merge" --> RD["Render Docker"]
    RD -- "TLS" --> NEON[("Neon PostgreSQL")]
    USER["Học sinh"] -- "HTTPS" --> RD
```

CI (build, test, kiểm tra kiến trúc, emoji, OpenAPI lint, gitleaks) phải xanh thì mới merge vào `main`; merge vào `main` thì Render deploy (làm ở US-03).

Tách rõ các môi trường:

| Môi trường | Ứng dụng | Cơ sở dữ liệu | Cần tài khoản? |
|---|---|---|---|
| Phát triển (mỗi thành viên) | `dotnet run --project src/StudyFlow.Web` hoặc `docker compose` | PostgreSQL local trong Docker | Không |
| CI | runner GitHub | PostgreSQL service container | Không |
| Thật (link cho người dùng) | Render, tự deploy khi merge vào `main` | Neon | Chỉ Thịnh quản trị |

Thành viên khác **không** cần tài khoản Render hay Neon: code và test trên máy mình, xem kết quả `main` ở link của Render.

## Docker

Dự kiến (S0-13): multi-stage build, image runtime `mcr.microsoft.com/dotnet/aspnet:10.0`, chạy bằng người dùng không phải root, lắng nghe cổng do biến `PORT` của Render cung cấp. `docker compose` chạy web và PostgreSQL local, có `healthcheck` gọi `/health`.

Điểm cần chú ý:

- Không ghi file ra đĩa. Filesystem của Render là tạm thời.
- Migration chạy khi khởi động (hoặc bước riêng) với biến kết nối từ môi trường; cách chọn do S0-11 quyết định và ghi lại trong spec.
- Bộ nhớ 512 MB: cần thử ASP.NET Core 10 và EF Core có chạy ổn khi demo (kiểm ở US-03).

## Biến môi trường

Không commit giá trị thật. Tên biến dưới đây là dự kiến, chốt ở S0-11 và S0-13.

| Biến | Dùng cho | Nơi đặt |
|---|---|---|
| `ConnectionStrings__Default` | Chuỗi kết nối PostgreSQL | Render (secret); local: `appsettings.Development.json` không chứa bí mật hoặc user-secrets |
| `ASPNETCORE_ENVIRONMENT` | `Development` hoặc `Production` | Render, compose |
| `PORT` | Cổng lắng nghe | Render đặt sẵn |

Chuỗi kết nối Neon bắt buộc TLS (`SSL Mode=Require`). Không in chuỗi kết nối vào log, issue hay PR.

## Giới hạn gói free (đọc ngày 2026-12-06)

### Render, Free Web Service ([render.com/docs/free](https://render.com/docs/free))

| Hạng mục | Giới hạn |
|---|---|
| Ngủ | Sau **15 phút** không có truy cập đến |
| Thức dậy | Khoảng **1 phút** |
| Giờ chạy | **750 giờ mỗi tháng cho cả workspace**; service đang ngủ không tính giờ |
| Hết giờ | Mọi Free web service bị tạm dừng đến đầu tháng sau |
| Tài nguyên | 0.1 CPU, 512 MB RAM |
| Hạn chế | Filesystem tạm, 1 instance, không SSH, chặn cổng ra 25/465/587, Render có thể khởi động lại bất kỳ lúc nào |
| Chưa kiểm chứng | Cách deploy bằng Docker image/deploy hook: trang Free không nhắc, thử ở US-03 |

### Neon, Free plan ([neon.com/faqs/free-plan-limits-and-quotas](https://neon.com/faqs/free-plan-limits-and-quotas))

| Hạng mục | Giới hạn |
|---|---|
| Dung lượng | 1 GB mỗi project |
| Compute | 100 CU-giờ mỗi project mỗi tháng |
| Tự tạm dừng | Sau 5 phút không hoạt động, kết nối lại sau vài trăm ms |
| Băng thông ra | 5 GB mỗi project mỗi tháng |
| Vượt giới hạn | Tạm dừng compute đến kỳ sau, hoặc lỗi khi ghi thêm khi vượt 1 GB. Không tính phí, không xóa dữ liệu |

### Hệ quả

1. **Cold start hai tầng**: Render ngủ sau 15 phút (thức khoảng 1 phút) và Neon ngủ sau 5 phút. **Trước buổi demo, mở link trước vài phút.**
2. Một service chạy liên tục gần hết 750 giờ của workspace: **chỉ nên có một Free web service** trong workspace. Ping `/health` định kỳ để giữ thức sẽ tiêu hết giờ, nên không dùng.
3. 1 GB đủ cho trần R9 (5.000 thẻ, 2.000 sự kiện, 1.000 việc, 50 mục nhạc mỗi không gian) với nhiều không gian nhỏ. Cần theo dõi dung lượng và dọn không gian bỏ hoang (US-07).
4. Không dùng Postgres miễn phí của Render (hết hạn sau 30 ngày).

## CI/CD

CI (`.github/workflows/ci.yml`) chạy trên mọi PR vào `main` và mọi push lên `main`. Năm check bắt buộc: `Build and test`, `No emoji`, `OpenAPI lint`, `Secret scan`, `PR title`. Chi tiết quy trình: [git-workflow.md](../process/git-workflow.md).

Deploy (làm ở US-03): khi merge vào `main` và CI xanh, Render build lại từ Dockerfile hoặc nhận image từ bước deploy của GitHub Actions. Phương án cụ thể chốt trong spec US-03 sau khi thử thật.

`/health` trả 200 khi ứng dụng sống; Render dùng làm health check.

## Phương án dự phòng

Nếu Render hoặc Neon không đáp ứng (điều khoản đổi, khó deploy bằng Docker): chuyển sang **Koyeb**, **Fly.io** hoặc **Azure Container Apps** (cùng Docker image), cơ sở dữ liệu dự phòng **Supabase Postgres free**. Vì chỉ dùng PostgreSQL chuẩn và không phụ thuộc tính năng riêng của Render hay Neon, việc chuyển chỉ là đổi biến môi trường và nơi chạy image.

## Việc cần làm tiếp

| Việc | Task |
|---|---|
| Dockerfile, `docker-compose.yml` | S0-13 |
| Nối Render và Neon, deploy tự động, đo RAM | US-03 |
| Xác nhận Docker hoạt động trên máy cả 4 người | S0-13 và ngày kickoff ([kickoff-sprint-1.md](../process/kickoff-sprint-1.md)) |
