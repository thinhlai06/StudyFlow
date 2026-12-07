# ADR-0005: ASP.NET Core MVC và JSON API, không dùng SPA

- Trạng thái: Đã chấp nhận
- Ngày: 2026-12-07
- Người quyết định: Thịnh (SM)

## Bối cảnh

Cả nhóm dùng C# và .NET; nhóm 4 người, mỗi người 3 giờ mỗi ngày trong 21 ngày. Giao diện cần nhiều trang (Hôm nay, Lịch, Plan, Việc, Thẻ, Tập trung, Môn học, Cài đặt), responsive, tiếng Việt. Không làm PWA.

## Quyết định

Dùng **ASP.NET Core MVC** (Razor view, ViewComponent) kết hợp **JSON API** cho thao tác động, và JavaScript thuần theo module (`wwwroot/{module}/`). Không dùng framework SPA (React, Vue, Angular). Thư viện giao diện: Bootstrap 5, Bootstrap Icons ([ADR-0007](0007-bootstrap-icons-no-emoji.md)), FullCalendar, Chart.js.

## Phương án đã cân nhắc

| Phương án | Ưu điểm | Nhược điểm |
|---|---|---|
| SPA (React/Vue) + API | Trải nghiệm liền mạch, nhạc chạy xuyên trang | Thêm toolchain Node, thêm ngôn ngữ và build; tốn công cho nhóm nhỏ |
| Blazor | Toàn C# | Cần kết nối liên tục (Server) hoặc tải nặng (WASM); không hợp 512 MB và cold start |
| MVC + JSON API + JS thuần (chọn) | Đơn giản, một ngôn ngữ chính, mỗi module có view và JS riêng | Điều hướng tải lại trang |

## Hệ quả

- Tốt: ít công cụ, dễ chia theo module, test API bằng `WebApplicationFactory`.
- Đánh đổi: mỗi lần điều hướng tải lại trang, nên **trình phát nhạc chỉ nằm ở trang Tập trung** ([ADR-0010](0010-youtube-music.md)). Không có state client giữ qua trang ngoài `localStorage` (ví dụ `endAt` của Pomodoro).
- API: lỗi trả `ProblemDetails` (RFC 9457), thời điểm ISO 8601 UTC, không có `OwnerId` trong request.

## Phương án dự phòng

Nếu muốn nhạc chạy xuyên trang: điều hướng từng phần bằng htmx hoặc Turbo mà không đổi sang SPA.
