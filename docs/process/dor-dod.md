# Definition of Ready và Definition of Done

## Definition of Ready (trước khi kéo vào Sprint)

Hiếu (PO) chuẩn bị, cả nhóm thống nhất ở Sprint Planning.

1. User story đúng mẫu "Là học sinh, tôi muốn... để...".
2. Có tiêu chí chấp nhận (AC) kiểm thử được trên trình duyệt, và có spec `docs/specs/US-xx-*.md` (viết từ [mẫu](../specs/_template.md)).
3. Đã ước lượng story point, tối đa 5. Lớn hơn thì chẻ nhỏ.
4. Có người phụ trách. Các US phụ thuộc đã xong hoặc nằm cùng Sprint.
5. Endpoint và schema đã có trong OpenAPI (nếu có API).

## Definition of Done (trước khi chuyển Done)

Review chéo; Thịnh (SM) kiểm soát quy trình; Hiếu (PO) xác nhận Done.

1. **CI xanh:** build, unit test, architecture test, integration test, không emoji, không secret.
2. Dữ liệu lưu và đọc lại đúng sau F5. Không có lỗi trong Console hoặc lỗi 500.
3. Đạt 100% AC. Dùng được trên laptop (từ 1024px). Icon lấy từ Bootstrap Icons.
4. Test viết **trước** code (đã thấy đỏ rồi mới xanh); mỗi AC có test hoặc cách kiểm tra tay ghi trong PR. Logic thuần có unit test. Có test hai không gian ẩn danh nếu thêm dữ liệu mới.
5. Spec, OpenAPI, ERD đã cập nhật nếu hành vi đổi. Quyết định kiến trúc mới có ADR.
6. PR được ít nhất 1 người khác review, **squash merge bởi con người** vào `main`, rồi chạy thử trên link deploy.
7. Hiếu (PO) nghiệm thu trên trình duyệt.

Với task Sprint 0 (S0-xx) không có giao diện, các mục 2, 3 và 7 chỉ áp dụng khi liên quan.

## Sửa spec sau khi đã giao việc

Spec là nguồn sự thật, nhưng được viết trước khi có code nên có thể sai hoặc thiếu. Người làm US phát hiện điều đó **được sửa spec** của chính US mình, với ba điều kiện:

1. Sửa spec và, nếu liên quan, OpenAPI (`docs/api/`) và ERD hoặc data dictionary (`docs/data/`) **trước khi viết code**, trong cùng PR với code.
2. Ghi rõ **phần đã sửa và lý do** trong mô tả PR.
3. **Báo ở Daily** nếu thay đổi ảnh hưởng người khác: đổi API, đổi dữ liệu, đổi chữ ký hoặc hành vi của port dùng chung (ví dụ `ISubjectLookup`, `IStudyLogService`, `IOwnerSettings`).

Giới hạn:

- Đổi **tiêu chí chấp nhận** (thêm, bớt, đổi nghĩa) cần Hiếu (PO) đồng ý trước khi merge.
- Spec **mâu thuẫn** với ERD, OpenAPI hoặc quy tắc nghiệp vụ R1 đến R10, hoặc cần sửa file của module khác: **dừng và hỏi người**, đúng như [AGENTS.md](../../AGENTS.md) mục 2. Không tự chọn một phía.
- Không sửa spec của US người khác khi chưa báo chủ US đó.

