# ADR-0009: Sở hữu theo module và baseline migration

- Trạng thái: Đã chấp nhận
- Ngày: 2026-12-07
- Người quyết định: Thịnh (SM)

## Bối cảnh

4 người code song song. Các điểm dễ conflict nhất: `Program.cs` và đăng ký DI, `AppDbContext` và `DbSet`, migration EF Core (hai người cùng sinh migration sẽ xung đột snapshot), layout và menu, CSS chung.

## Quyết định

**Sở hữu theo module.** Mỗi người sở hữu một cụm module (xem [module-map.md](../architecture/module-map.md)); [CODEOWNERS](../../.github/CODEOWNERS) gán người review theo thư mục. Task cùng module giao cùng một người.

**Chống conflict ở các điểm nóng:**

| Điểm nóng | Cách xử lý |
|---|---|
| `Program.cs`, DI | Mỗi module có `AddXxxModule()`; không ai sửa `Program.cs` ngoài chủ Platform |
| `AppDbContext`, `DbSet` | Không thêm `DbSet` thủ công; dùng `Set<T>()` và `ApplyConfigurationsFromAssembly`; mỗi bảng một `IEntityTypeConfiguration` trong thư mục module |
| Layout, menu | Menu sinh từ `NavItem` do module đăng ký |
| CSS, JS | `wwwroot/{module}/` riêng; token và style chung chỉ chủ Platform sửa |
| OpenAPI | `docs/api/paths/{module}.yaml` và `schemas/{module}.yaml` tách theo module |

**Baseline migration** (S0-11): tạo sẵn **mọi bảng Must và Should đã xếp Sprint** (11 bảng, xem [erd.md](../data/erd.md)). Thay đổi schema sau đó: một PR một migration, gắn label `migration`, merge tuần tự, rebase `main` và tạo lại nếu trùng, **không sửa migration đã merge**.

## Phương án đã cân nhắc

| Phương án | Ưu điểm | Nhược điểm |
|---|---|---|
| Mỗi US tự thêm migration | Schema khớp từng bước | Conflict migration thường xuyên khi 4 người song song |
| Baseline đủ bảng + migration tuần tự cho thay đổi sau (chọn) | Gần như không conflict ở giai đoạn đầu | Phải thiết kế ERD kỹ trước; có bảng chưa dùng ngay |
| Không dùng migration, tạo DB bằng script | Đơn giản | Mất lịch sử thay đổi, khó deploy tự động |

## Hệ quả

- Tốt: bốn người bắt đầu cùng một schema; ít conflict file dùng chung.
- Đánh đổi: ERD sai ở baseline phải sửa bằng migration mới, không sửa baseline.
- Quy ước: chỉ Thịnh review `**/Migrations/`; cột `IsSample` (US-08), `SubTasks` (US-20) và `TransferCodes` (US-10) thêm sau bằng migration riêng.
