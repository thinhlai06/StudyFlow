# Design tokens

Giá trị màu, chữ, khoảng cách dùng chung cho mọi trang. Chỉ chủ Platform (Thịnh) sửa file token và CSS chung; module chỉ **dùng** token, không tự đặt màu rời. Cách dùng ở component: [components.md](components.md). Bố cục và màn hình: [ui-ux-spec.md](ui-ux-spec.md).

> **Trạng thái.** Đây là đặc tả. File CSS thật (`wwwroot/css/tokens.css`) được tạo ở task S0-12 (layout chung). Bản mẫu trực quan (Sáng và Tối) **đã được duyệt ngày 2026-12-07** và giá trị dưới đây khớp bản mẫu đó, gồm màu chủ đạo **Indigo**. Đổi màu chỉ cần đổi các giá trị `--sf-primary*`.

## Nguyên tắc

1. Nền Bootstrap 5; token đặt tên `--sf-*` rồi gán vào biến Bootstrap (`--bs-*`) để lớp Bootstrap tự dùng đúng màu.
2. Sáng và Tối chuyển bằng thuộc tính `data-bs-theme="light|dark"` trên `<html>` (cơ chế của Bootstrap 5.3). US-09 làm nút chuyển; mặc định theo cài đặt hệ điều hành.
3. Mọi cặp chữ và nền đạt tối thiểu **4.5:1** (chữ lớn từ 24px: 3:1); thành phần giao diện (viền ô nhập, icon quan trọng) tối thiểu **3:1**. Không dùng màu làm tín hiệu duy nhất.
4. Không emoji. Icon theo [icon-guidelines.md](icon-guidelines.md).

## Cách gán vào Bootstrap

Theo [tài liệu color modes của Bootstrap 5.3](https://getbootstrap.com/docs/5.3/customize/color-modes/): đặt `data-bs-theme` trên `<html>` để đổi cả trang, và ghi đè **biến CSS dùng chung** thay vì sửa từng thành phần. Bootstrap không có sẵn nút đổi chế độ nên dự án tự làm (US-09). Màu trạng thái (thành công, cảnh báo, lỗi, thông tin) nên lấy từ các biến `--bs-<màu>-bg-subtle`, `--bs-<màu>-text-emphasis`, `--bs-<màu>-border-subtle` của Bootstrap, chỉnh giá trị cho khớp bảng bên dưới để không tự đặt thêm lớp mới. Mức vùng chạm 44px theo mức nâng cao của [WCAG 2.2 (Target Size)](https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum.html); mức tối thiểu AA là 24px.

## Màu nền và chữ

| Token | Sáng | Tối | Dùng cho |
|---|---|---|---|
| `--sf-bg` | `#F5F7FB` | `#0A0F1E` | Nền trang |
| `--sf-sidebar-bg` | `#FFFFFF` | `#0E1528` | Nền thanh điều hướng bên trái |
| `--sf-surface` | `#FFFFFF` | `#131C32` | Thẻ, modal |
| `--sf-surface-alt` | `#F3F5FA` | `#1A2542` | Hàng trong danh sách, ô phụ |
| `--sf-surface-hover` | `#F8FAFD` | `#1F2D4F` | Trạng thái hover cho bề mặt |
| `--sf-border` | `#E5E9F2` | `#243154` | Đường kẻ phân cách, viền thẻ |
| `--sf-border-control` | `#64748B` | `#7A86A8` | Viền ô nhập, checkbox (cần 3:1) |
| `--sf-text` | `#0F172A` | `#ECF1FC` | Chữ chính |
| `--sf-muted` | `#526077` | `#98A6C7` | Chữ phụ, nhãn |
| `--sf-subtle` | `#5F6C84` | `#7484A8` | Nhãn phụ rất nhẹ (tiêu đề nhóm sidebar) |
| `--sf-border-strong` | `#CBD4E3` | `#364775` | Viền nút phụ, viền nút chỉ icon, khung gạch đứt. **Không** dùng cho ô nhập và checkbox |

## Màu chủ đạo (Indigo, đề xuất)

| Token | Sáng | Tối | Dùng cho |
|---|---|---|---|
| `--sf-primary` | `#4F46E5` | `#818CF8` | Nút chính, vòng tiến độ, mục menu đang chọn |
| `--sf-primary-hover` | `#4338CA` | `#A5B4FC` | Nền nút chính khi hover / active |
| `--sf-on-primary` | `#FFFFFF` | `#0A0F1E` | Chữ và icon trên nền primary |
| `--sf-primary-text` | `#4338CA` | `#A5B4FC` | Chữ và liên kết màu primary trên nền thường |
| `--sf-primary-tint` | `#EEF2FF` | `rgb(129 140 248 / 0.15)` | Nền nhẹ cho mục chọn, badge |
| `--sf-primary-muted` | `#C7D2FE` | `#2B3766` | Cột biểu đồ chưa đạt mục tiêu, phần nền của thanh phân bố thẻ "mới" |

## Màu trạng thái

Mỗi trạng thái có ba giá trị: **chữ** (đặt trên nền nhẹ), **nền nhẹ** (badge, ô icon) và **nét** (chấm, thanh tiến độ, icon; cần 3:1 so với nền thẻ).

| Ý nghĩa | Token | Sáng (chữ / nền nhẹ / nét) | Tối (chữ / nền nhẹ / nét) |
|---|---|---|---|
| Thành công, đã xong | `--sf-success` | `#065F46` / `#ECFDF5` / `#059669` | `#6EE7B7` / `rgb(52 211 153 / 0.14)` / `#34D399` |
| Cảnh báo, sắp đến hạn, streak | `--sf-warning` | `#92400E` / `#FFFBEB` / `#D97706` | `#FCD34D` / `rgb(251 191 36 / 0.14)` / `#FBBF24` |
| Lỗi, quá hạn | `--sf-danger` | `#991B1B` / `#FEF2F2` / `#DC2626` | `#FCA5A5` / `rgb(248 113 113 / 0.15)` / `#F87171` |
| Thông tin | `--sf-info` | `#1D4ED8` / `#DBEAFE` / `#2563EB` | `#93C5FD` / `rgb(96 165 250 / 0.14)` / `#60A5FA` |

Dòng "Thông tin" chưa dùng trong bản mẫu; giữ để module cần thì dùng, không tự đặt màu khác.

Icon streak dùng màu nét của `--sf-warning` trên nền nhẹ của nó.

## Bảng màu môn học

8 màu cố định để chọn (US-04: "màu chọn từ bảng màu có sẵn"). Cơ sở dữ liệu lưu **màu sáng** (`ColorHex`, `char(7)`). Ở chế độ Tối, client đổi sang màu tối tương ứng để giữ độ tương phản. Màu môn chỉ dùng làm **chấm, dải màu, nền sự kiện**; **không** dùng làm màu chữ.

| Tên | Sáng (lưu DB) | Tối (hiển thị) |
|---|---|---|
| Xanh dương | `#2563EB` | `#60A5FA` |
| Hồng | `#DB2777` | `#F472B6` |
| Lục | `#059669` | `#34D399` |
| Cam | `#D97706` | `#FBBF24` |
| Tím | `#7C3AED` | `#A78BFA` |
| Đỏ | `#DC2626` | `#F87171` |
| Xanh ngọc | `#0891B2` | `#22D3EE` |
| Lục nhạt | `#65A30D` | `#A3E635` |

Mỗi màu đạt tối thiểu 3:1 so với `--sf-surface` cùng chế độ. Plan và danh sách việc dùng chung bảng màu này.

## Kiểm tra tương phản (đã tính)

| Cặp | Sáng | Tối |
|---|---|---|
| Chữ chính trên nền thẻ | 17.9 | 15.0 |
| Chữ phụ (`--sf-muted`) trên nền thẻ | 6.4 | 7.0 |
| Chữ phụ (`--sf-muted`) trên `--sf-surface-alt` | 5.8 | 6.2 |
| Nhãn phụ (`--sf-subtle`) trên `--sf-sidebar-bg` | 5.2 | 4.9 |
| `--sf-on-primary` trên `--sf-primary` | 6.3 | 6.7 |
| `--sf-on-primary` trên `--sf-primary-hover` | 8.4 | 9.2 |
| `--sf-primary-text` trên `--sf-primary-tint` | 7.1 | 7.5 |
| Chữ cảnh báo trên nền cảnh báo | 6.4 | 9.2 |
| Chữ lỗi trên nền lỗi | 6.8 | 7.8 |
| Viền ô nhập trên nền thẻ (cần 3:1) | 4.8 | 4.7 |
| Chữ thành công trên nền thành công | 6.8 | 9.0 |
| Nét thành công, cảnh báo, lỗi trên nền thẻ (cần 3:1) | 3.8, 3.2, 4.8 | 8.9, 10.2, 6.2 |
| Dấu tick trên ô checkbox đã chọn | 3.8 | 9.8 |
| `--sf-border-strong` trên nền thẻ (không dùng cho ô nhập) | 1.5 | 1.9 |
| `--sf-primary-muted` trên nền thẻ (xem ghi chú) | 1.5 | 1.5 |

**Ghi chú về cột chưa đạt mục tiêu.** `--sf-primary-muted` chỉ 1.5:1, thấp hơn mức 3:1 cho thành phần đồ họa. Chấp nhận trong biểu đồ 7 ngày vì **mỗi cột luôn có con số phút ngay trên đầu** và đường mục tiêu có nhãn chữ, nên màu không phải tín hiệu duy nhất. Nếu S0-12 muốn chặt hơn, đổi giá trị sáng sang `#818CF8` (3.4:1) và giữ nguyên cách dùng.

## Chữ

| Mục | Giá trị |
|---|---|
| Họ chữ | `system-ui, -apple-system, "Segoe UI", Roboto, "Helvetica Neue", Arial, sans-serif` (không tải font ngoài, hợp hosting free) |
| Cỡ nền | 16px (`1rem`), dòng 1.5 |
| `h1` trang | 1.625rem (26px), đậm 700 |
| `h2` tiêu đề khối | 1rem đến 1.125rem, đậm 600 |
| Chữ phụ | 0.875rem (14px) |
| Nhãn nhỏ | 0.75rem (12px), chỉ cho nhãn ngắn, không cho đoạn văn |
| Số lớn (KPI, đếm thẻ) | 2rem đến 2.25rem, đậm 700; dùng `font-variant-numeric: tabular-nums` |

Chữ tiếng Việt có dấu: không dùng `line-height` dưới 1.25 cho tiêu đề, kẻo bị cắt dấu.

## Khoảng cách, bo góc, đổ bóng

| Token | Giá trị | Ghi chú |
|---|---|---|
| Thang khoảng cách | 4, 8, 12, 16, 24, 32, 48 px | Dùng tiện ích Bootstrap `p-*`, `m-*`, `gap-*` tương ứng |
| `--sf-radius-sm` | 10px | Nút, ô nhập, hàng danh sách, ô icon, mục menu |
| `--sf-radius` | 12px | Khung chọn dạng segmented, nút điểm của thẻ ôn, ô lịch |
| `--sf-radius-lg` | 14px | Thẻ khối (card), nút bắt đầu Pomodoro, modal |
| `--sf-radius-xl` | 18px | Thẻ ghi nhớ trong màn ôn |
| `--sf-radius-pill` | 999px | Badge, thanh tiến độ, cột biểu đồ (bo trên 8px) |
| Đổ bóng | Thẻ khối dùng bóng nhẹ `--sf-shadow-card` (`0 1px 2px rgb(15 23 42 / 0.04), 0 4px 14px rgb(15 23 42 / 0.03)` ở Sáng; `0 2px 6px rgb(0 0 0 / 0.30)` ở Tối) kèm viền `1px` `--sf-border`. Modal/dropdown dùng `--sf-shadow-overlay`. Thẻ Pomodoro dùng thêm quầng sáng nhẹ `--sf-glow` / `--sf-glow-break` | |
| Vùng chạm | Tối thiểu 44x44px cho mọi nút, liên kết điều hướng, checkbox (kể cả vùng bấm bao quanh) | |

## Điểm ngắt (theo Bootstrap)

| Tên | Từ | Hành vi chính |
|---|---|---|
| `lg` | 992px | Mốc nền: sidebar cố định bên trái, nội dung chiếm phần còn lại; thẻ chỉ số tự xuống dòng khi hẹp. Thiết kế và kiểm tra **từ 1024px**; dưới đó không tối ưu (không hỗ trợ điện thoại) |
| `xl` | 1200px | Biểu đồ 2/3 và lịch 1/3; việc và bộ thẻ cạnh nhau |

## Khối CSS dự kiến (S0-12)

```css
:root,
[data-bs-theme="light"] {
  --sf-bg: #F5F7FB;
  --sf-sidebar-bg: #FFFFFF;
  --sf-surface: #FFFFFF;
  --sf-surface-alt: #F3F5FA;
  --sf-surface-hover: #F8FAFD;
  --sf-border: #E5E9F2;
  --sf-border-control: #64748B;
  --sf-border-strong: #CBD4E3;
  --sf-text: #0F172A;
  --sf-muted: #526077;
  --sf-subtle: #5F6C84;
  --sf-primary: #4F46E5;
  --sf-primary-hover: #4338CA;
  --sf-on-primary: #FFFFFF;
  --sf-primary-text: #4338CA;
  --sf-primary-tint: #EEF2FF;
  --sf-primary-muted: #C7D2FE;
  --sf-success: #059669;  --sf-success-text: #065F46;  --sf-success-tint: #ECFDF5;
  --sf-warning: #D97706;  --sf-warning-text: #92400E;  --sf-warning-tint: #FFFBEB;
  --sf-danger:  #DC2626;  --sf-danger-text:  #991B1B;  --sf-danger-tint:  #FEF2F2;
  --sf-radius-sm: 10px;
  --sf-radius: 12px;
  --sf-radius-lg: 14px;
  --sf-radius-xl: 18px;
  --sf-shadow-card: 0 1px 2px rgb(15 23 42 / 0.04), 0 4px 14px rgb(15 23 42 / 0.03);
  --sf-glow: radial-gradient(circle at 50% 42%, rgb(79 70 229 / 0.12), transparent 68%);
  --sf-glow-break: radial-gradient(circle at 50% 42%, rgb(5 150 105 / 0.14), transparent 68%);

  /* Gán vào Bootstrap để lớp có sẵn dùng đúng màu */
  --bs-body-bg: var(--sf-bg);
  --bs-body-color: var(--sf-text);
  --bs-secondary-color: var(--sf-muted);
  --bs-border-color: var(--sf-border);
  --bs-primary: var(--sf-primary);
  --bs-primary-rgb: 79, 70, 229;
  --bs-link-color: var(--sf-primary-text);
}

[data-bs-theme="dark"] {
  --sf-bg: #0A0F1E;
  --sf-sidebar-bg: #0E1528;
  --sf-surface: #131C32;
  --sf-surface-alt: #1A2542;
  --sf-surface-hover: #1F2D4F;
  --sf-border: #243154;
  --sf-border-control: #7A86A8;
  --sf-border-strong: #364775;
  --sf-text: #ECF1FC;
  --sf-muted: #98A6C7;
  --sf-subtle: #7484A8;
  --sf-primary: #818CF8;
  --sf-primary-hover: #A5B4FC;
  --sf-on-primary: #0A0F1E;
  --sf-primary-text: #A5B4FC;
  --sf-primary-tint: rgb(129 140 248 / 0.15);
  --sf-primary-muted: #2B3766;
  --sf-success: #34D399;  --sf-success-text: #6EE7B7;  --sf-success-tint: rgb(52 211 153 / 0.14);
  --sf-warning: #FBBF24;  --sf-warning-text: #FCD34D;  --sf-warning-tint: rgb(251 191 36 / 0.14);
  --sf-danger:  #F87171;  --sf-danger-text:  #FCA5A5;  --sf-danger-tint:  rgb(248 113 113 / 0.15);
  --sf-shadow-card: 0 2px 6px rgb(0 0 0 / 0.30);
  --sf-glow: radial-gradient(circle at 50% 42%, rgb(129 140 248 / 0.22), transparent 66%);
  --sf-glow-break: radial-gradient(circle at 50% 42%, rgb(52 211 153 / 0.20), transparent 66%);
  --bs-primary-rgb: 129, 140, 248;
}
```

Khối trên là gợi ý; S0-12 viết file thật và chỉnh các biến Bootstrap cần thêm (`.btn-primary`, `.form-control`, `.modal-content`, ...). Module không sửa file này; cần token mới thì xin chủ Platform.
