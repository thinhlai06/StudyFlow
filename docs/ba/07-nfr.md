# 07. Yêu cầu phi chức năng (NFR)

Các mục đánh dấu **(đề xuất)** là đề xuất của nhóm kỹ thuật, chưa có trong kế hoạch gốc, cần Hiếu (PO) xác nhận. Mục còn lại lấy từ backlog và quy tắc nghiệp vụ.

## 1. Bảo mật và riêng tư

| Mã | Yêu cầu | Nguồn |
|---|---|---|
| SEC-1 | Cô lập dữ liệu: `OwnerId` chỉ lấy từ server qua `ICurrentOwner`; mọi truy vấn qua Global Query Filter; cấm `IgnoreQueryFilters` và SQL thô khi chưa có review của Thịnh. | R1 |
| SEC-2 | Mỗi US thêm dữ liệu mới phải có integration test chứng minh hai không gian không thấy dữ liệu nhau. | R1 |
| SEC-3 | Mã không gian ngẫu nhiên 128-bit; cookie `HttpOnly`, `Secure`, `SameSite=Lax`, hạn 1 năm. | US-02 |
| SEC-4 | Toàn bộ truy cập qua HTTPS (Render cấp sẵn). | US-03 |
| SEC-5 | Chuỗi kết nối và khóa chỉ nằm ở biến môi trường hoặc secret, không commit. Repo công khai; CI quét secret bằng gitleaks. | US-03, S0-05 |
| SEC-6 | Không fetch URL do người dùng gửi: chỉ tách ID YouTube bằng regex và tự dựng URL (chống SSRF). | R10 |
| SEC-7 | Khi khôi phục từ file JSON, bỏ qua `OwnerId` trong file và gán `OwnerId` hiện tại; giới hạn dung lượng file; ánh xạ lại mọi ID. | US-06 |
| SEC-8 | Rate limit cho endpoint ghi và nhập hàng loạt theo IP và theo `OwnerId` (US-07, đang ở Backlog). | R9, US-07 |
| SEC-9 | Làm sạch (sanitize) nội dung HTML của thẻ nếu cho phép định dạng. | US-22 |
| SEC-10 | Không đưa dữ liệu cá nhân vào repo public hoặc issue. | AGENTS.md |

## 2. Hiệu năng

| Mã | Yêu cầu | Nguồn |
|---|---|---|
| PERF-1 | Lịch chỉ tải sự kiện trong khoảng đang xem (tham số `start`, `end`) và hiển thị mượt với vài trăm sự kiện. | US-11 |
| PERF-2 | Merge vào `main` tự deploy trong dưới 10 phút. | US-03 |
| PERF-3 | Dịch vụ free ngủ sau khoảng 15 phút không truy cập, mở lại mất khoảng 1 phút; README phải ghi rõ và nên mở link trước giờ demo vài phút. | US-03, rủi ro hosting trong kế hoạch |
| PERF-4 | Danh sách dài (thẻ, việc) phải có phân trang hoặc giới hạn. | US-22 |
| PERF-5 | Trần tài nguyên mỗi không gian: 5.000 thẻ, 2.000 sự kiện, 1.000 việc, 50 mục nhạc. | R9 |
| PERF-6 | Ứng dụng chạy trên tối đa 512 MB RAM và đĩa tạm (không ghi file lên đĩa). | Giới hạn Render free |

## 3. Độ tin cậy và dữ liệu

| Mã | Yêu cầu | Nguồn |
|---|---|---|
| REL-1 | Dữ liệu còn sau restart hoặc redeploy (DB nằm ngoài container). | US-03 |
| REL-2 | Migration chạy khi khởi động, có khóa để không chạy trùng. | US-02, US-03 |
| REL-3 | Thời gian lưu UTC; hiển thị theo múi giờ người dùng; ranh giới ngày học 00:00 theo múi giờ đó. | R2, R3 |
| REL-4 | Ghi StudyLog idempotent theo `SessionKey`. | R4 |
| REL-5 | Trang Hôm nay vẫn mở khi một widget lỗi. | US-36 |
| REL-6 | Pomodoro chạy đúng khi đổi tab hoặc tải lại trang (tính theo mốc thời gian, không đếm tick). | US-28 |

## 4. Khả năng truy cập (accessibility)

| Mã | Yêu cầu | Nguồn |
|---|---|---|
| A11Y-1 | Mọi icon có `aria-hidden` hoặc nhãn truy cập (`aria-label`). | `docs/ux/icon-guidelines.md` (S0-10) |
| A11Y-2 | Tương phản màu đủ ở cả chế độ sáng và tối. | US-09 |
| A11Y-3 | Thao tác chính dùng được bằng bàn phím; ôn thẻ có phím tắt (Space, 1 đến 4). | US-24b |
| A11Y-4 | Nhắm tới WCAG 2.1 mức AA cho các màn hình chính **(đề xuất)**. | |
| A11Y-5 | Vùng bấm tối thiểu 44x44px, cỡ chữ nền 16px. | `docs/ux/design-tokens.md` (S0-10) |

## 5. Giao diện và tương thích

| Mã | Yêu cầu | Nguồn |
|---|---|---|
| UX-1 | Giao diện tiếng Việt. | Kế hoạch |
| UX-2 | Thiết kế cho laptop, chiều rộng từ 1024px; không tối ưu cho điện thoại (quyết định 2026-12-07). Không làm PWA. | Kế hoạch, cập nhật theo chủ dự án |
| UX-3 | Icon lấy từ Bootstrap Icons; không dùng emoji (CI kiểm tra). | S0-05, S0-10 |
| UX-4 | Mọi màn hình có trạng thái trống, lỗi, đang tải. | `docs/ux/components.md` (S0-10) |
| UX-5 | Cập nhật giao diện không tải lại trang khi thêm, sửa, xóa, tick. | US-12a, US-18 |
| UX-6 | Trình duyệt hỗ trợ: bản mới nhất và liền trước của Chrome, Edge, Firefox, Safari (máy tính) **(đề xuất)**. | |

## 6. Khả năng bảo trì

| Mã | Yêu cầu | Nguồn |
|---|---|---|
| MNT-1 | Luật phụ thuộc hexagonal được ép bằng Architecture.Tests trong CI. | US-01 |
| MNT-2 | Logic thuần (SM-2, Streak, ngày học, parser nhập thẻ, tách ID YouTube, mở rộng RRULE) có unit test. | R1 đến R10 |
| MNT-3 | CI phải xanh mới merge; PR nhỏ dưới khoảng 400 dòng. | Quy trình |
| MNT-4 | Spec, OpenAPI và ERD cập nhật cùng PR với code. | Spec-driven |
