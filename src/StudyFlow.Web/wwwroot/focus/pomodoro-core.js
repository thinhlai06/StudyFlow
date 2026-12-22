const minuteMs = 60_000;
const lateLimitMs = 5 * minuteMs;
const modeSettings = {
    focus: "focusMinutes",
    "short-break": "shortBreakMinutes",
    "long-break": "longBreakMinutes",
};

export function createPhase(settings, mode = "focus", cycle = 1, subjectId = null, followsStudy = false, taskId = null) {
    const durationMs = settings[modeSettings[mode]] * minuteMs;
    return {
        mode,
        status: "idle",
        durationMs,
        remainingMs: durationMs,
        endAt: null,
        studiedMs: 0,
        cycle,
        followsStudy,
        cyclesBeforeLongBreak: settings.sessionsBeforeLongBreak,
        sessionKey: null,
        subjectId,
        taskId: taskId ?? null,
    };
}

export function remainingMs(state, now) {
    return state.status === "running"
        ? Math.max(0, Math.min(state.remainingMs, state.endAt - now))
        : state.remainingMs;
}

export function startTimer(state, now, sessionKey) {
    if (state.status === "running") {
        return state;
    }
    return {
        ...state,
        status: "running",
        endAt: now + state.remainingMs,
        sessionKey: state.mode === "focus" ? state.sessionKey ?? sessionKey : null,
    };
}

export function pauseTimer(state, now) {
    const remaining = remainingMs(state, now);
    return {
        ...state,
        status: "paused",
        remainingMs: remaining,
        endAt: null,
        studiedMs: elapsedStudyMs(state, now),
    };
}

function elapsedStudyMs(state, now) {
    return state.mode === "focus"
        ? state.studiedMs + state.remainingMs - remainingMs(state, now)
        : 0;
}

export function needsDiscardConfirmation(state, now) {
    return elapsedStudyMs(state, now) >= minuteMs;
}

export function studyMinutes(state, now) {
    return Math.min(240, Math.round(elapsedStudyMs(state, now) / minuteMs));
}

export function finishPhase(state, settings, now) {
    const minutes = studyMinutes(state, now);
    const endedAt = state.status === "running" ? Math.min(state.endAt, now) : now;
    const taskId = state.taskId ?? null;
    const completion = minutes > 0 && state.sessionKey
        ? { minutes, endedAt, sessionKey: state.sessionKey, subjectId: state.subjectId, taskId }
        : null;

    if (state.mode === "focus") {
        const cycle = Math.min(state.cycle, settings.sessionsBeforeLongBreak);
        const mode = completion && cycle === settings.sessionsBeforeLongBreak ? "long-break" : "short-break";
        return { state: createPhase(settings, mode, cycle, state.subjectId, Boolean(completion), taskId), completion };
    }

    const cycle = state.followsStudy && state.mode === "long-break" ? 1
        : Math.min(state.cycle + Number(Boolean(state.followsStudy)), settings.sessionsBeforeLongBreak);
    return { state: createPhase(settings, "focus", cycle, state.subjectId, false, taskId), completion };
}

export function skipPhase(state, settings) {
    if (state.mode === "focus") {
        return {
            state: createPhase(settings, "short-break", Math.min(state.cycle, settings.sessionsBeforeLongBreak), state.subjectId, false, state.taskId ?? null),
            completion: null,
        };
    }
    return finishPhase(state, settings, 0);
}

export function restoreTimer(state, settings, now) {
    if (state.status !== "running" || state.endAt > now) {
        return { state, completion: null };
    }
    if (now - state.endAt > lateLimitMs) {
        return {
            state: createPhase(settings, state.mode, state.cycle, state.subjectId, state.followsStudy, state.taskId ?? null),
            completion: null,
            expired: true,
        };
    }
    return finishPhase(state, settings, now);
}

export function isTimerState(state) {
    return state !== null && typeof state === "object"
        && Object.hasOwn(modeSettings, state.mode)
        && ["idle", "running", "paused"].includes(state.status)
        && Number.isFinite(state.durationMs) && state.durationMs > 0
        && Number.isFinite(state.remainingMs) && state.remainingMs >= 0 && state.remainingMs <= state.durationMs
        && Number.isFinite(state.studiedMs) && state.studiedMs >= 0
        && Number.isInteger(state.cycle) && state.cycle >= 1
        && Number.isInteger(state.cyclesBeforeLongBreak) && state.cyclesBeforeLongBreak >= 1
        && (state.status !== "running" || Number.isFinite(state.endAt))
        && (state.sessionKey === null || typeof state.sessionKey === "string")
        && (state.subjectId === null || typeof state.subjectId === "string")
        && (state.taskId === undefined || state.taskId === null || typeof state.taskId === "string");
}
