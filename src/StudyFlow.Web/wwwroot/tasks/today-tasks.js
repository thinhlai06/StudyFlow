/*
  Widget Viec hom nay tren / (US-36 AC 10):
  - Tick hoan thanh truc tiep qua PATCH /api/tasks/{id}/toggle khong tai lai trang.
  - Cap nhat pill so luong va trang thai trong tuc thi, kem toast Hoan tac khoi phuc dung vi tri.
  - Chi dung DOM API va textContent, khong chen chuoi HTML.
*/
(function () {
    'use strict';

    var REMOVE_DELAY_MS = 160;
    var TOAST_DELAY_MS = 6000;

    function prefersReducedMotion() {
        return Boolean(window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches);
    }

    function initWidget(widget) {
        if (!widget || widget.dataset.sfTodayTasksBound === 'true') { return; }
        widget.dataset.sfTodayTasksBound = 'true';

        var apiBase = widget.getAttribute('data-api') || '/api/tasks';
        var pillEl = widget.querySelector('[data-sf-today-tasks-pill]');
        var emptyEl = widget.querySelector('[data-sf-today-tasks-empty]');
        var addEmptyEl = widget.querySelector('[data-sf-today-tasks-add-empty]');
        var moreEl = widget.querySelector('[data-sf-today-tasks-more]');
        var moreTextEl = widget.querySelector('[data-sf-today-tasks-more-text]');
        var reloadBtn = widget.querySelector('[data-sf-today-tasks-reload]');
        var bodyEl = widget.querySelector('[data-sf-today-tasks-body]');
        var listEl = widget.querySelector('[data-sf-today-task-list]');

        var toastEl = widget.querySelector('[data-sf-today-task-toast]');
        var toastMsgEl = widget.querySelector('[data-sf-today-task-toast-msg]');
        var undoBtn = widget.querySelector('[data-sf-today-task-undo]');
        var errorToastEl = widget.querySelector('[data-sf-today-task-error-toast]');
        var errorMsgEl = widget.querySelector('[data-sf-today-task-error-msg]');

        var total = Math.max(0, Number(widget.getAttribute('data-total')) || 0);
        var overdue = Math.max(0, Number(widget.getAttribute('data-overdue')) || 0);
        var lastUndo = null;
        var undoBusy = false;

        function getToastInstance(el, autohide) {
            if (!el || !window.bootstrap || !window.bootstrap.Toast) { return null; }
            return window.bootstrap.Toast.getOrCreateInstance(el, {
                autohide: autohide,
                delay: TOAST_DELAY_MS
            });
        }

        function hideErrorToast() {
            var instance = getToastInstance(errorToastEl, false);
            if (instance) {
                instance.hide();
            }
        }

        function showStatus(message, undoEntry) {
            hideErrorToast();
            lastUndo = undoEntry || null;
            if (undoBtn) {
                undoBtn.hidden = !lastUndo;
                undoBtn.disabled = undoBusy;
            }
            if (toastMsgEl) {
                toastMsgEl.textContent = message;
            }
            var instance = getToastInstance(toastEl, true);
            if (instance) {
                instance.show();
            }
        }

        function showError(message) {
            if (errorMsgEl) {
                errorMsgEl.textContent = message || 'Không cập nhật được việc. Hãy thử lại.';
            }
            var instance = getToastInstance(errorToastEl, false);
            if (instance) {
                instance.show();
            }
        }

        function syncSummary() {
            widget.setAttribute('data-total', String(total));
            widget.setAttribute('data-overdue', String(overdue));

            if (pillEl) {
                if (total <= 0) {
                    pillEl.hidden = true;
                    pillEl.textContent = '';
                } else {
                    pillEl.hidden = false;
                    pillEl.textContent = overdue > 0
                        ? total + ' việc, ' + overdue + ' quá hạn'
                        : total + ' việc';
                }
            }

            var visibleRows = listEl ? listEl.querySelectorAll('.sf-today-task-row').length : 0;
            if (total <= 0) {
                if (bodyEl) { bodyEl.hidden = true; }
                if (moreEl) { moreEl.hidden = true; }
                if (emptyEl) { emptyEl.hidden = false; }
            } else if (visibleRows === 0) {
                if (bodyEl) { bodyEl.hidden = true; }
                if (emptyEl) { emptyEl.hidden = true; }
                if (moreTextEl) {
                    moreTextEl.textContent = 'Vẫn còn ' + total + ' việc đến hạn khác hôm nay trong danh sách.';
                }
                if (moreEl) { moreEl.hidden = false; }
            } else {
                if (emptyEl) { emptyEl.hidden = true; }
                if (moreEl) { moreEl.hidden = true; }
                if (bodyEl) { bodyEl.hidden = false; }
            }
        }

        function insertRowInOriginalOrder(row, orderIndex) {
            if (!listEl) { return; }
            var children = listEl.children;
            for (var i = 0; i < children.length; i++) {
                var childIndex = Number(children[i].getAttribute('data-order-index'));
                if (Number.isFinite(childIndex) && childIndex > orderIndex) {
                    listEl.insertBefore(row, children[i]);
                    return;
                }
            }
            listEl.appendChild(row);
        }

        function focusNextAvailableControl(preferredOrderIndex) {
            if (listEl) {
                var rows = listEl.querySelectorAll('.sf-today-task-row');
                var fallbackCheckbox = null;
                for (var i = 0; i < rows.length; i++) {
                    var cb = rows[i].querySelector('[data-sf-today-task-toggle]');
                    if (!cb || cb.disabled) { continue; }
                    var idx = Number(rows[i].getAttribute('data-order-index'));
                    if (Number.isFinite(idx) && idx >= preferredOrderIndex) {
                        cb.focus();
                        return;
                    }
                    fallbackCheckbox = cb;
                }
                if (fallbackCheckbox) {
                    fallbackCheckbox.focus();
                    return;
                }
            }

            if (total <= 0 && addEmptyEl) {
                addEmptyEl.focus();
            } else if (moreEl && !moreEl.hidden && reloadBtn) {
                reloadBtn.focus();
            }
        }

        function toggleTaskApi(taskId) {
            return fetch(apiBase + '/' + encodeURIComponent(taskId) + '/toggle', {
                method: 'PATCH',
                cache: 'no-store',
                headers: { 'Accept': 'application/json' }
            }).then(function (response) {
                if (!response.ok) {
                    return response.json().catch(function () { return null; }).then(function (problem) {
                        var msg = (problem && problem.detail) || 'Không cập nhật được việc. Hãy thử lại.';
                        throw new Error(msg);
                    });
                }
                return response.json();
            });
        }

        function finishRemoval(row, undoEntry) {
            if (row.parentNode === listEl) {
                listEl.removeChild(row);
                total = Math.max(0, total - 1);
                if (undoEntry.overdue) {
                    overdue = Math.max(0, overdue - 1);
                }
            }
            row.classList.remove('is-completing');
            syncSummary();
            showStatus('Đã đánh dấu hoàn thành.', undoEntry);
            focusNextAvailableControl(undoEntry.orderIndex);
        }

        function handleToggleChange(checkbox) {
            var row = checkbox.closest('.sf-today-task-row');
            if (!row || checkbox.disabled) { return; }

            var taskId = row.getAttribute('data-task-id');
            if (!taskId) { return; }

            var isOverdue = row.getAttribute('data-overdue') === 'true';
            var orderIndex = Number(row.getAttribute('data-order-index'));
            if (!Number.isFinite(orderIndex)) { orderIndex = 0; }

            checkbox.disabled = true;
            checkbox.setAttribute('aria-busy', 'true');

            toggleTaskApi(taskId)
                .then(function (saved) {
                    if (!saved || !saved.completedAt) {
                        checkbox.checked = false;
                        checkbox.disabled = false;
                        checkbox.removeAttribute('aria-busy');
                        showStatus('Việc đã được mở lại.', null);
                        checkbox.focus();
                        return;
                    }

                    var undoEntry = {
                        id: taskId,
                        overdue: isOverdue,
                        orderIndex: orderIndex,
                        row: row,
                        checkbox: checkbox
                    };

                    if (prefersReducedMotion()) {
                        finishRemoval(row, undoEntry);
                    } else {
                        row.classList.add('is-completing');
                        setTimeout(function () {
                            finishRemoval(row, undoEntry);
                        }, REMOVE_DELAY_MS);
                    }
                })
                .catch(function (err) {
                    checkbox.checked = false;
                    checkbox.disabled = false;
                    checkbox.removeAttribute('aria-busy');
                    showError(err && err.message ? err.message : 'Không cập nhật được việc. Hãy thử lại.');
                    checkbox.focus();
                });
        }

        if (listEl) {
            listEl.addEventListener('change', function (event) {
                var target = event.target;
                if (target && target.matches('[data-sf-today-task-toggle]')) {
                    handleToggleChange(target);
                }
            });
        }

        if (toastEl) {
            toastEl.addEventListener('hidden.bs.toast', function () {
                if (!undoBusy) {
                    lastUndo = null;
                    if (undoBtn) {
                        undoBtn.hidden = true;
                    }
                }
            });
        }

        if (undoBtn) {
            undoBtn.addEventListener('click', function () {
                if (!lastUndo || undoBusy) { return; }
                var entry = lastUndo;
                undoBusy = true;
                undoBtn.disabled = true;

                toggleTaskApi(entry.id)
                    .then(function (saved) {
                        if (!saved || saved.completedAt) {
                            throw new Error('Không hoàn tác được việc. Hãy thử lại.');
                        }

                        entry.row.classList.remove('is-completing');
                        entry.checkbox.checked = false;
                        entry.checkbox.disabled = false;
                        entry.checkbox.removeAttribute('aria-busy');

                        if (entry.row.parentNode !== listEl) {
                            insertRowInOriginalOrder(entry.row, entry.orderIndex);
                            total += 1;
                            if (entry.overdue) {
                                overdue += 1;
                            }
                        }

                        syncSummary();
                        if (lastUndo === entry) {
                            showStatus('Đã hoàn tác.', null);
                        }
                        entry.checkbox.focus();
                    })
                    .catch(function (err) {
                        showError(err && err.message ? err.message : 'Không hoàn tác được việc. Hãy thử lại.');
                    })
                    .then(function () {
                        undoBusy = false;
                        if (undoBtn) {
                            undoBtn.hidden = !lastUndo;
                            undoBtn.disabled = false;
                        }
                    });
            });
        }

        if (reloadBtn) {
            reloadBtn.addEventListener('click', function () {
                window.location.reload();
            });
        }
    }

    function boot() {
        var widgets = document.querySelectorAll('[data-sf-today-tasks]');
        for (var i = 0; i < widgets.length; i++) {
            initWidget(widgets[i]);
        }
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', boot);
    } else {
        boot();
    }
})();
