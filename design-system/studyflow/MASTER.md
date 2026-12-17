# StudyFlow Design System Master File

> **LOGIC:** When building or refining a specific page, read `design-system/studyflow/pages/[page-name].md` first.
> Its rules override this Master file for page-specific layout and interaction details; otherwise strictly follow the global tokens and specs below.

---

**Project:** StudyFlow (Vietnamese Student Study Workspace)
**Style Direction:** Paper & Cobalt Studio (Light) / Linear Obsidian (Dark)
**Pattern:** App Shell (Left Navigation Rail + Scannable Workspace + Contextual Detail Panel)
**Density:** 7/10 (Standard-High Operate Productivity)
**Token Architecture:** Three-layer CSS tokens (`Primitive -> Semantic -> Component`) synced with `tokens.json` (W3C DTCG) and `src/StudyFlow.Web/wwwroot/css/tokens.css`.

---

## 1. Three-Layer Token System

### Layer 1: Primitive Scale (Colors, Spacing, Radius, Motion)

| Category | Tokens | Values |
|---|---|---|
| Neutral Light | `--sf-gray-25`, `50`, `100`, `200`, `300`, `500`, `600`, `900` | `#FFFFFF`, `#F7F8FA`, `#F1F3F6`, `#E4E7EC`, `#CDD3DC`, `#667085`, `#4B5563`, `#111827` |
| Neutral Dark | `--sf-dark-950`, `900`, `850`, `800`, `750`, `700`, `600` | `#090D12`, `#0D1117`, `#161B22`, `#1C2128`, `#242B35`, `#2B313B`, `#3B4351` |
| Cobalt Brand | `--sf-cobalt-50`, `200`, `500`, `600`, `700` | `#E8F0FE`, `#AECBFA`, `#58A6FF`, `#1967D2`, `#1557B0` |
| Spacing (4px base) | `--sf-space-1` .. `--sf-space-12` | `4px, 8px, 12px, 16px, 20px, 24px, 32px, 48px` |
| Radius | `--sf-radius-sm`, `default`, `lg`, `xl`, `pill` | `8px, 10px, 12px, 14px, 999px` |
| Motion | `--sf-dur-fast`, `--sf-dur-base`, `--sf-ease-out` | `120ms`, `180ms`, `cubic-bezier(0.2, 0.8, 0.2, 1)` |

### Layer 2: Semantic Roles (Light / Dark)

| Role | Light | Dark | CSS Variable | Contrast Target |
|---|---|---|---|---|
| Page Canvas | `#F7F8FA` | `#0D1117` | `--sf-bg` | Base ground |
| Sidebar Rail | `#F1F3F6` | `#090D12` | `--sf-sidebar-bg` | Subtle elevation step |
| Card Surface | `#FFFFFF` | `#161B22` | `--sf-surface` | Hairline bordered |
| Recessed Surface | `#F3F4F6` | `#1C2128` | `--sf-surface-alt` | Inputs / chips / pills |
| Primary Text | `#111827` | `#F0F6FC` | `--sf-text` | >= 12:1 |
| Muted Text | `#4B5563` | `#9CA3AF` | `--sf-muted` | >= 6.5:1 |
| Primary Action | `#1967D2` | `#58A6FF` | `--sf-primary` | >= 5.4:1 with `--sf-on-primary` |
| Success | `#188038` | `#3FB950` | `--sf-success` | Paired with icon/text |
| Warning | `#B06000` | `#D29922` | `--sf-warning` | Paired with icon/text |
| Danger | `#D93025` | `#F85149` | `--sf-danger` | Paired with icon/text |

### Layer 3: Component Tokens

- `--sf-card-padding: 18px 20px;`
- `--sf-card-radius: var(--sf-radius-lg);`
- `--sf-control-height: 44px;`
- `--sf-sidebar-width: 228px;`
- `--sf-container-max: 1200px;`

---

## 2. Typography (Self-Hosted Vietnamese Font)

- **Primary Font Family:** `'Be Vietnam Pro'` (weights `400..700`, self-hosted in `wwwroot/fonts/be-vietnam-pro-{400,500,600,700}-{vietnamese,latin}.woff2`, `font-display: swap`, zero external CDN — designed specifically for Vietnamese diacritics).
- **Fallback Stack:** `system-ui, -apple-system, "Segoe UI", Roboto, "Helvetica Neue", Arial, sans-serif`.
- **Scale & Roles:**
  - Page H1 (`.sf-page-title`): `1.5rem` (24px), `700`, `line-height: 1.25`, `letter-spacing: -0.025em`, `text-wrap: balance`.
  - Section H2 (`.sf-card-title`): `0.9375rem` (15px), `600`, `letter-spacing: -0.01em`.
  - Body: `0.9375rem`–`1rem`, `400`, `line-height: 1.55`.
  - Metadata / Pills / Badges: `0.75rem`–`0.8125rem`, `500–600`, `font-variant-numeric: tabular-nums`.

---

## 3. Rules & Anti-Patterns (Strict Compliance)

- **Zero AI Slop:** No purple/indigo decorative glows, no puffy colored square icon tiles, no one-sided `border-left` / `border-top` accent stripes on rounded cards, no emojis in UI or docs.
- **Icons:** Bootstrap Icons exclusively via `<icon name="..." size="..." />` TagHelper. Decorative icons beside labels carry `aria-hidden="true"`; icon-only controls carry Vietnamese `aria-label` + `title`.
- **Touch & Pointer Ergonomics:** Minimum `44x44px` hit target on all primary interactive buttons, inputs, tabs, and modal close buttons; `cursor: pointer` on all interactive controls; `touch-action: manipulation`.
- **Resilience & Safety:** Delayed loading skeletons (`300ms` threshold to avoid flash), structured `.sf-empty` guidance states, `ProblemDetails` field-level validation, `textContent`-only DOM manipulation (zero `innerHTML`/`outerHTML`/`insertAdjacentHTML`/`document.write`), `prefers-reduced-motion: reduce` honored globally.
- **No External Hosts:** Zero external CDN font/script/CSS links in any Razor view (`LayoutTests.Pages_DoNotDependOnAnyExternalHost`).

---

## 4. Page Overrides Index

1. [today.md](pages/today.md) — Executive Student Cockpit (`/`)
2. [calendar.md](pages/calendar.md) — Google Calendar Workspace (`/lich`)
3. [plans.md](pages/plans.md) — Interactive Study Roadmap (`/plan`)
4. [tasks.md](pages/tasks.md) — Filterable Task Manager (`/viec`)
5. [cards.md](pages/cards.md) — Flashcards & SM-2 Review (`/the`, `/the/{id}`, `/the/{id}/on`)
6. [focus.md](pages/focus.md) — Pomodoro Studio & Collapsible Music Tray (`/tap-trung`)
7. [subjects.md](pages/subjects.md) — Subject Directory & SubjectPicker (`/mon-hoc`)
8. [settings.md](pages/settings.md) — Profile, Goals & Safe Backup (`/cai-dat`)
