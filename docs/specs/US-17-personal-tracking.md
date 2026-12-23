# US-17: Trang Cá nhân Theo dõi Báo cáo, Yêu cầu Nhận đồ & Phiếu Bàn giao

| Mục | Giá trị |
|---|---|
| Module | `claims` + `reports` *(frontend `/me` tiêu thụ `/me/reports` từ `reports`, `/me/claims` & `/me/finder-handovers` từ `claims`)* |
| Ưu tiên | Should |
| Story point | 2 |
| Sprint | Sprint 3 |
| Phụ trách | Quang Anh *(Hiếu review endpoint `/me/reports`)* |
| Phụ thuộc | `US-04`, `US-05`, `US-12`, `US-14`, `US-15` |

## Bối cảnh

Sinh viên cần một nơi tập trung (*"Của tôi"*) để theo dõi toàn bộ tin đã đăng, kiểm tra tiến trình Claim (gồm Phiếu nhận đồ + mã 6 ký tự ghim lên đầu khi đã duyệt) và nhập mã bàn giao nếu đang tạm giữ đồ cho người khác.

## User story

Là sinh viên, tôi muốn xem tập trung danh sách tin báo mất/nhặt đã đăng và các yêu cầu nhận đồ của mình để kịp thời bổ sung bằng chứng, lấy mã bàn giao hoặc xác nhận đã trao đồ.

## Tiêu chí chấp nhận (AC)

1. **Given** người dùng đã đăng nhập gọi `GET /api/v1/me/reports` và `GET /api/v1/me/claims` **When** mở trang `/me` **Then** chỉ trả dữ liệu thuộc `current_user.id` với phân trang chuẩn và nhãn trạng thái 100% tiếng Việt (`/me/reports` hiển thị đầy đủ cả tin đã `RESOLVED`/`CLOSED`/`REMOVED` theo `created_at DESC` để chủ tin đối chiếu lịch sử; Guest gọi API trả `401 Unauthorized` và truy cập `/me` chuyển hướng về `/login?next=/me`). Khi 1 trong 2 tab chưa có dữ liệu, hiển thị trạng thái trống rõ ràng kèm nút CTA tương ứng (`Đăng tin mới` / `Tìm trên bảng tin`).
2. **Given** người dùng có Claim đang ở `APPROVED` (`AWAITING_HANDOVER`) **When** gọi `GET /api/v1/me/claims` và mở trang `/me` **Then** API sắp xếp ưu tiên các Claim `APPROVED` lên đầu trang 1 (đảm bảo không bị đẩy sang trang 2 khi có >20 Claim cũ) và UI ghim nổi bật `PickupSlipBand` ở đầu trang (hiển thị địa điểm quầy không lộ số tủ nội bộ, hoặc liên hệ người nhặt, mã 6 ký tự `K7M 49P`, nút `Sao chép mã`, trạng thái khóa nếu `isHandoverLocked=true`, và cảnh báo đỏ chống gửi mã qua Zalo). Khi Claim chuyển sang `HANDED_OVER` hoặc `REVOKED`, `pickupSlip` lập tức bằng `null`.
3. **Given** người dùng là Finder có tin `FOUND` chế độ `HELD_BY_FINDER` đang ở `AWAITING_HANDOVER` **When** mở tab *"Tin đã đăng"* **Then** trang gọi `GET /api/v1/me/finder-handovers` (Tầng 3 `claims` — không lộ `handoverCode` hay `proofText`) để gắn `FinderHandoverCard` inline ngay dưới tin `FOUND` tương ứng, cho phép nhập mã 6 ký tự gửi `POST /api/v1/claims/{claimId}/confirm-handover` và hiển thị rõ số lượt còn lại (`400`), trạng thái khóa 5 lần (`423`) hoặc quá hạn 72h (`409`).
4. **Given** người dùng có Claim đang `NEED_MORE_INFO` **When** mở tab *"Yêu cầu nhận đồ"* **Then** hiển thị nổi bật câu hỏi của Kiểm duyệt viên và khung gửi bổ sung ngay tại chỗ (`POST /api/v1/claims/{claimId}/supplement`), kèm nút `Rút yêu cầu` có hộp thoại xác nhận cho các Claim ở `PENDING`/`NEED_MORE_INFO`/`ON_HOLD`.

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/v1/me/reports` | Danh sách báo cáo cá nhân (gồm cả lịch sử `CLOSED`/`REMOVED`) |
| GET | `/api/v1/me/claims` | Danh sách Claim cá nhân (ghim `APPROVED` lên đầu kèm `pickupSlip`) |
| GET | `/api/v1/me/finder-handovers` | Danh sách hồ sơ `HELD_BY_FINDER` chờ Finder nhập mã xác nhận |

## Dữ liệu & Luật áp dụng

- Tận dụng `idx_reports_reporter` và `idx_claims_claimant`. Tuân thủ `R1`, `R2`, `R6`, `R11`.

## Giao diện

- Màn hình `/me` responsive Mobile `375px–390px` (2 tab phân đoạn `Tin đã đăng` / `Yêu cầu nhận đồ`) và Desktop `1280px`; sử dụng `ChainOfCustodyStrip`, `PickupSlipBand`, `FinderHandoverCard`, không lồng thẻ trong thẻ.

## Kiểm thử (TDD — Viết trước khi code)

- Integration test: Guest (`401`), 2 tài khoản sinh viên tách biệt hoàn toàn trên `/me/reports`, `/me/claims` và `/me/finder-handovers`; kiểm tra Claim `APPROVED` luôn đứng đầu trang 1 khi có `> 20` Claim cũ; `pickupSlip` bằng `null` sau `HANDED_OVER`/`REVOKED`; `/me/finder-handovers` không chứa `handoverCode` hay `proofText`.
- Trình duyệt: kiểm tra đầy đủ trạng thái trống, `Chờ duyệt`, `Chờ bổ sung`, `Phiếu nhận đồ` (tại quầy & người nhặt giữ) và `FinderHandoverCard` ở `390×844` và `1280×768`.

## Ngoài phạm vi

- Không có chức năng xuất PDF hay lịch sử trò chuyện.
