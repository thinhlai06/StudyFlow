/*
  Trang /mon-hoc (US-04): danh sach mon, them, sua, xoa co xac nhan neu ro he qua.
  - Ba trang thai: dang tai (khung xuong, chi hien neu cho tren 300 ms), trong, loi tai (kem "Thu lai").
  - Du lieu nguoi dung (ten mon) chi duoc ghi vao DOM bang textContent hoac setAttribute, khong chen chuoi HTML.
  - Loi tu API (ProblemDetails.errors, khoa camelCase) gan vao dung o; 409 la "Mon nay da co.".
*/
(function () {
    'use strict';

    var root = document.querySelector('[data-sf-subjects]');
    if (!root) { return; }

    // 8 mau cua bang mau mon hoc (docs/ux/design-tokens.md), dung thu tu de chon mau mac dinh cho mon moi.
    var PALETTE = ['#2563EB', '#DB2777', '#059669', '#D97706', '#7C3AED', '#DC2626', '#0891B2', '#65A30D'];

    var stateEls = root.querySelectorAll('[data-sf-state]');
    var rowsEl = document.getElementById('sf-subject-rows');
    var rowTemplate = document.getElementById('sf-subject-row');
    var toastsEl = document.getElementById('sf-subject-toasts');

    var modalEl = document.getElementById('sf-subject-modal');
    var modal = bootstrap.Modal.getOrCreateInstance(modalEl);
    var form = document.getElementById('sf-subject-form');
    var modalTitle = document.getElementById('sf-subject-modal-title');
    var nameInput = document.getElementById('sf-subject-name');
    var nameError = document.getElementById('sf-subject-name-error');
    var colorError = document.getElementById('sf-subject-color-error');
    var formError = document.getElementById('sf-subject-form-error');
    var saveButton = document.getElementById('sf-subject-save');

    var deleteEl = document.getElementById('sf-subject-delete-modal');
    var deleteModal = bootstrap.Modal.getOrCreateInstance(deleteEl);
    var deleteTitle = document.getElementById('sf-subject-delete-title');
    var deleteImpact = document.getElementById('sf-subject-delete-impact');
    var deleteCancel = document.getElementById('sf-subject-delete-cancel');
    var deleteConfirm = document.getElementById('sf-subject-delete-confirm');

    var items = [];
    var editingId = null;
    var deletingId = null;
    var saving = false;

    // ---------- Trang thai trang ----------
    function show(state) {
        for (var i = 0; i < stateEls.length; i++) {
            stateEls[i].hidden = stateEls[i].getAttribute('data-sf-state') !== state;
        }
    }

    function formatDuration(minutes) {
        var h = Math.floor(minutes / 60);
        var m = minutes % 60;
        if (h === 0) { return m + ' phút'; }
        if (m === 0) { return h + ' giờ'; }
        return h + ' giờ ' + m + ' phút';
    }

    function render() {
        while (rowsEl.firstChild) { rowsEl.removeChild(rowsEl.firstChild); }
        items.forEach(function (subject) {
            var row = rowTemplate.content.firstElementChild.cloneNode(true);
            row.querySelector('[data-sf-dot]').setAttribute('data-subject-color', subject.colorHex);
            row.querySelector('[data-sf-name]').textContent = subject.name;
            row.querySelector('[data-sf-tasks]').textContent = subject.taskCount + ' việc';
            row.querySelector('[data-sf-cards]').textContent = subject.cardCount + ' thẻ';
            row.querySelector('[data-sf-minutes]').textContent = formatDuration(subject.studyMinutes);

            var edit = row.querySelector('[data-sf-edit]');
            edit.setAttribute('aria-label', 'Sửa môn ' + subject.name);
            edit.setAttribute('title', 'Sửa môn ' + subject.name);
            edit.addEventListener('click', function () { openEdit(subject); });

            var del = row.querySelector('[data-sf-delete]');
            del.setAttribute('aria-label', 'Xóa môn ' + subject.name);
            del.setAttribute('title', 'Xóa môn ' + subject.name);
            del.addEventListener('click', function () { openDelete(subject); });

            var focusLink = row.querySelector('[data-sf-focus-link]');
            if (focusLink) {
                focusLink.href = '/tap-trung?subjectId=' + encodeURIComponent(subject.id);
                focusLink.setAttribute('aria-label', 'Tập trung môn ' + subject.name);
            }

            rowsEl.appendChild(row);
        });
        show(items.length ? 'list' : 'empty');
    }

    // showSkeleton: hien khung xuong ngay lap tuc cho lan tai dau va "Thu lai" de tranh nhay man hinh trang (BUG-36).
    function load(showSkeleton) {
        if (showSkeleton) { show('loading'); }
        return fetch('/api/subjects', { headers: { 'Accept': 'application/json' } })
            .then(function (response) {
                if (!response.ok) { throw new Error('http ' + response.status); }
                return response.json();
            })
            .then(function (data) {
                items = data;
                render();
            })
            .catch(function () {
                show('error');
            });
    }

    // ---------- Thong bao nhanh ----------
    function toast(message, isError) {
        var el = document.createElement('div');
        el.className = 'toast align-items-center border-0 ' + (isError ? 'text-bg-danger' : 'text-bg-success');
        el.setAttribute('role', isError ? 'alert' : 'status');
        el.setAttribute('aria-live', isError ? 'assertive' : 'polite');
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
        // Thanh cong tu tat sau 4 giay; loi khong tu tat cho den khi nguoi dung dong (docs/ux/components.md).
        var instance = new bootstrap.Toast(el, { autohide: !isError, delay: 4000 });
        el.addEventListener('hidden.bs.toast', function () { el.remove(); });
        instance.show();
    }

    // ---------- Modal them / sua ----------
    function colorRadios() { return form.querySelectorAll('input[name="colorHex"]'); }

    function setColor(hex) {
        colorRadios().forEach(function (radio) { radio.checked = radio.value === hex; });
    }

    function selectedColor() {
        var checked = form.querySelector('input[name="colorHex"]:checked');
        return checked ? checked.value : '';
    }

    function nextColor() {
        var used = {};
        items.forEach(function (s) { used[s.colorHex] = true; });
        for (var i = 0; i < PALETTE.length; i++) {
            if (!used[PALETTE[i]]) { return PALETTE[i]; }
        }
        return PALETTE[items.length % PALETTE.length];
    }

    function clearErrors() {
        nameInput.classList.remove('is-invalid');
        nameInput.removeAttribute('aria-invalid');
        nameError.textContent = '';
        colorError.textContent = '';
        colorError.hidden = true;
        formError.textContent = '';
        formError.hidden = true;
    }

    function setBusy(button, busy) {
        var spinner = button.querySelector('.spinner-border');
        button.disabled = busy;
        if (spinner) { spinner.hidden = !busy; }
    }

    function openCreate() {
        editingId = null;
        clearErrors();
        modalTitle.textContent = 'Thêm môn học';
        nameInput.value = '';
        setColor(nextColor());
        modal.show();
    }

    function openEdit(subject) {
        editingId = subject.id;
        clearErrors();
        modalTitle.textContent = 'Sửa môn học';
        nameInput.value = subject.name;
        setColor(subject.colorHex);
        modal.show();
    }

    modalEl.addEventListener('shown.bs.modal', function () { nameInput.focus(); nameInput.select(); });

    function showFieldError(field, message) {
        if (field === 'name') {
            nameInput.classList.add('is-invalid');
            nameInput.setAttribute('aria-invalid', 'true');
            nameError.textContent = message;
        } else if (field === 'colorHex') {
            colorError.textContent = message;
            colorError.hidden = false;
        } else {
            formError.textContent = message;
            formError.hidden = false;
        }
    }

    function applyProblem(response, problem) {
        if (response.status === 409) {
            showFieldError('name', (problem && problem.detail) || 'Môn này đã có.');
            return;
        }
        var errors = problem && problem.errors;
        if (response.status === 400 && errors) {
            Object.keys(errors).forEach(function (field) {
                showFieldError(field, errors[field][0]);
            });
            return;
        }
        if (response.status === 404) {
            showFieldError('', 'Môn này không còn nữa. Danh sách đã được tải lại.');
            load(false);
            return;
        }
        showFieldError('', 'Không lưu được môn. Hãy thử lại.');
    }

    form.addEventListener('submit', function (e) {
        e.preventDefault();
        if (saving) { return; }
        clearErrors();
        saving = true;
        setBusy(saveButton, true);

        var isEdit = editingId !== null;
        fetch(isEdit ? '/api/subjects/' + encodeURIComponent(editingId) : '/api/subjects', {
            method: isEdit ? 'PUT' : 'POST',
            headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
            body: JSON.stringify({ name: nameInput.value, colorHex: selectedColor() })
        }).then(function (response) {
            if (response.ok) {
                modal.hide();
                toast(isEdit ? 'Đã lưu môn học' : 'Đã thêm môn học', false);
                return load(false);
            }
            return response.json().catch(function () { return null; }).then(function (problem) {
                applyProblem(response, problem);
            });
        }).catch(function () {
            showFieldError('', 'Không kết nối được máy chủ. Hãy thử lại.');
        }).then(function () {
            saving = false;
            setBusy(saveButton, false);
        });
    });

    // ---------- Modal xoa ----------
    function impactText(subject) {
        var parts = [];
        if (subject.taskCount > 0) { parts.push(subject.taskCount + ' việc'); }
        if (subject.cardCount > 0) { parts.push(subject.cardCount + ' thẻ'); }
        if (subject.studyMinutes > 0) { parts.push(formatDuration(subject.studyMinutes) + ' đã học'); }

        var list;
        if (parts.length > 1) {
            list = parts.slice(0, -1).join(', ') + ' và ' + parts[parts.length - 1];
        } else {
            list = parts[0] || '';
        }
        return list
            ? list + ' sẽ chuyển về Không gắn môn.'
            : 'Môn này chưa có việc, thẻ hay giờ học nào gắn vào. Sự kiện và Plan gắn môn (nếu có) cũng chuyển về Không gắn môn.';
    }

    function openDelete(subject) {
        deletingId = subject.id;
        deleteTitle.textContent = 'Xóa môn ' + subject.name + '?';
        deleteImpact.textContent = impactText(subject);
        setBusy(deleteConfirm, false);
        deleteModal.show();
    }

    // "Huy" nhan focus truoc, de bam nham Enter khong xoa (docs/ux/components.md, "Hop thoai xac nhan").
    deleteEl.addEventListener('shown.bs.modal', function () { deleteCancel.focus(); });

    deleteConfirm.addEventListener('click', function () {
        if (!deletingId || deleteConfirm.disabled) { return; }
        setBusy(deleteConfirm, true);
        fetch('/api/subjects/' + encodeURIComponent(deletingId), { method: 'DELETE' })
            .then(function (response) {
                if (response.status === 204 || response.status === 404) {
                    deleteModal.hide();
                    toast('Đã xóa môn học', false);
                    return load(false);
                }
                toast('Không xóa được môn. Hãy thử lại.', true);
                return null;
            })
            .catch(function () { toast('Không kết nối được máy chủ. Hãy thử lại.', true); })
            .then(function () { setBusy(deleteConfirm, false); });
    });

    // ---------- Khoi dong ----------
    document.getElementById('sf-subject-add').addEventListener('click', openCreate);
    document.getElementById('sf-subject-add-empty').addEventListener('click', openCreate);
    document.getElementById('sf-subject-retry').addEventListener('click', function () { load(true); });
    load(true);
})();
