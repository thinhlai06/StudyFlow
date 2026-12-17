# Page Override: Tasks (`/viec`)

- **Role:** Fast, keyboard-first Todoist/Linear-style task manager.
- **Layout:** List pill switcher + progress header -> inline Quick Add (`Enter`) + Status Filter bar (`Tất cả | Hôm nay | Quá hạn | Ưu tiên cao`) -> hairline task list with `44px` checkbox hit targets and compact icon actions.
- **Trimming Rules:**
  - Replace `<select>` list color picker with shared `.sf-color-grid` swatch picker.
  - Remove `.modal-dialog-scrollable` clipping on `#task-editor`; place Priority and Estimate side-by-side.
  - No pink full-row background on overdue tasks; use crisp danger border + badge.
  - 300ms delayed skeleton, `.sf-empty` component, auto-hiding success toast, single inline validation (no duplicate red toast on empty quick-add), `SubjectPicker` Enter/IME guard.
