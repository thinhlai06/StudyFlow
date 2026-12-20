import {
    createPhase, finishPhase, isTimerState, needsDiscardConfirmation, pauseTimer, remainingMs, restoreTimer, startTimer, skipPhase,
} from "./pomodoro-core.js";
import { createPomodoroChime } from "./pomodoro-chime.js";
import { createStudyLogQueue, learningDate, loadTodaySummary } from "./pomodoro-study-log.js";

const timerKey = "studyflow.pomodoro.v1";
const settingsKey = "studyflow.pomodoro.settings.v1";
const muteKey = "studyflow.pomodoro.muted";
const root = document.querySelector("[data-sf-pomodoro]");
const inputs = Array.from(root.querySelectorAll("[data-sf-setting]"));
const modes = Array.from(root.querySelectorAll("[data-sf-mode]"));
const modeLabels = Object.fromEntries(modes.map(button => [button.dataset.sfMode, button.textContent.trim()]));
const primaryLabel = root.querySelector("[data-sf-toggle-label]");
const primaryIcon = root.querySelector("[data-sf-toggle] .bi");
const time = root.querySelector("[data-sf-time]");
const phase = root.querySelector("[data-sf-phase]");
const ring = root.querySelector("[data-sf-ring]");
const progress = root.querySelector("[data-sf-progress]");
const cycle = root.querySelector("[data-sf-cycle]");
const cycleDots = root.querySelector("[data-sf-cycle-dots]");
const notice = root.querySelector("[data-sf-timer-notice]");
const subject = root.querySelector("input[name='subjectId']");
const todayLoading = root.querySelector("[data-sf-today-loading]");
const todayTotal = root.querySelector("[data-sf-today-total]");
const summaryError = root.querySelector("[data-sf-today-error]");
const todayProgress = root.querySelector("[data-sf-today-progress]");
const saveError = root.querySelector("[data-sf-save-error]");
const saveMessage = root.querySelector("[data-sf-save-message]");
const saveToast = bootstrap.Toast.getOrCreateInstance(saveError, { autohide: false });
const discardDialog = root.querySelector("[data-sf-discard-modal]");
const discardModal = bootstrap.Modal.getOrCreateInstance(discardDialog);
let discardRequest = null;
const mute = root.querySelector("[data-sf-mute]");
const chime = createPomodoroChime();
const pageTitle = document.title;

let todayRequest = 0;
let todayRefreshing = false;
let today = null;
let deadlineAlarm;
let lastSaveError = "";
let changingPhase = false;
let showEndTitle = false;

async function refreshToday(showLoading = false) {
    const request = ++todayRequest;
    todayRefreshing = true;
    if (showLoading) {
        todayLoading.hidden = false;
        todayTotal.hidden = true;
        if (todayProgress) todayProgress.hidden = true;
    }
    try {
        const summary = await loadTodaySummary(Date.now());
        if (request === todayRequest) {
            today = summary;
            summaryError.hidden = true;
            todayTotal.textContent = `${today.minutes} / ${today.goal} phút`;
            todayTotal.hidden = false;
            if (todayProgress) {
                todayProgress.setAttribute("aria-valuemax", String(Math.max(1, today.goal)));
                todayProgress.setAttribute("aria-valuenow", String(Math.min(today.minutes, today.goal)));
                todayProgress.firstElementChild.style.width = `${Math.min(100, today.minutes / Math.max(1, today.goal) * 100)}%`;
                todayProgress.hidden = false;
            }
        }
    } catch {
        if (request === todayRequest) summaryError.hidden = false;
        if (request === todayRequest && (!today || today.day !== learningDate(Date.now(), today.timeZone))) {
            todayTotal.textContent = "— / — phút";
            todayTotal.hidden = false;
            if (todayProgress) todayProgress.hidden = true;
        }
    } finally {
        if (request === todayRequest) {
            todayRefreshing = false;
            todayLoading.hidden = true;
        }
    }
}

function showSaveError(reason) {
    if (reason === "retry" && lastSaveError === reason) {
        return;
    }
    lastSaveError = reason;
    saveMessage.textContent = reason === "retry"
        ? "Chưa ghi được phiên học. StudyFlow sẽ tự gửi lại."
        : "Không ghi được phiên học. Kiểm tra giờ trên thiết bị và thử một phiên mới.";
    saveToast.show();
}

const studyLogs = createStudyLogQueue({
    storage: {
        getItem: key => localStorage.getItem(key),
        setItem: (key, value) => localStorage.setItem(key, value),
    },
    onSaved: (pending, entries) => {
        const minutes = entries.reduce((total, entry) => total + entry.minutes, 0);
        root.querySelector("[data-sf-saved-notice]").textContent = `+${minutes} phút đã được ghi vào nhật ký hôm nay`;
        if (!pending && lastSaveError === "retry") {
            lastSaveError = "";
            saveToast.hide();
        }
        void refreshToday();
    },
    onFailure: showSaveError,
});

function readStored(key) {
    try {
        return JSON.parse(localStorage.getItem(key));
    } catch {
        return null;
    }
}

function store(key, value) {
    try {
        localStorage.setItem(key, JSON.stringify(value));
    } catch {
        // The current timer still works if the browser blocks storage.
    }
}

const storedSettings = readStored(settingsKey);
mute.checked = readStored(muteKey) === true;
const settings = Object.fromEntries(inputs.map(input => {
    const saved = storedSettings?.[input.name];
    if (Number.isInteger(saved) && saved >= Number(input.min) && saved <= Number(input.max)) {
        input.value = String(saved);
    }
    return [input.name, input.valueAsNumber];
}));

function updateSettingsLabel() {
    root.querySelector("[data-sf-settings-label]").textContent = `Tùy chỉnh (${settings.focusMinutes}/${settings.shortBreakMinutes}/${settings.longBreakMinutes} phút)`;
}
updateSettingsLabel();
root.querySelector("[data-sf-today-retry]").addEventListener("click", () => void refreshToday(true));

const restored = readStored(timerKey);
let state = isTimerState(restored) ? restored : createPhase(settings);
// Honor ?subjectId=... deep-link from Subjects when timer is idle; otherwise restore saved subject.
const urlSubjectId = new URLSearchParams(window.location.search).get("subjectId");
if (urlSubjectId && /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(urlSubjectId) && state.status === "idle") {
    state = { ...state, subjectId: urlSubjectId.toLowerCase() };
    store(timerKey, state);
}
// Restore the hidden value before the shared SubjectPicker initializes.
subject.value = state.subjectId ?? "";
subject.closest("[data-sf-subject-picker]")?.__sfPicker?.setValue(subject.value);

function drawTime(now) {
    const remaining = remainingMs(state, now);
    const seconds = Math.ceil(remaining / 1_000);
    const minutesPart = Math.floor(seconds / 60);
    const secondsPart = seconds % 60;
    const clock = String(minutesPart).padStart(2, "0") + ":" + String(secondsPart).padStart(2, "0");
    if (clock !== time.textContent) {
        time.textContent = clock;
        ring.setAttribute("aria-label", `Còn ${minutesPart} phút ${secondsPart} giây`);
    }
    progress.style.strokeDashoffset = String(100 * (1 - remaining / state.durationMs));
    const title = showEndTitle ? "Hết giờ - StudyFlow"
        : state.status === "running" ? `[${clock}] ${modeLabels[state.mode]} - StudyFlow` : pageTitle;
    if (document.title !== title) {
        document.title = title;
    }
}

function announceEnd(mode) {
    showEndTitle = true;
    document.title = "Hết giờ - StudyFlow";
    notice.textContent = mode === "focus" ? "Hết giờ học." : "Hết giờ nghỉ.";
    notice.hidden = false;
    if (!mute.checked) {
        chime.play();
    }
}

function dismissEndTitle() {
    if (showEndTitle) {
        showEndTitle = false;
        document.title = pageTitle;
    }
}

function clearTimerNotice() {
    dismissEndTitle();
    notice.hidden = true;
}

function setState(next, now) {
    state = next;
    if (discardRequest && discardRequest.state !== state) {
        discardModal.hide();
    }
    clearTimeout(deadlineAlarm);
    if (state.status === "running") {
        deadlineAlarm = setTimeout(() => updateTimer(), Math.max(0, state.endAt - Date.now()));
    }
    store(timerKey, state);
    root.dataset.mode = state.mode;
    phase.textContent = {
        idle: "Sẵn sàng",
        paused: "Tạm dừng",
        running: state.mode === "focus" ? "Đang tập trung" : "Đang nghỉ",
    }[state.status];
    primaryLabel.textContent = { idle: "Bắt đầu", running: "Tạm dừng", paused: "Tiếp tục" }[state.status];
    primaryIcon.classList.toggle("bi-play-fill", state.status !== "running");
    primaryIcon.classList.toggle("bi-pause-fill", state.status === "running");
    cycle.textContent = `Phiên ${state.cycle} / ${state.cyclesBeforeLongBreak} trước khi nghỉ dài`;
    if (cycleDots) {
        cycleDots.replaceChildren(...Array.from({ length: state.cyclesBeforeLongBreak }, (_, index) => {
            const dot = document.createElement("span");
            dot.className = index < state.cycle ? "sf-pomodoro-dot is-reached" : "sf-pomodoro-dot";
            return dot;
        }));
    }
    for (const mode of modes) {
        mode.setAttribute("aria-pressed", String(mode.dataset.sfMode === state.mode));
    }
    drawTime(now);
}

async function applyTransition(result, now, endedMode = null) {
    changingPhase = Boolean(result.completion);
    try {
        if (result.completion) {
            // Save the queue entry before overwriting the active timer, so a reload can retry it.
            await studyLogs.enqueue(result.completion);
        }
        setState({ ...result.state, subjectId: state.subjectId }, now);
        if (endedMode) {
            announceEnd(endedMode);
        }
        if (result.completion) {
            void studyLogs.flush();
        }
    } catch {
        showSaveError("retry");
    } finally {
        changingPhase = false;
    }
}

function updateTimer(now = Date.now()) {
    if (changingPhase) {
        return true;
    }
    if (state.status !== "running") {
        return false;
    }
    if (remainingMs(state, now) === 0) {
        void applyTransition(finishPhase(state, settings, now), now, state.mode);
        return true;
    }
    drawTime(now);
    return false;
}

root.querySelector("[data-sf-toggle]").addEventListener("click", () => {
    const now = Date.now();
    if (updateTimer(now)) {
        return;
    }
    const key = state.mode === "focus" && !state.sessionKey && state.status !== "running"
        ? `pomodoro-${crypto.randomUUID()}`
        : state.sessionKey;
    if (state.status !== "running" && !mute.checked) {
        void chime.prepare();
    }
    clearTimerNotice();
    const selected = { ...state, subjectId: subject.value || null };
    setState(state.status === "running" ? pauseTimer(selected, now) : startTimer(selected, now, key), now);
});

function requestDiscard(button, action, alwaysConfirm = false) {
    const now = Date.now();
    if (updateTimer(now)) return;
    if ((alwaysConfirm && state.status !== "idle") || needsDiscardConfirmation(state, now)) {
        discardRequest = { button, state, action };
        discardModal.show(button);
        return;
    }
    action(now);
}

root.querySelector("[data-sf-reset]").addEventListener("click", event => {
    requestDiscard(event.currentTarget, now => {
        clearTimerNotice();
        setState(createPhase(settings, state.mode, Math.min(state.cycle, settings.sessionsBeforeLongBreak),
            state.subjectId, state.followsStudy), now);
    }, true);
});

root.querySelector("[data-sf-skip]").addEventListener("click", event => {
    requestDiscard(event.currentTarget, now => {
        clearTimerNotice();
        void applyTransition(skipPhase(state, settings), now);
    }, true);
});

function switchMode(button, now) {
    clearTimerNotice();
    setState(createPhase(settings, button.dataset.sfMode, Math.min(state.cycle, settings.sessionsBeforeLongBreak),
        state.subjectId), now);
}

discardDialog.addEventListener("shown.bs.modal", () => {
    // Bootstrap ignores hide() during the opening animation.
    if (discardRequest?.state !== state) {
        discardModal.hide();
        return;
    }
    root.querySelector("[data-sf-discard-cancel]").focus();
});
discardDialog.addEventListener("hidden.bs.modal", () => {
    discardRequest?.button.focus();
    discardRequest = null;
});
root.querySelector("[data-sf-discard-confirm]").addEventListener("click", () => {
    const now = Date.now();
    if (discardRequest && state === discardRequest.state && !updateTimer(now)) {
        discardRequest.action(now);
        discardModal.hide();
    } else {
        discardModal.hide();
    }
});

for (const button of modes) {
    button.addEventListener("click", () => {
        const now = Date.now();
        if (button.dataset.sfMode === state.mode || updateTimer(now)) {
            return;
        }
        requestDiscard(button, time => switchMode(button, time));
    });
}

for (const input of inputs) {
    input.addEventListener("input", () => {
        const invalid = !input.validity.valid;
        input.classList.toggle("is-invalid", invalid);
        input.setAttribute("aria-invalid", String(invalid));
    });
    input.addEventListener("change", () => {
        if (!input.validity.valid) {
            return;
        }
        settings[input.name] = input.valueAsNumber;
        store(settingsKey, settings);
        updateSettingsLabel();
        if (state.status === "idle") {
            setState(createPhase(settings, state.mode, Math.min(state.cycle, settings.sessionsBeforeLongBreak),
                state.subjectId, state.followsStudy),
                Date.now());
        }
    });
}

root.addEventListener("sf:subject-change", event => {
    state = { ...state, subjectId: event.detail.id };
    store(timerKey, state);
});

mute.addEventListener("change", () => {
    store(muteKey, mute.checked);
    if (!mute.checked && state.status === "running") {
        void chime.prepare();
    }
});

const now = Date.now();
const recovery = restoreTimer(state, settings, now);
const recoveredMode = state.status === "running" && state.endAt <= now && !recovery.expired ? state.mode : null;
void applyTransition(recovery, now, recoveredMode);
if (recovery.expired) {
    notice.textContent = "Phiên trước đã hết hạn khi bạn không mở trang.";
    notice.hidden = false;
}
root.querySelector("[data-sf-mode-controls]").disabled = false;
root.querySelector("[data-sf-timer-controls]").disabled = false;
mute.disabled = false;
setInterval(updateTimer, 250);
document.addEventListener("pointerdown", dismissEndTitle);
document.addEventListener("keydown", dismissEndTitle);
async function prepareRestoredChime() {
    if (state.status === "running" && !mute.checked && await chime.prepare()) {
        document.removeEventListener("pointerdown", prepareRestoredChime);
        document.removeEventListener("keydown", prepareRestoredChime);
    }
}
if (restored?.status === "running") {
    document.addEventListener("pointerdown", prepareRestoredChime);
    document.addEventListener("keydown", prepareRestoredChime);
}
document.addEventListener("visibilitychange", () => {
    updateTimer();
    if (!document.hidden) {
        dismissEndTitle();
        void refreshToday();
    }
});
window.addEventListener("online", () => {
    void studyLogs.flush();
    void refreshToday();
});
setInterval(() => {
    void studyLogs.flush();
    if (!todayRefreshing && (!today || today.day !== learningDate(Date.now(), today.timeZone))) {
        void refreshToday();
    }
}, 30_000);
document.addEventListener("keydown", event => {
    if (event.repeat || event.ctrlKey || event.metaKey || event.altKey || event.isComposing) {
        return;
    }
    const target = event.target;
    if (target && (target.tagName === "INPUT" || target.tagName === "TEXTAREA" || target.tagName === "SELECT" || target.isContentEditable)) {
        return;
    }
    if (document.querySelector(".modal.show")) {
        return;
    }
    if (event.code === "Space" || event.key === " ") {
        if (target?.closest?.("button, a, summary, [role=button]")) return;
        event.preventDefault();
        root.querySelector("[data-sf-toggle]")?.click();
    } else if (event.key.toLowerCase() === "r") {
        event.preventDefault();
        root.querySelector("[data-sf-reset]")?.click();
    } else if (event.key.toLowerCase() === "m") {
        event.preventDefault();
        if (!mute.disabled) {
            mute.checked = !mute.checked;
            mute.dispatchEvent(new Event("change"));
        }
    }
});

void studyLogs.flush();
void refreshToday(true);
