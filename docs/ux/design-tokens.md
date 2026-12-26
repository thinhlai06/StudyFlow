# Design Tokens — Hệ Thị Giác Ký Gửi Khuôn Viên

Tất cả màu sắc, kiểu chữ, khoảng cách và chi tiết trình duyệt phải khai báo qua biến CSS trong `frontend/src/shared/styles/tokens.css`. Cấm viết mã màu cứng trong component.

## 1. Bảng màu, Kiểu chữ, Bo góc & Bóng đổ (Đã kiểm định WCAG 2.1 AA/AAA)

```css
:root {
  /* Surfaces (Daylight uncoated warm paper) */
  --cf-ground: #F9F8F5;
  --cf-surface: #FFFFFF;
  --cf-tint: #F1EFE9;
  --cf-rule: #DFDDD7;
  --cf-rule-strong: #C5C2B8;

  /* Committed Navigation Shell (Postal Indigo) */
  --cf-shell: #172554;
  --cf-shell-hover: #1E3A8A;
  --cf-shell-ink: #F8FAFC;
  --cf-shell-muted: #CBD5E1;

  /* Typography Ink (AA >= 4.5:1 trên cả --cf-surface, --cf-ground và --cf-tint) */
  --cf-ink: #14171F;          /* >16:1 trên #FFFFFF */
  --cf-ink-2: #4A5162;        /* 7.8:1 trên #FFFFFF */
  --cf-ink-muted: #5F6778;    /* 5.56:1 trên #FFFFFF, 4.93:1 trên --cf-tint #F1EFE9 */

  /* Semantic — FOUND / Primary Intake / Approved (Spruce Teal) */
  --cf-teal: #0F766E;
  --cf-teal-hover: #115E59;
  --cf-teal-bg: #ECFDF5;
  --cf-teal-ink-2: #115E59;   /* Hue-tinted secondary ink on teal surface */
  --cf-teal-rule: #99E6D8;

  /* Semantic — LOST / Reject / Anti-Fraud Alert (Rust Red) */
  --cf-rust: #B91C1C;
  --cf-rust-bg: #FEF2F2;
  --cf-rust-ink-2: #991B1B;
  --cf-rust-rule: #FECACA;

  /* Semantic — Privacy Vault / Masked MSSV / Pending Info (Parcel Ochre) */
  --cf-ochre: #92400E;
  --cf-ochre-bg: #FEF9E7;
  --cf-ochre-ink-2: #78350F;
  --cf-ochre-rule: #F3D999;

  /* Semantic — Under Verification / Active Selection (Indigo Tint) */
  --cf-indigo-bg: #EEF2FF;
  --cf-indigo-ink: #1E3A8A;
  --cf-indigo-ink-2: #312E81; /* Hue-tinted secondary ink on indigo surface */
  --cf-indigo-rule: #C7D2FE;

  /* Dark Evidence Stage (Lightbox & Ground Truth Photo Frame) */
  --cf-stage-bg: #1E293B;
  --cf-stage-ink: #F8FAFC;

  /* Browser Surfaces & Focus */
  --cf-focus: #1D4ED8;
  --cf-selection-bg: #C7D2FE;
  --cf-selection-ink: #172554;

  /* Typography */
  --cf-font-sans: 'Be Vietnam Pro', system-ui, -apple-system, sans-serif;
  --cf-font-mono: 'JetBrains Mono', ui-monospace, monospace;

  /* Radii & Shadows */
  --cf-radius-panel: 10px;
  --cf-radius-control: 8px;
  --cf-radius-badge: 5px;
  --cf-radius-pill: 9999px;
  --cf-shadow-dialog: 0 24px 60px rgba(20, 23, 31, 0.28);
}
```

## 2. Kiểu chữ (Fixed Scale — Tối ưu Dấu Tiếng Việt)

- **UI Sans (`--cf-font-sans`):** `'Be Vietnam Pro', system-ui, -apple-system, sans-serif`
- **Data / Code Mono (`--cf-font-mono`):** `'JetBrains Mono', ui-monospace, monospace` (kèm `font-variant-numeric: tabular-nums`, chỉ dùng cho mã hồ sơ `#FND-0142`, `MSSV ***044`, mốc giờ `HH:mm`, tỷ lệ phần trăm và `handover_code` — không dùng làm chữ trang trí).

| Vai trò | Cỡ chữ | Độ đậm | Line-height | Ghi chú |
|---|---:|---:|---:|---|
| Tiêu đề trang (`h1`) | `21px` (`1.3125rem`) | `700` | `1.3` | `letter-spacing: -0.02em` |
| Tiêu đề khối (`h2`) | `16px` (`1rem`) | `700` | `1.35` | Khoảng cách phía trên lớn hơn phía dưới |
| Tiêu đề thẻ tin (`h3`) | `15px` (`0.9375rem`) | `600` | `1.38` | Tối đa 2 dòng trên feed |
| Văn bản nội dung | `14px` (`0.875rem`) | `400` | `1.55` | Độ dài đoạn tối đa `65–75ch` |
| Ô nhập liệu (`input`/`textarea`) | `16px` (`1rem`) | `400` | `1.45` | Cố định `16px` để tránh iOS tự zoom |
| Nhãn / Badge / Siêu dữ liệu | `12px` (`0.75rem`) | `600` | `1.3` | Không ép `text-transform: uppercase` làm kicker |
| Mã bàn giao (`handover_code`) | `28px` (`1.75rem`) | `700` | `1.2` | `--cf-font-mono`, `letter-spacing: 0.14em` |

## 3. Khoảng cách, Bo góc, Chuyển động & Bề mặt Trình duyệt

- **Bước khoảng cách (4px grid):** `4 / 8 / 12 / 16 / 20 / 24 / 32px`.
- **Bo góc:** Container/Panel `var(--cf-radius-panel)` (`10px`), Nút/Input/Notice `var(--cf-radius-control)` (`8px`), Badge `var(--cf-radius-badge)` (`5px`), Filter pill `var(--cf-radius-pill)` (`9999px`).
- **Bóng đổ:** Hạn chế tối đa — chủ yếu dùng viền mảnh `1px solid var(--cf-rule)`; chỉ dùng bóng sâu `var(--cf-shadow-dialog)` cho `<dialog>`.
- **Chuyển động:** `150ms–200ms ease` chỉ cho thay đổi trạng thái (hover, chuyển tab, mở hộp thoại, cập nhật thanh Chuỗi Lưu Giữ). Tôn trọng `@media (prefers-reduced-motion: reduce)`.
- **Chuẩn hóa trình duyệt:**
  ```css
  ::selection { background: var(--cf-selection-bg); color: var(--cf-selection-ink); }
  html { caret-color: var(--cf-shell); scrollbar-color: var(--cf-rule-strong) transparent; }
  a { text-underline-offset: 3px; }
  :focus-visible { outline: 2px solid var(--cf-focus); outline-offset: 2px; }
  ```
