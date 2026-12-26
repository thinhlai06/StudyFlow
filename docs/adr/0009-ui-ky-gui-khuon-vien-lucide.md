# ADR-0009: Hệ Thị Giác Ký Gửi Khuôn Viên (Impeccable) & Lucide Icons Không Emoji

- Trạng thái: Đã chấp nhận
- Ngày: 2026-12-23
- Người quyết định: Cả nhóm

## Bối cảnh

Ứng dụng đồ thất lạc trường học phải tạo cảm giác tin cậy, rõ ràng dưới ánh nắng ban ngày (Mobile `390px`) và tốc độ cao cho bàn làm việc 2 cột của Kiểm duyệt viên (`1280px–1440px`). Các giao diện AI tạo sẵn thường rơi vào lỗi nền xám đơn điệu, hộp cảnh báo có thanh viền dày bên trái (`border-left: 4px`), dòng chữ nhỏ in hoa thừa trên tiêu đề (kicker), thẻ lồng thẻ và tràn emoji.

## Quyết định

Áp dụng hệ thị giác **Ký Gửi Khuôn Viên** được thiết kế theo quy trình *Operate* của Impeccable và xác minh trực tiếp trên trình duyệt (triển khai thực tế kiểm định WCAG 2.1 AA tái lập bằng Chrome Lighthouse Accessibility `>= 90` / `axe-core`):
- Vỏ điều hướng **Postal Indigo (`#172554`)** + hành động chính **Spruce Teal (`#0F766E`)** trên nền giấy sáng ấm (**`#F9F8F5`**) và đường kẻ mảnh `1px` (`#DFDDD7`).
- Kiểu chữ **`Be Vietnam Pro`** (tối ưu dấu chồng tầng tiếng Việt) + **`JetBrains Mono`** (`tabular-nums`) dành riêng cho mã hồ sơ, mốc giờ và mã bàn giao 6 ký tự.
- Ba điểm nhấn đặc trưng: **Thanh Chuỗi Lưu Giữ 4 chặng**, **Vạch phân rã độ khớp chia 10 bậc**, và **Trục đối chiếu ngang tầm mắt** trong Bàn làm việc Kiểm duyệt viên.
- Chỉ dùng **Lucide Icons** (`stroke-width: 1.75`), cấm tuyệt đối emoji trong UI và tài liệu (khóa bởi CI).

## Phương án đã cân nhắc

| Phương án | Ưu điểm | Nhược điểm |
|---|---|---|
| Ký Gửi Khuôn Viên (Impeccable) + Lucide Icons | Rõ nét ban ngày, có bản sắc phòng ký gửi đại học, đạt WCAG AA, 0 AI-slop | Cần định nghĩa CSS Design Tokens rõ từ Sprint 1 (`US-08`) |
| Cuống Vé Ký Gửi (Ticket Wallet) | Rất nổi bật ở phiếu nhận đồ | Có thể hơi rườm rà ở bảng nhiều Claim của Moderator |
| Giao diện trắng xám mặc định | Không mất công chọn màu | Dễ lẫn với template AI mặc định, thiếu tín hiệu chuỗi lưu giữ |

## Hệ quả

- Mọi component React dùng biến CSS token trong `docs/ux/design-tokens.md`, cấm mã màu cứng và cấm `border-left` trang trí/kicker in hoa/nested cards.
- Mọi ảnh làm mờ hiển thị bằng lớp phủ HTML/CSS sắc nét kèm `aria-label` thay vì nướng chữ vào ảnh.

## Phương án dự phòng

Toàn bộ màu sắc và kích thước gom về một file `tokens.css` duy nhất nên có thể tinh chỉnh độ tương phản hoặc bổ sung chế độ tối sau v1.0 mà không sửa component.
