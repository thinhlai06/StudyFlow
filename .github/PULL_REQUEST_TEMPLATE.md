<!--
Toàn bộ PR viết bằng TIẾNG VIỆT (tiêu đề, mô tả, checklist, ghi chú).
Tên file, identifier và commit message vẫn viết bằng tiếng Anh.
Tiêu đề PR phải có dạng "[US-xx] Mô tả" hoặc "[S0-xx] Mô tả".
-->

## Task

- ID: <!-- US-xx hoặc S0-xx -->
- Closes #<!-- số issue -->

## Issue này làm gì

<!--
Mô tả ngắn gọn, dễ hiểu, TỐI ĐA 100 từ: issue này giải quyết việc gì, làm xong thì
người dùng hoặc nhóm có được gì. Viết cho người chưa đọc issue vẫn hiểu.
-->

## Thay đổi chính

<!-- Những gì đã đổi và vì sao. PR nhỏ, dưới khoảng 400 dòng. -->

-

## Checklist tiêu chí chấp nhận (AC)

<!-- Chép các AC của issue vào đây và tick từng mục đã đạt. -->

- [ ]

## Definition of Done

- [ ] CI xanh: build, unit test, architecture test, integration test, không emoji, không secret
- [ ] Dữ liệu lưu và đọc lại đúng sau F5, không lỗi Console hoặc 500
- [ ] Đạt 100% AC, dùng được trên laptop và điện thoại, icon lấy từ Bootstrap Icons
- [ ] Có spec `docs/specs/US-xx-*.md`; test viết trước và đã thấy đỏ; mỗi AC có test hoặc cách kiểm tra tay ghi trong PR
- [ ] Logic thuần có unit test; có test hai không gian ẩn danh nếu thêm dữ liệu mới
- [ ] Spec, OpenAPI, ERD đã cập nhật nếu hành vi đổi; quyết định kiến trúc mới có ADR
- [ ] Đã rebase `main`, chạy `dotnet build` và `dotnet test` trước khi mở PR
- [ ] Không commit `bin/`, `obj/`, `.env*`, chuỗi kết nối hay khóa bí mật
- [ ] Có ít nhất 1 người khác review (chủ module liên quan nếu có)

## Ghi chú cho người review

<!-- Chỗ cần xem kỹ, rủi ro, việc để lại cho PR sau. Có migration thì gắn label "migration". -->
