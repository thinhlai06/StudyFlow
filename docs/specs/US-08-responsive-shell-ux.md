# US-08: Khung Giao diện Responsive Ký Gửi Khuôn Viên & Trạng thái Cold-Start

| Mục | Giá trị |
|---|---|
| Module | `frontend` |
| Ưu tiên | Must |
| Story point | 3 |
| Sprint | Sprint 1 |
| Phụ trách | Quang Anh |
| Phụ thuộc | `US-01`, `US-02` |

## Bối cảnh

Toàn bộ các màn hình của 4 thành viên phải chia sẻ chung một bộ Design Tokens, vỏ điều hướng, hộp thoại chuẩn tiếp cận và xử lý khởi động lạnh Render Free ngay từ Sprint 1 để tránh lệch phong cách hay dính các lỗi "AI-slop".

## User story

Là người dùng trên cả điện thoại và laptop, tôi muốn ứng dụng có giao diện rõ nét ngoài trời, điều hướng nhất quán theo vai trò và thông báo lịch sự khi máy chủ miễn phí đang thức giấc.

## Tiêu chí chấp nhận (AC)

1. **Given** `frontend/src/shared/styles/tokens.css` **When** xây dựng mọi màn hình **Then** sử dụng đúng hệ biến **Ký Gửi Khuôn Viên** trong `docs/ux/design-tokens.md` (`#172554` Postal Indigo shell, `#F9F8F5` ground, `#5F6778` `--cf-ink-muted`, `#0F766E` Teal CTA, `#B91C1C` Rust, `#92400E` Ochre, `--cf-indigo-ink-2`, `--cf-font-sans`, `--cf-font-mono`), đồng bộ `::selection`, `caret-color`, `:focus-visible`.
2. **Given** viewport di động `375px–390px` và laptop `1280×768` **When** chuyển đổi vai trò Guest / Student / Moderator **Then** hiển thị đúng cấu trúc điều hướng ở `docs/ux/ui-ux-spec.md` mục 3 (bao gồm lối vào `Tổng quan` cho Moderator), vùng chạm di động `>= 44×44px`, ô nhập liệu `>= 16px`, không tràn ngang.
3. **Given** request đầu tiên tới `/api/v1/*` mất hơn `4 giây` (mô phỏng Render Cold-Start) **When** người dùng đang chờ **Then** hiện skeleton + `ColdStartBanner` có spinner và nút `Thử lại`, không trắng màn hình.
4. **Given** hai request API song song cùng nhận `401` khi Access Token 15 phút hết hạn **When** `apiClient` xử lý **Then** dùng **single-flight refresh mutex** gọi đúng 1 lần `POST /api/v1/auth/refresh` kèm `X-CSRF-Token`: nếu refresh thành công (`200`), chạy lại cả 2 request ban đầu; nếu refresh thất bại (`401`), từ chối cả 2 request đang chờ (không lặp vô hạn), xóa trạng thái phiên và chuyển hướng các route cần đăng nhập về `/login?next=<current_path>`.
5. **Given** chạy bộ lệnh kiểm tra chất lượng CI **When** thực thi `npm --prefix frontend run lint`, `npm --prefix frontend test`, `npm --prefix frontend run build`, `powershell -ExecutionPolicy Bypass -File ci-cd/scripts/check-no-emoji.ps1` và kiểm tra Lighthouse Accessibility (`>= 90`) **Then** đạt `0` lỗi lint/build/test, `0` emoji, chỉ dùng `lucide-react`, không `border-left` trang trí hộp cảnh báo, không kicker in hoa, không nested card và `StatusLabelMap` phủ 100% enum tiếng Việt.

## Hợp đồng API

Không tạo endpoint mới; tiêu thụ `/health` (đọc `demoMode`), `/api/v1/auth/me`, `/api/v1/auth/refresh`.

## Dữ liệu & Luật áp dụng

- Không thay đổi DB. Tuân thủ `R1` (CSRF + single-flight refresh), `R10` (cold-start UX), `R11`.

## Giao diện

- Cung cấp các component dùng chung trong `frontend/src/shared/`: `AppShell`, `ChainOfCustodyStrip` (hỗ trợ `DROPPED_AT_DESK`/`HELD_BY_FINDER`/`LOST`/`CLOSED`/`REMOVED`), `NoticeBanner`, `AccessibleDialog`, `BlurredPrivacyImage`, `ColdStartBanner`, `StatusLabelMap`.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test (Vitest): single-flight refresh mutex cho cả nhánh thành công (`200`) lẫn nhánh thất bại (`401` → không lặp vô hạn & clear auth state), `StatusLabelMap` phủ đủ 100% 6 nhóm enum trong `ui-ux-spec.md` §5, `ColdStartBanner` xuất hiện sau `4000ms`.
- Trình duyệt: kiểm tra `375×812`, `390×844` và `1280×768` với `0` lỗi Console và Lighthouse Accessibility `>= 90`.

## Ngoài phạm vi

- Không làm Chế độ Tối (Dark Mode) trong v1.0 vì hệ thị giác Ký Gửi Khuôn Viên tối ưu cho sử dụng ban ngày ngoài khuôn viên.
