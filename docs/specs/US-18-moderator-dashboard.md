# US-18: Dashboard Thống kê Tổng quan cho Kiểm duyệt viên

| Mục | Giá trị |
|---|---|
| Module | `moderation` |
| Ưu tiên | Should |
| Story point | 3 |
| Sprint | Sprint 3 |
| Phụ trách | Dũng |
| Phụ thuộc | `US-13`, `US-15`, `US-16` |

## Bối cảnh

Phòng CTSV cần cái nhìn tổng quan về hiệu quả trao trả đồ thất lạc trong trường, phát hiện ngay các hồ sơ chờ bàn giao quá hạn 72 giờ cần xử lý và nhận biết khu vực nào hay rơi đồ nhất.

## User story

Là kiểm duyệt viên, tôi muốn xem bảng thống kê tổng quan về số tin đang mở, Claim chờ duyệt, hồ sơ quá hạn bàn giao, tỷ lệ trao trả thành công và phân bố theo khu vực/danh mục để điều phối trực quầy hiệu quả.

## Tiêu chí chấp nhận (AC)

1. **Given** `MODERATOR` gọi `GET /api/v1/moderation/dashboard` **When** hệ thống tổng hợp từ PostgreSQL **Then** trả `200 OK` gồm: `openReportsCount`, `pendingClaimsCount`, `awaitingHandoverCount`, `overdueHandoverCount` (Claim `APPROVED` có `handover_expires_at < now_utc`), `resolvedReportsCount`, `recoveryRatePercent` (`resolved_found / total_non_removed_found * 100`), `byCategory` và `byZone`.
2. **Given** tài khoản `USER` hoặc Guest gọi `GET /api/v1/moderation/dashboard` **When** gửi request **Then** trả `401`/`403 Forbidden`.
3. **Given** `overdueHandoverCount > 0` **When** hiển thị trên Dashboard **Then** có nút bấm trực tiếp dẫn sang tab `Chờ bàn giao` trên Hàng đợi kiểm duyệt để rà soát hoặc thu hồi duyệt.

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/v1/moderation/dashboard` | Thống kê vận hành Kiểm duyệt viên |

## Dữ liệu & Luật áp dụng

- Truy vấn tổng hợp đọc trực tiếp qua các port của `reports` và `claims`; không lưu bảng thống kê dư thừa. Tuân thủ `R1`, `R4`, `R11`.

## Giao diện

- Màn hình `/moderation/dashboard` tối ưu Laptop `1280px+` theo hệ thị giác **Ký Gửi Khuôn Viên**: dải số liệu phẳng tabular `JetBrains Mono` ngăn bởi đường kẻ mảnh (không hộp màu lòe loẹt hay sparkline trang trí thừa), 2 bảng thanh ngang phân bố theo 8 khu vực và 8 danh mục.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: tính `recoveryRatePercent` khi tổng bằng `0` (trả `0.0`, không chia cho 0), đếm `overdueHandoverCount` theo `IClock`.
- Integration test: xác minh số đếm chính xác sau chuỗi tạo tin → duyệt → quá hạn 72h → hoàn tất bàn giao; `USER` bị `403`.
- Trình duyệt: kiểm tra `1280×768` với 0 lỗi Console.

## Ngoài phạm vi

- Không xuất báo cáo Excel/PDF hay lọc chuỗi thời gian tùy chỉnh trong v1.0.
