# ADR-0001: Kiến trúc Hexagonal Modular Monolith theo DAG 4 tầng

- Trạng thái: Đã chấp nhận
- Ngày: 2026-12-23
- Người quyết định: Cả nhóm (Thịnh đề xuất)

## Bối cảnh

Nhóm gồm 4 sinh viên phát triển CampusFind trong 21 ngày (3 Sprint) trên 1 container Render 512 MB RAM, nhưng cần chứng minh rõ ràng kiến trúc, Design Patterns, TDD và khả năng mở rộng khi bảo trì (`CR-01`) mà không dẫm chân nhau trên Git.

## Quyết định

Áp dụng **Modular Monolith Hexagonal** trong 1 monorepo (`backend/` + `frontend/`), tách 1 hạt nhân `platform` (Tầng 0) và 6 module nghiệp vụ (`auth`, `notifications`, `reports`, `matching`, `claims`, `moderation`) theo **đồ thị có hướng không vòng lặp (Strict 4-Tier DAG)**, kiểm tra tự động bằng `tests/architecture/test_boundaries.py`. Phá vòng lặp `reports ⇄ matching` bằng Dependency Inversion (`IImageFeaturePort`) + `IDomainEventBus`; chuyển `IAuditLogger` xuống Tầng 0 (`platform`).

## Phương án đã cân nhắc

| Phương án | Ưu điểm | Nhược điểm |
|---|---|---|
| Modular Monolith Hexagonal (DAG 4 tầng) | 4 người sở hữu module độc lập; TDD chạy <1s không cần DB; 1 container 512 MB; rõ 5 Design Patterns | Cần khung chuẩn ở Sprint 0 và viết `ports.py` cẩn thận |
| Microservices (Core + ML + Queue) | Tách tài nguyên lý thuyết | Nhân đôi cold-start free tier, quá tải vận hành & CI trong 21 ngày |
| FastAPI phân lớp phẳng (`routers/services/models`) | Khởi đầu nhanh 1–2 ngày | Nhanh xung đột Git, khó tách TDD, yếu lập luận kiến trúc & khó làm `CR-01` |

## Hệ quả

- Cả nhóm phải tuân thủ quy tắc chỉ import `<module>.ports` giữa các module; `composition_root.py` là nơi duy nhất lắp ráp adapter.
- Mọi thao tác xuyên module (`approve_claim`, `confirm_handover`) dùng chung một `IUnitOfWork` theo scope request.

## Phương án dự phòng

Nếu quy mô trường mở rộng lớn về sau, module `matching` vốn đã tách biệt hoàn toàn sau `IDomainEventBus` và `IReportReadPort` có thể tách thành worker/service độc lập mà không sửa nghiệp vụ `reports`.
