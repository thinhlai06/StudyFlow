(function () {
    "use strict";

    var MAX_BYTES = 5 * 1024 * 1024;
    var ERASE_PHRASE = "XÓA TOÀN BỘ";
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
    var backupStatus = document.getElementById("sf-backup-status");
    var previewModalEl = document.getElementById("sf-backup-preview-modal");
    var previewMeta = document.getElementById("sf-backup-preview-meta");
    var previewCounts = document.getElementById("sf-backup-preview-counts");
    var modalError = document.getElementById("sf-backup-modal-error");
    var restoreConfirmBtn = document.getElementById("sf-backup-restore-confirm");

    var eraseForm = document.getElementById("sf-erase-form");
    var eraseInput = document.getElementById("sf-erase-input");
    var eraseSubmitBtn = document.getElementById("sf-erase-submit");
    var eraseStatus = document.getElementById("sf-erase-status");

    if (!fileInput || !previewModalEl || !eraseForm) {
        return;
    }

    var previewModal = window.bootstrap ? window.bootstrap.Modal.getOrCreateInstance(previewModalEl) : null;
    var pendingRawJson = null;

    function showStatus(el, kind, message) {
        el.className = "alert mt-3 mb-0 alert-" + kind;
        el.textContent = message;
        el.hidden = false;
    }

    function hideStatus(el) {
        el.textContent = "";
        el.hidden = true;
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

    function renderCounts(counts) {
        previewCounts.replaceChildren();
        for (var i = 0; i < TABLE_LABELS.length; i += 1) {
            var key = TABLE_LABELS[i][0];
            var label = TABLE_LABELS[i][1];
            var value = counts && typeof counts[key] === "number" ? counts[key] : 0;

            var li = document.createElement("li");
            li.className = "list-group-item d-flex justify-content-between align-items-center px-0";

            var nameSpan = document.createElement("span");
            nameSpan.textContent = label;

            var countBadge = document.createElement("span");
            countBadge.className = "badge rounded-pill text-bg-secondary";
            countBadge.textContent = String(value);

            li.appendChild(nameSpan);
            li.appendChild(countBadge);
            previewCounts.appendChild(li);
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

        var raw;
        try {
            raw = await file.text();
            JSON.parse(raw);
        } catch (err) {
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
        }
    });

    restoreConfirmBtn.addEventListener("click", async function () {
        if (!pendingRawJson || restoreConfirmBtn.disabled) {
            return;
        }

        restoreConfirmBtn.disabled = true;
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
            if (previewModal) {
                previewModal.hide();
            }
            showStatus(backupStatus, "success", "Đã khôi phục toàn bộ dữ liệu thành công.");
            window.setTimeout(function () { window.location.reload(); }, 600);
        } catch (err) {
            showStatus(modalError, "danger", "Không kết nối được máy chủ. Dữ liệu cũ vẫn được giữ nguyên.");
        } finally {
            restoreConfirmBtn.disabled = false;
        }
    });

    previewModalEl.addEventListener("hidden.bs.modal", function () {
        pendingRawJson = null;
        hideStatus(modalError);
    });

    eraseInput.addEventListener("input", function () {
        eraseSubmitBtn.disabled = eraseInput.value.trim() !== ERASE_PHRASE;
        hideStatus(eraseStatus);
    });

    eraseForm.addEventListener("submit", async function (event) {
        event.preventDefault();
        if (eraseSubmitBtn.disabled) {
            return;
        }

        eraseSubmitBtn.disabled = true;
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
                showStatus(eraseStatus, "success", "Đã xóa toàn bộ dữ liệu và đặt lại cài đặt mặc định.");
                window.setTimeout(function () { window.location.reload(); }, 600);
                return;
            }

            var payload = await response.json().catch(function () { return null; });
            showStatus(eraseStatus, "danger", extractProblemMessage(payload, "Không thể xóa dữ liệu. Hãy thử lại."));
            eraseSubmitBtn.disabled = eraseInput.value.trim() !== ERASE_PHRASE;
        } catch (err) {
            showStatus(eraseStatus, "danger", "Không kết nối được máy chủ. Dữ liệu chưa bị xóa.");
            eraseSubmitBtn.disabled = eraseInput.value.trim() !== ERASE_PHRASE;
        }
    });
})();
