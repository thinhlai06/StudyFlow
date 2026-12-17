# Page Override: Subjects (`/mon-hoc`) & SubjectPicker

- **Role:** Clean subject directory and shared searchable subject combobox.
- **Layout:** `max-width: 1200px` 3-column card grid with leading color dot (no `border-top: 4px` stripe), unified inline stats + `"Tập trung"` footer bar, structured card skeletons.
- **SubjectPicker Rules:**
  - Trailing chevron affordance + one-click `×` clear button when selected (`44x44px` hit target).
  - `spellcheck="false"` and programmatic `Picker.prototype.setValue(id)`.
