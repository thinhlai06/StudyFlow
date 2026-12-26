# Quy chuẩn Biểu tượng (Icon Guidelines)

CampusFind sử dụng duy nhất bộ **`lucide-react`** với nét vẽ đồng nhất `strokeWidth={1.75}` và **cấm tuyệt đối emoji** trong toàn bộ giao diện, thông báo, API message và tài liệu (kiểm tra tự động bởi CI).

## 1. Kích thước & Khả năng tiếp cận

- Trong nút, badge hoặc nhãn nội tuyến: `16px` (`size={16}`).
- Thanh điều hướng di động / công cụ chính: `20px` (`size={20}`).
- Trạng thái trống (empty state): `32px` (`size={32}`, màu `--cf-ink-muted`).
- Biểu tượng đi kèm chữ luôn đặt `aria-hidden="true"`. Nút chỉ có biểu tượng bắt buộc có `aria-label` tiếng Việt rõ ràng (ví dụ `"Đóng hộp thoại"`, `"Xóa tìm kiếm"`, `"Thông báo"`).

## 2. Ánh xạ Biểu tượng Chuẩn theo Danh mục Đồ vật (8 Danh mục — 1 Icon Duy nhất)

| Mã danh mục (`code`) | Tên tiếng Việt | Biểu tượng Lucide chuẩn |
|---|---|---|
| `ELECTRONICS` | Thiết bị điện tử | `Smartphone` |
| `WALLET_MONEY` | Ví & Tiền mặt | `Wallet` |
| `DOCUMENTS_CARDS` | Giấy tờ & Thẻ sinh viên | `IdCard` |
| `KEYS` | Chìa khóa & Thẻ từ | `KeyRound` |
| `BAGS_BACKPACKS` | Ba lô & Túi xách | `Backpack` |
| `BOOKS_STATIONERY` | Sách vở & Dụng cụ học tập | `BookOpen` |
| `CLOTHING_ACCESSORIES` | Đồ cá nhân & Phụ kiện | `Watch` |
| `OTHER` | Đồ vật khác | `Package` |

## 3. Ánh xạ Biểu tượng Nghiệp vụ, Điều hướng & Bảo mật

| Ngữ cảnh | Biểu tượng Lucide | Ghi chú |
|---|---|---|
| Bảo vệ riêng tư / Ảnh đã che mờ | `ShieldCheck` / `Shield` | Logo, banner riêng tư và lớp phủ `blur.webp` |
| Ghi chú bí mật / Két xác minh | `Lock` | `secret_verification_note`, `private_proof_note` và khóa che mờ |
| Bật/Tắt xem ảnh gốc (Chủ tin) | `Eye` / `EyeOff` | Nút chuyển xem ảnh gốc của chính mình trên `/reports/:id` |
| Gửi tại Quầy CTSV (`DROPPED_AT_DESK`) | `Building2` | Thể hiện điểm lưu giữ chính thức |
| Người nhặt tạm giữ (`HELD_BY_FINDER`) | `UserCheck` | Thể hiện cá nhân đang giữ tạm |
| Khu vực khuôn viên / Thời hạn 72h | `MapPin` / `Clock` | Kèm tên khu vực và hạn bàn giao |
| Tìm kiếm / Gợi ý khớp thông minh | `Search` / `ScanSearch` | Không dùng biểu tượng `Sparkles` kiểu AI-slop |
| Thông báo In-App / Dashboard Moderator | `Bell` / `LayoutDashboard` | Chuông Topbar và điều hướng trang Tổng quan |
| So sánh ảnh song song (Moderator) | `Columns2` / `Maximize2` | Nút mở Lightbox 2 khung |
| Nhật ký kiểm toán (Audit Log) | `ScrollText` | Mở hộp thoại lịch sử kiểm duyệt |
| Xác nhận hoàn tất / Sao chép mã | `BadgeCheck` / `Copy` / `Check` | Trạng thái hoàn tất và sao chép `handover_code` |
| Cảnh báo nhận vơ / PII / Xung đột `409` | `AlertTriangle` | Đi kèm chữ tiếng Việt cụ thể, không chỉ dùng màu |
| Hỏng hoặc hết hạn Presigned URL ảnh | `ImageOff` | Trạng thái fallback của `BlurredPrivacyImage` |
| Quay lại / Đóng hộp thoại / Xóa ảnh | `ArrowLeft` / `X` / `Trash2` | Luôn gắn `aria-label` tiếng Việt khi chỉ có icon |
| Khởi động lạnh (Cold-Start) | `Loader2` (`animate-spin`) | Dừng xoay khi `prefers-reduced-motion: reduce` |
