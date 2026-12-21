// US-23: Nhap the hang loat tu van ban hoac tep UTF-8, xem truoc va nhap nguyen tu.
// Chi dung DOM/textContent an toan, khong chen chuoi HTML danh dau.
(function () {
    'use strict';

    var root = document.getElementById('sf-cards');
    var modalEl = document.getElementById('sf-import-modal');
    var openBtn = document.getElementById('sf-import-open');
    if (!root || !modalEl || !openBtn) { return; }

    var deckId = root.dataset.deckId;
    var modal = new bootstrap.Modal(modalEl);

    var fileInput = document.getElementById('sf-import-file');
    var fileBtn = document.getElementById('sf-import-file-btn');
    var fileNameEl = document.getElementById('sf-import-file-name');
    var textEl = document.getElementById('sf-import-text');
    var textErrEl = document.getElementById('sf-import-text-error');
    var bannerEl = document.getElementById('sf-import-banner');
    var previewBox = document.getElementById('sf-import-preview');
    var summaryEl = document.getElementById('sf-import-summary');
    var errorsEl = document.getElementById('sf-import-errors');
    var previewBtn = document.getElementById('sf-import-preview-btn');
    var submitBtn = document.getElementById('sf-import-submit-btn');
    var submitLabel = document.getElementById('sf-import-submit-label');
    var toastsEl = document.getElementById('sf-card-toasts');

    var sepInputs = modalEl.querySelectorAll('input[name="sf-import-sep"]');
    var dupInputs = modalEl.querySelectorAll('input[name="sf-import-dup"]');

    var lastPreview = null;
    var busy = false;
    var returnFocusEl = null;

    function selectedValue(inputs, fallback) {
        for (var i = 0; i < inputs.length; i++) {
            if (inputs[i].checked) { return inputs[i].value; }
        }
        return fallback;
    }

    function setBusy(btn, isBusy) {
        btn.disabled = isBusy;
        if (isBusy) {
            btn.setAttribute('aria-busy', 'true');
        } else {
            btn.removeAttribute('aria-busy');
        }
        var spinner = btn.querySelector('.spinner-border');
        if (spinner) { spinner.hidden = !isBusy; }
    }

    function showErrorToast(message) {
        if (!toastsEl) { return; }
        var el = document.createElement('div');
        el.className = 'toast align-items-center border-0 text-bg-danger';
        el.setAttribute('role', 'alert');
        el.setAttribute('aria-live', 'assertive');
        el.setAttribute('aria-atomic', 'true');
        var flex = document.createElement('div');
        flex.className = 'd-flex';
        var body = document.createElement('div');
        body.className = 'toast-body';
        body.textContent = message;
        var close = document.createElement('button');
        close.type = 'button';
        close.className = 'btn-close btn-close-white me-2 m-auto';
        close.setAttribute('data-bs-dismiss', 'toast');
        close.setAttribute('aria-label', 'Đóng');
        flex.appendChild(body);
        flex.appendChild(close);
        el.appendChild(flex);
        toastsEl.appendChild(el);
        var instance = new bootstrap.Toast(el, { autohide: false });
        el.addEventListener('hidden.bs.toast', function () { el.remove(); });
        instance.show();
    }

    function clearErrors() {
        textEl.classList.remove('is-invalid');
        textErrEl.textContent = '';
        bannerEl.hidden = true;
        bannerEl.textContent = '';
    }

    function updateSubmitButton() {
        if (!lastPreview || busy) {
            submitBtn.disabled = true;
            if (!lastPreview) {
                submitLabel.textContent = 'Nhập thẻ';
            }
            return;
        }

        var policy = selectedValue(dupInputs, 'Skip');
        var count = policy === 'AddAnyway'
            ? lastPreview.validCount + lastPreview.duplicateCount
            : lastPreview.validCount;

        submitLabel.textContent = count > 0 ? 'Nhập ' + count + ' thẻ' : 'Nhập thẻ';
        submitBtn.disabled = count <= 0;
    }

    function invalidatePreview() {
        lastPreview = null;
        previewBox.hidden = true;
        errorsEl.replaceChildren();
        updateSubmitButton();
    }

    function focusTextareaLine(lineNumber) {
        var text = textEl.value || '';
        var lines = text.split('\n');
        var targetIndex = Math.max(0, Math.min(lines.length - 1, (Number(lineNumber) || 1) - 1));
        var start = 0;
        for (var i = 0; i < targetIndex; i++) {
            start += lines[i].length + 1;
        }
        var end = start + lines[targetIndex].length;
        textEl.focus();
        textEl.setSelectionRange(start, end);
        if (lines.length > 1) {
            var ratio = targetIndex / lines.length;
            textEl.scrollTop = Math.max(0, Math.round(textEl.scrollHeight * ratio - textEl.clientHeight / 3));
        }
    }

    function renderPreview(preview) {
        lastPreview = preview;
        var errCount = preview.errors ? preview.errors.length : 0;
        var summary = preview.validCount + ' thẻ hợp lệ, ' + preview.duplicateCount + ' trùng';
        if (errCount > 0) {
            summary += ', ' + errCount + ' lỗi';
        }
        summaryEl.textContent = summary;

        errorsEl.replaceChildren();
        if (errCount > 0) {
            for (var i = 0; i < errCount; i++) {
                (function (err) {
                    var li = document.createElement('li');
                    var btn = document.createElement('button');
                    btn.type = 'button';
                    btn.className = 'sf-import-error-link';
                    btn.textContent = 'Dòng ' + err.line;
                    btn.addEventListener('click', function () {
                        focusTextareaLine(err.line);
                    });
                    li.appendChild(btn);
                    li.appendChild(document.createTextNode(': ' + err.message));
                    errorsEl.appendChild(li);
                })(preview.errors[i]);
            }
            errorsEl.hidden = false;
        } else {
            errorsEl.hidden = true;
        }

        previewBox.hidden = false;
        updateSubmitButton();
    }

    function parseProblem(response) {
        return response.json().catch(function () { return null; }).then(function (data) {
            return { status: response.status, data: data };
        });
    }

    function handleFailure(err) {
        if (!err || !err.status) {
            showErrorToast('Không kết nối được máy chủ. Văn bản của bạn vẫn được giữ nguyên.');
            bannerEl.textContent = 'Không kết nối được máy chủ. Hãy kiểm tra mạng và thử lại.';
            bannerEl.hidden = false;
            return;
        }

        var data = err.data || {};
        if (err.status === 400 && data.errors && data.errors.text && data.errors.text.length > 0) {
            textEl.classList.add('is-invalid');
            textErrEl.textContent = data.errors.text[0];
            textEl.focus();
            return;
        }

        var message = data.detail || data.title || 'Không thể xử lý yêu cầu. Hãy thử lại.';
        bannerEl.textContent = message;
        bannerEl.hidden = false;
        showErrorToast(message);
    }

    function runPreview() {
        if (busy) { return; }
        clearErrors();

        if (!textEl.value.trim()) {
            textEl.classList.add('is-invalid');
            textErrEl.textContent = 'Cần có nội dung văn bản để xem trước.';
            invalidatePreview();
            textEl.focus();
            return;
        }

        busy = true;
        setBusy(previewBtn, true);
        updateSubmitButton();

        fetch('/api/decks/' + encodeURIComponent(deckId) + '/cards/import/preview', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
            body: JSON.stringify({
                text: textEl.value,
                separator: selectedValue(sepInputs, 'Tab'),
                duplicates: selectedValue(dupInputs, 'Skip')
            })
        })
            .then(function (response) {
                if (!response.ok) {
                    return parseProblem(response).then(function (problem) { throw problem; });
                }
                return response.json();
            })
            .then(function (preview) {
                renderPreview(preview);
            })
            .catch(handleFailure)
            .then(function () {
                busy = false;
                setBusy(previewBtn, false);
                updateSubmitButton();
            });
    }

    function runImport() {
        if (busy || !lastPreview) { return; }
        clearErrors();
        busy = true;
        previewBtn.disabled = true;
        setBusy(submitBtn, true);
        submitLabel.textContent = 'Đang nhập...';

        fetch('/api/decks/' + encodeURIComponent(deckId) + '/cards/import', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
            body: JSON.stringify({
                text: textEl.value,
                separator: selectedValue(sepInputs, 'Tab'),
                duplicates: selectedValue(dupInputs, 'Skip')
            })
        })
            .then(function (response) {
                if (!response.ok) {
                    return parseProblem(response).then(function (problem) { throw problem; });
                }
                return response.json();
            })
            .then(function (result) {
                lastPreview = null;
                previewBox.hidden = true;
                errorsEl.replaceChildren();
                textEl.value = '';
                fileNameEl.textContent = 'Chưa chọn tệp';
                modal.hide();
                document.dispatchEvent(new CustomEvent('sf:cards-imported', { detail: result }));
            })
            .catch(handleFailure)
            .then(function () {
                busy = false;
                previewBtn.disabled = false;
                setBusy(submitBtn, false);
                updateSubmitButton();
            });
    }

    openBtn.addEventListener('click', function () {
        returnFocusEl = openBtn;
        clearErrors();
        updateSubmitButton();
        modal.show();
    });

    modalEl.addEventListener('shown.bs.modal', function () {
        textEl.focus();
    });

    modalEl.addEventListener('hidden.bs.modal', function () {
        if (returnFocusEl && document.contains(returnFocusEl)) {
            returnFocusEl.focus();
        }
        returnFocusEl = null;
    });

    fileBtn.addEventListener('click', function () {
        fileInput.value = '';
        fileInput.click();
    });

    fileInput.addEventListener('change', function () {
        var file = fileInput.files && fileInput.files[0];
        if (!file) { return; }

        clearErrors();
        fileNameEl.textContent = file.name;

        var reader = new FileReader();
        reader.onload = function () {
            textEl.value = typeof reader.result === 'string' ? reader.result : '';
            invalidatePreview();
        };
        reader.onerror = function () {
            showErrorToast('Không đọc được tệp đã chọn.');
        };
        reader.readAsText(file, 'UTF-8');
    });

    textEl.addEventListener('input', function () {
        clearErrors();
        invalidatePreview();
    });

    for (var i = 0; i < sepInputs.length; i++) {
        sepInputs[i].addEventListener('change', function () {
            clearErrors();
            invalidatePreview();
        });
    }

    for (var j = 0; j < dupInputs.length; j++) {
        dupInputs[j].addEventListener('change', function () {
            updateSubmitButton();
        });
    }

    previewBtn.addEventListener('click', runPreview);
    submitBtn.addEventListener('click', runImport);
})();
