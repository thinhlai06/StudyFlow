# Page Override: Cards & Review (`/the`, `/the/{id}`, `/the/{id}/on`)

- **Role:** Spaced-repetition flashcard library and distraction-free SM-2 review stage.
- **Layout:**
  - `/the`: Quick deck search/filter strip + compact 3-column deck grid (`.btn-icon-danger` delete, secondary `"Ôn thêm"` when 0 due).
  - `/the/{id}`: Aligned stats + search toolbar + clean card table + scrollable `#sf-card-modal` and `#sf-import-modal`.
  - `/the/{id}/on` (`_LayoutBare`): Centered `660px` stage, bilingual Vietnamese-first SM-2 grade buttons (`Quên / Khó / Nhớ / Dễ`), `100%` completion bar, `keepalive` session save, requeue indicator.
- **Trimming Rules:**
  - Zero raw hex literals in `cards.css` (`CardsPageMarkupTests` contract).
  - Compact deck footer spacing; remove redundant visual noise on card rows.
