// US-24b & UI-04: Phien on the SM-2 toan man hinh (/the/{id}/on).
// Chi dung DOM/textContent va window.renderCardText, khong chen chuoi HTML danh dau.
(function () {
    'use strict';

    var root = document.getElementById('sf-review');
    if (!root) { return; }

    var deckId = root.getAttribute('data-deck-id');
    var MAX_CARD_SECONDS = 120;
    var MIN_MINUTES = 1;
    var MAX_MINUTES = 240;
    var UNDO_WINDOW_MS = 3000;

    var stateEls = root.querySelectorAll('[data-sf-state]');
    var liveEl = document.getElementById('sf-review-live');
    var exitBtn = document.getElementById('sf-review-exit');
    var counterEl = document.getElementById('sf-review-counter');
    var cardStateEl = document.getElementById('sf-review-state');
    var progressEl = document.getElementById('sf-review-progress');
    var progressBarEl = document.getElementById('sf-review-progress-bar');

    var errorTextEl = document.getElementById('sf-review-error-text');
    var retryLoadBtn = document.getElementById('sf-review-retry');

    var frontEl = document.getElementById('sf-review-front');
    var frontLabelEl = document.getElementById('sf-review-front-label');
    var requeueBadgeEl = document.getElementById('sf-review-requeue-badge');
    var cardSurfaceEl = root.querySelector('[data-sf-card-surface]');
    var backWrapEl = document.getElementById('sf-review-back-wrap');
    var backEl = document.getElementById('sf-review-back');
    var revealWrapEl = document.getElementById('sf-review-reveal-wrap');
    var revealBtn = document.getElementById('sf-review-reveal');
    var gradesWrapEl = document.getElementById('sf-review-grades');
    var gradeBtns = gradesWrapEl.querySelectorAll('[data-sf-grade]');

    var actionErrorEl = document.getElementById('sf-review-action-error');
    var actionErrorTextEl = document.getElementById('sf-review-action-error-text');
    var actionRetryBtn = document.getElementById('sf-review-action-retry');

    var undoEl = document.getElementById('sf-review-undo');
    var undoTextEl = document.getElementById('sf-review-undo-text');
    var undoBtn = document.getElementById('sf-review-undo-btn');

    var doneSummaryEl = document.getElementById('sf-review-done-summary');
    var doneStatsEl = document.getElementById('sf-review-done-stats');
    var statCardsEl = document.getElementById('sf-review-stat-cards');
    var statRetentionEl = document.getElementById('sf-review-stat-retention');
    var statMinutesEl = document.getElementById('sf-review-stat-minutes');
    var sessionErrorEl = document.getElementById('sf-review-session-error');
    var sessionRetryBtn = document.getElementById('sf-review-session-retry');
    var nextDeckBtn = document.getElementById('sf-review-next-deck');
    var nextDeckLabelEl = document.getElementById('sf-review-next-deck-label');
    var homeBtn = document.getElementById('sf-review-home');
    var decksLinkBtn = document.getElementById('sf-review-decks-link');
    var backDeckBtn = document.getElementById('sf-review-back-deck');

    var queue = [];
    var initialTotal = 0;
    var completedCount = 0;
    var gradedAttempts = 0;
    var rememberedCount = 0;
    var totalSeconds = 0;
    var cardShownAtMs = 0;
    var pendingCommit = null;
    var failedCommit = null;

    var currentView = 'loading';
    var revealed = false;
    var busy = false;
    var exiting = false;
    var sessionSaved = false;
    var exitBypassOnce = false;
    var sessionKey = createSessionKey();

    function createSessionKey() {
        if (window.crypto && typeof window.crypto.randomUUID === 'function') {
            return window.crypto.randomUUID();
        }
        return 'rev-' + Date.now().toString(16) + '-' + Math.random().toString(16).slice(2, 10);
    }

    function announce(text) {
        if (liveEl) {
            liveEl.textContent = text || '';
        }
    }

    function showView(name) {
        currentView = name;
        for (var i = 0; i < stateEls.length; i++) {
            stateEls[i].hidden = stateEls[i].getAttribute('data-sf-state') !== name;
        }
    }

    function formatCardState(state) {
        if (state === 'New') { return 'Mới'; }
        if (state === 'Learning') { return 'Đang học'; }
        return 'Ôn tập';
    }

    function formatGradeLabel(grade) {
        if (grade === 1) { return 'Học lại'; }
        if (grade === 2) { return 'Khó'; }
        if (grade === 4) { return 'Dễ'; }
        return 'Tốt';
    }

    function setProgress(doneCount, total) {
        var percent = total > 0 ? Math.min(100, Math.round((doneCount / total) * 100)) : 100;
        progressEl.setAttribute('aria-valuenow', String(percent));
        progressBarEl.style.width = percent + '%';
    }

    function computeMinutes() {
        var rounded = Math.round(totalSeconds / 60);
        return Math.min(MAX_MINUTES, Math.max(MIN_MINUTES, rounded));
    }

    function setGradesBusy(isBusy, activeGrade) {
        for (var i = 0; i < gradeBtns.length; i++) {
            var btn = gradeBtns[i];
            var btnGrade = Number(btn.getAttribute('data-sf-grade'));
            var spinner = btn.querySelector('.sf-grade-spinner');
            btn.disabled = isBusy;
            if (isBusy) {
                btn.setAttribute('aria-busy', 'true');
                if (spinner) { spinner.hidden = btnGrade !== activeGrade; }
            } else {
                btn.removeAttribute('aria-busy');
                if (spinner) { spinner.hidden = true; }
            }
        }
    }

    function showUndoBar(text) {
        if (!undoEl || !undoTextEl) { return; }
        undoTextEl.textContent = text;
        undoEl.hidden = false;
    }

    function hideUndoBar() {
        if (undoEl) {
            undoEl.hidden = true;
        }
    }

    function updateIntervalLabels(intervals) {
        var map = {
            '1': 'Ôn lại trong phiên',
            '2': intervals && intervals.hard ? intervals.hard : '1 ngày',
            '3': intervals && intervals.good ? intervals.good : '1 ngày',
            '4': intervals && intervals.easy ? intervals.easy : '4 ngày'
        };

        for (var i = 0; i < gradeBtns.length; i++) {
            var btn = gradeBtns[i];
            var grade = btn.getAttribute('data-sf-grade');
            var labelEl = btn.querySelector('[data-sf-interval]');
            if (labelEl) {
                labelEl.textContent = map[grade] || '';
            }
        }
    }

    function showCurrentCard(fromKeyboard) {
        var card = queue[0];
        revealed = false;
        cardShownAtMs = Date.now();

        var requeuedCount = 0;
        for (var r = 0; r < queue.length; r++) {
            if (queue[r].isRequeued) { requeuedCount += 1; }
        }
        var progressText = Math.min(completedCount + 1, initialTotal) + ' / ' + initialTotal + ' thẻ';
        counterEl.textContent = requeuedCount > 0 ? progressText + ' · ' + requeuedCount + ' ôn lại' : progressText;
        setProgress(completedCount, initialTotal);

        cardStateEl.textContent = formatCardState(card.state);
        cardStateEl.setAttribute('data-sf-state-kind', card.state || 'Review');
        cardStateEl.hidden = false;

        if (requeueBadgeEl) {
            requeueBadgeEl.hidden = !card.isRequeued;
        }
        if (frontLabelEl) {
            frontLabelEl.textContent = 'Mặt trước · Bấm thẻ hoặc nhấn Space';
        }
        if (cardSurfaceEl) {
            cardSurfaceEl.classList.add('is-unrevealed');
        }

        if (typeof window.renderCardText === 'function') {
            window.renderCardText(frontEl, card.front);
            window.renderCardText(backEl, card.back);
        } else {
            frontEl.textContent = card.front;
            backEl.textContent = card.back;
        }

        updateIntervalLabels(card.intervals);

        backWrapEl.hidden = true;
        gradesWrapEl.hidden = true;
        revealWrapEl.hidden = false;
        actionErrorEl.hidden = true;
        setGradesBusy(false);

        showView('active');
        announce('Thẻ ' + progressText);
        if (fromKeyboard) {
            revealBtn.focus();
        }
    }

    function loadNextDueDeck() {
        if (!nextDeckBtn) { return; }
        fetch('/api/decks', { headers: { 'Accept': 'application/json' } })
            .then(function (response) {
                return response.ok ? response.json() : null;
            })
            .then(function (decks) {
                if (!Array.isArray(decks)) { return; }
                var safeNum = function (v) {
                    var n = Number(v);
                    return Number.isFinite(n) && n > 0 ? Math.floor(n) : 0;
                };
                var deckTodayTotal = function (d) {
                    if (d && d.todayQueue) {
                        return safeNum(d.todayQueue.new) + safeNum(d.todayQueue.learn) + safeNum(d.todayQueue.due);
                    }
                    if (d && d.counts) {
                        return safeNum(d.counts.due) + safeNum(d.counts.new);
                    }
                    return 0;
                };
                var candidates = decks.filter(function (d) {
                    if (!d || d.id === deckId) { return false; }
                    return deckTodayTotal(d) > 0;
                });
                candidates.sort(function (a, b) {
                    return deckTodayTotal(b) - deckTodayTotal(a);
                });
                if (candidates.length > 0 && currentView === 'done') {
                    var next = candidates[0];
                    nextDeckBtn.setAttribute('href', '/the/' + encodeURIComponent(next.id) + '/on');
                    if (nextDeckLabelEl) {
                        nextDeckLabelEl.textContent = 'Ôn bộ thẻ tiếp theo: ' + next.name;
                    }
                    nextDeckBtn.hidden = false;
                    homeBtn.classList.remove('btn-primary');
                    homeBtn.classList.add('btn-outline-secondary');
                }
            })
            .catch(function () { });
    }

    function showDoneScreen(alreadyCompletedAll, fromKeyboard) {
        cardStateEl.hidden = true;
        setProgress(1, 1);

        if (gradedAttempts === 0) {
            counterEl.textContent = '0 thẻ';
            doneSummaryEl.textContent = 'Không còn thẻ nào cần ôn trong hạn mức hôm nay.';
            if (doneStatsEl) { doneStatsEl.hidden = true; }
        } else {
            var mins = computeMinutes();
            var retention = Math.round((rememberedCount / gradedAttempts) * 100);
            counterEl.textContent = initialTotal + ' / ' + initialTotal + ' thẻ';
            doneSummaryEl.textContent = 'Bạn đã hoàn thành toàn bộ thẻ cần ôn hôm nay.';
            if (doneStatsEl && statCardsEl && statRetentionEl && statMinutesEl) {
                statCardsEl.textContent = completedCount + ' thẻ';
                statRetentionEl.textContent = retention + '%';
                statMinutesEl.textContent = mins + ' phút';
                doneStatsEl.hidden = false;
            }
        }

        if (nextDeckBtn) { nextDeckBtn.hidden = true; }
        homeBtn.classList.add('btn-primary');
        homeBtn.classList.remove('btn-outline-secondary');
        loadNextDueDeck();

        showView('done');
        announce('Đã hoàn thành phiên ôn.');
        if (alreadyCompletedAll && gradedAttempts > 0 && !sessionSaved && !pendingCommit) {
            recordSession(false);
        } else if (fromKeyboard) {
            homeBtn.focus();
        }
    }

    function revealAnswer(fromKeyboard) {
        if (currentView !== 'active' || revealed || busy || queue.length === 0) { return; }
        revealed = true;
        if (frontLabelEl) {
            frontLabelEl.textContent = 'Mặt trước';
        }
        if (cardSurfaceEl) {
            cardSurfaceEl.classList.remove('is-unrevealed');
        }
        backWrapEl.hidden = false;
        revealWrapEl.hidden = true;
        gradesWrapEl.hidden = false;
        announce('Đã hiện đáp án');
        if (fromKeyboard && gradeBtns.length >= 3) {
            gradeBtns[2].focus();
        }
    }

    function createAnswerPayload(card, grade) {
        return JSON.stringify({ cardId: card.cardId, grade: grade });
    }

    function applyEntryOptimistic(entry) {
        totalSeconds += entry.seconds;
        gradedAttempts += 1;
        if (entry.grade >= 2) {
            rememberedCount += 1;
        }
        if (entry.wasRequeued) {
            entry.requeuedCardRef = {
                cardId: entry.card.cardId,
                deckId: entry.card.deckId,
                front: entry.card.front,
                back: entry.card.back,
                state: entry.card.state,
                intervals: entry.card.intervals,
                isRequeued: true
            };
            queue.push(entry.requeuedCardRef);
        } else {
            completedCount += 1;
        }
    }

    function revertEntry(entry) {
        if (!entry) { return; }
        if (entry.wasRequeued && entry.requeuedCardRef) {
            var idx = queue.lastIndexOf(entry.requeuedCardRef);
            if (idx !== -1) {
                queue.splice(idx, 1);
            }
        } else if (completedCount > 0) {
            completedCount -= 1;
        }
        if (entry.grade >= 2 && rememberedCount > 0) {
            rememberedCount -= 1;
        }
        if (gradedAttempts > 0) {
            gradedAttempts -= 1;
        }
        totalSeconds = Math.max(0, totalSeconds - entry.seconds);
        queue.unshift(entry.card);
    }

    function sendAnswerRequest(entry, useKeepalive) {
        return fetch('/api/review/answers', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
            keepalive: Boolean(useKeepalive),
            body: entry.payloadStr
        }).then(function (response) {
            if (!response.ok) {
                throw new Error('http ' + response.status);
            }
            return response.json();
        }).then(function (result) {
            if (entry.requeuedCardRef) {
                if (result.card) {
                    entry.requeuedCardRef.state = result.card.state;
                }
                if (result.intervals) {
                    entry.requeuedCardRef.intervals = result.intervals;
                }
            }
            return result;
        });
    }

    function commitPending(entry, useKeepalive) {
        if (!entry || entry.inFlight || entry.committed) {
            return Promise.resolve(true);
        }
        clearTimeout(entry.timerId);
        entry.inFlight = true;
        if (pendingCommit === entry) {
            hideUndoBar();
        }

        return sendAnswerRequest(entry, useKeepalive)
            .then(function () {
                entry.inFlight = false;
                entry.committed = true;
                if (pendingCommit === entry) {
                    pendingCommit = null;
                }
                if (currentView === 'done' && gradedAttempts > 0 && !sessionSaved && !useKeepalive) {
                    return recordSession(false);
                }
                return true;
            })
            .catch(function () {
                entry.inFlight = false;
                if (pendingCommit === entry) {
                    pendingCommit = null;
                }
                revertEntry(entry);
                failedCommit = entry;
                showCurrentCard(false);
                revealAnswer(false);
                actionErrorTextEl.textContent = 'Không lưu được lượt chấm. Thẻ vẫn được giữ nguyên, hãy thử lại.';
                actionErrorEl.hidden = false;
                actionRetryBtn.focus();
                return false;
            });
    }

    function flushPendingCommit(useKeepalive) {
        if (!pendingCommit) {
            return Promise.resolve(true);
        }
        return commitPending(pendingCommit, useKeepalive);
    }

    function undoLastGrade() {
        if (!pendingCommit || pendingCommit.inFlight || busy) { return; }
        var entry = pendingCommit;
        clearTimeout(entry.timerId);
        pendingCommit = null;
        hideUndoBar();
        revertEntry(entry);
        showCurrentCard(false);
        revealAnswer(false);
        announce('Đã hoàn tác lượt chấm ' + formatGradeLabel(entry.grade) + '.');
    }

    function retryFailedCommit() {
        if (!failedCommit || busy) { return; }
        var entry = failedCommit;
        busy = true;
        actionErrorEl.hidden = true;
        setGradesBusy(true, entry.grade);

        sendAnswerRequest(entry, false)
            .then(function () {
                failedCommit = null;
                var idx = queue.indexOf(entry.card);
                if (idx !== -1) {
                    queue.splice(idx, 1);
                }
                applyEntryOptimistic(entry);
                busy = false;
                setGradesBusy(false);

                if (queue.length === 0) {
                    showDoneScreen(true, false);
                } else {
                    showCurrentCard(false);
                }
            })
            .catch(function () {
                busy = false;
                setGradesBusy(false);
                actionErrorTextEl.textContent = 'Không lưu được lượt chấm. Thẻ vẫn được giữ nguyên, hãy thử lại.';
                actionErrorEl.hidden = false;
                actionRetryBtn.focus();
            });
    }

    function submitGrade(grade, fromKeyboard) {
        if (currentView !== 'active' || !revealed || busy || queue.length === 0) { return; }

        if (failedCommit) {
            failedCommit = null;
        }

        if (pendingCommit) {
            busy = true;
            setGradesBusy(true, grade);
            flushPendingCommit(false).then(function (ok) {
                busy = false;
                setGradesBusy(false);
                if (ok && queue.length > 0 && currentView === 'active' && revealed) {
                    submitGrade(grade, fromKeyboard);
                }
            });
            return;
        }

        var card = queue.shift();
        var elapsed = Math.round((Date.now() - cardShownAtMs) / 1000);
        var seconds = Math.min(MAX_CARD_SECONDS, Math.max(0, elapsed));

        var entry = {
            card: card,
            grade: grade,
            seconds: seconds,
            wasRequeued: grade === 1,
            requeuedCardRef: null,
            timerId: null,
            inFlight: false,
            committed: false,
            payloadStr: createAnswerPayload(card, grade)
        };

        applyEntryOptimistic(entry);
        pendingCommit = entry;

        var undoMsg = grade === 1
            ? 'Đã chấm Học lại · Sẽ hỏi lại ở cuối phiên'
            : 'Đã chấm ' + formatGradeLabel(grade);
        showUndoBar(undoMsg);

        entry.timerId = setTimeout(function () {
            commitPending(entry, false);
        }, UNDO_WINDOW_MS);

        if (queue.length === 0) {
            showDoneScreen(false, fromKeyboard);
        } else {
            showCurrentCard(fromKeyboard);
        }
    }

    function recordSession(useKeepalive) {
        if (gradedAttempts === 0 || sessionSaved) {
            return Promise.resolve(true);
        }

        var payload = {
            sessionKey: sessionKey,
            minutes: computeMinutes(),
            cardsReviewed: gradedAttempts,
            deckId: deckId || null
        };

        return fetch('/api/review/sessions', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            keepalive: Boolean(useKeepalive),
            body: JSON.stringify(payload)
        }).then(function (response) {
            if (!response.ok) {
                throw new Error('http ' + response.status);
            }
            sessionSaved = true;
            sessionErrorEl.hidden = true;
            return true;
        }).catch(function () {
            sessionErrorEl.hidden = false;
            return false;
        });
    }

    function sendJsonBeacon(url, payloadStr) {
        if (navigator.sendBeacon) {
            var blob = new Blob([payloadStr], { type: 'application/json' });
            if (navigator.sendBeacon(url, blob)) {
                return true;
            }
        }
        fetch(url, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            keepalive: true,
            body: payloadStr
        }).catch(function () { });
        return false;
    }

    function flushAllAndNavigate(href) {
        if (exiting) { return; }
        exiting = true;

        flushPendingCommit(true).then(function (answerOk) {
            if (!answerOk) {
                exiting = false;
                return;
            }
            recordSession(true).then(function (sessionOk) {
                if (sessionOk) {
                    window.location.assign(href);
                    return;
                }
                exiting = false;
                exitBypassOnce = true;
                if (currentView === 'active') {
                    actionErrorTextEl.textContent = 'Không ghi được phiên học. Bấm Thoát lần nữa để rời trang mà không ghi phiên.';
                    actionErrorEl.hidden = false;
                }
            });
        });
    }

    function attachFlushLink(linkEl) {
        if (!linkEl) { return; }
        linkEl.addEventListener('click', function (e) {
            if ((!pendingCommit && (gradedAttempts === 0 || sessionSaved)) || exitBypassOnce) {
                return;
            }
            e.preventDefault();
            flushAllAndNavigate(linkEl.href);
        });
    }

    function loadQueue() {
        showView('loading');
        cardStateEl.hidden = true;
        hideUndoBar();

        fetch('/api/review/queue?deckId=' + encodeURIComponent(deckId), {
            headers: { 'Accept': 'application/json' }
        })
            .then(function (response) {
                if (!response.ok) {
                    throw new Error('http ' + response.status);
                }
                return response.json();
            })
            .then(function (data) {
                queue = Array.isArray(data.cards) ? data.cards.slice() : [];
                initialTotal = queue.length;
                completedCount = 0;

                if (data.doneToday || queue.length === 0) {
                    showDoneScreen(false, false);
                } else {
                    showCurrentCard(false);
                }
            })
            .catch(function () {
                errorTextEl.textContent = 'Không tải được danh sách thẻ cần ôn. Hãy kiểm tra mạng và thử lại.';
                showView('error');
                retryLoadBtn.focus();
            });
    }

    revealBtn.addEventListener('click', function () {
        revealAnswer(false);
    });
    if (cardSurfaceEl) {
        cardSurfaceEl.addEventListener('click', function () {
            if (revealed) { return; }
            var sel = window.getSelection ? String(window.getSelection()) : '';
            if (sel && sel.length > 0) { return; }
            revealAnswer(false);
        });
    }
    retryLoadBtn.addEventListener('click', loadQueue);

    if (undoBtn) {
        undoBtn.addEventListener('click', undoLastGrade);
    }

    actionRetryBtn.addEventListener('click', retryFailedCommit);

    sessionRetryBtn.addEventListener('click', function () {
        sessionRetryBtn.disabled = true;
        recordSession(false).then(function (ok) {
            sessionRetryBtn.disabled = false;
            if (ok) {
                homeBtn.focus();
            }
        });
    });

    for (var i = 0; i < gradeBtns.length; i++) {
        (function (btn) {
            btn.addEventListener('click', function () {
                var grade = Number(btn.getAttribute('data-sf-grade'));
                submitGrade(grade, false);
            });
        })(gradeBtns[i]);
    }

    attachFlushLink(exitBtn);
    attachFlushLink(homeBtn);
    attachFlushLink(decksLinkBtn);
    attachFlushLink(backDeckBtn);
    attachFlushLink(nextDeckBtn);

    window.addEventListener('pagehide', function () {
        if (pendingCommit && !pendingCommit.inFlight && !pendingCommit.committed) {
            clearTimeout(pendingCommit.timerId);
            sendJsonBeacon('/api/review/answers', pendingCommit.payloadStr);
            pendingCommit.committed = true;
            pendingCommit = null;
        }
        if (gradedAttempts > 0 && !sessionSaved) {
            var payloadStr = JSON.stringify({
                sessionKey: sessionKey,
                minutes: computeMinutes(),
                cardsReviewed: gradedAttempts,
                deckId: deckId || null
            });
            sendJsonBeacon('/api/review/sessions', payloadStr);
            sessionSaved = true;
        }
    });

    document.addEventListener('keydown', function (e) {
        if (e.repeat || e.ctrlKey || e.metaKey || e.altKey) { return; }
        if (currentView !== 'active' && currentView !== 'done') { return; }

        var target = e.target;
        var tag = target && target.tagName ? target.tagName.toUpperCase() : '';
        if (tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT' || (target && target.isContentEditable)) {
            return;
        }

        if ((e.key === 'z' || e.key === 'Z') && pendingCommit && !busy) {
            e.preventDefault();
            undoLastGrade();
            return;
        }

        if (currentView !== 'active') { return; }

        if (!revealed) {
            if (e.code === 'Space' || e.key === ' ') {
                e.preventDefault();
                revealAnswer(true);
                return;
            }
            if (e.key === 'Enter' && target !== exitBtn && target !== retryLoadBtn) {
                e.preventDefault();
                revealAnswer(true);
            }
            return;
        }

        if (busy) { return; }

        if (e.key === '1') {
            e.preventDefault();
            submitGrade(1, true);
        } else if (e.key === '2') {
            e.preventDefault();
            submitGrade(2, true);
        } else if (e.key === '3' || e.code === 'Space' || e.key === ' ') {
            e.preventDefault();
            submitGrade(3, true);
        } else if (e.key === '4') {
            e.preventDefault();
            submitGrade(4, true);
        }
    });

    loadQueue();
})();
