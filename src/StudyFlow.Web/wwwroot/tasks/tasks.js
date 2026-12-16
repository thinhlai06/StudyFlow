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
const toast = bootstrap.Toast.getOrCreateInstance(element("task-error-toast"), { autohide: false });
const save = form.querySelector('[type="submit"]');
const deleteButton = element("task-delete-accept");
const priorities = { Low: "Thấp", Normal: "Vừa", High: "Cao" };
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
    toast.show();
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
        picker.__sfPicker.selectedId = id;
        picker.__sfPicker.close(true);
    }
    editorErrors();
    editorModal.show();
}

function row(task) {
    const item = template.content.firstElementChild.cloneNode(true);
    item.dataset.taskId = task.id;
    item.classList.toggle("is-completed", Boolean(task.completedAt));
    const accent = item.querySelector("[data-task-accent]");
    const subjectColor = subjectColors.get(task.subjectId);
    if (subjectColor) {
        accent.style.setProperty("--sf-task-subject-color", subjectColor);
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
        priorityBadge.textContent = priorities[task.priority] ?? "Vừa";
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
            const opened = element("task-completed");
            const saved = await request(`${api}/${task.id}/toggle`, "PATCH");
            if (saved.completedAt && listId === task.listId) opened.open = true;
            await refreshAfterChange();
            (root.querySelector(`[data-task-id="${CSS.escape(task.id)}"] input`) ?? quickTitle).focus();
        } catch (error) {
            checkbox.checked = Boolean(task.completedAt);
            showError(error);
        } finally {
            checkbox.disabled = false;
        }
    });
    item.querySelector("[data-task-edit]").addEventListener("click", event => openEditor(task, event.currentTarget));
    item.querySelector("[data-task-delete]").addEventListener("click", event => {
        deleting = task;
        deleteOpener = event.currentTarget;
        element("task-delete-description").textContent = `“${task.title}” sẽ bị xóa.`;
        deleteModal.show();
    });
    return item;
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
    }
    status.textContent = "Đang tải việc…";
    status.hidden = !clear;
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
        const done = result.items.filter(task => task.completedAt);
        active.replaceChildren(...result.items.filter(task => !task.completedAt).map(row));
        completed.replaceChildren(...done.map(row));
        element("task-completed").hidden = done.length === 0;
        showCompletedCount();
        element("task-pages").hidden = pages <= 1;
        element("task-page-label").textContent = `Trang ${page} / ${pages}`;
        element("task-previous").disabled = page <= 1;
        element("task-next").disabled = page >= pages;
        status.textContent = "Chưa có việc nào";
        status.hidden = result.totalItems !== 0;
    } catch {
        if (requestVersion !== version) return;
        const retry = document.createElement("button");
        retry.className = "btn btn-outline-secondary ms-2";
        retry.type = "button";
        retry.textContent = "Thử lại";
        retry.addEventListener("click", () => void loadTasks({ clear }));
        status.replaceChildren("Không tải được việc.", retry);
        status.hidden = false;
    }
}

async function refreshAfterChange() {
    panel.dispatchEvent(new CustomEvent("sf:tasks-changed"));
    await loadTasks();
}

function showCompletedCount() {
    element("task-completed-label").textContent = `Đã xong (${completedCount})`;
}

panel.addEventListener("sf:task-list-counts", event => {
    completedCount = event.detail;
    showCompletedCount();
});
panel.addEventListener("sf:task-list-selected", event => {
    if (listId !== event.detail) element("task-completed").open = false;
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

quick.addEventListener("submit", async event => {
    event.preventDefault();
    if (!listId || quickSaving) return;
    quickSaving = true;
    fieldError(quickTitle);
    try {
        await request(api, "POST", { listId, title: quickTitle.value });
        quickTitle.value = "";
        await refreshAfterChange();
    } catch (error) {
        fieldError(quickTitle, error.errors?.title?.[0]);
        showError(error);
    } finally {
        quickSaving = false;
        quickTitle.focus();
    }
});

form.addEventListener("submit", async event => {
    event.preventDefault();
    if (save.disabled) return;
    save.disabled = true;
    editorErrors();
    const data = new FormData(form);
    const dueAt = data.get("dueAt");
    try {
        await request(editing ? `${api}/${editing.id}` : api, editing ? "PUT" : "POST", {
            listId, title: data.get("title"), note: data.get("note") || null,
            dueAt: dueAt ? new Date(dueAt).toISOString() : null, priority: data.get("priority"),
            estimateMin: data.get("estimateMin") ? Number(data.get("estimateMin")) : null,
            subjectId: data.get("subjectId") || null,
        });
        editorOpener = quickTitle;
        save.disabled = false;
        editorModal.hide();
        if (!editing) quickTitle.value = "";
        await refreshAfterChange();
    } catch (error) {
        editorErrors(error.errors);
        form.querySelector(".is-invalid")?.focus();
        showError(error);
    } finally {
        save.disabled = false;
    }
});

deleteButton.addEventListener("click", async () => {
    if (deleteButton.disabled) return;
    deleteButton.disabled = true;
    try {
        await request(`${api}/${deleting.id}`, "DELETE");
        deleteOpener = quickTitle;
        deleteButton.disabled = false;
        deleteModal.hide();
        await refreshAfterChange();
    } catch (error) {
        showError(error);
    } finally {
        deleteButton.disabled = false;
    }
});

void request("/api/subjects", "GET").then(subjects => {
    subjectNames = new Map(subjects.map(subject => [subject.id, subject.name]));
    subjectColors = new Map(subjects.map(subject => [subject.id, subject.colorHex]));
    if (listId) void loadTasks();
}).catch(() => {});
