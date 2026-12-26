<!-- Viết bằng tiếng Việt. Tiền tố hợp lệ gồm [US-xx], [S0-xx], [CR-01], [FIX], [DOCS], [REFACTOR], [CHORE]. -->
## Công việc

Closes #<!-- số issue -->

<!-- Tóm tắt vấn đề, thay đổi và tác động trong tối đa 100 từ. -->

## Tiêu chí nghiệm thu

| Tiêu chí | Kiểm thử hoặc cách xác minh | Kết quả |
|---|---|---|
| AC 1 | | |

## Kiểm tra trước khi hợp nhất

<!-- Chỉ đánh dấu bước đã xác minh. Ghi lý do nếu một mục không áp dụng. -->

- [ ] Đã cập nhật đặc tả, OpenAPI và mô hình dữ liệu trước khi sửa hành vi. Có ADR nếu đổi kiến trúc.
- [ ] Mỗi AC có kiểm thử đã thất bại đúng lý do trước khi triển khai. `pytest backend/tests` đạt, gồm `tests/architecture/test_boundaries.py`. Độ phủ `domain/` và `application/` đạt ít nhất 80%.
- [ ] Đã kiểm thử phân quyền 401/403, ảnh riêng tư, ghi chú bí mật và quyền xem mã bàn giao theo vai trò.
- [ ] Migration có nhãn `migration`, `alembic heads` trả đúng một head. Đã nâng cấp, hạ một phiên bản và nâng cấp lại trên PostgreSQL cục bộ.
- [ ] `npm --prefix frontend run lint`, `npm --prefix frontend test` và `npm --prefix frontend run build` đều đạt.
- [ ] Đã thử trên điện thoại 375–390 px (390×844) và laptop 1280×768 với 0 lỗi Console, không tràn ngang. Kiểm tra trạng thái đang tải, rỗng và lỗi.
- [ ] Giao diện tiếng Việt, chỉ dùng biểu tượng Lucide, không lộ enum hay tên cột. Vùng chạm đạt 44×44 px và độ tương phản đạt WCAG AA.
- [ ] `npx --yes @redocly/cli@2.87.0 lint docs/api/openapi.yaml` và `check-no-emoji` đạt.
- [ ] Không đưa bí mật, dữ liệu cá nhân, tệp môi trường thật hoặc dòng ghi công tự động vào lịch sử Git.
- [ ] Đã tự rà soát toàn bộ thay đổi và xác nhận tất cả kiểm tra CI bắt buộc đạt trên đúng SHA trước khi hợp nhất.

## Bằng chứng tự rà soát

<!-- Ghi SHA, liên kết kết quả kiểm thử, lỗi tìm thấy và cách sửa. Nêu giả định, rủi ro còn lại và việc chưa làm. -->
