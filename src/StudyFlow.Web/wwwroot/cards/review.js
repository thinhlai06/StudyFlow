// US-24b: Phien on the SM-2 toan man hinh (/the/{id}/on).
// Chi dung DOM/textContent va window.renderCardText, khong chen chuoi HTML danh dau.
(function () {
    'use strict';

    var root = document.getElementById('sf-review');
    if (!root) { return; }

    var deckId = root.getAttribute('data-deck-id');
    var MAX_CARD_SECONDS = 120;
    var MIN_MINUTES = 1;
    var MAX_MINUTES = 240;

    var stateEls = root.querySelectorAll('[data-sf-state]');
    var exitBtn = document.getElementById('sf-review-exit');
    var counterEl = document.getElementById('sf-review-counter');
    var cardStateEl = document.getElementById('sf-review-state');
    var progressEl = document.getElementById('sf-review-progress');
    var progressBarEl = document.getElementById('sf-review-progress-bar');

    var errorTextEl = document.getElementById('sf-review-error-text');
    var retryLoadBtn = document.getElementById('sf-review-retry');

    var frontEl = document.getElementById('sf-review-front');
    var frontLabelEl = document.getElementById('sf-review-front-label');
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

    var doneSummaryEl = document.getElementById('sf-review-done-summary');
    var sessionErrorEl = document.getElementById('sf-review-session-error');
    var sessionRetryBtn = document.getElementById('sf-review-session-retry');
    var homeBtn = document.getElementById('sf-review-home');

    var queue = [];
    var initialTotal = 0;
    var completedCount = 0;
    var gradedAttempts = 0;
    var totalSeconds = 0;
    var cardShownAtMs = 0;
    var pendingCardSeconds = null;
    var lastFailedGrade = null;

    var currentView = 'loading';
    var revealed = false;
    var busy = false;
    var sessionSaved = false;
    var exitBypassOnce = false;
    var sessionKey = createSessionKey();

    function createSessionKey() {
        if (window.crypto && typeof window.crypto.randomUUID === 'function') {
            return window.crypto.randomUUID();
        }
        return 'rev-' + Date.now().toString(16) + '-' + Math.random().toString(16).slice(2, 10);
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

    function setProgress(doneCount, total) {
        var percent = total > 0 ? Math.min(100, Math.round((doneCount / total) * 100)) : 100;
        progressEl.setAttribute('aria-valuenow', String(percent));
        progressBarEl.style.width = percent + '%';
    }

    function computeMinutes() {
        var rounded = Math.round(totalSeconds / 60);
        return Math.min(MAX_MINUTES, Math.max(MIN_MINUTES, rounded));
    }

    function setGradesBusy(isBusy) {
        for (var i = 0; i < gradeBtns.length; i++) {
            gradeBtns[i].disabled = isBusy;
            if (isBusy) {
                gradeBtns[i].setAttribute('aria-busy', 'true');
            } else {
                gradeBtns[i].removeAttribute('aria-busy');
            }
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

    function showCurrentCard() {
        var card = queue[0];
        revealed = false;
        pendingCardSeconds = null;
        lastFailedGrade = null;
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
        revealBtn.focus();
    }

    function showDoneScreen(alreadyCompletedAll) {
        cardStateEl.hidden = true;
        setProgress(1, 1);

        if (gradedAttempts === 0) {
            counterEl.textContent = '0 thẻ';
            doneSummaryEl.textContent = 'Không còn thẻ nào cần ôn trong hạn mức hôm nay.';
        } else {
            var mins = computeMinutes();
            counterEl.textContent = initialTotal + ' / ' + initialTotal + ' thẻ';
            doneSummaryEl.textContent = 'Đã ôn ' + gradedAttempts + ' lượt trong ' + mins + ' phút.';
        }

        showView('done');
        if (alreadyCompletedAll && gradedAttempts > 0 && !sessionSaved) {
            recordSession(true);
        } else {
            homeBtn.focus();
        }
    }

    function revealAnswer() {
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
        if (gradeBtns.length >= 3) {
            gradeBtns[2].focus();
        }
    }

    function submitGrade(grade) {
        if (currentView !== 'active' || !revealed || busy || queue.length === 0) { return; }

        var card = queue[0];
        if (pendingCardSeconds === null) {
            var elapsed = Math.round((Date.now() - cardShownAtMs) / 1000);
            pendingCardSeconds = Math.min(MAX_CARD_SECONDS, Math.max(0, elapsed));
        }

        busy = true;
        lastFailedGrade = grade;
        actionErrorEl.hidden = true;
        setGradesBusy(true);

        fetch('/api/review/answers', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
            body: JSON.stringify({ cardId: card.cardId, grade: grade })
        })
            .then(function (response) {
                if (!response.ok) {
                    throw new Error('http ' + response.status);
                }
                return response.json();
            })
            .then(function (result) {
                totalSeconds += pendingCardSeconds || 0;
                pendingCardSeconds = null;
                lastFailedGrade = null;
                gradedAttempts += 1;

                var finishedCard = queue.shift();
                if (result.requeue) {
                    queue.push({
                        cardId: finishedCard.cardId,
                        deckId: finishedCard.deckId,
                        front: finishedCard.front,
                        back: finishedCard.back,
                        state: result.card ? result.card.state : finishedCard.state,
                        intervals: result.intervals || finishedCard.intervals,
                        isRequeued: true
                    });
                } else {
                    completedCount += 1;
                }

                busy = false;
                setGradesBusy(false);

                if (queue.length === 0) {
                    showDoneScreen(true);
                } else {
                    showCurrentCard();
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

    function loadQueue() {
        showView('loading');
        cardStateEl.hidden = true;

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
                    showDoneScreen(false);
                } else {
                    showCurrentCard();
                }
            })
            .catch(function () {
                errorTextEl.textContent = 'Không tải được danh sách thẻ cần ôn. Hãy kiểm tra mạng và thử lại.';
                showView('error');
                retryLoadBtn.focus();
            });
    }

    revealBtn.addEventListener('click', revealAnswer);
    if (cardSurfaceEl) {
        cardSurfaceEl.addEventListener('click', function () {
            if (revealed) { return; }
            var sel = window.getSelection ? String(window.getSelection()) : '';
            if (sel && sel.length > 0) { return; }
            revealAnswer();
        });
    }
    retryLoadBtn.addEventListener('click', loadQueue);

    actionRetryBtn.addEventListener('click', function () {
        if (lastFailedGrade !== null) {
            submitGrade(lastFailedGrade);
        }
    });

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
                submitGrade(grade);
            });
        })(gradeBtns[i]);
    }

    exitBtn.addEventListener('click', function (e) {
        if (gradedAttempts === 0 || sessionSaved || exitBypassOnce) {
            return;
        }
        e.preventDefault();
        recordSession(false).then(function (ok) {
            if (ok) {
                window.location.href = exitBtn.href;
                return;
            }
            exitBypassOnce = true;
            actionErrorTextEl.textContent = 'Không ghi được phiên học. Bấm Thoát lần nữa để rời trang mà không ghi phiên.';
            actionErrorEl.hidden = false;
        });
    });

    window.addEventListener('pagehide', function () {
        if (gradedAttempts > 0 && !sessionSaved) {
            recordSession(true);
        }
    });

    document.addEventListener('keydown', function (e) {
        if (e.repeat || e.ctrlKey || e.metaKey || e.altKey) { return; }
        if (currentView !== 'active') { return; }

        var target = e.target;
        var tag = target && target.tagName ? target.tagName.toUpperCase() : '';
        if (tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT' || (target && target.isContentEditable)) {
            return;
        }

        if (!revealed) {
            if (e.code === 'Space' || e.key === ' ') {
                e.preventDefault();
                revealAnswer();
                return;
            }
            if (e.key === 'Enter' && target !== exitBtn && target !== retryLoadBtn) {
                e.preventDefault();
                revealAnswer();
            }
            return;
        }

        if (busy) { return; }

        if (e.key === '1') {
            e.preventDefault();
            submitGrade(1);
        } else if (e.key === '2') {
            e.preventDefault();
            submitGrade(2);
        } else if (e.key === '3' || e.code === 'Space' || e.key === ' ') {
            e.preventDefault();
            submitGrade(3);
        } else if (e.key === '4') {
            e.preventDefault();
            submitGrade(4);
        }
    });

    loadQueue();
})();
