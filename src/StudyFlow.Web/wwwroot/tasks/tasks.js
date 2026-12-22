const element = id => document.getElementById(id);
const root = document.querySelector("[data-study-tasks]");
const panel = root.closest('[role="tabpanel"]');
const api = root.dataset.api;
const quick = element("task-quick-form");
const quickTitle = element("task-quick-title");
const editor = element("task-editor");
const form = element("task-editor-form");
const confirm = element("task-delete-modal");
const editorModal = bootstrap.Modal.getOrCreateInstance(editor);
const deleteModal = bootstrap.Modal.getOrCreateInstance(confirm);
const errorToast = bootstrap.Toast.getOrCreateInstance(element("task-error-toast"), { autohide: false });
const successToastEl = element("task-success-toast");
const successToast = successToastEl ? bootstrap.Toast.getOrCreateInstance(successToastEl, { autohide: true, delay: 3200 }) : null;
const filterBar = element("task-filter-bar");
const filterButtons = Array.from(root.querySelectorAll("[data-task-filter]"));
const filterCountEl = element("task-filter-count");
const skeletonEl = element("task-loading-skeleton");
const emptyEl = element("task-empty-state");
const emptyTitleEl = element("task-empty-title");
const emptyTextEl = element("task-empty-text");
const save = form.querySelector('[type="submit"]');
const deleteButton = element("task-delete-accept");
const priorities = { Low: "Thấp", High: "Cao" };
const undo = element("task-undo");
let undoTask = null;
let undoBusy = false;
let initialRender = true;
function setBusy(button, busy) {
    button.disabled = busy;
    button.querySelector(".spinner-border").hidden = !busy;
}
const localDate = new Intl.DateTimeFormat("vi-VN", { dateStyle: "short", timeStyle: "short" });
const picker = form.querySelector("[data-sf-subject-picker]");
const template = element("task-row-template");
let subjectNames = new Map();
let subjectColors = new Map();
let listId;
let page = 1;
let version = 0;
let editing;
let deleting;
let quickSaving = false;
let editorOpener;
let deleteOpener;
let completedCount = 0;
let activeFilter = "all";
let lastLoadedResult = null;
let suppressSubjectEnter = false;

async function request(url, method, input) {
    const response = await fetch(url, {
        method,
        cache: "no-store",
        headers: input ? { "Content-Type": "application/json" } : undefined,
        body: input ? JSON.stringify(input) : undefined,
    });
    const data = response.status === 204 ? null : await response.json().catch(() => null);
    if (!response.ok) {
        throw new TaskRequestError(response.status, data);
    }
    return data;
}

class TaskRequestError extends Error {
    constructor(status, data) {
        super(data?.detail ?? "Không thực hiện được thao tác. Hãy thử lại.");
        this.errors = status === 400 ? data?.errors : null;
    }
}

function showError(error) {
    element("task-error-message").textContent = error instanceof TaskRequestError
        ? error.message : "Không thực hiện được thao tác. Hãy thử lại.";
    errorToast.show();
}

function showSuccess(message, task = null) {
    undoTask = task;
    undo.hidden = !task;
    if (!successToast) return;
    element("task-success-message").textContent = message;
    successToast.show();
}

function fieldError(input, message, hint = input.getAttribute("aria-describedby")) {
    input.classList.toggle("is-invalid", Boolean(message));
    input.setAttribute("aria-invalid", String(Boolean(message)));
    element(hint).textContent = message ?? "";
}

function editorErrors(errors = {}) {
    for (const name of ["title", "note", "dueAt", "priority", "estimateMin"]) {
        fieldError(form.elements[name], errors[name]?.[0]);
    }
    const subjectInput = picker.querySelector("[data-sf-subject-input]");
    fieldError(subjectInput, errors.subjectId?.[0], "task-subjectId-error");
    subjectInput.setAttribute("aria-errormessage", "task-subjectId-error");
}

function localInputValue(value) {
    if (!value) return "";
    const date = new Date(value);
    return new Date(date.getTime() - date.getTimezoneOffset() * 60_000).toISOString().slice(0, 19);
}

function openEditor(task, trigger) {
    editing = task;
    editorOpener = trigger;
    element("task-editor-title").textContent = task ? "Sửa việc" : "Thêm việc";
    form.elements.title.value = task?.title ?? quickTitle.value;
    form.elements.note.value = task?.note ?? "";
    form.elements.dueAt.value = localInputValue(task?.dueAt);
    form.elements.priority.value = task?.priority ?? "Normal";
    form.elements.estimateMin.value = task?.estimateMin ?? "";
    const id = task?.subjectId ?? "";
    picker.querySelector("[data-sf-subject-value]").value = id;
    if (picker.__sfPicker) {
        if (typeof picker.__sfPicker.setValue === "function") {
            picker.__sfPicker.setValue(id);
        } else {
            picker.__sfPicker.selectedId = id;
            picker.__sfPicker.close(true);
        }
    }
    editorErrors();
    element("task-editor-error").hidden = true;
    editorModal.show();
}

function isSameLocalDay(dateA, dateB) {
    return dateA.getFullYear() === dateB.getFullYear()
        && dateA.getMonth() === dateB.getMonth()
        && dateA.getDate() === dateB.getDate();
}

function matchesFilter(task) {
    if (activeFilter === "all") return true;
    const now = new Date();
    const due = task.dueAt ? new Date(task.dueAt) : null;
    if (activeFilter === "overdue") return Boolean(due && due.getTime() < now.getTime());
    if (activeFilter === "today") return Boolean(due && isSameLocalDay(due, now));
    if (activeFilter === "high") return task.priority === "High";
    return true;
}

function row(task) {
    const item = template.content.firstElementChild.cloneNode(true);
    item.dataset.taskId = task.id;
    item.classList.toggle("is-completed", Boolean(task.completedAt));
    const accent = item.querySelector("[data-task-accent]");
    const subjectColor = subjectColors.get(task.subjectId);
    if (subjectColor) {
        accent.setAttribute("data-sf-color", subjectColor);
        accent.style.setProperty("--sf-task-subject-color", "var(--sf-swatch, " + subjectColor + ")");
        accent.classList.add("has-subject");
    }
    const checkbox = item.querySelector('input[type="checkbox"]');
    checkbox.checked = Boolean(task.completedAt);
    checkbox.setAttribute("aria-label", (checkbox.checked ? "Đánh dấu chưa xong: " : "Đánh dấu xong: ") + task.title);
    item.querySelector("[data-task-title]").textContent = task.title;
    const deadline = item.querySelector("[data-task-deadline]");
    const remaining = task.dueAt ? new Date(task.dueAt).getTime() - Date.now() : Infinity;
    const isOverdue = !task.completedAt && remaining < 0;
    item.classList.toggle("is-overdue", isOverdue);
    if (!task.completedAt && remaining < 48 * 60 * 60 * 1000) {
        deadline.hidden = false;
        deadline.classList.add(isOverdue ? "sf-task-badge-danger" : "task-due-soon");
        deadline.textContent = isOverdue ? "Quá hạn" : "Sắp đến";
    }
    const priorityBadge = item.querySelector("[data-task-priority]");
    if (task.completedAt) {
        priorityBadge.textContent = "Xong";
        priorityBadge.classList.add("sf-task-badge-done");
    } else {
        priorityBadge.textContent = priorities[task.priority] ?? "";
        priorityBadge.hidden = !priorities[task.priority];
        priorityBadge.classList.add(`sf-task-priority-${(task.priority ?? "Normal").toLowerCase()}`);
    }
    item.querySelector("[data-task-meta]").textContent = [
        subjectNames.get(task.subjectId),
        task.dueAt && "Hạn " + localDate.format(new Date(task.dueAt)),
        task.estimateMin && task.estimateMin + " phút",
    ].filter(Boolean).join(" · ");
    const note = item.querySelector("[data-task-note]");
    note.textContent = task.note ?? "";
    note.hidden = !task.note;
    checkbox.addEventListener("change", async () => {
        checkbox.disabled = true;
        try {
            const nextId = item.nextElementSibling?.dataset.taskId;
            const previousId = item.previousElementSibling?.dataset.taskId;
            const saved = await request(`${api}/${task.id}/toggle`, "PATCH");
            showSuccess(saved.completedAt ? "Đã đánh dấu hoàn thành." : "Đã chuyển lại sang chưa xong.", saved.completedAt ? task : null);
            await refreshAfterChange();
            const focusId = saved.completedAt ? nextId ?? previousId : task.id;
            (focusId && element("task-open-list").querySelector(`[data-task-id="${CSS.escape(focusId)}"] input`) || quickTitle).focus();
        } catch (error) {
            checkbox.checked = Boolean(task.completedAt);
            showError(error);
        } finally {
            checkbox.disabled = false;
        }
    });
    const focusLink = item.querySelector("[data-task-focus]");
    if (focusLink) {
        if (task.completedAt) {
            focusLink.hidden = true;
            focusLink.removeAttribute("href");
        } else {
            const params = new URLSearchParams({ taskId: task.id });
            if (task.subjectId) {
                params.set("subjectId", task.subjectId);
            }
            focusLink.hidden = false;
            focusLink.setAttribute("href", `/tap-trung?${params.toString()}`);
            focusLink.setAttribute("aria-label", `Tập trung: ${task.title}`);
            focusLink.setAttribute("title", "Tập trung với Pomodoro");
        }
    }
    item.querySelector("[data-task-edit]").addEventListener("click", event => openEditor(task, event.currentTarget));
    item.querySelector("[data-task-delete]").addEventListener("click", event => {
        deleting = task;
        deleteOpener = event.currentTarget;
        element("task-delete-description").textContent = `“${task.title}” sẽ bị xóa.`;
        deleteModal.show();
    });
    return item;
}

function renderLoadedTasks() {
    if (!lastLoadedResult) return;
    const active = element("task-open-list");
    const completed = element("task-completed-list");
    const status = element("task-results-status");
    const allOpen = lastLoadedResult.items.filter(task => !task.completedAt);
    const done = lastLoadedResult.items.filter(task => task.completedAt);
    const filteredOpen = allOpen.filter(matchesFilter);

    active.replaceChildren(...filteredOpen.map(row));
    completed.replaceChildren(...done.map(row));
    element("task-completed").hidden = done.length === 0;
    showCompletedCount();

    if (filterBar) {
        filterBar.hidden = allOpen.length === 0;
    }
    if (filterCountEl) {
        filterCountEl.textContent = activeFilter === "all"
            ? `${allOpen.length} việc đang mở`
            : `${filteredOpen.length} / ${allOpen.length} việc`;
    }

    const pages = Math.max(1, Math.ceil(lastLoadedResult.totalItems / lastLoadedResult.pageSize));
    element("task-pages").hidden = pages <= 1;
    element("task-page-label").textContent = `Trang ${page} / ${pages}`;
    element("task-previous").disabled = page <= 1;
    element("task-next").disabled = page >= pages;

    status.hidden = true;
    if (lastLoadedResult.totalItems === 0) {
        if (emptyTitleEl) emptyTitleEl.textContent = "Chưa có việc nào";
        if (emptyTextEl) emptyTextEl.textContent = "Nhập tên việc ở ô trên rồi nhấn Enter để thêm nhanh.";
        if (emptyEl) emptyEl.hidden = false;
    } else if (filteredOpen.length === 0 && activeFilter !== "all") {
        if (emptyTitleEl) emptyTitleEl.textContent = "Không có việc khớp bộ lọc";
        if (emptyTextEl) emptyTextEl.textContent = "Thử chuyển về Tất cả để xem đầy đủ danh sách việc.";
        if (emptyEl) emptyEl.hidden = false;
    } else if (emptyEl) {
        emptyEl.hidden = true;
    }
}

async function loadTasks({ clear = false } = {}) {
    const requestVersion = ++version;
    const status = element("task-results-status");
    const active = element("task-open-list");
    const completed = element("task-completed-list");
    if (clear) {
        active.replaceChildren();
        completed.replaceChildren();
        element("task-completed").hidden = true;
        element("task-pages").hidden = true;
        if (emptyEl) emptyEl.hidden = true;
        if (filterBar) filterBar.hidden = true;
    }
    status.hidden = true;
    const showSkeleton = clear && skeletonEl ? setTimeout(() => { skeletonEl.hidden = false; }, 300) : null;
    try {
        const query = new URLSearchParams({ listId, page });
        const result = await request(`${api}?${query}`, "GET");
        if (requestVersion !== version) return;
        const pages = Math.max(1, Math.ceil(result.totalItems / result.pageSize));
        if (page > pages) {
            page = pages;
            await loadTasks({ clear });
            return;
        }
        lastLoadedResult = result;
        renderLoadedTasks();
        if (initialRender) {
            initialRender = false;
            if (location.hash === "#task-quick-title") quickTitle.focus();
        }
    } catch {
        if (requestVersion !== version) return;
        const retry = document.createElement("button");
        retry.className = "btn btn-outline-secondary ms-2";
        retry.type = "button";
        retry.textContent = "Thử lại";
        retry.addEventListener("click", () => void loadTasks({ clear }));
        status.replaceChildren("Không tải được việc.", retry);
        status.hidden = false;
    } finally {
        if (showSkeleton) clearTimeout(showSkeleton);
        if (skeletonEl) skeletonEl.hidden = true;
    }
}

async function refreshAfterChange() {
    panel.dispatchEvent(new CustomEvent("sf:tasks-changed"));
    await loadTasks();
}

function showCompletedCount() {
    element("task-completed-label").textContent = `Đã xong (${completedCount})`;
}

for (const btn of filterButtons) {
    btn.addEventListener("click", () => {
        activeFilter = btn.dataset.taskFilter || "all";
        for (const other of filterButtons) {
            other.setAttribute("aria-pressed", String(other === btn));
        }
        renderLoadedTasks();
    });
}

panel.addEventListener("sf:task-list-counts", event => {
    completedCount = event.detail;
    showCompletedCount();
});
panel.addEventListener("sf:task-list-selected", event => {
    if (listId === event.detail) return;
    element("task-completed").open = false;
    activeFilter = "all";
    for (const btn of filterButtons) {
        btn.setAttribute("aria-pressed", String(btn.dataset.taskFilter === "all"));
    }
    lastLoadedResult = null;
    listId = event.detail;
    page = 1;
    fieldError(quickTitle);
    void loadTasks({ clear: true });
});

element("task-previous").addEventListener("click", () => { page--; void loadTasks({ clear: true }); });
element("task-next").addEventListener("click", () => { page++; void loadTasks({ clear: true }); });
element("task-expand").addEventListener("click", event => openEditor(null, event.currentTarget));
editor.addEventListener("shown.bs.modal", () => form.elements.title.focus());
confirm.addEventListener("shown.bs.modal", () => element("task-delete-cancel").focus());
editor.addEventListener("hidden.bs.modal", () => (editorOpener?.isConnected ? editorOpener : quickTitle).focus());
confirm.addEventListener("hidden.bs.modal", () => (deleteOpener?.isConnected ? deleteOpener : quickTitle).focus());
editor.addEventListener("hide.bs.modal", event => { if (save.disabled) event.preventDefault(); });
confirm.addEventListener("hide.bs.modal", event => { if (deleteButton.disabled) event.preventDefault(); });

if (picker) {
    const pickerInput = picker.querySelector("[data-sf-subject-input]");
    if (pickerInput) {
        pickerInput.addEventListener("keydown", event => {
            if (event.key === "Enter" || event.isComposing) {
                suppressSubjectEnter = true;
                setTimeout(() => { suppressSubjectEnter = false; }, 0);
            }
        });
    }
}

quick.addEventListener("submit", async event => {
    event.preventDefault();
    if (!listId || quickSaving) return;
    if (!quickTitle.value.trim()) {
        fieldError(quickTitle, "Hãy nhập tiêu đề việc cần làm.");
        quickTitle.focus();
        return;
    }
    quickSaving = true;
    fieldError(quickTitle);
    try {
        await request(api, "POST", { listId, title: quickTitle.value });
        quickTitle.value = "";
        showSuccess("Đã thêm việc mới.");
        await refreshAfterChange();
    } catch (error) {
        fieldError(quickTitle, error.errors?.title?.[0]);
        if (!error.errors) showError(error);
    } finally {
        quickSaving = false;
        quickTitle.focus();
    }
});

form.addEventListener("submit", async event => {
    event.preventDefault();
    if (suppressSubjectEnter || save.disabled) return;
    const pickerInput = picker?.querySelector("[data-sf-subject-input]");
    if (pickerInput && pickerInput.getAttribute("aria-busy") === "true") return;
    setBusy(save, true);
    editorErrors();
    element("task-editor-error").hidden = true;
    const data = new FormData(form);
    const dueAt = data.get("dueAt");
    const isEdit = Boolean(editing);
    try {
        await request(isEdit ? `${api}/${editing.id}` : api, isEdit ? "PUT" : "POST", {
            listId, title: data.get("title"), note: data.get("note") || null,
            dueAt: dueAt ? new Date(dueAt).toISOString() : null, priority: data.get("priority"),
            estimateMin: data.get("estimateMin") ? Number(data.get("estimateMin")) : null,
            subjectId: data.get("subjectId") || null,
        });
        editorOpener = quickTitle;
        setBusy(save, false);
        editorModal.hide();
        if (!isEdit) quickTitle.value = "";
        showSuccess(isEdit ? "Đã lưu thay đổi việc." : "Đã thêm việc mới.");
        await refreshAfterChange();
    } catch (error) {
        editorErrors(error.errors ?? {});
        form.querySelector(".is-invalid")?.focus();
        if (!error.errors) {
            const alert = element("task-editor-error");
            alert.textContent = error instanceof TaskRequestError ? error.message : "Không lưu được việc. Hãy thử lại.";
            alert.hidden = false;
        }
    } finally {
        setBusy(save, false);
    }
});

deleteButton.addEventListener("click", async () => {
    if (deleteButton.disabled) return;
    setBusy(deleteButton, true);
    try {
        await request(`${api}/${deleting.id}`, "DELETE");
        deleteOpener = quickTitle;
        setBusy(deleteButton, false);
        deleteModal.hide();
        showSuccess("Đã xóa việc.");
        await refreshAfterChange();
    } catch (error) {
        showError(error);
    } finally {
        setBusy(deleteButton, false);
    }
});

picker.addEventListener("sf:subject-change", event => {
    const { id, name, colorHex } = event.detail;
    if (!id) return;
    subjectNames.set(id, name);
    subjectColors.set(id, colorHex);
    renderLoadedTasks();
});

undo.addEventListener("click", async () => {
    if (!undoTask || undoBusy) return;
    const task = undoTask;
    undoBusy = true;
    undo.disabled = true;
    try {
        await request(`${api}/${task.id}/toggle`, "PATCH");
        showSuccess("Đã hoàn tác.");
        await refreshAfterChange();
    } catch (error) {
        showError(error);
    } finally {
        undoBusy = false;
        undo.disabled = false;
    }
});

panel.addEventListener("sf:list-success", event => showSuccess(event.detail));

void request("/api/subjects", "GET").then(subjects => {
    for (const subject of subjects) {
        if (!subjectNames.has(subject.id)) subjectNames.set(subject.id, subject.name);
        if (!subjectColors.has(subject.id)) subjectColors.set(subject.id, subject.colorHex);
    }
    renderLoadedTasks();
}).catch(() => {});
