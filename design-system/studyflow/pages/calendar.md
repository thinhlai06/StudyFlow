# Page Override: Calendar (`/lich`)

- **Role:** Google Calendar-inspired time-blocking & schedule workspace.
- **Layout:** Clean Google Calendar header (`[Hôm nay]` pill + circular `[<]` `[>]` + active range title + `[Tuần | Tháng | Ngày | Danh sách]` + `[Chi tiết]` + elevated Cobalt pill `[+ Tạo lịch]`) -> slim subject filter strip (`Hiện tất cả` reset + checkbox-style subject pills) -> full-bleed `1fr` FullCalendar grid + collapsible `280px` drawer (auto-closed `<1280px`).
- **Trimming Rules:**
  - Remove low-value static gesture hint text from filter bar to reclaim vertical grid space.
  - Zero `border-left` / `inset box-shadow` side-tab stripes (`impeccable detect` = 0).
  - Real keyboard accelerators: `T` (Today) and `N` (New event).
  - All controls `>= 44px` hit target; non-underlined list day headers; opaque dark-mode warning toast.
