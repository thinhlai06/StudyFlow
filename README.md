# StudyFlow

Ứng dụng web giúp học sinh quản lý thời gian và ghi nhớ kiến thức. Gom lịch, việc cần làm, thẻ ghi nhớ kiểu Anki (SM-2), Pomodoro, nhạc tập trung và streak vào một nơi, và cho các công cụ này **dùng chung dữ liệu**. Mở link là dùng, không cần đăng ký hay đăng nhập: mỗi trình duyệt có một không gian riêng, tách hẳn với người khác.

> **Trạng thái:** Sprint 0 (setup) đã xong. Có khung solution hexagonal, dữ liệu nền, layout, Docker, CI và đủ tài liệu; **chưa có tính năng cho người dùng**. Sprint 1 làm các lát cắt đầu tiên (không gian ẩn danh, deploy, môn học, lịch, thẻ, Pomodoro). Spec của Sprint 1: [docs/specs/](docs/specs/).
>
> **Bản chạy thật:** *(chờ Thịnh điền URL Render sau bước thiết lập tay)* — chi tiết triển khai ở [docs/runbooks/deploy.md](docs/runbooks/deploy.md). Dịch vụ miễn phí trên Render **ngủ sau khoảng 15 phút** không có người truy cập; khi mở lại, Render báo trễ **50 giây trở lên** (khoảng 1 phút), cộng thêm thời gian Neon thức dậy (vài trăm mili giây sau 5 phút không hoạt động). Trước buổi demo hãy mở link trước vài phút.

## Công nghệ

- ASP.NET Core MVC + JSON API trên .NET 10 LTS, kiến trúc Hexagonal (Ports and Adapters), chia theo module
- PostgreSQL (Neon khi triển khai), EF Core 10 + Npgsql
- Bootstrap 5 + Bootstrap Icons (lưu trong repo, không dùng CDN); JavaScript thuần cho từng trang
- Docker, triển khai trên Render, CI/CD bằng GitHub Actions

## Nhóm

| Thành viên | Vai trò | Module chính | GitHub |
|---|---|---|---|
| Thịnh | Scrum Master, Dev | Platform, Môn học, lõi SM-2 và Streak | [@thinhlai06](https://github.com/thinhlai06) |
| Hiếu | Product Owner, Dev | Lịch, Plan, trang Hôm nay | [@dtc235140044](https://github.com/dtc235140044) |
| Quang Anh | Dev | Thẻ ghi nhớ, Cài đặt | [@dangquanganh-0909](https://github.com/dangquanganh-0909) |
| Dũng | Dev | Focus (StudyLog, Pomodoro), việc cần làm, nhạc | [@phamdungx1303-dev](https://github.com/phamdungx1303-dev) |

## Bắt đầu trong 10 phút

Cần: Git, .NET SDK 10 (xem `global.json`), Docker Desktop, một IDE hỗ trợ .NET 10 (Visual Studio 2026, Rider 2025.3 trở lên, hoặc VS Code với C# Dev Kit; Visual Studio 2022 không mở được net10.0).

```
git clone https://github.com/thinhlai06/StudyFlow.git
cd StudyFlow
dotnet tool restore
dotnet build
```

### Cách 1: Docker (khuyên dùng, có sẵn PostgreSQL)

```
docker compose -f ci-cd/docker/docker-compose.yml up --build
```

Mở http://localhost:5080 (kiểm tra sống: http://localhost:5080/health). Dữ liệu nằm trong volume nên còn sau khi tắt và bật lại.

### Cách 2: `dotnet run`

Cần một PostgreSQL đang chạy (ví dụ `docker compose -f ci-cd/docker/docker-compose.yml up -d db`) và biến môi trường `ConnectionStrings__Default` (**không** ghi vào file trong repo):

```
dotnet run --project src/StudyFlow.Web
```

Mở http://localhost:5080. Chi tiết, chạy test và thêm migration: [docs/runbooks/local-dev.md](docs/runbooks/local-dev.md).

### Chạy test

```
dotnet test
```

Integration test cần `ConnectionStrings__Default` trỏ tới PostgreSQL (mỗi lớp test tự tạo và xóa database riêng). Domain, Application và Architecture test không cần database.

## Cấu trúc thư mục

| Thư mục | Nội dung |
|---|---|
| `src/StudyFlow.Domain` | Entity, quy tắc thuần (SM-2, Streak, ngày học, bộ phân tích). Không phụ thuộc EF hay ASP.NET |
| `src/StudyFlow.Application` | Use case, DTO, port (`ICurrentOwner`, `IClock`, ...). Chỉ phụ thuộc Domain |
| `src/StudyFlow.Infrastructure` | EF Core, repository, migration, adapter ra bên ngoài |
| `src/StudyFlow.Web` | Controller, view Razor, ViewComponent, JS và CSS |
| `tests/` | Domain.Tests, Application.Tests, Integration.Tests, Architecture.Tests |
| `docs/` | Toàn bộ tài liệu, mục lục ở [docs/README.md](docs/README.md) |
| `ci-cd/` | Dockerfile, docker-compose, script kiểm tra trong CI |
| `.github/` | Workflow CI, mẫu issue và PR, CODEOWNERS |

Mỗi tầng chia theo module `Modules/{Platform, Subjects, Calendar, Plans, Tasks, Cards, Focus, Music, Today}`. Module không gọi thẳng nhau, chỉ qua port công khai (namespace `...Modules.<Tên>.Ports`); `Architecture.Tests` kiểm tra điều này.

## Tài liệu: đọc gì trước

1. [AGENTS.md](AGENTS.md): luật làm việc cho cả người và AI agent (đọc đầu tiên, rất ngắn)
2. [docs/process/git-workflow.md](docs/process/git-workflow.md) và [docs/process/dor-dod.md](docs/process/dor-dod.md): nhánh, PR, khi nào xong
3. [docs/architecture/hexagonal-guide.md](docs/architecture/hexagonal-guide.md) và [module-map.md](docs/architecture/module-map.md): đặt code ở đâu, ai sở hữu gì
4. [docs/ba/05-business-rules.md](docs/ba/05-business-rules.md): quy tắc R1 đến R10
5. Spec của US bạn làm: `docs/specs/US-xx-*.md`, cùng OpenAPI ([docs/api/](docs/api/openapi.yaml)) và ERD ([docs/data/](docs/data/erd.md))
6. [docs/process/sprint-plan.md](docs/process/sprint-plan.md): ai làm gì trong 3 Sprint; [docs/process/kickoff-sprint-1.md](docs/process/kickoff-sprint-1.md): chương trình khởi động

## Quy trình làm việc

Dự án làm theo **spec-driven**: spec, hợp đồng API và dữ liệu có trước, rồi test, rồi mới code. Mọi thay đổi đi theo luồng **nhánh mới → Pull Request → `main`**; không push thẳng vào `main`.

- Nhận việc: mở issue của bạn trong milestone *Sprint 1*, đọc mục "Đọc trước" của issue và spec của nó
- Tên nhánh: `feature/US-xx-mo-ta`, `fix/US-xx-mo-ta`, `chore/S0-xx-mo-ta`, `docs/S0-xx-mo-ta`; luôn tạo từ `main` mới nhất
- Commit: `type(ID): mô tả ngắn bằng tiếng Anh`, ví dụ `feat(US-24a): add SM-2 scheduler`. **Không** thêm `Co-Authored-By` hay dòng ghi công AI
- PR: tiêu đề `[US-xx] Mô tả` (tiếng Việt), dùng mẫu PR, ghi `Closes #<số issue>`, dưới khoảng 400 dòng
- CI phải xanh (build và test, không emoji, OpenAPI lint, quét secret, tiêu đề PR); không bắt buộc approve nhưng nên nhờ một thành viên khác xem PR; chỉ **Squash merge**
- Có migration thì gắn label `migration`, merge tuần tự, không sửa migration đã merge

Chi tiết: [git-workflow.md](docs/process/git-workflow.md). Nghi thức Scrum: [scrum.md](docs/process/scrum.md).

## Lưu ý an toàn

Repo này **công khai**. Không commit chuỗi kết nối, khóa API, `.env*` hay dữ liệu cá nhân; công cụ quét secret chặn trong CI. Giao diện bằng tiếng Việt, không dùng emoji (CI kiểm tra), icon lấy từ Bootstrap Icons.
