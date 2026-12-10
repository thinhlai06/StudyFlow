import {
    createPhase, finishPhase, isTimerState, needsDiscardConfirmation, pauseTimer, remainingMs, restoreTimer, startTimer,
} from "./pomodoro-core.js";

const timerKey = "studyflow.pomodoro.v1";
const settingsKey = "studyflow.pomodoro.settings.v1";
const root = document.querySelector("[data-sf-pomodoro]");
const inputs = Array.from(root.querySelectorAll("[data-sf-setting]"));
const modes = Array.from(root.querySelectorAll("[data-sf-mode]"));
const primaryLabel = root.querySelector("[data-sf-toggle-label]");
const primaryIcon = root.querySelector("[data-sf-toggle] .bi");
const time = root.querySelector("[data-sf-time]");
const phase = root.querySelector("[data-sf-phase]");
const ring = root.querySelector("[data-sf-ring]");
const progress = root.querySelector("[data-sf-progress]");
const cycle = root.querySelector("[data-sf-cycle]");
const notice = root.querySelector("[data-sf-timer-notice]");
const subject = root.querySelector("input[name='subjectId']");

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
const settings = Object.fromEntries(inputs.map(input => {
    const saved = storedSettings?.[input.name];
    if (Number.isInteger(saved) && saved >= Number(input.min) && saved <= Number(input.max)) {
        input.value = String(saved);
    }
    return [input.name, input.valueAsNumber];
}));

const restored = readStored(timerKey);
let state = isTimerState(restored) ? restored : createPhase(settings);
// Restore the hidden value before the shared SubjectPicker initializes.
subject.value = state.subjectId ?? "";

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
}

function setState(next, now) {
    state = next;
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
    for (const mode of modes) {
        mode.setAttribute("aria-pressed", String(mode.dataset.sfMode === state.mode));
    }
    drawTime(now);
}

function updateTimer(now = Date.now()) {
    if (state.status !== "running") {
        return false;
    }
    if (remainingMs(state, now) === 0) {
        setState(finishPhase(state, settings, now).state, now);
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
    notice.hidden = true;
    setState(state.status === "running" ? pauseTimer(state, now) : startTimer(state, now, key), now);
});

root.querySelector("[data-sf-reset]").addEventListener("click", () => {
    setState(createPhase(settings, state.mode, Math.min(state.cycle, settings.sessionsBeforeLongBreak), state.subjectId),
        Date.now());
});

root.querySelector("[data-sf-skip]").addEventListener("click", () => {
    const now = Date.now();
    setState(finishPhase(state, settings, now).state, now);
});

for (const mode of modes) {
    mode.addEventListener("click", () => {
        const next = mode.dataset.sfMode;
        const now = Date.now();
        if (next === state.mode || needsDiscardConfirmation(state, now) && !window.confirm("Bỏ phiên đang chạy?")) {
            return;
        }
        setState(createPhase(settings, next, Math.min(state.cycle, settings.sessionsBeforeLongBreak), state.subjectId), now);
    });
}

for (const input of inputs) {
    input.addEventListener("input", () => {
        const invalid = !input.validity.valid;
        input.classList.toggle("is-invalid", invalid);
        input.setAttribute("aria-invalid", String(invalid));
        if (invalid) {
            return;
        }
        settings[input.name] = input.valueAsNumber;
        store(settingsKey, settings);
        if (state.status === "idle") {
            setState(createPhase(settings, state.mode, Math.min(state.cycle, settings.sessionsBeforeLongBreak), state.subjectId),
                Date.now());
        }
    });
}

root.addEventListener("sf:subject-change", event => {
    state = { ...state, subjectId: event.detail.id };
    store(timerKey, state);
});

const now = Date.now();
const recovery = restoreTimer(state, settings, now);
setState(recovery.state, now);
if (recovery.expired) {
    notice.textContent = "Phiên trước đã hết hạn khi bạn không mở trang.";
    notice.hidden = false;
}
root.querySelector("[data-sf-mode-controls]").disabled = false;
root.querySelector("[data-sf-timer-controls]").disabled = false;
setInterval(updateTimer, 250);
document.addEventListener("visibilitychange", () => updateTimer());
