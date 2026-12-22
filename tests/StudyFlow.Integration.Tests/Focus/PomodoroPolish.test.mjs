import assert from "node:assert/strict";
import { test } from "node:test";
import { createPhase, startTimer, pauseTimer, finishPhase, skipPhase, restoreTimer, isTimerState } from "../../../src/StudyFlow.Web/wwwroot/focus/pomodoro-core.js";
import { createStudyLogQueue } from "../../../src/StudyFlow.Web/wwwroot/focus/pomodoro-study-log.js";

const settings = { focusMinutes: 25, shortBreakMinutes: 5, longBreakMinutes: 15, sessionsBeforeLongBreak: 4 };

test("BUG-02 skipping running or paused focus never records study or advances cycle", () => {
    const running = startTimer(createPhase(settings), 0, "session");
    for (const state of [running, pauseTimer(running, 600000)]) {
        const skipped = skipPhase(state, settings);
        assert.equal(skipped.completion, null);
        assert.equal(skipped.state.mode, "short-break");
        assert.equal(skipped.state.followsStudy, false);
        assert.equal(skipPhase(skipped.state, settings).state.cycle, 1);
    }
});

test("BUG-02 natural completion records study and skipping its break advances cycle", () => {
    const running = startTimer(createPhase(settings), 0, "session");
    const finished = finishPhase(running, settings, 1500000);
    assert.equal(finished.completion.minutes, 25);
    assert.equal(skipPhase(finished.state, settings).state.cycle, 2);
});

test("US-28 taskId flows through phase transitions and legacy states remain valid", () => {
    const taskId = "01944444-1111-7222-8333-444444444444";
    const subjectId = "01944444-2222-7222-8333-444444444444";
    const initial = createPhase(settings, "focus", 1, subjectId, false, taskId);
    assert.equal(initial.taskId, taskId);
    assert.equal(isTimerState(initial), true);

    const legacy = { ...initial };
    delete legacy.taskId;
    assert.equal(isTimerState(legacy), true);

    const running = startTimer(initial, 0, "session-task");
    const finished = finishPhase(running, settings, 1500000);
    assert.equal(finished.completion.taskId, taskId);
    assert.equal(finished.completion.subjectId, subjectId);
    assert.equal(finished.state.taskId, taskId);
    assert.equal(skipPhase(finished.state, settings).state.taskId, taskId);
});

test("US-28 studyLogQueue sends taskId and retries without taskId when deleted (400)", async () => {
    const data = new Map();
    const sent = [];
    const savedEvents = [];
    const queue = createStudyLogQueue({
        storage: {
            getItem: k => data.get(k) ?? null,
            setItem: (k, v) => data.set(k, v),
        },
        request: async (_url, init) => {
            const body = JSON.parse(init.body);
            sent.push(body);
            if (body.taskId) {
                return {
                    status: 400,
                    json: async () => ({ errors: { taskId: ["Không tìm thấy việc."] } }),
                };
            }
            return { status: 201, json: async () => body };
        },
        onSaved: (pending, entries) => savedEvents.push({ pending, entries }),
    });

    await queue.enqueue({
        minutes: 25,
        endedAt: Date.UTC(2026, 11, 22, 10, 0, 0),
        sessionKey: "pomodoro-task-retry",
        subjectId: "01944444-2222-7222-8333-444444444444",
        taskId: "01944444-1111-7222-8333-444444444444",
    });
    await queue.flush();

    assert.equal(sent.length, 2);
    assert.equal(sent[0].taskId, "01944444-1111-7222-8333-444444444444");
    assert.equal(Object.hasOwn(sent[1], "taskId"), false);
    assert.equal(sent[1].subjectId, "01944444-2222-7222-8333-444444444444");
    assert.equal(savedEvents.length, 1);
    assert.equal(savedEvents[0].pending, false);
});

test("US-28 restoreTimer >5m expired keeps taskId and studyLogQueue strips taskId then subjectId across two 400s", async () => {
    const taskId = "01944444-1111-7222-8333-444444444444";
    const subjectId = "01944444-2222-7222-8333-444444444444";
    const running = startTimer(createPhase(settings, "focus", 1, subjectId, false, taskId), 0, "expired-key");
    const late = restoreTimer(running, settings, 1500000 + 6 * 60000);
    assert.equal(late.expired, true);
    assert.equal(late.completion, null);
    assert.equal(late.state.taskId, taskId);

    const data = new Map();
    const sent = [];
    const queue = createStudyLogQueue({
        storage: { getItem: k => data.get(k) ?? null, setItem: (k, v) => data.set(k, v) },
        request: async (_url, init) => {
            const body = JSON.parse(init.body);
            sent.push(body);
            if (body.taskId) {
                return { status: 400, json: async () => ({ errors: { taskId: ["Xóa việc."] } }) };
            }
            if (body.subjectId) {
                return { status: 400, json: async () => ({ errors: { subjectId: ["Xóa môn."] } }) };
            }
            return { status: 201, json: async () => body };
        },
    });
    await queue.enqueue({
        minutes: 25,
        endedAt: Date.UTC(2026, 11, 22, 10, 0, 0),
        sessionKey: "pomodoro-both-fk-retry",
        subjectId,
        taskId,
    });
    await queue.flush();

    assert.equal(sent.length, 3);
    assert.equal(Object.hasOwn(sent[2], "taskId"), false);
    assert.equal(Object.hasOwn(sent[2], "subjectId"), false);
});
