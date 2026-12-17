# Page Override: Settings (`/cai-dat`)

- **Role:** Calm, trustworthy space profile, daily goal settings, and safe JSON backup/erase controls.
- **Layout:** `max-width: 820px` single vertical stack of editorial cards (replacing puffy `44x44` icon tiles with clean inline section icons), inline timezone detection feedback, compact backup preview hiding 0-count tables.
- **Trimming Rules:**
  - Hide static button `<icon>` while `.spinner-border` is active during save/erase.
  - Add dirty-form unsaved indicator + `beforeunload` warning when edits are unsaved.
  - Zero inline `style="max-width"` or `style="border-color"`.
