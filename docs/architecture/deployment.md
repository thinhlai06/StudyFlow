# Triển khai

Docker image chạy trên **Render** (Free Web Service), cơ sở dữ liệu **PostgreSQL trên Neon** (Free plan), CI/CD bằng **GitHub Actions**. Quyết định gốc: [ADR-0002](../adr/0002-postgresql-neon.md), [ADR-0003](../adr/0003-docker-render.md).

> **Trạng thái.** Dockerfile và `docker-compose` (S0-13) đã có; quy trình CD (`cd.yml`, `smoke-test.sh`, `render.yaml`, [runbook deploy](../runbooks/deploy.md)) đã hoàn tất ở US-03. Bản chạy thật đang hoạt động tại `https://studyflow-2j33.onrender.com` (Render Free Existing Image: 0.1 CPU, 512 MB RAM, không đĩa bền vững, không SSH, không đòi thẻ). Số đo đã ghi nhận: deploy qua CD khoảng 2 phút (2026-12-10, PR #66), khởi động container khoảng 18 giây (2026-12-10, local 512 MB/0.1 CPU), cold start Render sau khi ngủ là 23,53 giây (`GET /health` trả `200`, đo ngày 2026-12-13), RAM 52 MiB lúc rảnh và 80 MiB sau tải, không OOM (2026-12-10, local 512 MB/0.1 CPU). Điều khoản free tier thay đổi theo thời gian: kiểm tra lại trên trang chính thức trước khi dựa vào con số.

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

Đã triển khai (S0-13, cập nhật US-03): multi-stage build, image runtime `mcr.microsoft.com/dotnet/aspnet:10.0`, chạy bằng người dùng không phải root (`$APP_UID`), nhận `ARG GIT_SHA=dev` gán `ENV APP_VERSION=$GIT_SHA`, lắng nghe cổng 8080 (`PORT=8080` trên Render). `docker compose` chạy web và PostgreSQL local, có `healthcheck` gọi `/health`.

Điểm cần chú ý:

- Không ghi file ra đĩa. Filesystem của Render là tạm thời (không đĩa bền vững trên gói Free).
- Migration chạy khi khởi động với biến `ConnectionStrings__Default` từ môi trường (US-02).
- Bộ nhớ 512 MB: số đo RAM thực tế đạt 52 MiB lúc rảnh và 80 MiB sau tải (không OOM, đo ngày 2026-12-10 trên image production giới hạn 512 MB RAM và 0.1 CPU).

## Biến môi trường

Không commit giá trị thật. Tên biến dưới đây là dự kiến, chốt ở S0-11 và S0-13.

| Biến | Dùng cho | Nơi đặt |
|---|---|---|
| `ConnectionStrings__Default` | Chuỗi kết nối PostgreSQL | Render (secret); local: `appsettings.Development.json` không chứa bí mật hoặc user-secrets |
| `ASPNETCORE_ENVIRONMENT` | `Development` hoặc `Production` | Render (`Production`), compose |
| `PORT` | Cổng lắng nghe (`8080`) | Render (`8080`) |
| `APP_VERSION` | Mã phiên bản trả qua header `X-StudyFlow-Version` | Đặt sẵn trong image qua `ARG GIT_SHA` (mặc định `dev`) |

Chuỗi kết nối Neon bắt buộc TLS (`SSL Mode=Require`). Không in chuỗi kết nối vào log, issue hay PR.

## Giới hạn gói free (đọc lại ngày 2026-12-09)

### Render, Free Web Service ([render.com/docs/free](https://render.com/docs/free))

| Hạng mục | Giới hạn |
|---|---|
| Ngủ | Sau **15 phút** không có truy cập đến |
| Thức dậy | **50 giây trở lên** (khoảng **1 phút**) |
| Giờ chạy | **750 giờ mỗi tháng cho cả workspace**; service đang ngủ không tính giờ |
| Hết giờ | Mọi Free web service bị tạm dừng đến đầu tháng sau (không tự tính phí) |
| Tài nguyên | 0.1 CPU, 512 MB RAM |
| Hạn chế | Không đĩa bền vững (filesystem tạm), 1 instance, không SSH, chặn cổng ra 25/465/587, Render có thể khởi động lại bất kỳ lúc nào |
| Deploy bằng image | **Đã kiểm ở US-03 (bước 1.3):** gói Free chọn được với **Existing Image** (`runtime: image`), không đòi thẻ; dùng Deploy Hook kèm `imgURL` trỏ GHCR công khai |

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

Deploy (`.github/workflows/cd.yml`, US-03): khi push vào `main` (hoặc chạy tay qua `workflow_dispatch`), job `build-push` build `ci-cd/docker/Dockerfile` với `GIT_SHA=${{ github.sha }}` và đẩy `ghcr.io/thinhlai06/studyflow:<sha>` cùng `:latest` lên GHCR. Job `deploy` (tự bỏ qua và giữ xanh khi chưa đặt secret/biến) gọi `RENDER_DEPLOY_HOOK_URL` kèm `imgURL` của commit, chờ `/health` trả `200` và header `X-StudyFlow-Version` khớp `github.sha`, rồi chạy `ci-cd/scripts/smoke-test.sh`. Chi tiết xem [runbook deploy](../runbooks/deploy.md).

`/health` trả 200 khi ứng dụng sống; Render dùng làm health check.

## Phương án dự phòng

Nếu Render hoặc Neon không đáp ứng (điều khoản đổi, khó deploy bằng Docker): chuyển sang **Koyeb**, **Fly.io** hoặc **Azure Container Apps** (cùng Docker image), cơ sở dữ liệu dự phòng **Supabase Postgres free**. Vì chỉ dùng PostgreSQL chuẩn và không phụ thuộc tính năng riêng của Render hay Neon, việc chuyển chỉ là đổi biến môi trường và nơi chạy image.

## Việc cần làm tiếp

| Việc | Task | Trạng thái |
|---|---|---|
| Dockerfile, `docker-compose.yml` | S0-13 | Xong |
| Pipeline CD (`cd.yml`), `smoke-test.sh`, `render.yaml`, runbook | US-03 | Xong phần mã & script |
| Thiết lập tay Render/Neon, thử deploy thật, đo cold start và RAM | US-03 (Giai đoạn 5) | Xong (2026-12-10; cold start đo 2026-12-13) |
| Xác nhận Docker hoạt động trên máy cả 4 người | S0-13 và ngày kickoff ([kickoff-sprint-1.md](../process/kickoff-sprint-1.md)) | Theo lịch nhóm |
