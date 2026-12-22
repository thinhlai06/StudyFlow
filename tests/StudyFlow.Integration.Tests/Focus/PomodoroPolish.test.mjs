import assert from "node:assert/strict";
import { test } from "node:test";
import { createPhase, startTimer, pauseTimer, finishPhase, skipPhase } from "../../../src/StudyFlow.Web/wwwroot/focus/pomodoro-core.js";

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
