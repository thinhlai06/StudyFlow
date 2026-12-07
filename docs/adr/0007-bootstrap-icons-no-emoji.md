# ADR-0007: Bootstrap 5 và Bootstrap Icons, cấm emoji

- Trạng thái: Đã chấp nhận
- Ngày: 2026-12-07
- Người quyết định: Thịnh (SM)

## Bối cảnh

Cần giao diện nhất quán giữa 4 người làm và cả AI agent. Emoji hiển thị khác nhau giữa hệ điều hành và font, khó kiểm soát màu và kích thước. Máy chủ free chỉ có 512 MB RAM nên không muốn thêm bước build front-end.

## Quyết định

Dùng **Bootstrap 5** và **Bootstrap Icons**, tải sẵn vào `wwwroot` (vendored, quản lý bằng LibMan) thay vì CDN. Icon chèn qua TagHelper chung. **Cấm emoji** trong giao diện và tài liệu: CI có check `No emoji` (`ci-cd/scripts/check-no-emoji.sh` hoặc `.ps1`) quét `src/` và `docs/ux/`. Mỗi module có CSS và JS riêng; token và style chung chỉ chủ Platform sửa.

## Phương án đã cân nhắc

| Phương án | Ưu điểm | Nhược điểm |
|---|---|---|
| Emoji | Không cần thư viện | Khác nhau theo nền tảng; khó đồng bộ phong cách; khó kiểm soát |
| Font Awesome | Nhiều icon | Bản miễn phí hạn chế; thêm thư viện thứ hai |
| Bootstrap Icons (chọn) | Cùng hệ với Bootstrap, SVG nhẹ, miễn phí | Số lượng icon ít hơn Font Awesome |
| Tailwind | Linh hoạt | Cần bước build, không khớp Razor đơn giản |

## Hệ quả

- Tốt: giao diện đồng nhất, kiểm tra tự động được. Bảng icon cho từng chức năng nằm trong tài liệu UX (task S0-10).
- Đánh đổi: phải tự quản lý phiên bản thư viện vendored.
- Hạn chế của check: chỉ quét `src/` và `docs/ux/`; các tài liệu khác không bị chặn bằng máy nhưng vẫn tuân theo luật ở [AGENTS.md](../../AGENTS.md).

## Phương án dự phòng

Không có. Nếu thiếu icon, tạo SVG nội bộ có cùng kích thước và ghi vào hướng dẫn icon.
