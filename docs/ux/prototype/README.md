# Bản mẫu giao diện (mã nguồn)

Mã nguồn các màn hình của bản mẫu đã được duyệt ngày 2026-12-07, lưu để đối chiếu khi code: kích thước, khoảng cách, màu và bố cục chính xác. Bản mẫu vẽ bằng HTML với CSS gắn trực tiếp; **chỉ là hình mẫu, không phải code để sao chép vào ứng dụng** (màu và kích thước phải đi qua token trong [design-tokens.md](../design-tokens.md), icon qua icon TagHelper).

| File | Màn hình |
|---|---|
| `Main.dc.html` | Hôm nay (Sáng và Tối) |
| `Focus.dc.html` | Tập trung (Pomodoro) |
| `Tasks.dc.html` | Việc cần làm |
| `Calendar.dc.html` | Lịch (tháng) |
| `Cards.dc.html` | Bộ thẻ |
| `Review.dc.html` | Ôn thẻ |

Cách đọc: mở file bằng trình soạn thảo. Phần `<div style="...">` là giao diện; khối `<script type="text/x-dc">` cuối file chứa dữ liệu mẫu và bảng màu Sáng/Tối (`theme(dark)`). Các file dùng cú pháp của công cụ thiết kế (`{{...}}`, `sc-for`, `sc-if`) nên không mở trực tiếp bằng trình duyệt được.

Khác biệt cố ý so với bản mẫu (xem ghi chú "Lệch bản mẫu" ở [components.md](../components.md)): checkbox dùng `--sf-border-control`, vùng bấm tối thiểu 44px, đồng hồ Pomodoro tính từ mốc thời gian, nút "Nhập hàng loạt" thay "Nhập CSV". Phần điện thoại đã bỏ, bản mẫu không còn màn 375px.
