# US-17: Trang Cá nhân Theo dõi Báo cáo, Yêu cầu Nhận đồ & Phiếu Bàn giao

| Mục | Giá trị |
|---|---|
| Module | `claims` |
| Ưu tiên | Should |
| Story point | 2 |
| Sprint | Sprint 3 |
| Phụ trách | Quang Anh |
| Phụ thuộc | `US-04`, `US-05`, `US-12`, `US-14`, `US-15` |

## Bối cảnh

Sinh viên cần một nơi tập trung (*"Của tôi"*) để theo dõi toàn bộ tin đã đăng, kiểm tra tiến trình Claim (gồm Phiếu nhận đồ + mã 6 ký tự ghim lên đầu khi đã duyệt) và nhập mã bàn giao nếu đang tạm giữ đồ cho người khác.

## User story

Là sinh viên, tôi muốn xem tập trung danh sách tin báo mất/nhặt đã đăng và các yêu cầu nhận đồ của mình để kịp thời bổ sung bằng chứng, lấy mã bàn giao hoặc xác nhận đã trao đồ.

## Tiêu chí chấp nhận (AC)

1. **Given** người dùng đã đăng nhập gọi `GET /api/v1/me/reports` và `GET /api/v1/me/claims` **When** mở trang `/me` **Then** chỉ trả dữ liệu thuộc `current_user.id` với phân trang chuẩn và nhãn trạng thái 100% tiếng Việt.
2. **Given** người dùng có Claim đang ở `APPROVED` (`AWAITING_HANDOVER`) **When** mở trang `/me` **Then** ghim nổi bật `PickupSlipBand` ở đầu trang (hiển thị địa điểm quầy hoặc liên hệ người nhặt, mã 6 ký tự `K7M 49P`, nút `Sao chép mã` và cảnh báo đỏ chống gửi mã qua Zalo).
3. **Given** người dùng là Finder có tin `FOUND` chế độ `HELD_BY_FINDER` đang ở `AWAITING_HANDOVER` **When** xem tab *"Tin đã đăng"* **Then** hiển thị ngay khối nhập mã 6 ký tự *"Xác nhận đã trao đồ"* gắn với `POST /api/v1/claims/{id}/confirm-handover`.
4. **Given** người dùng có Claim đang `NEED_MORE_INFO` **When** mở tab *"Yêu cầu nhận đồ"* **Then** hiển thị nổi bật câu hỏi của Kiểm duyệt viên và khung gửi bổ sung ngay tại chỗ.

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/v1/me/reports` | Danh sách báo cáo cá nhân |
| GET | `/api/v1/me/claims` | Danh sách Claim cá nhân kèm `pickupSlip` nếu `APPROVED` |

## Dữ liệu & Luật áp dụng

- Tận dụng `idx_reports_reporter` và `idx_claims_claimant`. Tuân thủ `R1`, `R2`, `R6`, `R11`.

## Giao diện

- Màn hình `/me` responsive Mobile `390px` (2 tab phân đoạn `Tin đã đăng` / `Yêu cầu nhận đồ`) và Desktop `1280px`; sử dụng `ChainOfCustodyStrip` và không lồng thẻ trong thẻ.

## Kiểm thử (TDD — Viết trước khi code)

- Integration test: 2 tài khoản sinh viên tách biệt hoàn toàn trên `/me/reports` và `/me/claims`; `pickupSlip` biến mất ngay sau khi bàn giao `HANDED_OVER` hoặc bị `REVOKED`.
- Trình duyệt: kiểm tra đầy đủ trạng thái `Chờ duyệt`, `Chờ bổ sung`, `Phiếu nhận đồ` (cả tại quầy và người nhặt giữ) ở `390×844` và `1280×768`.

## Ngoài phạm vi

- Không có chức năng xuất PDF hay lịch sử trò chuyện.
