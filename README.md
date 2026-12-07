# StudyFlow

Ứng dụng web giúp học sinh quản lý thời gian và ghi nhớ kiến thức. Gom lịch, việc cần làm, thẻ ghi nhớ kiểu Anki (SM-2), Pomodoro, nhạc tập trung và streak vào một nơi, và cho các công cụ này **dùng chung dữ liệu**. Mở link là dùng, không cần đăng ký hay đăng nhập.

> **Trạng thái:** Sprint 0 (setup dự án). Đã có khung solution hexagonal, CI và tài liệu nền; chưa có tính năng ứng dụng. README này là khung, sẽ được hoàn thiện ở task S0-14.

## Công nghệ

- ASP.NET Core MVC + JSON API trên .NET 10 LTS, kiến trúc Hexagonal (Ports & Adapters)
- PostgreSQL (Neon), EF Core 10 + Npgsql
- Bootstrap 5 + Bootstrap Icons
- Docker, triển khai trên Render, CI/CD bằng GitHub Actions

## Nhóm

| Thành viên | Vai trò | GitHub |
|---|---|---|
| Thịnh | Scrum Master, Dev | [@thinhlai06](https://github.com/thinhlai06) |
| Hiếu | Product Owner, Dev | [@dtc235140044](https://github.com/dtc235140044) |
| Quang Anh | Dev | [@dangquanganh-0909](https://github.com/dangquanganh-0909) |
| Dũng | Dev | [@phamdungx1303-dev](https://github.com/phamdungx1303-dev) |

## Quy trình làm việc

Mọi thay đổi đi theo luồng **nhánh mới → Pull Request → `main`**. Không push thẳng vào `main`.

- Tên nhánh: `feature/US-xx-mo-ta`, `fix/US-xx-mo-ta`, `chore/S0-xx-mo-ta`, `docs/S0-xx-mo-ta`
- Commit: `type(ID): mô tả ngắn bằng tiếng Anh`, ví dụ `feat(US-24a): add SM-2 scheduler`
- Tiêu đề PR: `[US-xx] Mô tả` hoặc `[S0-xx] Mô tả`, ghi `Closes #<số issue>`
- Chỉ dùng **Squash merge**

## Tài liệu

Tài liệu nằm trong thư mục `docs/`, mục lục ở [docs/README.md](docs/README.md).

## Chạy local

Cần .NET SDK 10 (xem `global.json`).

```
dotnet build
dotnet test
dotnet run --project src/StudyFlow.Web
```

Mở `http://localhost:5080/health` để kiểm tra ứng dụng chạy. Chạy bằng Docker: xem [docs/runbooks/local-dev.md](docs/runbooks/local-dev.md). Triển khai sẽ được bổ sung ở S0-14.
