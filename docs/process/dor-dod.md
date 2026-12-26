# Definition of Ready (DoR) & Definition of Done (DoD)

## 1. Definition of Ready (Khi nào một US đủ điều kiện kéo vào Sprint?)

Một User Story chỉ được bắt đầu viết code khi đáp ứng đủ:
1. Đã có **GitHub Issue (`#n`)** gắn nhãn Sprint/Module và có file đặc tả `docs/specs/US-xx-*.md` ghi rõ bối cảnh, các tiêu chí chấp nhận (AC) dạng Given/When/Then kiểm thử được và mục Ngoài phạm vi.
2. Đã ước lượng Story Point (`<= 5 SP`; nếu lớn hơn phải chia nhỏ) và chỉ định **1 người chịu trách nhiệm chính (DRI)** rõ ràng (với US liên module như `US-19`, `US-21`, ghi rõ 1 Lead DRI cùng phần SP cụ thể của từng đồng sở hữu).
3. Đã xác định rõ bảng DB, port liên module và không còn mâu thuẫn với `docs/ba/05-business-rules.md` (`R1–R12`) hay `docs/api/openapi.yaml`.
4. Các US/port phụ thuộc đã được chốt chữ ký hoặc đã merge vào `main`.

## 2. Definition of Done (Khi nào một US được coi là Hoàn tất?)

1. **Contract-first:** Nếu có thay đổi API hoặc DB, `docs/api/` (vượt qua `npx --yes @redocly/cli@2.87.0 lint docs/api/openapi.yaml`) và `docs/data/` đã cập nhật trong cùng PR.
2. **TDD có minh chứng:** Mỗi AC có ít nhất 1 test tự động (unit `domain/` + `application/` và/hoặc integration với PostgreSQL thật) viết trước khi cài đặt; không bỏ qua hay làm yếu test.
3. **Kiến trúc, Độ phủ & Bảo mật sạch:**
   - `pytest backend/tests` (gồm `tests/architecture/test_boundaries.py`) xanh 100%.
   - Độ phủ kiểm thử lớp `domain/` + `application/` đạt **`>= 80%`** (theo NFR-13).
   - Endpoint có dữ liệu nhạy cảm có integration test chứng minh kiểm soát quyền (`401`/`403` với Guest, User khác hoặc Claimant khi truy cập `orig.webp` đang che mờ / `handover_code` / `proofText`).
4. **Giao diện chuẩn Ký Gửi Khuôn Viên (nếu có UI):**
   - `npm --prefix frontend run lint`, `npm --prefix frontend run build` và `npm --prefix frontend test` xanh 100%.
   - Kiểm tra trực tiếp trên trình duyệt ở Mobile (`375px–390px`) và Laptop (`1280×768`) với `0` lỗi Console, không tràn ngang, đủ trạng thái loading/empty/error.
   - Đạt kiểm tra không emoji (`check-no-emoji`), không lộ tên enum kỹ thuật tiếng Anh, tuân thủ `docs/ux/ui-ux-spec.md`.
5. **Migration, Review & Merge sạch:**
   - Nếu PR có Alembic migration: vượt qua kiểm tra `alembic heads == 1` và `upgrade/downgrade/upgrade` sạch.
   - CI GitHub Actions xanh 100%, đã ghi bằng chứng tự rà soát trên đúng SHA của PR, cập nhật spec nếu hành vi thay đổi và tạo PR sạch không AI attribution.
