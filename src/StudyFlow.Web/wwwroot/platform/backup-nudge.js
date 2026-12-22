/*
  Banner nhac sao luu thong minh tren trang Hom nay / (US-06 AC 9):
  - Chi hien khi totalRecords >= 15 VA (chua tung sao luu HOAC lan sao luu cuoi > 7 ngay) VA chua tam an 7 ngay.
  - Bam "Tai ban sao luu" tai file JSON va cap nhat moc sao luu, an banner tuc thi khong tai lai trang.
  - Chi dung DOM API va textContent, khong chen chuoi HTML.
*/
(function () {
    "use strict";

    var MIN_RECORDS = 15;
    var WINDOW_MS = 7 * 24 * 60 * 60 * 1000;
    var CLOCK_SKEW_MS = 5 * 60 * 1000;
    var LAST_BACKUP_KEY = "studyflow.backup.lastAt";
    var DISMISS_KEY = "studyflow.backup.nudgeDismissedUntil";
    var ISO_TIMESTAMP_PATTERN = /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}/;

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

    function readDismissedUntilMs() {
        try {
            var raw = window.localStorage.getItem(DISMISS_KEY);
            if (!raw || !/^\d+$/.test(raw)) { return null; }
            var parsed = Number(raw);
            if (!Number.isFinite(parsed) || parsed <= 0 || parsed > Date.now() + WINDOW_MS + CLOCK_SKEW_MS) {
                return null;
            }
            return parsed;
        } catch (err) {
            return null;
        }
    }

    function isFreshBackup(lastMs) {
        if (!lastMs) { return false; }
        var ageMs = Date.now() - lastMs;
        return ageMs >= -CLOCK_SKEW_MS && ageMs <= WINDOW_MS;
    }

    function recordBackupNow() {
        try {
            window.localStorage.setItem(LAST_BACKUP_KEY, new Date().toISOString());
            window.localStorage.removeItem(DISMISS_KEY);
        } catch (err) { /* bo qua neu private mode */ }
    }

    function snoozeSevenDays() {
        try {
            window.localStorage.setItem(DISMISS_KEY, String(Date.now() + WINDOW_MS));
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

    function initBanner(banner) {
        if (!banner || banner.dataset.sfBackupNudgeBound === "true") { return; }
        banner.dataset.sfBackupNudgeBound = "true";

        var textEl = banner.querySelector("[data-sf-backup-nudge-text]");
        var errorEl = banner.querySelector("[data-sf-backup-nudge-error]");
        var downloadBtn = banner.querySelector("[data-sf-backup-nudge-download]");
        var dismissBtn = banner.querySelector("[data-sf-backup-nudge-dismiss]");

        var dismissedUntil = readDismissedUntilMs();
        if (dismissedUntil && Date.now() < dismissedUntil) {
            return;
        }

        var lastBackupMs = readLastBackupMs();
        if (isFreshBackup(lastBackupMs)) {
            return;
        }

        var downloading = false;

        function setDownloadBusy(busy) {
            downloading = busy;
            if (!downloadBtn) { return; }
            downloadBtn.classList.toggle("disabled", busy);
            downloadBtn.setAttribute("aria-disabled", busy ? "true" : "false");
            var spinner = downloadBtn.querySelector(".spinner-border");
            var icon = downloadBtn.querySelector("[data-sf-btn-icon]");
            if (spinner) { spinner.hidden = !busy; }
            if (icon) { icon.hidden = busy; }
        }

        function hideBanner(moveFocus) {
            banner.hidden = true;
            if (moveFocus) {
                var mainEl = document.getElementById("main");
                if (mainEl) {
                    mainEl.focus({ preventScroll: true });
                }
            }
        }

        function renderBannerMessage(totalRecords, isStale) {
            if (!textEl) { return; }
            var countStrong = document.createElement("strong");
            countStrong.setAttribute("data-sf-backup-nudge-count", "");
            countStrong.textContent = String(totalRecords);

            if (isStale) {
                textEl.replaceChildren(
                    "Bản sao lưu gần nhất đã hơn 7 ngày. Tải bản mới để giữ an toàn ",
                    countStrong,
                    " bản ghi học tập hiện có."
                );
            } else {
                textEl.replaceChildren(
                    "Bạn đã tích lũy ",
                    countStrong,
                    " bản ghi học tập. Hãy tải bản sao lưu JSON để an tâm khi đổi thiết bị hoặc xóa cookie."
                );
            }
        }

        window.addEventListener("storage", function (event) {
            if (!event || (event.key !== LAST_BACKUP_KEY && event.key !== DISMISS_KEY)) { return; }
            var nextDismiss = readDismissedUntilMs();
            var nextLast = readLastBackupMs();
            if ((nextDismiss && Date.now() < nextDismiss) || isFreshBackup(nextLast)) {
                hideBanner(false);
            }
        });

        if (dismissBtn) {
            dismissBtn.addEventListener("click", function () {
                snoozeSevenDays();
                hideBanner(true);
            });
        }

        if (downloadBtn) {
            downloadBtn.addEventListener("click", async function (event) {
                event.preventDefault();
                if (downloading) { return; }
                if (errorEl) {
                    errorEl.textContent = "";
                    errorEl.hidden = true;
                }
                setDownloadBusy(true);
                try {
                    var response = await fetch(downloadBtn.getAttribute("href") || "/api/backup", {
                        method: "GET",
                        cache: "no-store",
                        credentials: "same-origin"
                    });
                    if (!response.ok) {
                        throw new Error(response.status === 401 ? "unauthorized" : "download_failed");
                    }
                    var contentType = response.headers.get("Content-Type") || "";
                    if (contentType.toLowerCase().indexOf("application/json") === -1) {
                        throw new Error("invalid_content_type");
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
                    hideBanner(true);
                } catch (err) {
                    if (errorEl) {
                        errorEl.textContent = err && err.message === "unauthorized"
                            ? "Phiên học chưa sẵn sàng. Hãy tải lại trang rồi thử lại."
                            : "Không tải được bản sao lưu. Hãy thử lại sau.";
                        errorEl.hidden = false;
                    }
                } finally {
                    setDownloadBusy(false);
                }
            });
        }

        fetch("/api/backup/status", {
            method: "GET",
            cache: "no-store",
            credentials: "same-origin",
            headers: { "Accept": "application/json" }
        })
            .then(function (response) { return response.ok ? response.json() : null; })
            .then(function (status) {
                if (!status || typeof status.totalRecords !== "number" || status.totalRecords < MIN_RECORDS) {
                    return;
                }
                var latestDismiss = readDismissedUntilMs();
                var latestBackup = readLastBackupMs();
                if ((latestDismiss && Date.now() < latestDismiss) || isFreshBackup(latestBackup)) {
                    return;
                }
                renderBannerMessage(status.totalRecords, Boolean(latestBackup));
                banner.hidden = false;
            })
            .catch(function () {
                // Im lang giu banner an khi mang gian doan.
            });
    }

    function boot() {
        var banners = document.querySelectorAll("[data-sf-backup-nudge]");
        for (var i = 0; i < banners.length; i += 1) {
            initBanner(banners[i]);
        }
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", boot);
    } else {
        boot();
    }
})();
