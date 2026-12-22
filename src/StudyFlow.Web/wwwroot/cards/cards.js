/*
  Trang /the/{id} (US-22): them, sua, xoa, tim kiem (debounce 300ms), phan trang 50 the.
  - Hien thi noi dung the qua renderCardText (chi dung DOM API, khong chen chuoi HTML).
  - Loi mang/server khi luu: giu nguyen noi dung modal va hien toast loi khong tu tat (AC 13).
*/
(function () {
    'use strict';

    var root = document.querySelector('[data-sf-cards]');
    if (!root) { return; }

    var deckId = root.getAttribute('data-deck-id');
    var PAGE_SIZE = 50;
    var LOADING_DELAY_MS = 300;
    var SEARCH_DEBOUNCE_MS = 300;
    var COUNTER_THRESHOLD = 1600;
    var MAX_CONTENT_LENGTH = 2000;
    var MATURE_INTERVAL_DAYS = 21;

    var stateEls = root.querySelectorAll('[data-sf-state]');
    var rowsEl = document.getElementById('sf-card-rows');
    var rowTemplate = document.getElementById('sf-card-row');
    var totalEl = document.getElementById('sf-card-total');
    var searchInput = document.getElementById('sf-card-search');
    var searchClearBtn = document.getElementById('sf-card-search-clear');
    var paginationEl = document.getElementById('sf-card-pagination');
    var pageInfoEl = document.getElementById('sf-card-page-info');
    var prevBtn = document.getElementById('sf-card-prev');
    var nextBtn = document.getElementById('sf-card-next');
    var toastsEl = document.getElementById('sf-card-toasts');

    var deckNewEl = root.querySelector('[data-sf-deck-new]');
    var deckLearningEl = root.querySelector('[data-sf-deck-learning]');
    var deckMatureEl = root.querySelector('[data-sf-deck-mature]');
    var todayNewEl = root.querySelector('[data-sf-today-new]');
    var todayLearnEl = root.querySelector('[data-sf-today-learn]');
    var todayDueEl = root.querySelector('[data-sf-today-due]');
    var deckReviewLink = document.getElementById('sf-deck-review');

    var modalEl = document.getElementById('sf-card-modal');
    var modal = bootstrap.Modal.getOrCreateInstance(modalEl);
    var form = document.getElementById('sf-card-form');
    var modalTitle = document.getElementById('sf-card-modal-title');
    var formError = document.getElementById('sf-card-form-error');
    var frontInput = document.getElementById('sf-card-front');
    var frontError = document.getElementById('sf-card-front-error');
    var frontCounter = document.getElementById('sf-card-front-counter');
    var backInput = document.getElementById('sf-card-back');
    var backError = document.getElementById('sf-card-back-error');
    var backCounter = document.getElementById('sf-card-back-counter');
    var previewFront = document.getElementById('sf-card-preview-front');
    var previewBack = document.getElementById('sf-card-preview-back');
    var boldBtn = document.getElementById('sf-format-bold');
    var listBtn = document.getElementById('sf-format-list');
    var saveBtn = document.getElementById('sf-card-save');
    var saveNextBtn = document.getElementById('sf-card-save-next');

    var deleteEl = document.getElementById('sf-card-delete-modal');
    var deleteModal = bootstrap.Modal.getOrCreateInstance(deleteEl);
    var deletePreview = document.getElementById('sf-card-delete-preview');
    var deleteCancel = document.getElementById('sf-card-delete-cancel');
    var deleteConfirm = document.getElementById('sf-card-delete-confirm');

    var currentPage = 1;
    var totalItems = 0;
    var currentQuery = '';
    var searchTimer = null;
    var editingId = null;
    var deletingId = null;
    var saving = false;
    var activeTextarea = frontInput;
    var returnFocusEl = null;

    function renderText(container, text) {
        if (window.renderCardText) {
            window.renderCardText(container, text);
        } else {
            container.textContent = text || '';
        }
    }

    function show(state) {
        for (var i = 0; i < stateEls.length; i++) {
            stateEls[i].hidden = stateEls[i].getAttribute('data-sf-state') !== state;
        }
    }

    function statusInfo(card) {
        if (card.state === 'New') {
            return { text: 'Mới', cls: 'badge rounded-pill sf-badge-new' };
        }
        if (card.intervalDays >= MATURE_INTERVAL_DAYS) {
            return { text: 'Thuộc', cls: 'badge rounded-pill sf-badge-mature' };
        }
        return { text: 'Đang học', cls: 'badge rounded-pill sf-badge-learning' };
    }

    function formatDue(iso) {
        if (!iso) { return ''; }
        var d = new Date(iso);
        if (Number.isNaN(d.getTime())) { return ''; }
        var now = new Date();
        if (d.getFullYear() === now.getFullYear()
            && d.getMonth() === now.getMonth()
            && d.getDate() === now.getDate()) {
            return 'Hôm nay';
        }
        return d.toLocaleDateString('vi-VN');
    }

    function renderRows(items) {
        while (rowsEl.firstChild) { rowsEl.removeChild(rowsEl.firstChild); }
        items.forEach(function (card) {
            var row = rowTemplate.content.firstElementChild.cloneNode(true);
            renderText(row.querySelector('[data-sf-front]'), card.front);
            renderText(row.querySelector('[data-sf-back]'), card.back);

            var badge = row.querySelector('[data-sf-state-badge]');
            var info = statusInfo(card);
            badge.className = info.cls;
            badge.textContent = info.text;

            row.querySelector('[data-sf-due]').textContent = formatDue(card.dueAt);

            var edit = row.querySelector('[data-sf-edit]');
            edit.setAttribute('aria-label', 'Sửa thẻ ' + card.front.slice(0, 40));
            edit.setAttribute('title', 'Sửa thẻ');
            edit.addEventListener('click', function () {
                returnFocusEl = edit;
                openEdit(card);
            });

            var del = row.querySelector('[data-sf-delete]');
            del.setAttribute('aria-label', 'Xóa thẻ ' + card.front.slice(0, 40));
            del.setAttribute('title', 'Xóa thẻ');
            del.addEventListener('click', function () {
                returnFocusEl = del;
                openDelete(card);
            });

            rowsEl.appendChild(row);
        });
    }

    function updatePagination() {
        var totalPages = Math.max(1, Math.ceil(totalItems / PAGE_SIZE));
        totalEl.textContent = currentQuery
            ? totalItems + ' kết quả'
            : totalItems + ' thẻ';

        if (totalPages <= 1) {
            paginationEl.hidden = true;
            return;
        }

        paginationEl.hidden = false;
        pageInfoEl.textContent = 'Trang ' + currentPage + ' / ' + totalPages + ' (' + totalItems + ' thẻ)';
        prevBtn.disabled = currentPage <= 1;
        nextBtn.disabled = currentPage >= totalPages;
    }

    function safeCount(value) {
        var num = Number(value);
        return Number.isFinite(num) && num > 0 ? Math.floor(num) : 0;
    }

    function setTodayCounter(el, count) {
        if (!el) { return; }
        var value = safeCount(count);
        el.textContent = String(value);
        el.classList.toggle('is-zero', value === 0);
    }

    function refreshDeckCounts() {
        return fetch('/api/decks/' + encodeURIComponent(deckId), { headers: { 'Accept': 'application/json' } })
            .then(function (r) { return r.ok ? r.json() : null; })
            .then(function (deck) {
                if (!deck || !deck.counts) { return; }
                if (deckNewEl) { deckNewEl.textContent = String(safeCount(deck.counts.new)); }
                if (deckLearningEl) { deckLearningEl.textContent = String(safeCount(deck.counts.learning)); }
                if (deckMatureEl) { deckMatureEl.textContent = String(safeCount(deck.counts.mature)); }

                var q = deck.todayQueue || { new: deck.counts.new, learn: 0, due: deck.counts.due };
                var tNew = safeCount(q.new);
                var tLearn = safeCount(q.learn);
                var tDue = safeCount(q.due);
                setTodayCounter(todayNewEl, tNew);
                setTodayCounter(todayLearnEl, tLearn);
                setTodayCounter(todayDueEl, tDue);

                if (deckReviewLink) {
                    deckReviewLink.hidden = (tNew + tLearn + tDue) === 0;
                }
            })
            .catch(function () { });
    }

    function load(showSkeleton) {
        var timer = null;
        if (showSkeleton) { timer = setTimeout(function () { show('loading'); }, LOADING_DELAY_MS); }

        var url = '/api/decks/' + encodeURIComponent(deckId) + '/cards?page=' + currentPage + '&pageSize=' + PAGE_SIZE;
        if (currentQuery) {
            url += '&q=' + encodeURIComponent(currentQuery);
        }

        return fetch(url, { headers: { 'Accept': 'application/json' } })
            .then(function (response) {
                if (!response.ok) { throw new Error('http ' + response.status); }
                return response.json();
            })
            .then(function (pageData) {
                clearTimeout(timer);
                totalItems = pageData.totalItems || 0;
                if (pageData.items.length === 0 && currentPage > 1 && totalItems > 0) {
                    currentPage = Math.max(1, Math.ceil(totalItems / PAGE_SIZE));
                    return load(false);
                }

                renderRows(pageData.items);
                updatePagination();
                if (pageData.items.length > 0) {
                    show('list');
                } else if (currentQuery) {
                    show('empty-search');
                } else {
                    show('empty');
                }
                return null;
            })
            .catch(function () {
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

    // ---------- Xem truoc, dem ky tu va thanh cong cu ----------
    function updateCounter(input, counterEl) {
        var len = input.value.trim().length;
        if (len >= COUNTER_THRESHOLD) {
            counterEl.textContent = len + ' / ' + MAX_CONTENT_LENGTH;
            counterEl.hidden = false;
        } else {
            counterEl.hidden = true;
        }
    }

    function updatePreview() {
        renderText(previewFront, frontInput.value);
        renderText(previewBack, backInput.value);
        updateCounter(frontInput, frontCounter);
        updateCounter(backInput, backCounter);
    }

    function insertBold(textarea) {
        var start = textarea.selectionStart || 0;
        var end = textarea.selectionEnd || 0;
        var val = textarea.value;
        var selected = val.slice(start, end);
        var inner = selected || 'chữ đậm';
        var replacement = '**' + inner + '**';
        textarea.value = val.slice(0, start) + replacement + val.slice(end);
        textarea.focus();
        if (selected) {
            textarea.setSelectionRange(start, start + replacement.length);
        } else {
            textarea.setSelectionRange(start + 2, start + 2 + inner.length);
        }
        updatePreview();
    }

    function insertList(textarea) {
        var start = textarea.selectionStart || 0;
        var end = textarea.selectionEnd || 0;
        var val = textarea.value;
        var lineStart = val.lastIndexOf('\n', Math.max(0, start - 1)) + 1;
        var lineEnd = val.indexOf('\n', end);
        if (lineEnd === -1) { lineEnd = val.length; }

        var block = val.slice(lineStart, lineEnd);
        var lines = block.split('\n').map(function (line) {
            return line.indexOf('- ') === 0 ? line : '- ' + line;
        });
        var replacement = lines.join('\n');
        textarea.value = val.slice(0, lineStart) + replacement + val.slice(lineEnd);
        textarea.focus();
        textarea.setSelectionRange(lineStart + replacement.length, lineStart + replacement.length);
        updatePreview();
    }

    frontInput.addEventListener('focus', function () { activeTextarea = frontInput; });
    backInput.addEventListener('focus', function () { activeTextarea = backInput; });
    frontInput.addEventListener('input', updatePreview);
    backInput.addEventListener('input', updatePreview);
    boldBtn.addEventListener('click', function () { insertBold(activeTextarea || frontInput); });
    listBtn.addEventListener('click', function () { insertList(activeTextarea || frontInput); });

    // ---------- Modal them / sua ----------
    function clearFieldError(input, errorEl) {
        input.classList.remove('is-invalid');
        input.removeAttribute('aria-invalid');
        errorEl.textContent = '';
    }

    function clearErrors() {
        clearFieldError(frontInput, frontError);
        clearFieldError(backInput, backError);
        formError.textContent = '';
        formError.hidden = true;
    }

    function setBusy(button, busy) {
        var spinner = button.querySelector('.spinner-border');
        button.disabled = busy;
        if (spinner) { spinner.hidden = !busy; }
    }

    function resetForNextCard() {
        clearErrors();
        frontInput.value = '';
        backInput.value = '';
        activeTextarea = frontInput;
        updatePreview();
    }

    function openCreate() {
        editingId = null;
        resetForNextCard();
        modalTitle.textContent = 'Thêm thẻ';
        saveNextBtn.hidden = false;
        modal.show();
    }

    function openEdit(card) {
        editingId = card.id;
        clearErrors();
        modalTitle.textContent = 'Sửa thẻ';
        frontInput.value = card.front;
        backInput.value = card.back;
        activeTextarea = frontInput;
        saveNextBtn.hidden = true;
        updatePreview();
        modal.show();
    }

    modalEl.addEventListener('shown.bs.modal', function () { frontInput.focus(); });
    modalEl.addEventListener('hidden.bs.modal', function () {
        if (returnFocusEl && document.contains(returnFocusEl)) { returnFocusEl.focus(); }
        returnFocusEl = null;
    });

    function showFieldError(field, message) {
        if (field === 'front') {
            frontInput.classList.add('is-invalid');
            frontInput.setAttribute('aria-invalid', 'true');
            frontError.textContent = message;
        } else if (field === 'back') {
            backInput.classList.add('is-invalid');
            backInput.setAttribute('aria-invalid', 'true');
            backError.textContent = message;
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
        if (response.status === 422) {
            var limitMsg = (problem && problem.detail) || 'Đã đạt tối đa 5.000 thẻ. Hãy xóa bớt thẻ không cần.';
            showFieldError('', limitMsg);
            toast(limitMsg, true);
            return;
        }
        if (response.status === 404) {
            showFieldError('', 'Thẻ hoặc bộ thẻ không còn nữa.');
            toast('Thẻ hoặc bộ thẻ không còn nữa.', true);
            return;
        }
        showFieldError('', 'Không lưu được thẻ. Hãy thử lại.');
        toast('Không lưu được thẻ. Hãy thử lại.', true);
    }

    function submitCard(keepOpen) {
        if (saving) { return; }
        clearErrors();
        saving = true;
        setBusy(saveBtn, true);
        setBusy(saveNextBtn, true);

        var isEdit = editingId !== null;
        var url = isEdit
            ? '/api/cards/' + encodeURIComponent(editingId)
            : '/api/decks/' + encodeURIComponent(deckId) + '/cards';

        fetch(url, {
            method: isEdit ? 'PUT' : 'POST',
            headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
            body: JSON.stringify({ front: frontInput.value, back: backInput.value })
        }).then(function (response) {
            if (response.ok) {
                toast(isEdit ? 'Đã lưu thẻ' : 'Đã thêm thẻ', false);
                if (!isEdit && keepOpen) {
                    resetForNextCard();
                    frontInput.focus();
                } else {
                    modal.hide();
                }
                if (!isEdit) { currentPage = 1; }
                return Promise.all([load(false), refreshDeckCounts()]);
            }
            return response.json().catch(function () { return null; }).then(function (problem) {
                applyProblem(response, problem);
            });
        }).catch(function () {
            // AC 13: giu nguyen noi dung modal va hien toast loi khong tu tat.
            showFieldError('', 'Không kết nối được máy chủ. Thay đổi chưa được lưu.');
            toast('Không kết nối được máy chủ. Hãy thử lại.', true);
        }).then(function () {
            saving = false;
            setBusy(saveBtn, false);
            setBusy(saveNextBtn, false);
        });
    }

    form.addEventListener('submit', function (e) {
        e.preventDefault();
        submitCard(false);
    });
    saveNextBtn.addEventListener('click', function () { submitCard(true); });

    // ---------- Modal xoa ----------
    function openDelete(card) {
        deletingId = card.id;
        var snippet = card.front.length > 80 ? card.front.slice(0, 80) + '...' : card.front;
        deletePreview.textContent = 'Thẻ: "' + snippet + '"';
        setBusy(deleteConfirm, false);
        deleteModal.show();
    }

    deleteEl.addEventListener('shown.bs.modal', function () { deleteCancel.focus(); });
    deleteEl.addEventListener('hidden.bs.modal', function () {
        if (returnFocusEl && document.contains(returnFocusEl)) { returnFocusEl.focus(); }
        returnFocusEl = null;
    });

    deleteConfirm.addEventListener('click', function () {
        if (!deletingId || deleteConfirm.disabled) { return; }
        setBusy(deleteConfirm, true);
        fetch('/api/cards/' + encodeURIComponent(deletingId), { method: 'DELETE' })
            .then(function (response) {
                if (response.status === 204 || response.status === 404) {
                    deleteModal.hide();
                    toast('Đã xóa thẻ', false);
                    return Promise.all([load(false), refreshDeckCounts()]);
                }
                toast('Không xóa được thẻ. Hãy thử lại.', true);
                return null;
            })
            .catch(function () { toast('Không kết nối được máy chủ. Hãy thử lại.', true); })
            .then(function () { setBusy(deleteConfirm, false); });
    });

    // ---------- Tim kiem va phan trang ----------
    function syncSearchClearButton() {
        if (searchClearBtn) {
            searchClearBtn.hidden = searchInput.value.length === 0;
        }
    }

    searchInput.addEventListener('input', function () {
        syncSearchClearButton();
        clearTimeout(searchTimer);
        searchTimer = setTimeout(function () {
            currentQuery = searchInput.value.trim();
            currentPage = 1;
            load(false);
        }, SEARCH_DEBOUNCE_MS);
    });

    if (searchClearBtn) {
        searchClearBtn.addEventListener('click', function () {
            clearTimeout(searchTimer);
            searchInput.value = '';
            currentQuery = '';
            currentPage = 1;
            syncSearchClearButton();
            load(false);
            searchInput.focus();
        });
    }

    document.getElementById('sf-card-clear-search').addEventListener('click', function () {
        clearTimeout(searchTimer);
        searchInput.value = '';
        currentQuery = '';
        currentPage = 1;
        syncSearchClearButton();
        load(false);
        searchInput.focus();
    });

    prevBtn.addEventListener('click', function () {
        if (currentPage > 1) {
            currentPage -= 1;
            load(false);
        }
    });

    nextBtn.addEventListener('click', function () {
        var totalPages = Math.max(1, Math.ceil(totalItems / PAGE_SIZE));
        if (currentPage < totalPages) {
            currentPage += 1;
            load(false);
        }
    });

    document.addEventListener('sf:cards-imported', function (e) {
        var result = (e && e.detail) || { added: 0, skipped: 0 };
        currentPage = 1;
        load(false);
        refreshDeckCounts();
        toast('Đã thêm ' + result.added + ' thẻ, bỏ qua ' + result.skipped, false);
    });

    // ---------- Khoi dong ----------
    var addBtn = document.getElementById('sf-card-add');
    var addEmptyBtn = document.getElementById('sf-card-add-empty');
    addBtn.addEventListener('click', function () { returnFocusEl = addBtn; openCreate(); });
    addEmptyBtn.addEventListener('click', function () { returnFocusEl = addEmptyBtn; openCreate(); });
    document.getElementById('sf-card-retry').addEventListener('click', function () { load(true); });
    window.addEventListener('pageshow', function (e) {
        if (e && e.persisted) {
            refreshDeckCounts();
            load(false);
        }
    });
    load(true);
})();
