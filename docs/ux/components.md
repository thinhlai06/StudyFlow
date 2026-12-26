# Danh mục Thành phần Giao diện (Component Specifications)

Mỗi thành phần tương tác phải hỗ trợ đầy đủ các trạng thái: `default`, `hover`, `focus-visible`, `active`, `disabled`, `loading`, và `error`.

## 1. Thành phần Cốt lõi

| Component | Vai trò | Yêu cầu bắt buộc |
|---|---|---|
| `AppShell` | Vỏ điều hướng Postal Indigo (`#172554`) + Mobile Bottom Bar | Nút chạm di động `>= 44×44px`; tự ẩn tab ngang trên `<640px` và chuyển sang Bottom Bar; hiện biểu tượng chuông kèm số thông báo chưa đọc (`9+`); vai trò Moderator có lối vào nhanh `Tổng quan` trên cả mobile & desktop. |
| `ChainOfCustodyStrip` | Điểm nhấn thị giác theo trạng thái hồ sơ | `FOUND`: 4 chặng động (`"Tiếp nhận quầy"` khi `DROPPED_AT_DESK` hoặc `"Người nhặt tạm giữ"` khi `HELD_BY_FINDER` → `Đối chiếu` → `Chờ trao trả` → `Hoàn tất`); `LOST`: 2 chặng (`Đang tìm kiếm` → `Đã tìm thấy`); `CLOSED`/`REMOVED`: dải kết thúc trung tính/đỏ. Không chỉ phân biệt bằng màu mà có chấm đặc/rỗng và chữ đậm. |
| `BlurredPrivacyImage` | Khung ảnh báo cáo với lớp phủ riêng tư | Nhận `previewUrl` và `isBlurred`; khi `isBlurred=true` hiển thị lớp phủ HTML/CSS `Shield` + nhãn `"Đã che mờ"` hoặc `"Che MSSV"` (`aria-label` đầy đủ); khi ảnh lỗi/hết hạn Presigned URL tự thử làm mới 1 lần rồi hiện fallback `ImageOff` + nút `Tải lại`. |
| `ReportLedgerRow` | Hàng/Thẻ tin báo cáo trên bảng tin công khai | Không cắt cụt tên khu vực tiếng Việt; thời gian ghim cố định không xuống dòng; hiện badge `MSSV ***044` 1 dòng cho `DOCUMENTS_CARDS`; hiện đoạn trích `"Khớp mô tả: ..."` từ `matchSnippet` khi khớp ở mô tả. |
| `TenTickMatchMeter` | Thước đo độ khớp chia 10 vạch (`10-Tick Calibrated Meter`) | Nhận giá trị làm tròn `ROUND_HALF_UP` bậc `10%` (`0..100`) cho sinh viên; gán `aria-label` đọc được bằng screen reader; đổi nhãn sang `"Chưa có ảnh"` khi `usedImageWeight=false`. |
| `NoticeBanner` | Hộp thông báo ngữ nghĩa (`ochre`, `teal`, `rust`, `indigo`) | **Viền đầy đủ `1px` 4 cạnh** (cấm `border-left: 4px`), chữ phụ pha sắc theo màu nền (`--cf-*-ink-2`), biểu tượng Lucide `16px` dẫn đầu. |
| `AccessibleDialog` | Hộp thoại xác nhận / Nhập liệu / Lightbox / Audit Log | Dùng phần tử `<dialog>` chuẩn HTML5 (tự thoát khỏi `overflow: hidden` của phần tử cha), hỗ trợ `Esc` đóng, trả focus về nút mở khi đóng, có `aria-labelledby`. |
| `PiiGuardTextarea` | Ô nhập mô tả công khai có kiểm tra PII tức thì | Phát hiện regex chuỗi 8–12 số (SĐT/CCCD/MSSV), từ khóa `"mssv"`, `"cccd"`, `"cmnd"`, `"stk"`; hiện `NoticeBanner` đỏ nội tuyến ngay dưới ô nhập và checkbox xác nhận ngoại lệ. |
| `NotificationPopover` | Trung tâm Thông báo In-App (`US-11`) | Desktop mở dropdown phẳng `360px`, mobile `375px–390px` mở sheet toàn chiều rộng; nút `"Đánh dấu đã đọc tất cả"`; polling 60s chỉ khi tab visible; bấm 1 mục đánh dấu đọc và chuyển hướng `targetUrl`. Tin tự đóng sau 30 ngày có biểu tượng đồng hồ Lucide `Clock`. |
| `ColdStartBanner` | Thông báo khởi động lạnh Render Free | Tự kích hoạt nếu request đầu vượt `4000ms`; hiển thị spinner nhẹ + giải thích 15–30s + nút `Thử lại`. |

## 2. Thành phần Chuyên biệt cho Xác minh & Kiểm duyệt

- `BlindProofClaimModal`: Tự chọn `lostReportId` nếu đi từ Gợi ý khớp; chip gợi ý theo danh mục; bộ đánh giá độ chi tiết 3 mức (`Cần chi tiết hơn` / `Khá rõ ràng` / `Chi tiết dễ đối chiếu`); chọn tối đa 2 ảnh tích lũy có thumbnail xóa được; xử lý lỗi `429` (`CR-01`) hiển thị đếm ngược `Retry-After` hoặc thông báo hết 3 lượt. Giữ bản nháp khi chờ, khóa nút gửi và chỉ cho phép người dùng tự gửi lại sau khi hết thời gian. Giới hạn tải ảnh có thông báo riêng.
- `PickupSlipBand`: Dải phẳng màu `--cf-teal-bg` hiển thị địa điểm quầy (ẩn số tủ nội bộ) hoặc liên hệ người nhặt đã mở khóa, mã 6 ký tự `K7M 49P` (`--cf-font-mono`), nút `Sao chép mã`, trạng thái khóa mã nếu `isHandoverLocked=true`, và `NoticeBanner` đỏ cảnh báo cấm gửi mã qua tin nhắn.
- `FinderHandoverCard`: Hiển thị trên trang `/me` cho Người nhặt (`HELD_BY_FINDER` & `AWAITING_HANDOVER`, nạp từ `GET /api/v1/me/finder-handovers`): tên người được duyệt, hạn 72h, ô nhập mã 6 ký tự (chấp nhận khoảng trắng), hiển thị số lượt còn lại (`400`), thông báo khóa `423` sau 5 lần sai hoặc quá hạn `409`; **không bao giờ hiển thị `handoverCode` hay `proofText`**.
- `ModeratorTwoColumnWorkbench`:
  - Trái (`45%`): khung ảnh gốc `--cf-stage-bg` + nút `So sánh (Z)` + Ghi chú bí mật + vị trí tủ nội bộ.
  - Phải (`55%`): `CompetingClaimPills` tự xuống dòng (có chấm xanh ở Claim chưa xem) + cảnh báo `PoachingAlert` đỏ + lịch sử `qaHistory` & bằng chứng + chân thao tác 2 hàng không tràn ở `1280px` và **không chứa `handover_code`**.
- `DualPaneCompareLightbox`: Phím tắt `Z` mở, `Esc` đóng; chia đôi 50/50 ảnh gốc vs ảnh chứng minh, nút zoom `1x / 1.6x / 2.2x` có trạng thái active rõ ràng, ghim ghi chú bí mật dưới chân khung ảnh.
- `ModeratorDashboardMetrics`: Dải KPI phẳng theo hàng ngang (không lồng thẻ, dùng `tabular-nums`), cảnh báo đỏ khi `overdueHandoverCount > 0` dẫn thẳng sang tab `Chờ bàn giao`, kèm 2 khối thanh ngang phân bố theo danh mục & khu vực.
