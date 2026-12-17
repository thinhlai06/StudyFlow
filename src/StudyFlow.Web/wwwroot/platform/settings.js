// US-05: Bieu mau Cai dat ca nhan tren /cai-dat (GET/PATCH /api/settings).
// Chi dung DOM API va textContent/value, khong chen chuoi HTML danh dau.
(function () {
    'use strict';

    var form = document.getElementById('sf-settings-form');
    if (!form) { return; }

    var fieldset = document.getElementById('sf-settings-fieldset');
    var loadingEl = document.getElementById('sf-settings-loading');
    var loadErrorEl = document.getElementById('sf-settings-load-error');
    var loadErrorTextEl = document.getElementById('sf-settings-load-error-text');
    var retryBtn = document.getElementById('sf-settings-retry');

    var displayNameEl = document.getElementById('sf-settings-display-name');
    var displayNameErrEl = document.getElementById('sf-settings-display-name-error');
    var dailyGoalEl = document.getElementById('sf-settings-daily-goal');
    var dailyGoalErrEl = document.getElementById('sf-settings-daily-goal-error');
    var streakEl = document.getElementById('sf-settings-streak-threshold');
    var streakErrEl = document.getElementById('sf-settings-streak-threshold-error');
    var timeZoneEl = document.getElementById('sf-settings-timezone');
    var timeZoneErrEl = document.getElementById('sf-settings-timezone-error');
    var detectTzBtn = document.getElementById('sf-settings-detect-tz');
    var tzFeedbackEl = document.getElementById('sf-settings-tz-feedback');

    var statusEl = document.getElementById('sf-settings-status');
    var dirtyEl = document.getElementById('sf-settings-dirty');
    var saveBtn = document.getElementById('sf-settings-save');
    var saveLabelEl = document.getElementById('sf-settings-save-label');

    var saving = false;
    var savedSnapshot = null;

    function currentSnapshot() {
        return [
            displayNameEl.value.trim(),
            dailyGoalEl.value.trim(),
            streakEl.value.trim(),
            timeZoneEl.value
        ].join('|');
    }

    function isDirty() {
        return savedSnapshot !== null && currentSnapshot() !== savedSnapshot;
    }

    function updateDirty() {
        if (dirtyEl) {
            dirtyEl.hidden = !isDirty();
        }
    }

    function setSaving(isSaving) {
        saving = isSaving;
        saveBtn.disabled = isSaving;
        if (isSaving) {
            saveBtn.setAttribute('aria-busy', 'true');
            saveLabelEl.textContent = 'Đang lưu...';
        } else {
            saveBtn.removeAttribute('aria-busy');
            saveLabelEl.textContent = 'Lưu cài đặt';
        }
        var spinner = saveBtn.querySelector('.spinner-border');
        var icon = saveBtn.querySelector('[data-sf-btn-icon]');
        if (spinner) { spinner.hidden = !isSaving; }
        if (icon) { icon.hidden = isSaving; }
    }

    function showStatus(message, kind) {
        statusEl.textContent = message;
        statusEl.className = 'alert mb-3 ' + (kind === 'danger' ? 'alert-danger' : kind === 'info' ? 'alert-info' : 'alert-success');
        statusEl.setAttribute('role', kind === 'danger' ? 'alert' : 'status');
        statusEl.hidden = false;
    }

    function clearStatus() {
        statusEl.hidden = true;
        statusEl.textContent = '';
    }

    function clearFieldErrors() {
        var pairs = [
            [displayNameEl, displayNameErrEl],
            [dailyGoalEl, dailyGoalErrEl],
            [streakEl, streakErrEl],
            [timeZoneEl, timeZoneErrEl]
        ];
        for (var i = 0; i < pairs.length; i++) {
            pairs[i][0].classList.remove('is-invalid');
            pairs[i][1].textContent = '';
        }
    }

    function setFieldError(inputEl, errEl, message) {
        inputEl.classList.add('is-invalid');
        errEl.textContent = message;
    }

    function ensureTimeZoneOption(tz) {
        if (!tz) { return; }
        for (var i = 0; i < timeZoneEl.options.length; i++) {
            if (timeZoneEl.options[i].value === tz) {
                timeZoneEl.value = tz;
                return;
            }
        }
        var opt = document.createElement('option');
        opt.value = tz;
        opt.textContent = tz;
        timeZoneEl.appendChild(opt);
        timeZoneEl.value = tz;
    }

    function populate(data) {
        displayNameEl.value = data && data.displayName ? data.displayName : '';
        dailyGoalEl.value = data && data.dailyGoalMin != null ? String(data.dailyGoalMin) : '60';
        streakEl.value = data && data.streakThresholdMin != null ? String(data.streakThresholdMin) : '10';
        ensureTimeZoneOption(data && data.timeZone ? data.timeZone : 'Asia/Ho_Chi_Minh');
        savedSnapshot = currentSnapshot();
        updateDirty();
    }

    function loadSettings() {
        fieldset.disabled = true;
        form.hidden = true;
        if (loadingEl) { loadingEl.hidden = false; }
        loadErrorEl.hidden = true;
        clearFieldErrors();
        clearStatus();
        clearTzFeedback();

        fetch('/api/settings', { headers: { 'Accept': 'application/json' } })
            .then(function (response) {
                if (!response.ok) {
                    throw new Error('http ' + response.status);
                }
                return response.json();
            })
            .then(function (data) {
                populate(data);
                if (loadingEl) { loadingEl.hidden = true; }
                form.hidden = false;
                fieldset.disabled = false;
            })
            .catch(function () {
                if (loadingEl) { loadingEl.hidden = true; }
                loadErrorTextEl.textContent = 'Không tải được cài đặt hiện tại. Hãy kiểm tra kết nối và thử lại.';
                loadErrorEl.hidden = false;
                retryBtn.focus();
            });
    }

    function parseProblem(response) {
        return response.json().catch(function () { return null; }).then(function (data) {
            return { status: response.status, data: data };
        });
    }

    function applyProblemErrors(errors) {
        var firstInvalid = null;
        var map = {
            displayName: [displayNameEl, displayNameErrEl],
            dailyGoalMin: [dailyGoalEl, dailyGoalErrEl],
            streakThresholdMin: [streakEl, streakErrEl],
            timeZone: [timeZoneEl, timeZoneErrEl]
        };

        var keys = Object.keys(errors || {});
        for (var i = 0; i < keys.length; i++) {
            var key = keys[i];
            var msgs = errors[key];
            var target = map[key];
            if (target && Array.isArray(msgs) && msgs.length > 0) {
                setFieldError(target[0], target[1], msgs[0]);
                if (!firstInvalid) { firstInvalid = target[0]; }
            }
        }

        if (firstInvalid) {
            firstInvalid.focus();
            return true;
        }
        return false;
    }

    detectTzBtn.addEventListener('click', function () {
        if (fieldset.disabled || saving) { return; }
        clearFieldErrors();
        var detected = '';
        try {
            detected = Intl.DateTimeFormat().resolvedOptions().timeZone || '';
        } catch (err) {
            detected = '';
        }

        if (!detected) {
            setFieldError(timeZoneEl, timeZoneErrEl, 'Trình duyệt không cung cấp múi giờ IANA. Hãy chọn thủ công.');
            timeZoneEl.focus();
            return;
        }

        ensureTimeZoneOption(detected);
        updateDirty();
        if (tzFeedbackEl) {
            tzFeedbackEl.textContent = 'Đã chọn múi giờ trình duyệt (' + detected + '). Bấm Lưu cài đặt để áp dụng.';
            tzFeedbackEl.hidden = false;
        }
    });

    function clearTzFeedback() {
        if (tzFeedbackEl) {
            tzFeedbackEl.textContent = '';
            tzFeedbackEl.hidden = true;
        }
    }

    retryBtn.addEventListener('click', function () {
        clearTzFeedback();
        loadSettings();
    });

    timeZoneEl.addEventListener('change', clearTzFeedback);

    var inputs = [displayNameEl, dailyGoalEl, streakEl, timeZoneEl];
    for (var i = 0; i < inputs.length; i++) {
        inputs[i].addEventListener('input', function () {
            this.classList.remove('is-invalid');
            clearStatus();
            updateDirty();
        });
        inputs[i].addEventListener('change', function () {
            this.classList.remove('is-invalid');
            updateDirty();
        });
    }

    window.addEventListener('beforeunload', function (e) {
        if (isDirty() && !saving) {
            e.preventDefault();
            e.returnValue = '';
        }
    });

    form.addEventListener('submit', function (e) {
        e.preventDefault();
        if (fieldset.disabled || saving) { return; }

        clearFieldErrors();
        clearStatus();
        clearTzFeedback();

        var rawGoal = dailyGoalEl.value.trim();
        var rawStreak = streakEl.value.trim();
        var hasClientError = false;
        var firstClientErr = null;

        var parsedGoal = /^-?\d+$/.test(rawGoal) ? parseInt(rawGoal, 10) : NaN;
        var parsedStreak = /^-?\d+$/.test(rawStreak) ? parseInt(rawStreak, 10) : NaN;

        if (isNaN(parsedGoal) || parsedGoal < 10 || parsedGoal > 720) {
            setFieldError(dailyGoalEl, dailyGoalErrEl, 'Mục tiêu mỗi ngày phải là số nguyên từ 10 đến 720 phút.');
            hasClientError = true;
            firstClientErr = dailyGoalEl;
        }
        if (isNaN(parsedStreak) || parsedStreak < 1 || parsedStreak > 120) {
            setFieldError(streakEl, streakErrEl, 'Ngưỡng chuỗi học phải là số nguyên từ 1 đến 120 phút.');
            hasClientError = true;
            if (!firstClientErr) { firstClientErr = streakEl; }
        }
        if (hasClientError) {
            firstClientErr.focus();
            return;
        }

        var trimmedName = displayNameEl.value.trim();
        var payload = {
            displayName: trimmedName.length > 0 ? trimmedName : null,
            dailyGoalMin: parsedGoal,
            streakThresholdMin: parsedStreak,
            timeZone: timeZoneEl.value
        };

        setSaving(true);

        fetch('/api/settings', {
            method: 'PATCH',
            headers: {
                'Content-Type': 'application/json',
                'Accept': 'application/json'
            },
            body: JSON.stringify(payload)
        })
            .then(function (response) {
                if (!response.ok) {
                    return parseProblem(response).then(function (problem) { throw problem; });
                }
                return response.json();
            })
            .then(function (saved) {
                populate(saved);
                showStatus('Đã lưu cài đặt cá nhân.', 'success');
            })
            .catch(function (err) {
                if (err && err.status === 400 && err.data && err.data.errors) {
                    if (applyProblemErrors(err.data.errors)) {
                        return;
                    }
                }
                var msg = err && err.data && err.data.detail
                    ? err.data.detail
                    : 'Không lưu được cài đặt do lỗi mạng hoặc máy chủ. Dữ liệu bạn nhập vẫn được giữ nguyên, hãy thử lại.';
                showStatus(msg, 'danger');
            })
            .then(function () {
                setSaving(false);
            });
    });

    loadSettings();
})();
