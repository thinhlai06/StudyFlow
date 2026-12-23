# Quy trình Git, Nhánh, Commit & Code Review (Git Workflow)

Quy ước quản lý mã nguồn nhằm đảm bảo lịch sử Git minh bạch, bằng chứng code review/refactoring rõ ràng và không xung đột giữa 4 thành viên.

## 1. Chiến lược Nhánh

- `main`: Luôn xanh CI, luôn triển khai được lên Render. **Cấm push trực tiếp lên `main`**, cấm force-push, cấm tự merge PR của chính mình khi chưa có review chéo.
- Nhánh công việc luôn tạo mới từ `main` mới nhất (sau khi `docs/campusfind-foundation` được hợp nhất ở Sprint 0), giữ mỗi PR gọn dưới `~400` dòng thay đổi (các US lớn 4–5 SP như `US-09`, `US-13` có thể tách thành 2 PR tuần tự `[US-09] (1/2) ...` và `[US-09] (2/2) ...`):
  - Tính năng theo User Story: `feature/US-xx-short-name` (VD `feature/US-09-matching-engine`)
  - Sửa lỗi: `fix/short-description`
  - Việc nền / CI: `chore/S0-xx-short-name` hoặc `chore/short-name`
  - Tái cấu trúc mã nguồn: `refactor/short-name`
  - Tài liệu: `docs/short-name` (VD `docs/campusfind-foundation`)
  - Bảo trì sau `v1.0.0`: nhánh phát hành ngắn hạn `maintenance/CR-01-antispam-expiry-matching-v11` nhận các sub-PR nhỏ (`maintenance/CR-01a-expiry`, `maintenance/CR-01b-antispam`, `maintenance/CR-01c-matching-v11`, `maintenance/CR-01d-cron-ui`) có review chéo độc lập trước khi hợp nhất vào `main`.

## 2. Quy ước Commit & Pull Request

- **Commit message (tiếng Anh, Conventional Commits):** `type(ID): short English description`
  - Các `type`: `feat`, `fix`, `test`, `refactor`, `docs`, `chore`, `perf`.
  - Các `ID` hợp lệ: `US-xx`, `S0-xx`, `CR-01`, hoặc tên vùng/module (`docs`, `ci`, `deps`, `platform`, `auth`, `reports`, `matching`, `claims`, `moderation`, `notifications`, `frontend`).
  - Bằng chứng TDD khuyến khích tách commit: `test(US-14): add failing concurrency approval tests` → `feat(US-14): implement ACID lock and ON_HOLD FSM` → `refactor(US-14): extract handover code generator`.
- **Tiêu đề PR (tiếng Việt):** `[US-xx] ...`, `[S0-xx] ...`, `[CR-01] ...`, `[FIX] ...`, `[DOCS] ...`, `[REFACTOR] ...`, hoặc `[CHORE] ...`.
- **Nội dung PR:** Tóm tắt vấn đề tối đa 100 từ, liên kết `Closes #<issue>`, bảng ánh xạ từng AC sang tên test/kiểm thử tay, nêu rõ các giả định hoặc phần chưa làm.
- **Tuyệt đối không gắn `Co-Authored-By` hay bất kỳ dòng ghi công AI nào** vào commit, PR hoặc issue.
- **Migration Alembic:**
  - Mỗi PR chứa tối đa 1 file migration, gắn nhãn `migration`, **không bao giờ sửa file migration đã merge**.
  - Hợp nhất tuần tự từng PR `migration` một; các PR migration đang mở sau đó phải rebase lên `main` và cập nhật `down_revision`.
  - CI bắt buộc xác minh chỉ có đúng **1 head** (`alembic heads` trả 1 dòng) và migration vượt qua kiểm thử `alembic upgrade head` + `alembic downgrade -1 && alembic upgrade head` trên PostgreSQL trống.

## 3. Quy tắc Review Chéo, SLA & Phát hành Tag

- Mọi PR bắt buộc có ít nhất **1 thành viên khác review và Approve** trước khi merge (squash merge trên `main` để giữ lịch sử gọn; riêng nhánh `maintenance/CR-01-...` dùng merge commit hoặc squash có mô tả đủ 4 sub-PR).
- **SLA phản hồi review:** `<= 12 giờ` để không chặn dây chuyền Sprint 7 ngày.
- **Review bắt buộc với vùng nhạy cảm (`migration`, `platform/`, `composition_root.py`, hoặc quy tắc `R1–R10, R12`):**
  - Khi Hiếu, Quang Anh hoặc Dũng mở PR thuộc vùng nhạy cảm: **Thịnh (SM)** review bắt buộc (phê duyệt của Thịnh đồng thời tính là 1 lần review chéo bắt buộc, không cần chờ thêm người thứ hai trừ khi rủi ro cao).
  - Khi **Thịnh** mở PR thuộc vùng nhạy cảm: **Quang Anh** review bắt buộc (không bao giờ tự duyệt/tự merge).
- **Phân công review chéo mặc định:** Thịnh ↔ Quang Anh; Hiếu ↔ Dũng (chéo module để cả nhóm nắm kiến trúc).
- **Quy tắc review `CR-01`:** Mỗi sub-PR (`CR-01a..d`) vào nhánh `maintenance/CR-01-...` phải do một thành viên **không viết code trong sub-PR đó** review & approve; PR cuối từ `maintenance/CR-01-...` vào `main` có xác nhận của SM (Thịnh) + PO (Hiếu) sau khi `tests/regression/` xanh 100%.
- **Tag phát hành:**
  - **`v1.0.0`**: gắn trên `main` lúc Feature Freeze (17:00 Ngày 18) sau khi hoàn tất 100% nhóm Must (`US-01..US-16, US-19`) cùng các Should đã xong, báo cáo đánh giá 36 cặp hoàn chỉnh và CI xanh 100%.
  - **`v1.1.0`**: gắn trên `main` sau khi hợp nhất hoàn chỉnh bảo trì `CR-01` (`US-21`), đối chứng 36 frozen + 12 unseen holdout pairs và `tests/regression/` xanh 100%.
