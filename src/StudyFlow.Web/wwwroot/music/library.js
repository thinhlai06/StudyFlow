const panel = document.querySelector("[data-music-panel]");
const get = id => document.getElementById(id);
const api = panel.dataset.api;
const addDetails = get("music-add-details");
const addSummary = addDetails?.querySelector("summary");
const musicCount = get("music-count");
const addForm = get("music-add-form");
const addButton = addForm.querySelector('[type="submit"]');
const url = get("music-url");
const title = get("music-title");
const notice = get("music-notice");
const list = get("music-items");
const template = get("music-row-template");
const renameDialog = get("music-rename-dialog");
const renameForm = get("music-rename-form");
const renameInput = get("music-rename-title");
const renameButton = renameForm.querySelector('[type="submit"]');
const renameModal = bootstrap.Modal.getOrCreateInstance(renameDialog);
const deleteDialog = get("music-delete-dialog");
const deleteButton = get("music-delete-confirm");
const deleteModal = bootstrap.Modal.getOrCreateInstance(deleteDialog);
const retry = get("music-retry");
let items = [];
let editing;
let deleting;
let opener;
let revision = 0;
let loadingRequest = 0;

class MusicRequestError extends Error {
    constructor(problem) {
        super(problem?.detail ?? "Không thực hiện được thao tác. Hãy thử lại.");
        this.errors = problem?.errors ?? {};
    }
}

async function request(method, path = api, input) {
    const response = await fetch(path, {
        method,
        cache: "no-store",
        headers: input ? { "Content-Type": "application/json" } : undefined,
        body: input ? JSON.stringify(input) : undefined,
    });
    if (response.status === 204) return {};
    if (!response.ok) throw new MusicRequestError(await response.json().catch(() => null));
    return { data: await response.json(), fallback: response.headers.get("X-StudyFlow-Title-Fallback") === "true" };
}

function message(error) {
    return error instanceof MusicRequestError ? error.message : "Không kết nối được. Hãy thử lại.";
}

function fieldError(input, value = "") {
    input.classList.toggle("is-invalid", Boolean(value));
    input.setAttribute("aria-invalid", String(Boolean(value)));
    get(input.getAttribute("aria-describedby")).textContent = value;
}

function render() {
    list.replaceChildren(...items.map(item => {
        const row = template.content.firstElementChild.cloneNode(true);
        row.dataset.musicId = item.id;
        row.querySelector("[data-music-title]").textContent = item.title;
        row.querySelector("[data-music-kind]").textContent = item.playlistId ? "Playlist" : "Video";
        const thumb = row.querySelector("[data-music-thumb]");
        const fallback = row.querySelector("[data-music-fallback]");
        if (item.thumbUrl) {
            thumb.addEventListener("error", () => {
                thumb.hidden = true;
                fallback.hidden = false;
            });
            thumb.src = item.thumbUrl;
            thumb.hidden = false;
            fallback.hidden = true;
        }
        const openLink = row.querySelector("[data-music-open]");
        if (openLink) {
            const href = item.videoId
                ? `https://www.youtube.com/watch?v=${encodeURIComponent(item.videoId)}`
                : (item.playlistId ? `https://www.youtube.com/playlist?list=${encodeURIComponent(item.playlistId)}` : "");
            if (href) {
                openLink.href = href;
                openLink.setAttribute("aria-label", `Mở ${item.title} trên YouTube`);
                openLink.hidden = false;
            }
        }
        const rename = row.querySelector("[data-music-rename]");
        rename.setAttribute("aria-label", `Đổi tên ${item.title}`);
        rename.addEventListener("click", () => {
            editing = item;
            opener = rename;
            renameInput.value = item.title;
            fieldError(renameInput);
            get("music-rename-error").hidden = true;
            renameModal.show(rename);
        });
        const remove = row.querySelector("[data-music-delete]");
        remove.setAttribute("aria-label", `Xóa ${item.title}`);
        remove.addEventListener("click", () => {
            deleting = item;
            opener = remove;
            get("music-delete-description").textContent = `“${item.title}” sẽ bị xóa khỏi thư viện nhạc.`;
            get("music-delete-error").hidden = true;
            deleteModal.show(remove);
        });
        return row;
    }));
    get("music-empty").hidden = items.length !== 0;
    if (musicCount) {
        musicCount.textContent = items.length > 0 ? `${items.length} mục` : "";
        musicCount.hidden = items.length === 0;
    }
}

function showPanelError(error, canRetry) {
    get("music-error-message").textContent = message(error);
    retry.hidden = !canRetry;
    get("music-error").hidden = false;
}

async function load() {
    const loading = get("music-loading");
    const showLoading = setTimeout(() => { loading.hidden = false; }, 300);
    const requestId = ++loadingRequest;
    const startingRevision = revision;
    get("music-error").hidden = true;
    try {
        const { data } = await request("GET");
        if (requestId !== loadingRequest || startingRevision !== revision) return;
        items = data;
        render();
        if (addDetails) addDetails.open = items.length === 0;
    } catch (error) {
        if (requestId === loadingRequest && startingRevision === revision) showPanelError(error, true);
    } finally {
        clearTimeout(showLoading);
        loading.hidden = true;
    }
}

addForm.addEventListener("submit", async event => {
    event.preventDefault();
    if (addButton.disabled) return;
    addButton.disabled = true;
    addButton.querySelector(".spinner-border").hidden = false;
    notice.hidden = true;
    get("music-error").hidden = true;
    fieldError(url);
    fieldError(title);
    try {
        const result = await request("POST", api, { url: url.value, title: title.value });
        revision++;
        items = [...items.filter(item => item.id !== result.data.id), result.data];
        get("music-error").hidden = true;
        render();
        addForm.reset();
        notice.textContent = "Đã thêm vào thư viện" + (result.fallback ? ". Chưa lấy được tên từ YouTube. Bạn có thể đổi tên mục vừa thêm." : ".");
        notice.hidden = false;
        if (addDetails) addDetails.open = false;
        (addSummary ?? url).focus({ preventScroll: true });
        list.querySelector(`[data-music-id="${CSS.escape(result.data.id)}"]`)?.scrollIntoView({ block: "nearest", behavior: matchMedia("(prefers-reduced-motion: reduce)").matches ? "instant" : "smooth" });
    } catch (error) {
        const errors = error.errors ?? {};
        fieldError(url, errors.url?.[0]);
        fieldError(title, errors.title?.[0]);
        const invalid = addForm.querySelector(".is-invalid");
        if (invalid) invalid.focus();
        else showPanelError(error, false);
    } finally {
        addButton.disabled = false;
        addButton.querySelector(".spinner-border").hidden = true;
    }
});

for (const [dialog, action, initial] of [
    [renameDialog, renameButton, renameInput],
    [deleteDialog, deleteButton, get("music-delete-cancel")],
]) {
    dialog.addEventListener("shown.bs.modal", () => initial.focus());
    dialog.addEventListener("hide.bs.modal", event => { if (action.disabled) event.preventDefault(); });
    dialog.addEventListener("hidden.bs.modal", () => {
        const fallbackFocus = addDetails && !addDetails.open && addSummary ? addSummary : url;
        (opener?.isConnected ? opener : fallbackFocus).focus();
    });
}

renameForm.addEventListener("submit", async event => {
    event.preventDefault();
    if (renameButton.disabled) return;
    renameButton.disabled = true;
    fieldError(renameInput);
    const alert = get("music-rename-error");
    alert.hidden = true;
    try {
        const { data } = await request("PUT", `${api}/${editing.id}`, { title: renameInput.value });
        revision++;
        items = items.map(item => item.id === data.id ? data : item);
        render();
        renameButton.disabled = false;
        renameModal.hide();
    } catch (error) {
        const hint = error.errors?.title?.[0];
        if (hint) {
            fieldError(renameInput, hint);
            renameInput.focus();
        } else {
            alert.textContent = message(error);
            alert.hidden = false;
        }
    } finally {
        renameButton.disabled = false;
    }
});

deleteButton.addEventListener("click", async () => {
    if (deleteButton.disabled) return;
    deleteButton.disabled = true;
    const alert = get("music-delete-error");
    alert.hidden = true;
    try {
        await request("DELETE", `${api}/${deleting.id}`);
        revision++;
        items = items.filter(item => item.id !== deleting.id);
        render();
        if (addDetails && items.length === 0) addDetails.open = true;
        deleteButton.disabled = false;
        deleteModal.hide();
    } catch (error) {
        alert.textContent = message(error);
        alert.hidden = false;
    } finally {
        deleteButton.disabled = false;
    }
});

retry.addEventListener("click", load);
get("music-error-close").addEventListener("click", () => { get("music-error").hidden = true; });
void load();
