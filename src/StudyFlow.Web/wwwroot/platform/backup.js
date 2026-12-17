(function () {
    "use strict";

    var MAX_BYTES = 5 * 1024 * 1024;
    var ERASE_PHRASE = "XÓA TOÀN BỘ";
    var FLASH_KEY = "studyflow.settings.flash";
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

    consumeFlash();
})();
