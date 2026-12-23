# Danh mục Thành phần Giao diện (Component Specifications)

Mỗi thành phần tương tác phải hỗ trợ đầy đủ các trạng thái: `default`, `hover`, `focus-visible`, `active`, `disabled`, `loading`, và `error`.

## 1. Thành phần Cốt lõi

| Component | Vai trò | Yêu cầu bắt buộc |
|---|---|---|
| `AppShell` | Vỏ điều hướng Postal Indigo (`#172554`) + Mobile Bottom Bar | Nút chạm di động `>= 44×44px`; tự ẩn tab ngang trên `<640px` và chuyển sang Bottom Bar; hiện biểu tượng chuông kèm số thông báo chưa đọc. |
| `ChainOfCustodyStrip` | Điểm nhấn thị giác 4 chặng (`Tiếp nhận quầy → Đối chiếu → Chờ trao trả → Hoàn tất`) | Cập nhật động theo `report.status`; không chỉ phân biệt bằng màu mà có hình chấm đặc/rỗng và chữ đậm. |
| `BlurredPrivacyImage` | Khung ảnh báo cáo với lớp phủ riêng tư | Nhận `previewUrl` và `isBlurred`; khi `isBlurred=true` hiển thị lớp phủ HTML/CSS `shield` + nhãn `"Đã che mờ"` hoặc `"Che MSSV"` (`aria-label` đầy đủ); khi ảnh lỗi/hết hạn Presigned URL tự thử làm mới 1 lần rồi hiện fallback `image-off` + nút `Tải lại`. |
| `ReportLedgerRow` | Hàng/Thẻ tin báo cáo trên bảng tin công khai | Không cắt cụt tên khu vực tiếng Việt; thời gian ghim cố định không xuống dòng; hiện badge `MSSV ***044` 1 dòng cho `DOCUMENTS_CARDS`; hiện đoạn trích `"Khớp mô tả: ..."` khi khớp ở mô tả. |
| `TenTickMatchMeter` | Thước đo độ khớp chia 10 vạch (`10-Tick Calibrated Meter`) | Nhận giá trị làm tròn bậc `10%` (`0..100`) cho sinh viên; gán `aria-label` đọc được bằng screen reader; đổi nhãn sang `"Chưa có ảnh"` khi `usedImageWeight=false`. |
| `NoticeBanner` | Hộp thông báo ngữ nghĩa (`ochre`, `teal`, `rust`, `indigo`) | **Viền đầy đủ `1px` 4 cạnh** (cấm `border-left: 4px`), chữ phụ pha sắc theo màu nền, biểu tượng Lucide `16px` dẫn đầu. |
| `AccessibleDialog` | Hộp thoại xác nhận / Nhập liệu / Lightbox / Audit Log | Dùng phần tử `<dialog>` chuẩn HTML5 (tự thoát khỏi `overflow: hidden` của phần tử cha), hỗ trợ `Esc` đóng, trả focus về nút mở khi đóng, có `aria-labelledby`. |
| `PiiGuardTextarea` | Ô nhập mô tả công khai có kiểm tra PII tức thì | Phát hiện regex chuỗi 8–12 số (SĐT/CCCD/MSSV), từ khóa `"mssv"`, `"cccd"`, `"cmnd"`, `"stk"`; hiện `NoticeBanner` đỏ nội tuyến ngay dưới ô nhập và checkbox xác nhận ngoại lệ. |
| `ColdStartBanner` | Thông báo khởi động lạnh Render Free | Tự kích hoạt nếu request đầu vượt `4000ms`; hiển thị spinner nhẹ + giải thích 15–30s + nút `Thử lại`. |

## 2. Thành phần Chuyên biệt cho Xác minh & Kiểm duyệt

- `BlindProofClaimModal`: Tự chọn `lostReportId` nếu đi từ Gợi ý khớp; chip gợi ý theo danh mục; bộ đánh giá độ chi tiết 3 mức (`Cần chi tiết hơn` / `Khá rõ ràng` / `Chi tiết dễ đối chiếu`); chọn tối đa 2 ảnh có hiển thị thumbnail xóa được.
- `PickupSlipBand`: Dải phẳng màu `--cf-teal-bg` hiển thị địa điểm quầy (ẩn số tủ nội bộ) hoặc liên hệ người nhặt đã mở khóa, mã 6 ký tự `K7M 49P` (`JetBrains Mono`), nút `Sao chép mã`, và `NoticeBanner` đỏ cảnh báo cấm gửi mã qua tin nhắn.
- `ModeratorTwoColumnWorkbench`:
  - Trái (`45%`): khung ảnh gốc `--cf-stage-bg` + nút `So sánh (Z)` + Ghi chú bí mật + vị trí tủ nội bộ.
  - Phải (`55%`): `CompetingClaimPills` tự xuống dòng (có chấm xanh ở Claim chưa xem) + cảnh báo chống nhận vơ + bằng chứng + chân thao tác 2 hàng không tràn ở `1280px` và **không chứa `handover_code`**.
- `DualPaneCompareLightbox`: Phím tắt `Z` mở, `Esc` đóng; chia đôi 50/50 ảnh gốc vs ảnh chứng minh, nút zoom `1x / 1.6x / 2.2x` có trạng thái active rõ ràng, ghim ghi chú bí mật dưới chân khung ảnh.
