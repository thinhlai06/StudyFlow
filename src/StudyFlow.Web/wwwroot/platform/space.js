// US-02: khong gian an danh moi. Chi duoc nap khi server vua tao khong gian (xem _Layout.cshtml).
// 1) Gui mui gio IANA cua trinh duyet dung mot lan (R2). 2) Hien modal chao (chua co co welcomed) hoac banner (da co co).
// Du lieu nguoi dung chi gan bang textContent hoac value, khong chen HTML.
(function () {
    'use strict';

    var WELCOMED_KEY = 'studyflow.welcomed';
    var SETTINGS_URL = '/api/settings';

    function wasWelcomed() {
        try { return window.localStorage.getItem(WELCOMED_KEY) === '1'; } catch (e) { return false; }
    }

    function markWelcomed() {
        try { window.localStorage.setItem(WELCOMED_KEY, '1'); } catch (e) { /* che do rieng tu: bo qua */ }
    }

    function patchSettings(body) {
        return window.fetch(SETTINGS_URL, {
            method: 'PATCH',
            credentials: 'same-origin',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(body)
        });
    }

    function sendTimeZoneOnce() {
        var zone;
        try { zone = Intl.DateTimeFormat().resolvedOptions().timeZone; } catch (e) { return; }
        if (!zone) { return; }
        // That bai thi giu mac dinh Asia/Ho_Chi_Minh den khi nguoi dung doi (US-05); khong thu lai.
        patchSettings({ timeZone: zone }).catch(function () { });
    }

    function errorText(response) {
        return response.json().then(function (problem) {
            var fieldErrors = problem && problem.errors && problem.errors.displayName;
            return (fieldErrors && fieldErrors[0]) || (problem && problem.detail) || 'Không lưu được tên. Hãy thử lại.';
        }, function () { return 'Không lưu được tên. Hãy thử lại.'; });
    }

    function showBanner() {
        var banner = document.getElementById('sf-space-banner');
        if (banner) { banner.hidden = false; }
    }

    function showWelcome() {
        var element = document.getElementById('sf-welcome-modal');
        var form = document.getElementById('sf-welcome-form');
        var input = document.getElementById('sf-welcome-name');
        var feedback = document.getElementById('sf-welcome-error');
        var submit = document.getElementById('sf-welcome-submit');
        if (!element || !form || !input || !feedback || !submit || !window.bootstrap) { return; }

        var spinner = submit.querySelector('.spinner-border');
        var modal = new window.bootstrap.Modal(element);

        function setBusy(busy) {
            submit.disabled = busy;
            input.disabled = busy;
            if (spinner) { spinner.hidden = !busy; }
        }

        // Dong bang cach nao (Bat dau, Bo qua, Esc, bam ra ngoai) cung dat co welcomed.
        element.addEventListener('hidden.bs.modal', markWelcomed);
        element.addEventListener('shown.bs.modal', function () { input.focus(); });

        form.addEventListener('submit', function (event) {
            event.preventDefault();
            var name = input.value.trim();
            input.classList.remove('is-invalid');
            feedback.textContent = '';
            if (name === '') { modal.hide(); return; }

            setBusy(true);
            patchSettings({ displayName: name }).then(function (response) {
                if (response.ok) {
                    setBusy(false);
                    if (window.location.pathname === '/' || window.location.pathname === '') {
                        var heading = document.querySelector('.sf-page-title');
                        if (heading) {
                            var base = heading.textContent.trim();
                            var greeting = base.indexOf(',') !== -1 ? base.slice(0, base.indexOf(',')) : base;
                            var updated = (greeting || 'Xin chào') + ', ' + name;
                            heading.textContent = updated;
                            document.title = updated + ' - StudyFlow';
                        }
                    }
                    modal.hide();
                    return;
                }
                return errorText(response).then(function (message) {
                    setBusy(false);
                    feedback.textContent = message;
                    input.classList.add('is-invalid');
                    input.focus();
                });
            }).catch(function () {
                setBusy(false);
                feedback.textContent = 'Không lưu được tên. Hãy thử lại.';
                input.classList.add('is-invalid');
                input.focus();
            });
        });

        modal.show();
    }

    sendTimeZoneOnce();
    if (wasWelcomed()) { showBanner(); } else { showWelcome(); }
}());
