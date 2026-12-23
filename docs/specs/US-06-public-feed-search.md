# US-06: Xem, Tìm kiếm Tiếng Việt & Lọc Bảng tin Công khai (Guest & User)

| Mục | Giá trị |
|---|---|
| Module | `reports` |
| Ưu tiên | Must |
| Story point | 3 |
| Sprint | Sprint 1 |
| Phụ trách | Hiếu (cùng Dũng hỗ trợ backend tìm kiếm) |
| Phụ thuộc | `US-03`, `US-04`, `US-05` |

## Bối cảnh

Sinh viên mất đồ cần kiểm tra nhanh bảng tin khuôn viên ngay khi mở link (kể cả chưa đăng nhập), gõ từ khóa không dấu như `"thu vien"`, `"vi da"`, `"tai nghe"` và lọc theo danh mục, khu vực, ngày.

## User story

Là khách chưa đăng nhập hoặc sinh viên, tôi muốn tìm kiếm tiếng Việt (có dấu và không dấu) và lọc bảng tin công khai theo loại tin, danh mục, khu vực và khoảng ngày để nhanh chóng phát hiện món đồ của mình.

## Tiêu chí chấp nhận (AC)

1. **Given** bảng tin có cả tin `OPEN`, `UNDER_VERIFICATION`, `AWAITING_HANDOVER`, `RESOLVED`, `CLOSED`, `REMOVED` **When** gọi `GET /api/v1/reports` (mặc định `includeResolved=false`) **Then** chỉ trả tin `OPEN` và `UNDER_VERIFICATION` (ẩn hoàn toàn `CLOSED`/`REMOVED`), sắp theo `created_at DESC` có phân trang `page`/`pageSize`.
2. **Given** truyền `includeResolved=true` **When** gọi `GET /api/v1/reports` **Then** trả thêm tin `AWAITING_HANDOVER` và `RESOLVED` (chỉ đọc), vẫn loại bỏ `CLOSED`/`REMOVED`.
3. **Given** tin `FOUND` có tiêu đề `"Ví da đen ở Giảng đường A1"` **When** tìm `q=vi da giang duong` hoặc `q=đồng hồ` / `q=dong ho` **Then** tìm kiếm khớp chính xác cả bản có dấu, không dấu và ký tự `đ/d` — **tuyệt đối không tìm kiếm trên `secret_verification_note` hay `private_proof_note`**.
4. **Given** lọc kết hợp `type`, `categoryCode`, `zoneCode`, `dateFrom`, `dateTo` **When** gọi API **Then** trả đúng tập giao và trả `meta` phân trang chính xác.
5. **Given** tin `FOUND` đang ở `UNDER_VERIFICATION` **When** hiển thị trên bảng tin công khai **Then** chỉ hiện nhãn `"Đang xác minh"` và **không bao giờ trả hay hiển thị số lượng Claim**.

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/v1/reports` | Tìm kiếm & lọc bảng tin công khai (Guest & User) |

## Dữ liệu & Luật áp dụng

- Tận dụng chỉ mục `idx_reports_feed` và `idx_reports_category_zone`.
- Tuân thủ `R2`, `R3`, `R4`, `R8` (`đ -> d`), `R11`.

## Giao diện

- Màn hình chính chuẩn **Ký Gửi Khuôn Viên** (`docs/ux/ui-ux-spec.md` mục 4.1): thanh lọc trái (Desktop) / thanh chip ngang (Mobile `390px`), nút xóa tìm kiếm `×` truy cập được, đoạn trích `"Khớp mô tả: ..."` khi khớp ở mô tả, đủ trạng thái skeleton, Cold-Start và Empty State có nút `Xóa bộ lọc` + `Đăng tin báo mất`.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: chuẩn hóa truy vấn tiếng Việt (`đ/Đ` → `d`), kiểm tra không khớp chuỗi nằm trong `secret_verification_note`.
- Integration test: tổ hợp bộ lọc đa tiêu chí, `includeResolved`, kiểm tra Guest không nhận trường bí mật hay `claimCount`.
- Trình duyệt: kiểm tra `390×844` và `1280×768` không tràn ngang, không cắt chữ tên khu vực tiếng Việt.

## Ngoài phạm vi

- Không áp dụng lọc `expires_at` 30 ngày trong v1.0 (thuộc `CR-01` / `US-21`).
