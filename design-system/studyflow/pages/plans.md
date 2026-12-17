# Page Override: Plans (`/plan`)

- **Role:** Study Roadmap Workspace — track long-term exam/project milestones and completion progress.
- **Layout:** Compact status/summary header (inline honest `"Bản xem trước · Dữ liệu mẫu"` badge + 3-metric bar) -> client-side filter segmented strip (`Tất cả | Sắp đến hạn | Đang tiến hành | Cần tăng tốc`) -> 2-column `.sf-plan-grid` with milestone checklist and `6px` progress tracks.
- **Trimming Rules:**
  - Zero internal sprint jargon (`US-13`).
  - Zero eyebrows above headings; status tags sit inline beside `<h2>`.
  - Keep interactive filtering strictly honest (filtering the preview templates client-side via `plans.js` using `textContent` only) until US-13 backend API lands.
