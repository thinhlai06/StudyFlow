# US-08: Khung Giao diện Responsive Ký Gửi Khuôn Viên & Trạng thái Cold-Start

| Mục | Giá trị |
|---|---|
| Module | `frontend` |
| Ưu tiên | Must |
| Story point | 3 |
| Sprint | Sprint 1 |
| Phụ trách | Quang Anh |
| Phụ thuộc | `US-01` |

## Bối cảnh

Toàn bộ các màn hình của 4 thành viên phải chia sẻ chung một bộ Design Tokens, vỏ điều hướng, hộp thoại chuẩn tiếp cận và xử lý khởi động lạnh Render Free ngay từ Sprint 1 để tránh lệch phong cách hay dính các lỗi "AI-slop".

## User story

Là người dùng trên cả điện thoại và laptop, tôi muốn ứng dụng có giao diện rõ nét ngoài trời, điều hướng nhất quán theo vai trò và thông báo lịch sự khi máy chủ miễn phí đang thức giấc.

## Tiêu chí chấp nhận (AC)

1. **Given** `frontend/src/shared/styles/tokens.css` **When** xây dựng mọi màn hình **Then** sử dụng đúng hệ màu **Ký Gửi Khuôn Viên** (`#172554` Postal Indigo shell, `#F9F8F5` ground, `#0F766E` Teal CTA, `#B91C1C` Rust, `#92400E` Ochre), font `Be Vietnam Pro` + `JetBrains Mono` (`tabular-nums`), đồng bộ `::selection`, `caret-color`, `:focus-visible`.
2. **Given** viewport di động `390×844` và laptop `1280×768` **When** chuyển đổi vai trò Guest / Student / Moderator **Then** hiển thị đúng cấu trúc điều hướng ở `docs/ux/ui-ux-spec.md` mục 3, vùng chạm di động `>= 44×44px`, ô nhập liệu `>= 16px`, không tràn ngang.
3. **Given** request đầu tiên tới `/api/v1/*` mất hơn `4 giây` (mô phỏng Render Cold-Start) **When** người dùng đang chờ **Then** hiện skeleton + `ColdStartBanner` có spinner và nút `Thử lại`, không trắng màn hình.
4. **Given** hai request API song song cùng nhận `401` khi Access Token 15 phút hết hạn **When** `apiClient` xử lý **Then** dùng **single-flight refresh mutex** gọi đúng 1 lần `POST /api/v1/auth/refresh` kèm `X-CSRF-Token` rồi chạy lại cả 2 request ban đầu.
5. **Given** kiểm tra mã nguồn và giao diện **Then** không có emoji, chỉ dùng `lucide-react`, không dùng `border-left` trang trí hộp thông báo, không kicker in hoa trên tiêu đề, không nested card và không lộ tên enum kỹ thuật.

## Hợp đồng API

Không tạo endpoint mới; tiêu thụ `/health`, `/api/v1/auth/me`, `/api/v1/auth/refresh`.

## Dữ liệu & Luật áp dụng

- Không thay đổi DB. Tuân thủ `R1` (CSRF + single-flight refresh), `R10` (cold-start UX), `R11`.

## Giao diện

- Cung cấp các component dùng chung trong `frontend/src/shared/`: `AppShell`, `ChainOfCustodyStrip`, `NoticeBanner`, `AccessibleDialog`, `BlurredPrivacyImage`, `ColdStartBanner`, `StatusLabelMap`.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test (Vitest): single-flight refresh mutex khi 2 request cùng trả `401`, `StatusLabelMap` phủ đủ 100% enum sang tiếng Việt, `ColdStartBanner` xuất hiện sau `4000ms`.
- Trình duyệt: kiểm tra `390×844` và `1280×768` với 0 lỗi Console và kiểm tra tương phản WCAG AA.

## Ngoài phạm vi

- Không làm Chế độ Tối (Dark Mode) trong v1.0 vì hệ thị giác Ký Gửi Khuôn Viên tối ưu cho sử dụng ban ngày ngoài khuôn viên.
