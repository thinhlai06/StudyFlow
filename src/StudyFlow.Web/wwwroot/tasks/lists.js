const element = id => document.getElementById(id);
const api = element("task-lists").dataset.api;
const tabs = element("task-list-tabs");
const panel = element("task-list-panel");
const add = element("task-list-add");
const edit = element("task-list-edit");
const remove = element("task-list-delete");
const editor = element("task-list-editor");
const confirmation = element("task-list-confirm");
const form = element("task-list-form");
const nameField = element("task-list-name");
const colorField = element("task-list-color");
const swatches = Array.from(document.querySelectorAll("[data-task-list-swatch]"));
const save = form.querySelector('[type="submit"]');
const confirm = element("task-list-delete-confirm");
const editorModal = bootstrap.Modal.getOrCreateInstance(editor);
const deleteModal = bootstrap.Modal.getOrCreateInstance(confirmation);
let lists = [];
let selectedId;
let editingId;
let opener;
function setBusy(button, busy) {
    button.disabled = busy;
    button.querySelector(".spinner-border").hidden = !busy;
}
function notify(message) {
    panel.dispatchEvent(new CustomEvent("sf:list-success", { detail: message }));
}
async function problem(response) {
    return (await response.json().catch(() => null))?.detail || "Không thực hiện được thao tác. Hãy thử lại.";
}

function setColorSwatch(swatch, color) {
    swatch.dataset.taskListColor = color.toUpperCase();
    swatch.style.setProperty("--sf-task-list-color", color);
}

function updateColorPreview() {
    const active = colorField.value.toUpperCase();
    setColorSwatch(element("task-list-color-preview"), active);
    for (const btn of swatches) {
        const match = btn.value.toUpperCase() === active;
        btn.checked = match;
        btn.closest("label").classList.toggle("is-selected", match);
    }
}

for (const btn of swatches) {
    btn.addEventListener("change", () => {
        colorField.value = btn.value;
        updateColorPreview();
    });
}

function render(id, moveFocus = false, reloadTasks = false) {
    const selected = lists.find(list => list.id === id) ?? lists[0];
    const changed = selected.id !== selectedId;
    selectedId = selected.id;
    tabs.replaceChildren(...lists.map(list => {
        const active = list.id === selectedId;
        const button = document.createElement("button");
        button.type = "button";
        button.id = `task-list-${list.id}`;
        button.className = "sf-task-list-pill";
        button.setAttribute("role", "tab");
        button.setAttribute("aria-controls", panel.id);
        button.setAttribute("aria-selected", String(active));
        button.tabIndex = active ? 0 : -1;
        const dot = document.createElement("span");
        dot.className = "task-list-color";
        setColorSwatch(dot, list.colorHex);
        dot.setAttribute("aria-hidden", "true");
        const name = document.createElement("span");
        name.className = "sf-task-list-name";
        name.textContent = list.name;
        const count = document.createElement("span");
        count.className = "sf-task-list-count";
        count.textContent = `còn ${list.remaining} việc`;
        button.append(dot, name, count);
        button.addEventListener("click", () => render(list.id, true));
        return button;
    }));
    const activeTab = tabs.querySelector('[aria-selected="true"]');
    panel.setAttribute("aria-labelledby", activeTab.id);
    const done = selected.total - selected.remaining;
    const progress = element("task-list-progress");
    progress.max = selected.total || 1;
    progress.value = done;
    element("task-list-progress-label").textContent = `Đã xong ${done}/${selected.total} việc`;
    if (changed || reloadTasks) {
        panel.dispatchEvent(new CustomEvent("sf:task-list-selected", { detail: selected.id }));
    }
    panel.dispatchEvent(new CustomEvent("sf:task-list-counts", { detail: selected.total - selected.remaining }));
    if (moveFocus) activeTab.focus();
}

tabs.addEventListener("keydown", event => {
    const index = lists.findIndex(list => list.id === selectedId);
    const targets = { ArrowLeft: index - 1, ArrowRight: index + 1, Home: 0, End: lists.length - 1 };
    if (!Object.hasOwn(targets, event.key)) return;
    event.preventDefault();
    render(lists[(targets[event.key] + lists.length) % lists.length].id, true);
});

async function loadLists() {
    const loading = element("task-lists-loading");
    const showLoading = setTimeout(() => { loading.hidden = false; }, 300);
    element("task-lists-error").hidden = true;
    element("task-lists-content").hidden = true;
    add.disabled = true;
    try {
        const response = await fetch(api, { cache: "no-store" });
        if (!response.ok) throw new Error();
        lists = await response.json();
        render(selectedId, false, true);
        add.disabled = false;
        element("task-lists-content").hidden = false;
    } catch {
        element("task-lists-error").hidden = false;
    } finally {
        clearTimeout(showLoading);
        loading.hidden = true;
    }
}

function showFieldErrors(errors = {}) {
    for (const [field, hint] of [[nameField, "task-list-name-error"], [colorField, "task-list-color-error"]]) {
        const message = errors[field.name]?.[0] ?? "";
        field.classList.toggle("is-invalid", Boolean(message));
        field.setAttribute("aria-invalid", String(Boolean(message)));
        element(hint).textContent = message;
    }
}

function openEditor(button, list) {
    opener = button;
    editingId = list?.id;
    element("task-list-editor-title").textContent = list ? "Sửa danh sách" : "Thêm danh sách";
    nameField.value = list?.name ?? "";
    colorField.value = list?.colorHex ?? swatches[0].value;
    updateColorPreview();
    showFieldErrors();
    element("task-list-save-error").hidden = true;
    editorModal.show(button);
}

add.addEventListener("click", () => openEditor(add));
colorField.addEventListener("change", updateColorPreview);
edit.addEventListener("click", () => openEditor(edit, lists.find(list => list.id === selectedId)));
remove.addEventListener("click", () => {
    opener = remove;
    const list = lists.find(item => item.id === selectedId);
    element("task-list-delete-text").textContent = `Danh sách này có ${list.total} việc sẽ bị xóa.`;
    element("task-list-delete-error").hidden = true;
    deleteModal.show(remove);
});

for (const [dialog, action, initial] of [[editor, save, nameField], [confirmation, confirm, confirmation.querySelector("[data-task-list-cancel]")]]) {
    dialog.addEventListener("shown.bs.modal", () => initial.focus());
    dialog.addEventListener("hide.bs.modal", event => {
        if (action.disabled) event.preventDefault();
    });
    dialog.addEventListener("hidden.bs.modal", () => {
        if (opener) opener.focus();
        else if (element("task-lists-error").hidden) tabs.querySelector('[aria-selected="true"]')?.focus();
        else element("task-lists-retry").focus();
    });
}

form.addEventListener("submit", async event => {
    event.preventDefault();
    if (save.disabled) return;
    setBusy(save, true);
    showFieldErrors();
    element("task-list-save-error").hidden = true;
    try {
        const response = await fetch(editingId ? `${api}/${editingId}` : api, {
            method: editingId ? "PUT" : "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ name: nameField.value, colorHex: colorField.value }),
        });
        if (response.status === 400) {
            const { errors } = await response.json();
            showFieldErrors(errors);
            const invalid = form.querySelector(".is-invalid");
            if (!invalid) throw new Error();
            invalid.focus();
            return;
        }
        if (!response.ok) throw new Error(await problem(response));
        const saved = await response.json();
        lists = editingId ? lists.map(list => list.id === saved.id ? saved : list) : [...lists, saved];
        render(saved.id);
        notify(editingId ? "Đã lưu danh sách." : "Đã thêm danh sách.");
        opener = null;
        setBusy(save, false);
        editorModal.hide();
    } catch (error) {
        element("task-list-save-error").textContent = error.message || "Không lưu được danh sách. Hãy thử lại.";
        element("task-list-save-error").hidden = false;
    } finally {
        setBusy(save, false);
    }
});

confirm.addEventListener("click", async () => {
    setBusy(confirm, true);
    element("task-list-delete-error").hidden = true;
    try {
        const response = await fetch(`${api}/${selectedId}`, { method: "DELETE" });
        if (!response.ok) throw new Error(await problem(response));
        await loadLists();
        notify("Đã xóa danh sách.");
        opener = null;
        setBusy(confirm, false);
        deleteModal.hide();
    } catch (error) {
        element("task-list-delete-error").textContent = error.message || "Không xóa được danh sách. Hãy thử lại.";
        element("task-list-delete-error").hidden = false;
    } finally {
        setBusy(confirm, false);
    }
});

element("task-lists-retry").addEventListener("click", loadLists);
panel.addEventListener("sf:tasks-changed", async () => {
    try {
        const response = await fetch(api, { cache: "no-store" });
        if (response.ok) {
            const updated = await response.json();
            if (updated.some(list => list.id === selectedId)) {
                const focusWasOnTab = tabs.contains(document.activeElement);
                lists = updated;
                render(selectedId, focusWasOnTab);
            }
        }
    } catch {
        // The task save succeeded. Counts will reload on the next request.
    }
});
void loadLists();
