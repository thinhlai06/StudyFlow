# Quy chuẩn Biểu tượng (Icon Guidelines)

CampusFind sử dụng duy nhất bộ **`lucide-react`** với nét vẽ đồng nhất `strokeWidth={1.75}` và **cấm tuyệt đối emoji** trong toàn bộ giao diện, thông báo, API message và tài liệu (kiểm tra tự động bởi CI).

## 1. Kích thước & Khả năng tiếp cận

- Trong nút, badge hoặc nhãn nội tuyến: `16px` (`size={16}`).
- Thanh điều hướng di động / công cụ chính: `20px` (`size={20}`).
- Trạng thái trống (empty state): `32px` (`size={32}`, màu `--cf-ink-muted`).
- Biểu tượng đi kèm chữ luôn đặt `aria-hidden="true"`. Nút chỉ có biểu tượng bắt buộc có `aria-label` tiếng Việt rõ ràng (ví dụ `"Đóng hộp thoại"`, `"Xóa tìm kiếm"`, `"Thông báo"`).

## 2. Ánh xạ Biểu tượng theo Danh mục Đồ vật (8 Danh mục)

| Mã danh mục (`code`) | Tên tiếng Việt | Biểu tượng Lucide |
|---|---|---|
| `ELECTRONICS` | Thiết bị điện tử | `Smartphone` / `Headphones` |
| `WALLET_MONEY` | Ví & Tiền mặt | `Wallet` |
| `DOCUMENTS_CARDS` | Giấy tờ & Thẻ sinh viên | `IdCard` |
| `KEYS` | Chìa khóa & Thẻ từ | `KeyRound` |
| `BAGS_BACKPACKS` | Ba lô & Túi xách | `Backpack` |
| `BOOKS_STATIONERY` | Sách vở & Dụng cụ học tập | `BookOpen` |
| `CLOTHING_ACCESSORIES` | Đồ cá nhân & Phụ kiện | `Watch` / `CupSoda` |
| `OTHER` | Đồ vật khác | `Package` |

## 3. Ánh xạ Biểu tượng Nghiệp vụ & Bảo mật

| Ngữ cảnh | Biểu tượng Lucide | Ghi chú |
|---|---|---|
| Bảo vệ riêng tư / Ảnh đã che mờ | `ShieldCheck` / `Shield` | Dùng trên logo, banner riêng tư và lớp phủ `blur.webp` |
| Ghi chú bí mật / Két xác minh | `KeyRound` / `Lock` | Dùng cho `secret_verification_note` và trạng thái khóa che mờ |
| Gửi tại Quầy CTSV (`DROPPED_AT_DESK`) | `Building2` | Thể hiện độ tin cậy của điểm lưu giữ chính thức |
| Người nhặt tạm giữ (`HELD_BY_FINDER`) | `UserCheck` | Thể hiện cá nhân đang giữ tạm |
| Khu vực khuôn viên | `MapPin` | Kèm tên khu vực |
| Gợi ý khớp thông minh | `ScanSearch` | Không dùng biểu tượng `Sparkles` kiểu AI-slop |
| So sánh ảnh song song (Moderator) | `Columns2` / `Maximize2` | Nút mở Lightbox 2 khung |
| Nhật ký kiểm toán (Audit Log) | `ScrollText` | Mở hộp thoại lịch sử kiểm duyệt |
| Xác nhận hoàn tất bàn giao | `BadgeCheck` | Trạng thái `RESOLVED` / `HANDED_OVER` |
| Cảnh báo nhận vơ / PII / Xung đột `409` | `AlertTriangle` | Đi kèm chữ tiếng Việt cụ thể, không chỉ dùng màu |
| Khởi động lạnh (Cold-Start) | `Loader2` (`animate-spin`) | Dừng xoay khi `prefers-reduced-motion: reduce` |
