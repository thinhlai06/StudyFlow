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

1. **Given** `MODERATOR` gọi `GET /api/v1/moderation/dashboard` **When** hệ thống tổng hợp trực tiếp từ PostgreSQL qua `IReportReadPort.get_dashboard_report_stats()` và `IClaimQueryPort.get_dashboard_claim_stats(now_utc)` **Then** trả `200 OK` với định nghĩa chính xác từng chỉ số:
   - `openReportsCount`: tổng số báo cáo (`LOST` + `FOUND`) có `status IN ('OPEN', 'UNDER_VERIFICATION')`.
   - `pendingClaimsCount`: tổng số Claim có `status IN ('PENDING', 'NEED_MORE_INFO')`.
   - `awaitingHandoverCount`: tổng số báo cáo `FOUND` có `status = 'AWAITING_HANDOVER'`.
   - `overdueHandoverCount`: số Claim có `status = 'APPROVED' AND handover_expires_at < now_utc` (quá hạn 72h; *lưu ý cảnh báo chờ duyệt >24h hiển thị chi tiết từng hồ sơ ở Hàng đợi `/moderation/queue` trong `US-13`*).
   - `resolvedReportsCount`: tổng số báo cáo `FOUND` có `status = 'RESOLVED'`.
   - `recoveryRatePercent`: `ROUND(resolved_found * 100.0 / total_non_removed_found, 1)` (trả `0.0` nếu mẫu số bằng `0`).
   - `byCategory`: đủ 8 danh mục `item_categories` (gồm cả mục `count = 0`, sắp theo `sort_order`), đếm báo cáo `LOST + FOUND` có `status <> 'REMOVED'`.
   - `byZone`: đủ 8 khu vực `campus_zones` (gồm cả mục `count = 0`, sắp theo `sort_order`), đếm báo cáo `LOST + FOUND` có `status <> 'REMOVED' AND zone_code IS NOT NULL`.
2. **Given** Guest gọi `GET /api/v1/moderation/dashboard` **When** gửi request **Then** trả `401 Unauthorized`; tài khoản `USER` gọi trả `403 Forbidden`.
3. **Given** `overdueHandoverCount > 0` **When** hiển thị trên Dashboard **Then** tô màu `--cf-rust` và có nút bấm trực tiếp dẫn sang tab `Chờ bàn giao` (`/moderation/queue?tab=AWAITING_HANDOVER`) để rà soát hoặc thu hồi duyệt.

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/v1/moderation/dashboard` | Thống kê vận hành Kiểm duyệt viên |

## Dữ liệu & Luật áp dụng

- Truy vấn tổng hợp đọc trực tiếp qua `IReportReadPort` và `IClaimQueryPort`; không lưu bảng thống kê dư thừa. Tuân thủ `R1`, `R4`, `R11`.

## Giao diện

- Màn hình `/moderation/dashboard` (`ModeratorDashboardMetrics` trong `docs/ux/components.md`) tối ưu Laptop `1280px+` theo hệ thị giác **Ký Gửi Khuôn Viên**: dải số liệu phẳng tabular `--cf-font-mono` ngăn bởi đường kẻ mảnh (không lồng thẻ hay sparkline trang trí thừa), 2 bảng thanh ngang phân bố theo 8 khu vực và 8 danh mục, có lối vào nhanh từ thanh điều hướng Moderator trên cả Desktop và Mobile.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: tính `recoveryRatePercent` làm tròn 1 chữ số thập phân & khi mẫu số bằng `0` (`0.0`), đếm `overdueHandoverCount` theo `IClock`, bao gồm mục `count = 0` trong `byCategory`/`byZone`.
- Integration test: xác minh đủ 8 chỉ số chính xác sau chuỗi tạo tin → duyệt → quá hạn 72h → hoàn tất bàn giao → gỡ tin `REMOVED`; Guest (`401`) và `USER` (`403`).
- Trình duyệt: kiểm tra `1280×768` với 0 lỗi Console.

## Ngoài phạm vi

- Không xuất báo cáo Excel/PDF hay lọc chuỗi thời gian tùy chỉnh trong v1.0.
