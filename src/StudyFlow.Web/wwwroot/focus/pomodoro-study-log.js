const pendingKey = "studyflow.pomodoro.pending";

export function createStudyLogQueue({ storage, request = fetch, onSaved = () => {}, onFailure = () => {} }) {
    let memoryQueue = null;
    let draining = null;
    let drainAgain = false;

    function readPending() {
        if (memoryQueue !== null) {
            return memoryQueue;
        }
        try {
            const pending = JSON.parse(storage.getItem(pendingKey));
            return Array.isArray(pending) ? pending : [];
        } catch {
            return [];
        }
    }

    function changePending(change) {
        function apply() {
            const entries = change(readPending());
            try {
                storage.setItem(pendingKey, JSON.stringify(entries));
                memoryQueue = null;
            } catch {
                // Keep unsent sessions available in this tab when persistent storage is blocked.
                memoryQueue = entries;
            }
        }

        // Hold the lock only while updating storage. PostgreSQL deduplicates simultaneous sends.
        const locks = globalThis.navigator?.locks;
        return locks ? locks.request(pendingKey, apply) : apply();
    }

    function enqueue(completion) {
        const entry = {
            type: "Focus",
            minutes: completion.minutes,
            endedAtUtc: new Date(completion.endedAt).toISOString(),
            sessionKey: completion.sessionKey,
        };
        if (completion.subjectId) {
            entry.subjectId = completion.subjectId;
        }
        if (completion.taskId) {
            entry.taskId = completion.taskId;
        }
        return changePending(entries => entries.some(item => item.sessionKey === entry.sessionKey)
            ? entries
            : [...entries, entry]);
    }

    function post(entry) {
        return request("/api/studylogs", {
            method: "POST",
            headers: { "Content-Type": "application/json", Accept: "application/json" },
            body: JSON.stringify(entry),
            signal: AbortSignal.timeout(10_000),
        });
    }

    async function send(entry) {
        try {
            let current = entry;
            let response = await post(current);
            for (let attempt = 0; attempt < 2 && response.status === 400 && (current.subjectId || current.taskId); attempt++) {
                const problem = await response.json().catch(() => null);
                const errors = problem?.errors ?? {};
                const dropSubject = Boolean(current.subjectId && Object.hasOwn(errors, "subjectId"));
                const dropTask = Boolean(current.taskId && Object.hasOwn(errors, "taskId"));
                if (!dropSubject && !dropTask) {
                    break;
                }
                const cleaned = { ...current };
                if (dropSubject) { delete cleaned.subjectId; }
                if (dropTask) { delete cleaned.taskId; }
                current = cleaned;
                await changePending(entries => entries.map(item => item.sessionKey === entry.sessionKey
                    ? current
                    : item));
                response = await post(current);
            }

            if (response.status === 200 || response.status === 201) {
                return "saved";
            }
            return response.status === 429 || response.status >= 500 ? "retry" : "rejected";
        } catch {
            return "retry";
        }
    }

    async function drain() {
        const saved = [];
        do {
            drainAgain = false;
            for (const entry of readPending()) {
                const status = await send(entry);
                if (status === "retry") {
                    onFailure("retry");
                    break;
                }

                await changePending(entries => entries.filter(item => item.sessionKey !== entry.sessionKey));
                if (status === "saved") {
                    saved.push(entry);
                } else {
                    onFailure("rejected");
                }
            }
        } while (drainAgain);

        if (saved.length) {
            onSaved(readPending().length > 0, saved);
        }
    }

    function flush() {
        if (draining) {
            drainAgain = true;
            return draining;
        }
        draining = drain().finally(() => {
            draining = null;
            if (drainAgain) {
                void flush();
            }
        });
        return draining;
    }

    return { enqueue, flush };
}

export function learningDate(now, timeZone) {
    const parts = new Intl.DateTimeFormat("en-CA", {
        timeZone, year: "numeric", month: "2-digit", day: "2-digit",
    }).formatToParts(now);
    const date = Object.fromEntries(parts.map(part => [part.type, part.value]));
    return `${date.year}-${date.month}-${date.day}`;
}

export async function loadTodaySummary(now, request = fetch) {
    const { timeZone, dailyGoalMin } = await getJson("/api/settings", request);
    const day = learningDate(now, timeZone);
    const query = new URLSearchParams({ from: day, to: day, groupBy: "day" });
    const summary = await getJson(`/api/studylogs/summary?${query}`, request);
    return { minutes: summary.totalMinutes, goal: dailyGoalMin, day, timeZone };
}

async function getJson(path, request) {
    const response = await request(path, { headers: { Accept: "application/json" }, signal: AbortSignal.timeout(10_000) });
    if (!response.ok) {
        throw new Error(`Request failed with status ${response.status}.`);
    }
    return response.json();
}
