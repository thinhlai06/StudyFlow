# Page Override: Today (`/`)

- **Role:** Executive Student Cockpit — answer "What should I study right now?" within 3 seconds.
- **Layout:** Compact 2-column telemetry strip (`GoalRing` + `StreakBadge`, trimmed meta copy, zero boxed icon tiles) -> `7:5` split row (`TodayTasks` + `TodayEvents`, side-by-side from `992px+`) -> balanced multi-column `DueCards` deck strip.
- **Trimming Rules:**
  - Merge `StreakBadge` duplicate meta paragraphs (`Dài nhất` + `7 ngày gần nhất`) into one crisp horizontal metadata row so both KPI cards match height cleanly.
  - Keep `TodayTasks` aligned 1-to-1 with `TodayEvents` (`.sf-today-widget`, subtle count pill, non-underlined action link, hairline rows).
  - Never stretch `DueCards` into a single 900px-wide column; use `repeat(auto-fill, minmax(280px, 1fr))`.
