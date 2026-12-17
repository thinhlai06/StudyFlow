# Page Override: Focus & Music (`/tap-trung`)

- **Role:** Pomofocus-inspired distraction-free Pomodoro timer with collapsible study audio tray.
- **Layout:** `1.45fr : 1fr` split — Left: serene Pomodoro stage (shared `.sf-segmented` mode pills, `8px` crisp progress ring, `60px` tabular clock, single Cobalt CTA, inline `SubjectPicker` + collapsible `Tùy chỉnh`); Right: compact `Phiên hôm nay` bar + `MusicPanel`.
- **Trimming Rules:**
  - Collapse `"Thêm liên kết YouTube"` form behind `+ Thêm nhạc` toggle once tracks exist so the music tray stays uncluttered during deep focus.
  - Read `?subjectId=` from URL on idle load; bind real `Space / R / M` shortcuts.
  - Safe `"Mở YouTube"` link built solely from validated `videoId`/`playlistId` + thumbnail `onerror` fallback.
