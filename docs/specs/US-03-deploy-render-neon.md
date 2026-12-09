# US-03: Deploy Docker (Render + Neon)

| Mục | Giá trị |
|---|---|
| Module | Platform |
| Ưu tiên | Must |
| Story point | 3 |
| Sprint | Sprint 1 |
| Người phụ trách | thinhlai06 (Thịnh) |
| Issue | #36 |
| Phụ thuộc | US-01 (Dockerfile, `/health`, CI đã có); nên làm sau US-02 để smoke test kiểm được cookie |

## Bối cảnh

Nhóm cần một link thật, miễn phí, có HTTPS, tự cập nhật từ `main`, để giảng viên và bạn bè mở bằng link và để Hiếu nghiệm thu trên bản chạy thật. Quyết định nền: [ADR-0002](../adr/0002-postgresql-neon.md) (PostgreSQL trên Neon), [ADR-0003](../adr/0003-docker-render.md) (Docker trên Render, đang ở trạng thái Đề xuất vì chưa thử thật). Giới hạn gói free và rủi ro đã ghi ở [deployment.md](../architecture/deployment.md). US này **thử thật** và chốt cách deploy; kết quả cập nhật lại ADR-0003.

## User story

Là nhóm phát triển, chúng tôi muốn bản chạy thật trên Internet (miễn phí, có HTTPS, đóng gói Docker) tự cập nhật từ nhánh `main` để giảng viên và bạn bè mở bằng link và không có bất ngờ ở ngày demo.

## Quyết định đã chốt trong spec

| Điểm | Quyết định | Ghi chú |
|---|---|---|
| Cách deploy | Phương án chính (đã kiểm khả thi ở bước 1.3: Render Free chọn được với "Existing Image", không đòi thẻ): GitHub Actions build image (`ghcr.io/thinhlai06/studyflow:<sha>` và `:latest`), đẩy lên GHCR (package công khai), gọi **deploy hook** của Render kèm `imgURL` (URL-encode) theo mã commit. Thêm header `X-StudyFlow-Version` (P1) để xác nhận bản mới đã chạy trước khi smoke test. Phương án phụ (chỉ dùng nếu về sau Render đổi chính sách không cho image từ registry): Render tự build từ `ci-cd/docker/Dockerfile`. | Kết quả kiểm khả thi ngày 2026-12-09 xác nhận dùng đường chính GHCR. Ghi vào [ADR-0003](../adr/0003-docker-render.md). |
| Kích hoạt | Workflow `cd.yml` chạy khi push vào `main` (tức sau khi PR đã qua CI xanh và squash merge). | Branch protection đã bắt CI xanh trước khi merge. |
| Nơi giữ bí mật | Chuỗi kết nối Neon **chỉ ở biến môi trường của Render**. GitHub chỉ giữ secret `RENDER_DEPLOY_HOOK_URL` và biến (không bí mật) `PUBLIC_BASE_URL`. | Lệch nhẹ so với ghi chú backlog (chuỗi Neon cả ở GitHub secret): không cần vì migration chạy trong ứng dụng khi khởi động (US-02), nên giảm số nơi giữ bí mật. |
| Kết nối Neon | Dùng chuỗi kết nối **trực tiếp (không qua pooler)**, `SSL Mode=Require`, `Maximum Pool Size=10`. | Một instance, ít kết nối; tránh khác biệt hành vi của pooler với khóa migration. |
| Cổng | Đặt biến `PORT=8080` trên Render cho khớp image (Dockerfile nghe 8080). Nếu Render không cho đổi `PORT`, đặt `ASPNETCORE_HTTP_PORTS` theo `PORT` của Render. | Chưa kiểm chứng, thử ở lần deploy đầu. |
| Tài khoản | Tạo dịch vụ Render và dự án Neon là việc tay của Thịnh (nhóm đã có tài khoản từ S0-01). Không agent hay người khác tạo tài khoản hộ. | Quy tắc an toàn trong [AGENTS.md](../../AGENTS.md). |
| Migration | Ứng dụng tự migrate khi khởi động (US-02, AC 9). US-03 chỉ kiểm chứng trên Neon. | |

## Tiêu chí chấp nhận (AC)

1. **Given** Render và Neon đã thiết lập theo runbook **When** mở URL công khai `https://<tên>.onrender.com` **Then** thấy trang Hôm nay qua HTTPS với chứng chỉ hợp lệ.
2. **Given** đã có dữ liệu trên bản chạy thật **When** Render khởi động lại hoặc deploy bản mới **Then** dữ liệu còn nguyên (DB ở Neon, không nằm trong container).
3. **Given** một PR đã squash merge vào `main` với CI xanh **When** workflow `cd.yml` chạy **Then** image mới được build (gắn thẻ `:<sha>` và `:latest`, truyền `GIT_SHA`), đẩy lên GHCR, Render chạy đúng bản đó (header `X-StudyFlow-Version` trên `/health` khớp mã commit `github.sha`), `/health` trả `200` và smoke test xanh; tổng thời gian từ merge đến smoke test xanh **dưới 10 phút** (ghi số đo thực tế vào PR).
4. **Given** hai lần deploy gần nhau hoặc ứng dụng khởi động lại **When** migrate chạy **Then** không lỗi và không migrate trùng (cơ chế của US-02, kiểm lại trên Neon).
5. **Given** repo công khai **When** quét toàn bộ lịch sử bằng gitleaks và đọc `render.yaml`, `cd.yml`, log workflow **Then** không có chuỗi kết nối, khóa hay mật khẩu; mọi giá trị bí mật chỉ nằm trong biến môi trường Render hoặc GitHub secret.
6. **Given** deploy xong **When** smoke test chạy **Then** kiểm đủ: `GET /health` là `200`; `GET /` là `200` và có `Set-Cookie: studyflow_owner` với cờ `HttpOnly`, `Secure`, `SameSite=Lax`; gọi `GET /api/settings` bằng cookie vừa nhận là `200`; gọi `GET /api/settings` không cookie là `401`. Smoke test thất bại thì workflow đỏ.
7. **Given** README **When** người mới đọc **Then** thấy URL bản chạy thật, thời gian khởi động lại khi dịch vụ free đang ngủ (khoảng 1 phút, cộng thêm Neon thức dậy), và lời khuyên mở link trước giờ demo vài phút.
8. **Given** bản chạy thật **When** đo bộ nhớ sau smoke test và sau vài thao tác tạo, sửa **Then** ứng dụng chạy ổn trong **512 MB** (không bị Render khởi động lại vì hết bộ nhớ); ghi số đo vào PR. Nếu sát trần thì đặt thêm biến môi trường giới hạn heap và ghi vào runbook.
9. **Given** Deploy lần đầu **When** hết Ngày 3 **Then** URL công khai đã chạy (mốc của kế hoạch); cuối mỗi Sprint demo trên chính link này.

## API

Không có endpoint API mới. Dùng `GET /health` đã có ([paths/platform.yaml](../api/paths/platform.yaml)); bổ sung mô tả header phản hồi `X-StudyFlow-Version` (trả trên mọi phản hồi HTTP, gồm `/health`, `/`, `/api/settings` kể cả `401`, và file tĩnh) để kiểm chứng đúng phiên bản đang chạy khi deploy. Smoke test gọi `/health`, `/` và `/api/settings` của US-02.

## Dữ liệu

Không có bảng hay migration mới. Neon chạy cùng các migration đã có.

Biến môi trường trên Render (tên cố định, **giá trị không commit**):

| Biến | Ý nghĩa |
|---|---|
| `ConnectionStrings__Default` | Chuỗi kết nối Neon (trực tiếp, `SSL Mode=Require`). Secret. |
| `ASPNETCORE_ENVIRONMENT` | `Production`. |
| `PORT` | `8080` (xem bảng quyết định). |
| `APP_VERSION` | Không đặt tay trên Render: nằm sẵn trong image qua `ARG GIT_SHA=dev` và `ENV APP_VERSION=$GIT_SHA` (mặc định `dev` khi chạy ngoài CD). |

## Giao diện

Không có giao diện mới. Trong lúc máy chủ thức dậy, màn chờ "Đang đánh thức máy chủ, vui lòng chờ khoảng 1 phút" do Render hiện; trang ứng dụng chỉ cần không báo lỗi trắng khi Neon vừa thức (request đầu chậm vài trăm ms, không phải lỗi).

## Tệp cần tạo

| Tệp | Nội dung |
|---|---|
| `.github/workflows/cd.yml` | Job `build-push`: đăng nhập GHCR bằng `GITHUB_TOKEN` (quyền `packages: write`), build `ci-cd/docker/Dockerfile` với `GIT_SHA=${{ github.sha }}`, đẩy `ghcr.io/thinhlai06/studyflow:<sha>` và `:latest`. Job `deploy`: tự bỏ qua (vẫn xanh kèm ghi chú) nếu thiếu secret `RENDER_DEPLOY_HOOK_URL` hoặc biến `PUBLIC_BASE_URL`; khi đủ thì gọi hook kèm `imgURL` URL-encode, chờ `/health` trả `200` và `X-StudyFlow-Version` khớp SHA (tối đa 10 phút, giãn cách), rồi chạy `smoke-test.sh`. Có `workflow_dispatch` và `concurrency`. |
| `ci-cd/render/render.yaml` | Mô tả dịch vụ web (Blueprint): gói `free`, `runtime: image`, `image.url: ghcr.io/thinhlai06/studyflow:latest`, vùng `singapore`, `healthCheckPath: /health`, `autoDeployTrigger: off`, danh sách tên biến môi trường (giá trị `sync: false` cho chuỗi kết nối). |
| `ci-cd/scripts/smoke-test.sh` | Nhận `BASE_URL` (và `EXPECTED_VERSION`, `WAIT_SECONDS` tùy chọn), thực hiện AC 6 và chờ header phiên bản nếu được truyền, thoát khác `0` nếu sai. Chạy được cả ở máy local lẫn trong workflow. |
| `docs/runbooks/deploy.md` | Các bước tạo dự án Neon và dịch vụ Render (bằng tay), đổi quyền package GHCR sang công khai, biến cần đặt, cách xem log, cách rollback (deploy lại bằng `imgURL` của SHA trước đó), thời gian khởi động, số đo RAM. Không chứa giá trị bí mật. |
| Mã ứng dụng & test (P1) | `ci-cd/docker/Dockerfile` (`ARG GIT_SHA=dev`, `ENV APP_VERSION=$GIT_SHA`), `src/StudyFlow.Web/Modules/Platform/VersionHeaderStartupFilter.cs` (đăng ký trong `PlatformModule.AddPlatformModule()`), `tests/StudyFlow.Integration.Tests/VersionHeaderTests.cs`. |
| Cập nhật | `docs/api/paths/platform.yaml` (header `X-StudyFlow-Version` ở `/health`), `README.md` (AC 7), [ADR-0003](../adr/0003-docker-render.md) (đổi trạng thái sau khi thử), [deployment.md](../architecture/deployment.md) (bỏ các dòng "chưa kiểm chứng" đã thử), [openapi.yaml](../api/openapi.yaml) (địa chỉ máy chủ thật khi có). |

## Kiểm thử

Spec này chủ yếu là hạ tầng nên test là kiểm chứng trên môi trường thật; vẫn viết kịch bản trước.

- Unit test (Domain) và test use case (Application): không có.
- Integration test hai không gian: không thêm dữ liệu mới nên không áp dụng.
- Smoke test tự động (`smoke-test.sh`) chạy sau mỗi deploy; tự thử trước ở local bằng `docker compose` để thấy đỏ khi tắt DB, xanh khi bật.
- Kiểm tra tay: mở URL trên trình duyệt thường và cửa sổ ẩn danh (hai không gian); tạo dữ liệu, bấm "Manual Deploy" hoặc đẩy một commit nhỏ, xác nhận dữ liệu còn; để dịch vụ ngủ rồi mở lại đo thời gian; xem Render Metrics cho RAM.
- Quét bí mật: workflow `Secret scan` xanh, và đọc lại log của lần chạy `cd.yml` đầu.

## Ngoài phạm vi

- Tên miền riêng, CDN, nhiều instance, môi trường staging.
- Ping giữ thức (làm hết 750 giờ free của workspace, không dùng).
- Giám sát, cảnh báo, sao lưu cơ sở dữ liệu Neon.
- Rate limit, dọn không gian bỏ hoang (US-07).
- Chuyển nhà cung cấp (Koyeb, Fly.io, Azure Container Apps) chỉ khi Render không chạy được; khi đó mở ADR mới.
