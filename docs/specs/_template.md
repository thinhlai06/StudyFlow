# US-xx: Tên User Story

| Mục | Giá trị |
|---|---|
| Module | `platform` / `auth` / `reports` / `matching` / `claims` / `moderation` / `notifications` / `evaluation` |
| Ưu tiên | Must / Should / Could |
| Story point | 2 / 3 / 4 / 5 |
| Sprint | Sprint 1 / 2 / 3 |
| Phụ trách | Thịnh / Hiếu / Quang Anh / Dũng |
| Phụ thuộc | Các US hoặc port phải chốt trước |

## Bối cảnh

Mô tả ngắn gọn vấn đề người dùng/hệ thống đang gặp và lý do cần tính năng này.

## User story

Là <vai trò>, tôi muốn ... để ...

## Tiêu chí chấp nhận (AC)

1. **Given** ... **When** ... **Then** ...
2. **Given** ... **When** ... **Then** ...

## Hợp đồng API

Khớp `docs/api/paths/{module}.yaml`. Không nhận `userId`/`role` từ client; lỗi chuẩn RFC 9457 `ProblemDetails`; thời gian ISO 8601 UTC.

| Method | Đường dẫn | Mô tả |
|---|---|---|
| | | |

## Dữ liệu & Luật áp dụng

- Bảng / cột / index liên quan (khớp `docs/data/data-dictionary.md`).
- Quy tắc nghiệp vụ áp dụng từ `docs/ba/05-business-rules.md` (`R1–R12`).

## Giao diện (Hệ Thị Giác Ký Gửi Khuôn Viên)

Trỏ tới mục tương ứng trong `docs/ux/ui-ux-spec.md`; tuân thủ Lucide Icons (0 emoji), không `border-left` trang trí, không kicker in hoa, không lộ tên enum kỹ thuật.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test (`domain` / `application` với port giả):
- Integration test (PostgreSQL / RBAC / ACL riêng tư):
- Kiểm thử trình duyệt (Mobile `390×844` & Laptop `1280×768`):

## Ngoài phạm vi

- Liệt kê rõ những gì cố ý không làm trong US này.
