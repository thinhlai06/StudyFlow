# ADR-0008: Spec-driven và AGENTS.md làm hợp đồng cho người và AI

- Trạng thái: Đã chấp nhận
- Ngày: 2026-12-07
- Người quyết định: Thịnh (SM)

## Bối cảnh

Thành viên có thể để AI viết phần lớn code. AI làm nhanh nhưng dễ tự suy diễn khi thiếu đặc tả, tạo code lệch ERD hoặc OpenAPI, hoặc sửa file của người khác. Cần một quy trình để dù ai làm (người hay AI) vẫn ra kết quả khớp thiết kế, và dễ review.

## Quyết định

Áp dụng **spec-driven development**: spec là nguồn sự thật, code đi theo spec.

1. Mỗi US có spec `docs/specs/US-xx-*.md` (AC dạng Given/When/Then, API, dữ liệu, UI, test).
2. Hợp đồng trước code: OpenAPI (`docs/api/paths/{module}.yaml`) và ERD hoặc data dictionary được cập nhật cùng PR.
3. Viết test theo AC trước, xác nhận nó fail đúng lý do, rồi mới implement.
4. Lệch khỏi spec thì sửa spec trước và báo trong PR.
5. [AGENTS.md](../../AGENTS.md) là hợp đồng cho mọi người và agent, gồm các điểm DỪNG và hỏi người thật khi thiếu spec, AC mơ hồ, xung đột với ERD, OpenAPI hoặc luật nghiệp vụ, phụ thuộc chưa merge, hoặc cần file của module khác.
6. Mọi thay đổi đi qua nhánh, PR và CI bắt buộc, do người xem xét.

Spec chi tiết không cần xong hết từ đầu: khung (BA, ERD, kiến trúc, OpenAPI, UI/UX, ADR) xong ở Sprint 0, spec chi tiết của từng US viết trước khi code US đó (spec Sprint 1 do Thịnh soạn, issue S0-15).

## Phương án đã cân nhắc

| Phương án | Ưu điểm | Nhược điểm |
|---|---|---|
| Làm trực tiếp, sửa dần | Nhanh lúc đầu | Lệch thiết kế, khó review, AI tự suy diễn |
| Spec-driven kèm AGENTS.md (chọn) | Có chuẩn để kiểm tra; AI có luật rõ | Tốn thời gian viết spec; cần kỷ luật cập nhật |
| Tài liệu chi tiết toàn bộ từ đầu | Đầy đủ | Không kịp trong Sprint 0, dễ lỗi thời |

## Hệ quả

- Tốt: mỗi AC có test; review dựa vào spec; AI không tự thêm tính năng ngoài phạm vi.
- Đánh đổi: thêm bước viết spec và hợp đồng trước khi code.
- Rủi ro: tài liệu lỗi thời. Giảm bằng quy tắc "đổi hành vi thì đổi spec trước" và checklist ở PR template.
