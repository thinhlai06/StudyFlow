/*
  Trang /the (US-21): danh sach bo the, tao, sua, xoa co xac nhan neu so the se mat.
  - Ba trang thai: dang tai (khung xuong, chi hien neu cho tren 300 ms), trong, loi tai (kem "Thu lai").
  - Du lieu nguoi dung (ten bo, mo ta, ten mon) chi duoc ghi vao DOM bang textContent hoac setAttribute, khong chen chuoi HTML.
  - Loi tu API (ProblemDetails.errors, khoa camelCase) gan vao dung o.
*/
(function () {
    'use strict';

    var root = document.querySelector('[data-sf-decks]');
    if (!root) { return; }

    var LOADING_DELAY_MS = 300;
    var DEFAULT_NEW_PER_DAY = 20;
    var DEFAULT_REVIEW_PER_DAY = 200;

    var stateEls = root.querySelectorAll('[data-sf-state]');
    var toolbarEl = document.getElementById('sf-deck-toolbar');
    var searchInput = document.getElementById('sf-deck-search');
    var dueOnlyBtn = document.getElementById('sf-deck-due-only');
    var countEl = document.getElementById('sf-deck-count');
    var clearFilterBtn = document.getElementById('sf-deck-clear-filter');
    var gridEl = document.getElementById('sf-deck-grid');
    var cardTemplate = document.getElementById('sf-deck-card');
    var toastsEl = document.getElementById('sf-deck-toasts');

    var modalEl = document.getElementById('sf-deck-modal');
    var modal = bootstrap.Modal.getOrCreateInstance(modalEl);
    var form = document.getElementById('sf-deck-form');
    var modalTitle = document.getElementById('sf-deck-modal-title');
    var nameInput = document.getElementById('sf-deck-name');
    var nameError = document.getElementById('sf-deck-name-error');
    var descInput = document.getElementById('sf-deck-description');
    var descError = document.getElementById('sf-deck-description-error');
    var subjectPickerEl = form.querySelector('[data-sf-subject-picker]');
    var subjectInput = subjectPickerEl ? subjectPickerEl.querySelector('[data-sf-subject-input]') : null;
    var subjectError = document.getElementById('sf-deck-subject-error');
    var optionsEl = document.getElementById('sf-deck-options');
    var newPerDayInput = document.getElementById('sf-deck-new-per-day');
    var newPerDayError = document.getElementById('sf-deck-new-per-day-error');
    var reviewPerDayInput = document.getElementById('sf-deck-review-per-day');
    var reviewPerDayError = document.getElementById('sf-deck-review-per-day-error');
    var formError = document.getElementById('sf-deck-form-error');
    var saveButton = document.getElementById('sf-deck-save');

    var deleteEl = document.getElementById('sf-deck-delete-modal');
    var deleteModal = bootstrap.Modal.getOrCreateInstance(deleteEl);
    var deleteTitle = document.getElementById('sf-deck-delete-title');
    var deleteImpact = document.getElementById('sf-deck-delete-impact');
    var deleteCancel = document.getElementById('sf-deck-delete-cancel');
    var deleteConfirm = document.getElementById('sf-deck-delete-confirm');

    var items = [];
    var subjectMap = {};
    var searchTerm = '';
    var dueOnly = false;
    var editingId = null;
    var deletingId = null;
    var saving = false;
    var ignoreSubmitUntil = 0;

    function show(state) {
        for (var i = 0; i < stateEls.length; i++) {
            stateEls[i].hidden = stateEls[i].getAttribute('data-sf-state') !== state;
        }
        if (toolbarEl) {
            toolbarEl.hidden = items.length === 0 || state === 'loading' || state === 'error';
        }
    }

    function setSegment(el, count) {
        if (count > 0) {
            el.hidden = false;
            el.style.flexGrow = String(count);
        } else {
            el.hidden = true;
            el.style.flexGrow = '0';
        }
    }

    function renderDeckMeta(metaEl, deck, total) {
        metaEl.replaceChildren();
        var subject = deck.subjectId ? subjectMap[deck.subjectId] : null;
        if (subject && subject.name) {
            var wrap = document.createElement('span');
            wrap.className = 'sf-deck-subject';
            var dot = document.createElement('span');
            dot.className = 'sf-deck-subject-dot';
            dot.setAttribute('aria-hidden', 'true');
            if (subject.colorHex && /^#[0-9a-fA-F]{6}$/.test(subject.colorHex)) {
                dot.style.backgroundColor = subject.colorHex;
            }
            wrap.appendChild(dot);
            wrap.appendChild(document.createTextNode(subject.name));
            metaEl.appendChild(wrap);
            metaEl.appendChild(document.createTextNode(' · ' + total + ' thẻ'));
            return;
        }
        metaEl.textContent = total + ' thẻ';
    }

    function getTodayQueue(deck) {
        if (deck && deck.todayQueue) {
            return {
                new: Number(deck.todayQueue.new) || 0,
                learn: Number(deck.todayQueue.learn) || 0,
                due: Number(deck.todayQueue.due) || 0
            };
        }
        var counts = (deck && deck.counts) || { new: 0, learning: 0, mature: 0, due: 0 };
        return { new: counts.new || 0, learn: 0, due: counts.due || 0 };
    }

    function matchesFilter(deck) {
        var queue = getTodayQueue(deck);
        var todayTotal = queue.new + queue.learn + queue.due;
        if (dueOnly && todayTotal === 0) {
            return false;
        }
        if (!searchTerm) {
            return true;
        }
        var needle = searchTerm.toLocaleLowerCase('vi');
        var subject = deck.subjectId ? subjectMap[deck.subjectId] : null;
        var haystack = [deck.name || '', deck.description || '', subject && subject.name ? subject.name : '']
            .join(' ')
            .toLocaleLowerCase('vi');
        return haystack.indexOf(needle) !== -1;
    }

    function render() {
        while (gridEl.firstChild) { gridEl.removeChild(gridEl.firstChild); }
        var visible = items.filter(matchesFilter);
        if (countEl) {
            countEl.textContent = (searchTerm || dueOnly)
                ? visible.length + ' / ' + items.length + ' bộ'
                : items.length + ' bộ thẻ';
        }
        visible.forEach(function (deck) {
            var counts = deck.counts || { new: 0, learning: 0, mature: 0, due: 0 };
            var queue = getTodayQueue(deck);
            var todayTotal = queue.new + queue.learn + queue.due;
            var total = counts.new + counts.learning + counts.mature;

            var card = cardTemplate.content.firstElementChild.cloneNode(true);
            var link = card.querySelector('[data-sf-link]');
            link.textContent = deck.name;
            link.setAttribute('href', '/the/' + encodeURIComponent(deck.id));

            renderDeckMeta(card.querySelector('[data-sf-meta]'), deck, total);

            var descEl = card.querySelector('[data-sf-desc]');
            if (deck.description) {
                descEl.textContent = deck.description;
                descEl.hidden = false;
            } else {
                descEl.textContent = '';
                descEl.hidden = true;
            }

            var iconEl = card.querySelector('[data-sf-deck-icon]');
            if (iconEl) {
                iconEl.classList.toggle('is-clear', total > 0 && todayTotal === 0);
            }

            var queueEl = card.querySelector('[data-sf-queue]');
            if (queueEl) {
                queueEl.setAttribute(
                    'aria-label',
                    'Hàng đợi hôm nay: ' + queue.new + ' mới, ' + queue.learn + ' đang học, ' + queue.due + ' đến hạn');
            }
            var qNewEl = card.querySelector('[data-sf-today-new]');
            var qLearnEl = card.querySelector('[data-sf-today-learn]');
            var qDueEl = card.querySelector('[data-sf-today-due]');
            if (qNewEl) {
                qNewEl.textContent = String(queue.new);
                qNewEl.classList.toggle('is-zero', queue.new === 0);
            }
            if (qLearnEl) {
                qLearnEl.textContent = String(queue.learn);
                qLearnEl.classList.toggle('is-zero', queue.learn === 0);
            }
            if (qDueEl) {
                qDueEl.textContent = String(queue.due);
                qDueEl.classList.toggle('is-zero', queue.due === 0);
            }

            var bar = card.querySelector('[data-sf-dist-bar]');
            bar.setAttribute(
                'aria-label',
                'Phân bố thẻ: ' + counts.mature + ' thuộc, ' + counts.learning + ' đang học, ' + counts.new + ' mới');
            setSegment(card.querySelector('[data-sf-bar-mature]'), counts.mature);
            setSegment(card.querySelector('[data-sf-bar-learning]'), counts.learning);
            setSegment(card.querySelector('[data-sf-bar-new]'), counts.new);

            card.querySelector('[data-sf-mature-count]').textContent = String(counts.mature);
            card.querySelector('[data-sf-learning-count]').textContent = String(counts.learning);
            card.querySelector('[data-sf-new-count]').textContent = String(counts.new);

            var dueEl = card.querySelector('[data-sf-due]');
            var reviewEl = card.querySelector('[data-sf-review]');
            var openEl = card.querySelector('[data-sf-open]');
            var hasReviewWork = todayTotal > 0;
            if (hasReviewWork) {
                dueEl.textContent = 'Còn ' + todayTotal + ' thẻ hôm nay';
                dueEl.classList.remove('is-clear');
            } else if (total === 0) {
                dueEl.textContent = 'Chưa có thẻ nào';
                dueEl.classList.add('is-clear');
            } else {
                dueEl.textContent = 'Đã ôn xong hôm nay';
                dueEl.classList.add('is-clear');
            }

            if (reviewEl) {
                if (hasReviewWork) {
                    reviewEl.setAttribute('href', '/the/' + encodeURIComponent(deck.id) + '/on');
                    reviewEl.hidden = false;
                } else {
                    reviewEl.hidden = true;
                    reviewEl.removeAttribute('href');
                }
            }
            if (openEl) {
                if (!hasReviewWork) {
                    openEl.setAttribute('href', '/the/' + encodeURIComponent(deck.id));
                    openEl.hidden = false;
                } else {
                    openEl.hidden = true;
                    openEl.removeAttribute('href');
                }
            }

            var edit = card.querySelector('[data-sf-edit]');
            edit.setAttribute('aria-label', 'Sửa bộ ' + deck.name);
            edit.setAttribute('title', 'Sửa bộ ' + deck.name);
            edit.addEventListener('click', function () { openEdit(deck); });

            var del = card.querySelector('[data-sf-delete]');
            del.setAttribute('aria-label', 'Xóa bộ ' + deck.name);
            del.setAttribute('title', 'Xóa bộ ' + deck.name);
            del.addEventListener('click', function () { openDelete(deck); });

            gridEl.appendChild(card);
        });
        if (!items.length) {
            show('empty');
        } else if (!visible.length) {
            show('empty-filter');
        } else {
            show('list');
        }
    }

    function fetchJson(url) {
        return fetch(url, { headers: { 'Accept': 'application/json' } }).then(function (response) {
            if (!response.ok) { throw new Error('http ' + response.status); }
            return response.json();
        });
    }

    function load(showSkeleton) {
        var timer = null;
        if (showSkeleton) { timer = setTimeout(function () { show('loading'); }, LOADING_DELAY_MS); }

        return Promise.all([
            fetchJson('/api/decks'),
            fetchJson('/api/subjects').catch(function () { return null; })
        ]).then(function (results) {
            clearTimeout(timer);
            items = results[0];
            if (Array.isArray(results[1])) {
                var nextMap = {};
                results[1].forEach(function (s) { nextMap[s.id] = s; });
                subjectMap = nextMap;
            }
            render();
        }).catch(function () {
            clearTimeout(timer);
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
        var instance = new bootstrap.Toast(el, { autohide: !isError, delay: 4000 });
        el.addEventListener('hidden.bs.toast', function () { el.remove(); });
        instance.show();
    }

    // ---------- Dong bo SubjectPicker ----------
    function setPickerValue(subjectId) {
        var id = subjectId || '';
        if (!subjectPickerEl) { return; }
        var picker = subjectPickerEl.__sfPicker;
        if (picker) {
            picker.selectedId = id;
            picker.hidden.value = id;
            picker.touched = false;
            picker.say('');
            picker.paintSelection();
            return;
        }
        var hidden = subjectPickerEl.querySelector('[data-sf-subject-value]');
        if (hidden) { hidden.value = id; }
    }

    function selectedSubjectId() {
        if (!subjectPickerEl) { return null; }
        var hidden = subjectPickerEl.querySelector('[data-sf-subject-value]');
        return hidden && hidden.value ? hidden.value : null;
    }

    if (subjectPickerEl) {
        subjectPickerEl.addEventListener('sf:subject-change', function (e) {
            var detail = e && e.detail;
            if (detail && detail.id && detail.name) {
                subjectMap[detail.id] = { id: detail.id, name: detail.name, colorHex: detail.colorHex };
            }
        });
    }

    // ---------- Modal tao / sua ----------
    function clearFieldError(input, errorEl) {
        input.classList.remove('is-invalid');
        input.removeAttribute('aria-invalid');
        errorEl.textContent = '';
    }

    function clearErrors() {
        clearFieldError(nameInput, nameError);
        clearFieldError(descInput, descError);
        clearFieldError(newPerDayInput, newPerDayError);
        clearFieldError(reviewPerDayInput, reviewPerDayError);
        subjectError.textContent = '';
        subjectError.hidden = true;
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
        ignoreSubmitUntil = 0;
        clearErrors();
        modalTitle.textContent = 'Tạo bộ thẻ';
        nameInput.value = '';
        descInput.value = '';
        setPickerValue('');
        newPerDayInput.value = String(DEFAULT_NEW_PER_DAY);
        reviewPerDayInput.value = String(DEFAULT_REVIEW_PER_DAY);
        optionsEl.open = false;
        modal.show();
    }

    function openEdit(deck) {
        editingId = deck.id;
        ignoreSubmitUntil = 0;
        clearErrors();
        modalTitle.textContent = 'Sửa bộ thẻ';
        nameInput.value = deck.name;
        descInput.value = deck.description || '';
        setPickerValue(deck.subjectId || '');
        newPerDayInput.value = String(deck.newPerDay);
        reviewPerDayInput.value = String(deck.reviewPerDay);
        optionsEl.open = deck.newPerDay !== DEFAULT_NEW_PER_DAY || deck.reviewPerDay !== DEFAULT_REVIEW_PER_DAY;
        modal.show();
    }

    modalEl.addEventListener('shown.bs.modal', function () { nameInput.focus(); nameInput.select(); });

    function setInvalid(input, errorEl, message) {
        input.classList.add('is-invalid');
        input.setAttribute('aria-invalid', 'true');
        errorEl.textContent = message;
    }

    function showFieldError(field, message) {
        if (field === 'name') {
            setInvalid(nameInput, nameError, message);
        } else if (field === 'description') {
            setInvalid(descInput, descError, message);
        } else if (field === 'newPerDay') {
            optionsEl.open = true;
            setInvalid(newPerDayInput, newPerDayError, message);
        } else if (field === 'reviewPerDay') {
            optionsEl.open = true;
            setInvalid(reviewPerDayInput, reviewPerDayError, message);
        } else if (field === 'subjectId') {
            subjectError.textContent = message;
            subjectError.hidden = false;
        } else {
            formError.textContent = message;
            formError.hidden = false;
        }
    }

    function applyProblem(response, problem) {
        var errors = problem && problem.errors;
        if (response.status === 400 && errors) {
            Object.keys(errors).forEach(function (field) {
                showFieldError(field, errors[field][0]);
            });
            return;
        }
        if (response.status === 404) {
            showFieldError('', 'Bộ thẻ này không còn nữa. Danh sách đã được tải lại.');
            load(false);
            return;
        }
        showFieldError('', 'Không lưu được bộ thẻ. Hãy thử lại.');
    }

    function parseOptionalInt(raw, fallback) {
        var trimmed = (raw || '').trim();
        if (!trimmed) { return fallback; }
        var n = Number(trimmed);
        return Number.isInteger(n) ? n : -1;
    }

    function isFromSubjectPicker(node) {
        return Boolean(subjectPickerEl && node && subjectPickerEl.contains(node));
    }

    function blockSubjectPickerEnter(e) {
        if (e.key === 'Enter' && isFromSubjectPicker(e.target)) {
            e.preventDefault();
            ignoreSubmitUntil = Date.now() + 400;
        }
    }

    form.addEventListener('keydown', blockSubjectPickerEnter);
    form.addEventListener('keypress', blockSubjectPickerEnter);

    form.addEventListener('submit', function (e) {
        e.preventDefault();
        if (saving) { return; }
        if ((subjectInput && subjectInput.getAttribute('aria-busy') === 'true')
            || Date.now() < ignoreSubmitUntil
            || (!e.submitter && isFromSubjectPicker(document.activeElement))) {
            return;
        }
        clearErrors();
        saving = true;
        setBusy(saveButton, true);

        var isEdit = editingId !== null;
        var payload = {
            name: nameInput.value,
            description: descInput.value,
            subjectId: selectedSubjectId(),
            newPerDay: parseOptionalInt(newPerDayInput.value, DEFAULT_NEW_PER_DAY),
            reviewPerDay: parseOptionalInt(reviewPerDayInput.value, DEFAULT_REVIEW_PER_DAY)
        };

        fetch(isEdit ? '/api/decks/' + encodeURIComponent(editingId) : '/api/decks', {
            method: isEdit ? 'PUT' : 'POST',
            headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
            body: JSON.stringify(payload)
        }).then(function (response) {
            if (response.ok) {
                modal.hide();
                toast(isEdit ? 'Đã lưu bộ thẻ' : 'Đã tạo bộ thẻ', false);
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
    function openDelete(deck) {
        var counts = deck.counts || { new: 0, learning: 0, mature: 0 };
        var total = counts.new + counts.learning + counts.mature;
        deletingId = deck.id;
        deleteTitle.textContent = 'Xóa bộ ' + deck.name + '?';
        deleteImpact.textContent = total > 0
            ? 'Bộ thẻ này có ' + total + ' thẻ sẽ bị xóa.'
            : 'Bộ thẻ này chưa có thẻ nào.';
        setBusy(deleteConfirm, false);
        deleteModal.show();
    }

    deleteEl.addEventListener('shown.bs.modal', function () { deleteCancel.focus(); });

    deleteConfirm.addEventListener('click', function () {
        if (!deletingId || deleteConfirm.disabled) { return; }
        setBusy(deleteConfirm, true);
        fetch('/api/decks/' + encodeURIComponent(deletingId), { method: 'DELETE' })
            .then(function (response) {
                if (response.status === 204 || response.status === 404) {
                    deleteModal.hide();
                    toast('Đã xóa bộ thẻ', false);
                    document.dispatchEvent(new CustomEvent('sf:decks-changed'));
                    return load(false);
                }
                toast('Không xóa được bộ thẻ. Hãy thử lại.', true);
                return null;
            })
            .catch(function () { toast('Không kết nối được máy chủ. Hãy thử lại.', true); })
            .then(function () { setBusy(deleteConfirm, false); });
    });

    // ---------- Khoi dong ----------
    if (searchInput) {
        searchInput.addEventListener('input', function () {
            searchTerm = searchInput.value.trim();
            render();
        });
    }
    if (dueOnlyBtn) {
        dueOnlyBtn.addEventListener('click', function () {
            dueOnly = !dueOnly;
            dueOnlyBtn.setAttribute('aria-pressed', String(dueOnly));
            render();
        });
    }
    if (clearFilterBtn) {
        clearFilterBtn.addEventListener('click', function () {
            searchTerm = '';
            dueOnly = false;
            if (searchInput) { searchInput.value = ''; }
            if (dueOnlyBtn) { dueOnlyBtn.setAttribute('aria-pressed', 'false'); }
            render();
            if (searchInput) { searchInput.focus(); }
        });
    }
    document.getElementById('sf-deck-add').addEventListener('click', openCreate);
    document.getElementById('sf-deck-add-empty').addEventListener('click', openCreate);
    document.getElementById('sf-deck-retry').addEventListener('click', function () { load(true); });
    load(true);
})();
