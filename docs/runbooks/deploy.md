# Runbook triển khai StudyFlow (Render + Neon)

Tài liệu hướng dẫn thiết lập ban đầu, vận hành, kiểm tra và rollback bản chạy thật trên **Render** (Free Web Service, Docker image từ GHCR) và **Neon** (PostgreSQL Free plan). Không ghi chuỗi kết nối, khóa hay Deploy Hook thật vào file này.

## 1. Các bước thiết lập tay (theo thứ tự)

> Các bước gắn nhãn **[TAY]** do người quản trị (Thịnh) thực hiện trực tiếp trên GitHub, Neon và Render.

1. **Tạo dự án Neon [TAY]** (nếu chưa có):
   - Tạo project trên Neon (Free plan).
   - Lấy chuỗi kết nối **trực tiếp (direct connection, không qua pooler)**; thêm tham số `SSL Mode=Require;Maximum Pool Size=10` (một instance, tránh khác biệt hành vi của pooler với khóa migration EF Core).
   - Giữ chuỗi kết nối trong trình quản lý bí mật; **không** dán vào repo, issue, PR hay log.
2. **Chạy workflow `CD` lần đầu để đẩy image lên GHCR:**
   - Vào GitHub → tab **Actions** → workflow **CD** → **Run workflow** (hoặc sau khi squash merge vào `main`).
   - Job `Build and push image` đẩy `ghcr.io/thinhlai06/studyflow:<sha>` và `ghcr.io/thinhlai06/studyflow:latest`.
   - Job `Deploy to Render and smoke test` sẽ **tự bỏ qua và vẫn xanh** kèm ghi chú vì chưa có secret/biến deploy.
3. **Đặt gói GHCR sang công khai [TAY]:**
   - Mở trang package `studyflow` trên GitHub (`Packages` của tài khoản `thinhlai06`) → **Package settings** → **Change visibility** → **Public**.
   - Lý do: Render Free kéo image công khai không cần PAT; repo đã công khai và image không chứa bí mật.
4. **Tạo dịch vụ Web trên Render [TAY]:**
   - Render Dashboard → **New** → **Web Service** → chọn **Existing Image**.
   - Image URL: `ghcr.io/thinhlai06/studyflow:latest`.
   - Tên dịch vụ: ví dụ `studyflow` (hoặc tên nhóm chọn).
   - Region: **Singapore** (`singapore`).
   - Instance Type / Plan: **Free** (không đòi thẻ; 0.1 CPU, 512 MB RAM).
5. **Đặt biến môi trường trên Render [TAY]:**
   Trong mục **Environment** của dịch vụ Render, khai báo đúng tên các biến sau (giá trị thật chỉ nhập trực tiếp trên Render):

   | Tên biến | Giá trị / Quy ước |
   |---|---|
   | `ConnectionStrings__Default` | Chuỗi kết nối Neon trực tiếp (`SSL Mode=Require;Maximum Pool Size=10`). Secret. |
   | `ASPNETCORE_ENVIRONMENT` | `Production` |
   | `PORT` | `8080` |

   - Không đặt `APP_VERSION` trên Render: giá trị đã được nhúng sẵn trong image khi build (`ARG GIT_SHA` → `ENV APP_VERSION`).
   - Nếu Render không cho đổi `PORT` và giữ cổng mặc định `10000`, đặt thêm `ASPNETCORE_HTTP_PORTS=10000` (xem bảng quyết định trong [spec US-03](../specs/US-03-deploy-render-neon.md)).
6. **Cấu hình Health Check và tắt Auto-Deploy trên Render [TAY]:**
   - **Health Check Path**: `/health`
   - **Auto-Deploy**: tắt (**Off** / **No**) để chỉ deploy có kiểm soát qua `cd.yml` kèm thẻ SHA cụ thể.
   - Tham khảo cấu hình mẫu trong [render.yaml](../../ci-cd/render/render.yaml).
7. **Lấy Deploy Hook và khai báo trên GitHub [TAY]:**
   - Trên Render: **Settings** → sao chép **Deploy Hook** URL.
   - Trên GitHub repo → **Settings** → **Secrets and variables** → **Actions**:
     - Tab **Secrets**: tạo `RENDER_DEPLOY_HOOK_URL` với giá trị Deploy Hook vừa sao chép.
     - Tab **Variables**: tạo `PUBLIC_BASE_URL` với URL công khai của Render (ví dụ `https://<ten-dich-vu>.onrender.com`, không có `/` ở cuối).
8. **Chạy lại workflow `CD` để xác nhận triển khai:**
   - Vào **Actions** → **CD** → **Run workflow** trên nhánh `main`.
   - Theo dõi job `Deploy to Render and smoke test`: gọi hook với `imgURL` của commit hiện tại, chờ `/health` trả `200` và header `X-StudyFlow-Version` khớp `github.sha`, rồi chạy `smoke-test.sh` xanh.

## 2. Chạy smoke test bằng tay

Kiểm tra nhanh với máy local (`docker compose -f ci-cd/docker/docker-compose.yml up -d --build`) hoặc bản chạy thật:

```bash
BASE_URL=http://127.0.0.1:5080 bash ci-cd/scripts/smoke-test.sh
```

Khi cần chờ đúng một mã commit (ví dụ sau khi gọi deploy hook):

```bash
BASE_URL=https://<ten-dich-vu>.onrender.com EXPECTED_VERSION=<sha-40-ky-tu> WAIT_SECONDS=600 bash ci-cd/scripts/smoke-test.sh
```

Script thực hiện 4 kiểm tra: `GET /health` trả `200` (và khớp `X-StudyFlow-Version` nếu đặt `EXPECTED_VERSION`), `GET /` trả `200` kèm `Set-Cookie: studyflow_owner` có đủ `HttpOnly`, `Secure`, `SameSite=Lax`, `GET /api/settings` kèm cookie trả `200`, và không cookie trả `401`.

## 3. Xem log và kiểm tra Migration

- Vào Render Dashboard → chọn dịch vụ `studyflow` → tab **Logs**.
- Khi khởi động bản mới, kiểm tra log startup không có lỗi kết nối Neon và EF Core migration chạy sạch (không migrate trùng khi 2 lần deploy gần nhau).
- Lưu ý an toàn: log không được chứa `ConnectionStrings__Default` hay mật khẩu.

## 4. Đo RAM và xử lý khi sát trần 512 MB

- Mở tab **Metrics** trên Render Dashboard sau khi chạy smoke test và thực hiện vài thao tác tạo/sửa dữ liệu trên trình duyệt.
- Gói Free có giới hạn **512 MB RAM** và **0.1 CPU**; nếu vượt trần, Render sẽ khởi động lại container (OOM).
- Nếu mức RAM thực tế sát trần 512 MB, thêm biến môi trường giới hạn heap .NET trên Render (ví dụ `DOTNET_GCHeapHardLimit` ở dạng hex, chẳng hạn `19000000` tương đương ~400 MB) và ghi lại giá trị đã dùng vào mục Số đo bên dưới.

## 5. Rollback về bản trước

- **Nguyên tắc:** Giữ nguyên các thẻ `:<sha>` cũ trên GHCR, **không xóa** các phiên bản trước.
- **Cách 1 (khuyên dùng qua Deploy Hook):**
  1. Xác định mã commit `<sha-truoc>` ổn định trên nhánh `main` (40 ký tự hex).
  2. Gọi `POST` tới `RENDER_DEPLOY_HOOK_URL` (lấy từ trình quản lý bí mật của bạn, không lưu vào file hay lịch sử shell công khai) kèm tham số `imgURL` đã URL-encode trỏ đúng thẻ trước:
     ```text
     <RENDER_DEPLOY_HOOK_URL>&imgURL=ghcr.io%2Fthinhlai06%2Fstudyflow%3A<sha-truoc>
     ```
  3. Chờ và xác nhận bản cũ chạy lại bằng `smoke-test.sh` với `EXPECTED_VERSION=<sha-truoc>`.
- **Cách 2 (qua Render Dashboard):** Vào tab **Events** hoặc nút **Manual Deploy** trên Render Dashboard để triển khai lại. Lưu ý nếu chọn deploy từ `:latest`, thẻ `:latest` trên GHCR đang trỏ tới commit mới nhất, nên ưu tiên Cách 1 với `imgURL` gắn `<sha-truoc>` khi cần quay lại đúng bản cũ.

## 6. Số đo thực tế

| Hạng mục | Số đo thực tế | Ngày đo | Ghi chú |
|---|---|---|---|
| URL công khai | https://studyflow-2j33.onrender.com | 2026-12-10 | Render Free Web Service (Singapore) |
| Tổng thời gian từ merge đến smoke test xanh (AC 3) | khoảng 2 phút | 2026-12-10 | Lịch sử GitHub Actions của PR #66 (mục tiêu: dưới 10 phút) |
| Khởi động container | khoảng 18 giây | 2026-12-10 | Image production chạy local, giới hạn 512 MB RAM và 0.1 CPU |
| Thời gian thức dậy khi dịch vụ ngủ (AC 7) | 23,53 giây | 2026-12-13 | Gọi `GET /health` bằng `curl` sau khi dịch vụ ngủ (trả `200`); Render ngủ sau 15 phút, Neon ngủ sau 5 phút |
| RAM ổn định sau smoke test và thao tác (AC 8) | 52 MiB lúc rảnh, 80 MiB sau tải (không OOM) | 2026-12-10 | Image production chạy local, giới hạn 512 MB và 0.1 CPU (Render Free không hiện biểu đồ bộ nhớ; trần 512 MB) |
