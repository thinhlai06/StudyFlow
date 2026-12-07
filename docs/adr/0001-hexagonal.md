# ADR-0001: Kiến trúc hexagonal chia theo module

- Trạng thái: Đã chấp nhận
- Ngày: 2026-12-07
- Người quyết định: Thịnh (SM)

## Bối cảnh

4 người code song song trong 3 Sprint. Logic lõi (SM-2, Streak, ngày học) phải test được mà không cần DB. Cần giảm conflict khi nhiều người sửa cùng file, và cần luật mà máy kiểm tra được (kể cả với code do AI viết).

## Quyết định

Dùng kiến trúc hexagonal (Ports and Adapters) với 4 project: `Domain` ← `Application` ← `Infrastructure`, và `Web` (chỉ tham chiếu Infrastructure trong `Program.cs`). Mỗi project chia theo module `Modules/{Platform, Subjects, Calendar, Plans, Tasks, Cards, Focus, Music, Today}`; module chỉ gọi nhau qua port công khai trong namespace `...Modules.<Tên>.Ports`. Luật tầng và ranh giới module được ép bằng Architecture.Tests (NetArchTest và luật tự viết dùng Mono.Cecil) trong CI.

## Phương án đã cân nhắc

| Phương án | Ưu điểm | Nhược điểm |
|---|---|---|
| MVC một project, chia theo thư mục | Ít file nhất, dễ bắt đầu | Logic lẫn với EF và ASP.NET, khó test; không có luật máy ép |
| N-tier (UI, BLL, DAL) | Quen thuộc | BLL thường phụ thuộc DAL; vẫn khó test lõi |
| Hexagonal 4 project theo module (chọn) | Lõi thuần test nhanh; mỗi người một module; luật ép được | Nhiều file và khái niệm hơn cho người mới |
| Vertical slice thuần, một project | Gọn, ít lớp | Khó ép ranh giới bằng test; dễ chạm nhau |

## Hệ quả

- Tốt: SM-2, Streak, `LearningDay`, parser, RRULE viết và test không cần DB. Chủ module sở hữu thư mục riêng nên ít conflict. AI agent có luật rõ ràng để tuân theo ([hexagonal-guide.md](../architecture/hexagonal-guide.md)).
- Đánh đổi: nhiều boilerplate (port, DTO, repository) cho CRUD đơn giản. Module Subjects (US-04) là lát cắt mẫu để cả nhóm làm theo.
- Việc tiếp theo: giữ Architecture.Tests xanh; mỗi module tự đăng ký DI bằng `AddXxxModule()`.

## Phương án dự phòng

Nếu repository riêng cho từng bảng quá nặng, cho phép use case dùng port `IAppDbContext` thay vì repository. Việc này cần ADR mới.
