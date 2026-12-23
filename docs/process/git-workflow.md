# Quy trình Git, Nhánh, Commit & Code Review (Git Workflow)

Quy ước quản lý mã nguồn nhằm đảm bảo lịch sử Git minh bạch, bằng chứng code review/refactoring rõ ràng và không xung đột giữa 4 thành viên.

## 1. Chiến lược Nhánh

- `main`: Luôn xanh CI, luôn triển khai được lên Render. **Cấm push trực tiếp lên `main`**, cấm force-push, cấm tự merge PR của chính mình khi chưa có review chéo.
- Nhánh công việc tạo từ `main` mới nhất, dưới ~400 dòng thay đổi mỗi PR:
  - Tính năng theo User Story: `feature/US-xx-short-name` (VD `feature/US-09-matching-engine`)
  - Sửa lỗi: `fix/short-description`
  - Việc nền / CI / Refactoring: `chore/S0-xx-short-name` hoặc `refactor/short-name`
  - Tài liệu: `docs/short-name` (VD `docs/campusfind-foundation`)
  - Bảo trì sau `v1.0.0`: `maintenance/CR-01-antispam-expiry-matching-v11`

## 2. Quy ước Commit & Pull Request

- **Commit message (tiếng Anh, Conventional Commits):** `type(ID): short English description`
  - Các `type`: `feat`, `fix`, `test`, `refactor`, `docs`, `chore`, `perf`.
  - Bằng chứng TDD khuyến khích tách commit: `test(US-14): add failing concurrency approval tests` → `feat(US-14): implement ACID lock and ON_HOLD FSM` → `refactor(US-14): extract handover code generator`.
- **Tiêu đề PR (tiếng Việt):** `[US-xx] ...`, `[S0-xx] ...`, hoặc `[CR-01] ...`.
- **Nội dung PR:** Tóm tắt vấn đề tối đa 100 từ, liên kết `Closes #<issue>`, bảng ánh xạ từng AC sang tên test/kiểm thử tay, nêu rõ các giả định hoặc phần chưa làm.
- **Tuyệt đối không gắn `Co-Authored-By` hay bất kỳ dòng ghi công AI nào** vào commit, PR hoặc issue.
- **Migration Alembic:** Mỗi PR chứa tối đa 1 migration, gắn nhãn `migration`, merge tuần tự từng PR một (không sửa migration đã merge).

## 3. Quy tắc Review Chéo & Refactoring

- Mọi PR bắt buộc có ít nhất **1 thành viên khác review và Approve** trước khi merge (squash merge để giữ lịch sử `main` gọn).
- Thịnh (SM) review bắt buộc các PR đụng `migration`, `platform/`, `composition_root.py` hoặc quy tắc bảo mật `R1–R9`.
- **Phân công review cố định:** Thịnh ↔ Quang Anh; Hiếu ↔ Dũng (chéo module để cả nhóm nắm kiến trúc).
- Sau khi hoàn thành toàn bộ Sprint 1–3 (`US-01..US-20`) và chạy báo cáo 36 cặp, gắn tag phát hành **`v1.0.0`** trên `main`; sau khi hoàn tất bảo trì `CR-01` (`US-21`) và bộ `tests/regression/`, gắn tag **`v1.1.0`**.
