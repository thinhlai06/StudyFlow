(function () {
    "use strict";

    var MAX_BYTES = 5 * 1024 * 1024;
    var ERASE_PHRASE = "XÓA TOÀN BỘ";
    var FLASH_KEY = "studyflow.settings.flash";
    var LAST_BACKUP_KEY = "studyflow.backup.lastAt";
    var DISMISS_KEY = "studyflow.backup.nudgeDismissedUntil";
    var FRESH_WINDOW_MS = 7 * 24 * 60 * 60 * 1000;
    var CLOCK_SKEW_MS = 5 * 60 * 1000;
    var ISO_TIMESTAMP_PATTERN = /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}/;
    var STATUS_BREAKDOWN_LABELS = [
        ["subjects", "môn học"],
        ["events", "lịch học"],
        ["tasks", "việc"],
        ["decks", "bộ thẻ"],
        ["cards", "thẻ"],
        ["studyLogs", "nhật ký học"]
    ];
    var TABLE_LABELS = [
        ["subjects", "Môn học"],
        ["plans", "Kế hoạch"],
        ["taskLists", "Danh sách việc"],
        ["studyTasks", "Việc cần làm"],
        ["calendarEvents", "Lịch học"],
        ["decks", "Bộ thẻ"],
        ["cards", "Thẻ ghi nhớ"],
        ["reviewLogs", "Lịch sử ôn"],
        ["studyLogs", "Nhật ký học"],
        ["musicItems", "Thư viện nhạc"]
    ];

    var downloadLink = document.getElementById("sf-backup-download");
    var downloadSpinner = document.getElementById("sf-backup-download-spinner");
    var downloadLabel = document.getElementById("sf-backup-download-label");
    var healthBadge = document.getElementById("sf-backup-health-badge");
    var healthRecords = document.getElementById("sf-backup-health-records");
    var healthLast = document.getElementById("sf-backup-health-last");

    var fileInput = document.getElementById("sf-backup-file");
    var fileText = document.getElementById("sf-backup-file-text");
    var previewSpinner = document.getElementById("sf-backup-preview-spinner");
    var backupStatus = document.getElementById("sf-backup-status");
    var previewModalEl = document.getElementById("sf-backup-preview-modal");
    var previewMeta = document.getElementById("sf-backup-preview-meta");
    var previewCounts = document.getElementById("sf-backup-preview-counts");
    var previewZeros = document.getElementById("sf-backup-preview-zeros");
    var modalError = document.getElementById("sf-backup-modal-error");
    var restoreConfirmBtn = document.getElementById("sf-backup-restore-confirm");
    var restoreSpinner = document.getElementById("sf-backup-restore-spinner");
    var restoreLabel = document.getElementById("sf-backup-restore-label");

    var eraseForm = document.getElementById("sf-erase-form");
    var eraseInput = document.getElementById("sf-erase-input");
    var eraseSubmitBtn = document.getElementById("sf-erase-submit");
    var eraseSpinner = document.getElementById("sf-erase-spinner");
    var eraseLabel = document.getElementById("sf-erase-label");
    var eraseStatus = document.getElementById("sf-erase-status");

    if (!fileInput || !previewModalEl || !eraseForm) {
        return;
    }

    var previewModal = window.bootstrap ? window.bootstrap.Modal.getOrCreateInstance(previewModalEl) : null;
    var pendingRawJson = null;
    var restoring = false;
    var downloading = false;
    var currentStatus = null;
    var dateTimeFmt = new Intl.DateTimeFormat("vi-VN", { dateStyle: "short", timeStyle: "short" });

    function readLastBackupMs() {
        try {
            var raw = window.localStorage.getItem(LAST_BACKUP_KEY);
            if (!raw || !ISO_TIMESTAMP_PATTERN.test(raw)) { return null; }
            var parsed = Date.parse(raw);
            if (!Number.isFinite(parsed) || parsed <= 0 || parsed > Date.now() + CLOCK_SKEW_MS) {
                return null;
            }
            return parsed;
        } catch (err) {
            return null;
        }
    }

    function recordBackupNow() {
        try {
            window.localStorage.setItem(LAST_BACKUP_KEY, new Date().toISOString());
            window.localStorage.removeItem(DISMISS_KEY);
        } catch (err) { /* bo qua neu private mode */ }
    }

    function clearBackupMetadata() {
        try {
            window.localStorage.removeItem(LAST_BACKUP_KEY);
            window.localStorage.removeItem(DISMISS_KEY);
        } catch (err) { /* bo qua */ }
    }

    function parseDownloadFileName(headerValue) {
        if (!headerValue) { return "studyflow-backup.json"; }
        var utf8Match = /filename\*=UTF-8''([^;]+)/i.exec(headerValue);
        if (utf8Match && utf8Match[1]) {
            try { return decodeURIComponent(utf8Match[1].trim()); } catch (err) { /* fallback */ }
        }
        var asciiMatch = /filename="?([^";]+)"?/i.exec(headerValue);
        if (asciiMatch && asciiMatch[1]) {
            return asciiMatch[1].trim();
        }
        return "studyflow-backup.json";
    }

    function renderBackupHealth() {
        if (!healthBadge || !healthRecords || !healthLast) { return; }
        var lastMs = readLastBackupMs();
        var total = currentStatus && typeof currentStatus.totalRecords === "number" ? currentStatus.totalRecords : null;

        if (total === null) {
            healthRecords.textContent = "Không tải được số liệu bản ghi hiện có.";
        } else if (total === 0) {
            healthRecords.textContent = "Chưa có bản ghi dữ liệu nào trong không gian này.";
        } else {
            var parts = [];
            for (var i = 0; i < STATUS_BREAKDOWN_LABELS.length; i += 1) {
                var key = STATUS_BREAKDOWN_LABELS[i][0];
                var label = STATUS_BREAKDOWN_LABELS[i][1];
                var val = currentStatus[key];
                if (typeof val === "number" && val > 0) {
                    parts.push(val + " " + label);
                }
            }
            healthRecords.textContent = parts.length > 0
                ? total + " bản ghi hiện có (" + parts.join(" · ") + ")."
                : total + " bản ghi hiện có.";
        }

        if (lastMs) {
            healthLast.textContent = "Sao lưu gần nhất: " + dateTimeFmt.format(new Date(lastMs));
        } else {
            healthLast.textContent = "Chưa từng sao lưu trên trình duyệt này.";
        }

        var ageMs = lastMs ? Date.now() - lastMs : Infinity;
        var isFresh = Boolean(lastMs && ageMs >= -CLOCK_SKEW_MS && ageMs <= FRESH_WINDOW_MS);
        if (total === null) {
            healthBadge.className = "badge rounded-pill sf-backup-health-badge is-neutral";
            healthBadge.textContent = "Không kiểm tra được";
        } else if (total === 0) {
            healthBadge.className = "badge rounded-pill sf-backup-health-badge is-neutral";
            healthBadge.textContent = "Chưa có dữ liệu";
        } else if (isFresh) {
            healthBadge.className = "badge rounded-pill sf-backup-health-badge is-good";
            healthBadge.textContent = "Đã sao lưu gần đây";
        } else {
            healthBadge.className = "badge rounded-pill sf-backup-health-badge is-warn";
            healthBadge.textContent = "Nên sao lưu";
        }
    }

    async function loadBackupStatus() {
        if (!healthBadge) { return; }
        try {
            var response = await fetch("/api/backup/status", {
                method: "GET",
                cache: "no-store",
                credentials: "same-origin",
                headers: { "Accept": "application/json" }
            });
            if (!response.ok) {
                currentStatus = null;
                renderBackupHealth();
                return;
            }
            currentStatus = await response.json();
            renderBackupHealth();
        } catch (err) {
            currentStatus = null;
            renderBackupHealth();
        }
    }

    function setDownloadBusy(busy) {
        downloading = busy;
        if (!downloadLink) { return; }
        downloadLink.classList.toggle("disabled", busy);
        downloadLink.setAttribute("aria-disabled", busy ? "true" : "false");
        if (downloadSpinner) { downloadSpinner.hidden = !busy; }
        toggleButtonIcon(downloadLink, busy);
        if (downloadLabel) { downloadLabel.textContent = busy ? "Đang tạo bản sao lưu..." : "Tải bản sao lưu"; }
    }

    function showStatus(el, kind, message) {
        el.className = "alert mt-3 mb-0 alert-" + kind;
        el.textContent = message;
        el.hidden = false;
    }

    function hideStatus(el) {
        el.textContent = "";
        el.hidden = true;
    }

    function saveFlash(target, message) {
        try {
            window.sessionStorage.setItem(FLASH_KEY, JSON.stringify({ target: target, message: message }));
        } catch (err) { /* bo qua neu private mode */ }
    }

    function consumeFlash() {
        try {
            var raw = window.sessionStorage.getItem(FLASH_KEY);
            if (!raw) { return; }
            window.sessionStorage.removeItem(FLASH_KEY);
            var flash = JSON.parse(raw);
            if (!flash || !flash.message) { return; }
            showStatus(flash.target === "erase" ? eraseStatus : backupStatus, "success", flash.message);
        } catch (err) { /* bo qua */ }
    }

    function extractProblemMessage(problem, fallback) {
        if (!problem || typeof problem !== "object") {
            return fallback;
        }
        if (problem.errors && typeof problem.errors === "object") {
            var keys = Object.keys(problem.errors);
            for (var i = 0; i < keys.length; i += 1) {
                var list = problem.errors[keys[i]];
                if (Array.isArray(list) && list.length > 0 && typeof list[0] === "string") {
                    return list[0];
                }
            }
        }
        if (typeof problem.detail === "string" && problem.detail.trim() !== "") {
            return problem.detail;
        }
        return fallback;
    }

    function toggleButtonIcon(container, busy) {
        var icon = container ? container.querySelector("[data-sf-btn-icon]") : null;
        if (icon) { icon.hidden = busy; }
    }

    function setPreviewBusy(busy) {
        fileInput.disabled = busy;
        if (previewSpinner) { previewSpinner.hidden = !busy; }
        toggleButtonIcon(document.getElementById("sf-backup-file-label"), busy);
        if (fileText) { fileText.textContent = busy ? "Đang kiểm tra tệp..." : "Chọn tệp khôi phục (.json)"; }
    }

    function setRestoreBusy(busy) {
        restoring = busy;
        restoreConfirmBtn.disabled = busy;
        if (restoreSpinner) { restoreSpinner.hidden = !busy; }
        toggleButtonIcon(restoreConfirmBtn, busy);
        if (restoreLabel) { restoreLabel.textContent = busy ? "Đang khôi phục..." : "Khôi phục và ghi đè"; }
    }

    var erasing = false;

    function setEraseBusy(busy) {
        erasing = busy;
        eraseInput.disabled = busy;
        eraseSubmitBtn.disabled = busy || eraseInput.value.trim() !== ERASE_PHRASE;
        if (eraseSpinner) { eraseSpinner.hidden = !busy; }
        toggleButtonIcon(eraseSubmitBtn, busy);
        if (eraseLabel) { eraseLabel.textContent = busy ? "Đang xóa..." : "Xóa toàn bộ dữ liệu"; }
    }

    function renderCounts(counts) {
        previewCounts.replaceChildren();
        var zeroNames = [];
        for (var i = 0; i < TABLE_LABELS.length; i += 1) {
            var key = TABLE_LABELS[i][0];
            var label = TABLE_LABELS[i][1];
            var value = counts && typeof counts[key] === "number" ? counts[key] : 0;
            if (value === 0) {
                zeroNames.push(label);
                continue;
            }

            var li = document.createElement("li");
            li.className = "list-group-item d-flex justify-content-between align-items-center px-0";

            var nameSpan = document.createElement("span");
            nameSpan.textContent = label;

            var countBadge = document.createElement("span");
            countBadge.className = "badge rounded-pill sf-backup-count-badge";
            countBadge.textContent = String(value);

            li.appendChild(nameSpan);
            li.appendChild(countBadge);
            previewCounts.appendChild(li);
        }

        if (previewZeros) {
            if (zeroNames.length === TABLE_LABELS.length) {
                previewZeros.textContent = "Tệp sao lưu này không chứa bản ghi dữ liệu nào (chỉ có cài đặt).";
                previewZeros.hidden = false;
            } else if (zeroNames.length > 0) {
                previewZeros.textContent = "Không có bản ghi: " + zeroNames.join(", ") + ".";
                previewZeros.hidden = false;
            } else {
                previewZeros.hidden = true;
            }
        }
    }

    fileInput.addEventListener("change", async function () {
        hideStatus(backupStatus);
        hideStatus(modalError);
        pendingRawJson = null;

        var file = fileInput.files && fileInput.files[0];
        fileInput.value = "";
        if (!file) {
            return;
        }

        if (file.size > MAX_BYTES) {
            showStatus(backupStatus, "danger", "Tệp sao lưu vượt quá giới hạn tối đa 5 MB.");
            return;
        }

        setPreviewBusy(true);
        var raw;
        try {
            raw = await file.text();
            JSON.parse(raw);
        } catch (err) {
            setPreviewBusy(false);
            showStatus(backupStatus, "danger", "Tệp không phải định dạng JSON hợp lệ.");
            return;
        }

        try {
            var response = await fetch("/api/backup/preview", {
                method: "POST",
                headers: { "Content-Type": "application/json", "Accept": "application/json" },
                body: raw,
                credentials: "same-origin"
            });

            var payload = await response.json().catch(function () { return null; });
            if (!response.ok) {
                showStatus(backupStatus, "danger", extractProblemMessage(payload, "Tệp sao lưu không hợp lệ."));
                return;
            }

            pendingRawJson = raw;
            previewMeta.textContent = "Định dạng phiên bản " + String(payload.formatVersion) + " · " + file.name;
            renderCounts(payload.counts);
            if (previewModal) {
                previewModal.show();
            }
        } catch (err) {
            showStatus(backupStatus, "danger", "Không kết nối được máy chủ để kiểm tra tệp sao lưu.");
        } finally {
            setPreviewBusy(false);
        }
    });

    previewModalEl.addEventListener("hide.bs.modal", function (event) {
        if (restoring) {
            event.preventDefault();
        }
    });

    restoreConfirmBtn.addEventListener("click", async function () {
        if (!pendingRawJson || restoring) {
            return;
        }

        setRestoreBusy(true);
        hideStatus(modalError);
        try {
            var response = await fetch("/api/backup/restore", {
                method: "POST",
                headers: { "Content-Type": "application/json", "Accept": "application/json" },
                body: pendingRawJson,
                credentials: "same-origin"
            });
            var payload = await response.json().catch(function () { return null; });
            if (!response.ok) {
                showStatus(modalError, "danger", extractProblemMessage(payload, "Khôi phục dữ liệu thất bại."));
                return;
            }

            pendingRawJson = null;
            recordBackupNow();
            setRestoreBusy(false);
            if (previewModal) {
                previewModal.hide();
            }
            saveFlash("backup", "Đã khôi phục toàn bộ dữ liệu thành công.");
            window.location.reload();
        } catch (err) {
            showStatus(modalError, "danger", "Không kết nối được máy chủ. Dữ liệu cũ vẫn được giữ nguyên.");
        } finally {
            setRestoreBusy(false);
        }
    });

    previewModalEl.addEventListener("hidden.bs.modal", function () {
        pendingRawJson = null;
        hideStatus(modalError);
    });

    eraseInput.addEventListener("input", function () {
        if (erasing) { return; }
        eraseSubmitBtn.disabled = eraseInput.value.trim() !== ERASE_PHRASE;
        hideStatus(eraseStatus);
    });

    eraseForm.addEventListener("submit", async function (event) {
        event.preventDefault();
        if (erasing || eraseSubmitBtn.disabled) {
            return;
        }

        setEraseBusy(true);
        hideStatus(eraseStatus);
        try {
            var response = await fetch("/api/data/erase", {
                method: "POST",
                headers: { "Content-Type": "application/json", "Accept": "application/json" },
                body: JSON.stringify({ confirmText: eraseInput.value }),
                credentials: "same-origin"
            });

            if (response.status === 204) {
                eraseInput.value = "";
                clearBackupMetadata();
                saveFlash("erase", "Đã xóa toàn bộ dữ liệu và đặt lại cài đặt mặc định.");
                window.location.reload();
                return;
            }

            var payload = await response.json().catch(function () { return null; });
            showStatus(eraseStatus, "danger", extractProblemMessage(payload, "Không thể xóa dữ liệu. Hãy thử lại."));
            setEraseBusy(false);
        } catch (err) {
            showStatus(eraseStatus, "danger", "Không kết nối được máy chủ. Dữ liệu chưa bị xóa.");
            setEraseBusy(false);
        }
    });

    if (downloadLink) {
        downloadLink.addEventListener("click", async function (event) {
            event.preventDefault();
            if (downloading) { return; }
            hideStatus(backupStatus);
            setDownloadBusy(true);
            try {
                var response = await fetch(downloadLink.getAttribute("href") || "/api/backup", {
                    method: "GET",
                    cache: "no-store",
                    credentials: "same-origin"
                });
                if (!response.ok) {
                    var problem = await response.json().catch(function () { return null; });
                    var fallback = response.status === 401
                        ? "Phiên học chưa sẵn sàng. Hãy tải lại trang rồi thử lại."
                        : "Không tải được bản sao lưu. Hãy thử lại.";
                    showStatus(backupStatus, "danger", extractProblemMessage(problem, fallback));
                    return;
                }
                var contentType = response.headers.get("Content-Type") || "";
                if (contentType.toLowerCase().indexOf("application/json") === -1) {
                    showStatus(backupStatus, "danger", "Phản hồi bản sao lưu không hợp lệ. Hãy thử lại.");
                    return;
                }
                var blob = await response.blob();
                var fileName = parseDownloadFileName(response.headers.get("Content-Disposition"));
                var objectUrl = window.URL.createObjectURL(blob);
                var anchor = document.createElement("a");
                anchor.href = objectUrl;
                anchor.download = fileName;
                anchor.hidden = true;
                document.body.appendChild(anchor);
                anchor.click();
                document.body.removeChild(anchor);
                window.setTimeout(function () { window.URL.revokeObjectURL(objectUrl); }, 15000);

                recordBackupNow();
                renderBackupHealth();
                showStatus(backupStatus, "success", "Đã tải bản sao lưu thành công.");
            } catch (err) {
                showStatus(backupStatus, "danger", "Không kết nối được máy chủ để tải bản sao lưu.");
            } finally {
                setDownloadBusy(false);
            }
        });
    }

    consumeFlash();
    void loadBackupStatus();
})();
