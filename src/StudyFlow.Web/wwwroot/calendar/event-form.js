/*
  US-12a: Tao, sua, xoa su kien bang form modal tren trang /lich, khong tai lai trang.
  - Gui UTC ISO 8601 (new Date(datetimeLocal).toISOString()); ca ngay dung 00:00:00Z va can tren khong tinh (+1 ngay).
  - Du lieu nguoi dung chi gan bang textContent / value, khong chen chuoi HTML.
  - Loi tu API (ProblemDetails.errors khoa camelCase) gan vao dung o; 422 hien o alert dau form; loi mang/5xx hien toast khong tu tat.
*/
(() => {
  'use strict';

  const app = document.getElementById('sf-calendar-app');
  if (!app || typeof bootstrap === 'undefined') {
    return;
  }

  const crudUrl = app.dataset.crudUrl || '/api/events';
  const eventsUrl = app.dataset.eventsUrl || '/api/calendar/events';
  const addTopBtn = document.getElementById('sf-cal-add-btn');
  const addDayBtn = document.getElementById('sf-cal-day-add');
  const qvEditBtn = document.getElementById('sf-cal-qv-edit');
  const qvDeleteBtn = document.getElementById('sf-cal-qv-delete');
  const toastsEl = document.getElementById('sf-cal-toasts');

  const modalEl = document.getElementById('sf-event-modal');
  const modal = bootstrap.Modal.getOrCreateInstance(modalEl);
  const modalTitleEl = document.getElementById('sf-event-modal-title');
  const form = document.getElementById('sf-event-form');
  const formErrorEl = document.getElementById('sf-event-form-error');
  const seriesEditNoticeEl = document.getElementById('sf-event-series-edit-notice');

  const repeatModeBtns = Array.from(document.querySelectorAll('[data-sf-repeat-mode]'));
  const repeatOptionsEl = document.getElementById('sf-event-repeat-options');
  const weekdayBtns = Array.from(document.querySelectorAll('[data-sf-byday]'));
  const repeatEndBtns = Array.from(document.querySelectorAll('[data-sf-repeat-end]'));
  const repeatUntilWrapEl = document.getElementById('sf-event-repeat-until-wrap');
  const repeatUntilInput = document.getElementById('sf-event-repeat-until');
  const repeatCountWrapEl = document.getElementById('sf-event-repeat-count-wrap');
  const repeatCountInput = document.getElementById('sf-event-repeat-count');
  const rruleErrorEl = document.getElementById('sf-event-rrule-error');

  const titleInput = document.getElementById('sf-event-title');
  const titleErrorEl = document.getElementById('sf-event-title-error');
  const allDayInput = document.getElementById('sf-event-allday');
  const timeFieldsEl = document.getElementById('sf-event-time-fields');
  const dateFieldsEl = document.getElementById('sf-event-date-fields');

  const startInput = document.getElementById('sf-event-start');
  const startErrorEl = document.getElementById('sf-event-start-error');
  const endInput = document.getElementById('sf-event-end');
  const endErrorEl = document.getElementById('sf-event-end-error');

  const startDateInput = document.getElementById('sf-event-start-date');
  const startDateErrorEl = document.getElementById('sf-event-start-date-error');
  const endDateInput = document.getElementById('sf-event-end-date');
  const endDateErrorEl = document.getElementById('sf-event-end-date-error');
  const overlapWarnEl = document.getElementById('sf-event-overlap-warning');
  const overlapWarnTextEl = document.getElementById('sf-event-overlap-warning-text');

  const subjectWrapEl = document.getElementById('sf-event-subject-wrap');
  const subjectErrorEl = document.getElementById('sf-event-subject-error');
  const noteInput = document.getElementById('sf-event-note');
  const noteErrorEl = document.getElementById('sf-event-note-error');
  const saveBtn = document.getElementById('sf-event-save');

  const deleteModalEl = document.getElementById('sf-event-delete-modal');
  const deleteModal = bootstrap.Modal.getOrCreateInstance(deleteModalEl);
  const deleteTitleEl = document.getElementById('sf-event-delete-title');
  const deleteMsgEl = document.getElementById('sf-event-delete-message');
  const deleteCancelBtn = document.getElementById('sf-event-delete-cancel');
  const deleteConfirmBtn = document.getElementById('sf-event-delete-confirm');

  let editingId = null;
  let editingWasRecurring = false;
  let deletingEvent = null;
  let saving = false;
  let deleting = false;
  let returnFocusEl = null;
  let suppressSubjectSubmitUntil = 0;
  let repeatMode = 'none';
  let repeatEndMode = 'until';
  let lastTimedDurationMs = 60 * 60 * 1000;
  let lastAllDaySpanDays = 0;
  let overlapFetchTimer = null;
  let overlapAbortController = null;

  const JS_DAY_TO_BYDAY = ['SU', 'MO', 'TU', 'WE', 'TH', 'FR', 'SA'];
  const BYDAY_ORDER = ['MO', 'TU', 'WE', 'TH', 'FR', 'SA', 'SU'];

  function pad2(n) {
    return String(n).padStart(2, '0');
  }

  function toDateInputValue(date) {
    return `${date.getFullYear()}-${pad2(date.getMonth() + 1)}-${pad2(date.getDate())}`;
  }

  function toDateTimeLocalValue(date) {
    return `${toDateInputValue(date)}T${pad2(date.getHours())}:${pad2(date.getMinutes())}`;
  }

  function parseDateKey(key) {
    const parts = String(key).split('-').map(Number);
    return new Date(parts[0], parts[1] - 1, parts[2]);
  }

  function addDaysToKey(key, deltaDays) {
    const d = parseDateKey(key);
    d.setDate(d.getDate() + deltaDays);
    return toDateInputValue(d);
  }

  function diffDaysBetweenKeys(startKey, endKey) {
    const s = parseDateKey(startKey);
    const e = parseDateKey(endKey);
    const sUtc = Date.UTC(s.getFullYear(), s.getMonth(), s.getDate());
    const eUtc = Date.UTC(e.getFullYear(), e.getMonth(), e.getDate());
    return Math.round((eUtc - sUtc) / (24 * 60 * 60 * 1000));
  }

  function getCurrentStartDateKey() {
    if (allDayInput.checked) {
      return startDateInput.value || toDateInputValue(new Date());
    }
    return startInput.value ? startInput.value.slice(0, 10) : toDateInputValue(new Date());
  }

  function getSelectedByDays() {
    const selected = new Set();
    weekdayBtns.forEach((btn) => {
      if (btn.getAttribute('aria-pressed') === 'true' && btn.dataset.sfByday) {
        selected.add(btn.dataset.sfByday);
      }
    });
    return BYDAY_ORDER.filter((code) => selected.has(code));
  }

  function setSelectedByDays(codes) {
    const set = new Set(codes);
    weekdayBtns.forEach((btn) => {
      btn.setAttribute('aria-pressed', set.has(btn.dataset.sfByday) ? 'true' : 'false');
    });
  }

  function setRepeatEndMode(nextEnd) {
    repeatEndMode = nextEnd === 'count' ? 'count' : 'until';
    repeatEndBtns.forEach((btn) => {
      btn.setAttribute('aria-pressed', btn.dataset.sfRepeatEnd === repeatEndMode ? 'true' : 'false');
    });
    if (repeatUntilWrapEl) {
      repeatUntilWrapEl.hidden = repeatEndMode !== 'until';
    }
    if (repeatCountWrapEl) {
      repeatCountWrapEl.hidden = repeatEndMode !== 'count';
    }
  }

  function setRepeatMode(nextMode, autoInitDefaults) {
    repeatMode = nextMode === 'weekly' ? 'weekly' : 'none';
    repeatModeBtns.forEach((btn) => {
      btn.setAttribute('aria-pressed', btn.dataset.sfRepeatMode === repeatMode ? 'true' : 'false');
    });
    if (repeatOptionsEl) {
      repeatOptionsEl.hidden = repeatMode !== 'weekly';
    }
    if (repeatMode === 'weekly' && autoInitDefaults) {
      const startKey = getCurrentStartDateKey();
      if (getSelectedByDays().length === 0) {
        const d = parseDateKey(startKey);
        setSelectedByDays([JS_DAY_TO_BYDAY[d.getDay()]]);
      }
      if (repeatUntilInput && !repeatUntilInput.value) {
        repeatUntilInput.value = addDaysToKey(startKey, 84);
      }
      if (repeatCountInput && !repeatCountInput.value) {
        repeatCountInput.value = '12';
      }
    }
  }

  function resetRecurrenceForCreate(startKey) {
    editingWasRecurring = false;
    if (seriesEditNoticeEl) {
      seriesEditNoticeEl.hidden = true;
    }
    setSelectedByDays([]);
    if (repeatUntilInput) {
      repeatUntilInput.value = addDaysToKey(startKey, 84);
    }
    if (repeatCountInput) {
      repeatCountInput.value = '12';
    }
    setRepeatEndMode('until');
    setRepeatMode('none', false);
  }

  function populateRecurrenceFromRrule(rrule, startKey) {
    editingWasRecurring = Boolean(rrule);
    if (seriesEditNoticeEl) {
      seriesEditNoticeEl.hidden = !editingWasRecurring;
    }
    if (!rrule) {
      setSelectedByDays([]);
      if (repeatUntilInput) {
        repeatUntilInput.value = addDaysToKey(startKey, 84);
      }
      if (repeatCountInput) {
        repeatCountInput.value = '12';
      }
      setRepeatEndMode('until');
      setRepeatMode('none', false);
      return;
    }

    const parts = {};
    String(rrule).split(';').forEach((seg) => {
      const idx = seg.indexOf('=');
      if (idx > 0) {
        parts[seg.slice(0, idx)] = seg.slice(idx + 1);
      }
    });

    const days = parts.BYDAY ? parts.BYDAY.split(',').filter(Boolean) : [];
    setSelectedByDays(days);

    if (parts.COUNT && /^\d+$/.test(parts.COUNT)) {
      if (repeatCountInput) {
        repeatCountInput.value = parts.COUNT;
      }
      if (repeatUntilInput) {
        repeatUntilInput.value = addDaysToKey(startKey, 84);
      }
      setRepeatEndMode('count');
    } else if (parts.UNTIL && /^\d{8}T\d{6}Z$/.test(parts.UNTIL)) {
      const y = parts.UNTIL.slice(0, 4);
      const m = parts.UNTIL.slice(4, 6);
      const d = parts.UNTIL.slice(6, 8);
      if (repeatUntilInput) {
        repeatUntilInput.value = `${y}-${m}-${d}`;
      }
      if (repeatCountInput) {
        repeatCountInput.value = '12';
      }
      setRepeatEndMode('until');
    } else {
      setRepeatEndMode('until');
    }

    setRepeatMode('weekly', false);
  }

  function setRruleError(message) {
    if (!rruleErrorEl) {
      return;
    }
    rruleErrorEl.textContent = message || '';
    rruleErrorEl.hidden = !message;
    if (repeatUntilInput) {
      repeatUntilInput.classList.toggle('is-invalid', Boolean(message) && repeatEndMode === 'until');
    }
    if (repeatCountInput) {
      repeatCountInput.classList.toggle('is-invalid', Boolean(message) && repeatEndMode === 'count');
    }
  }

  function nextRoundedHour(baseDate) {
    const d = new Date(baseDate.getTime());
    d.setMinutes(0, 0, 0);
    d.setHours(d.getHours() + 1);
    return d;
  }

  function defaultTimedRangeForDateKey(dateKey) {
    const now = new Date();
    const todayKey = toDateInputValue(now);
    const rounded = nextRoundedHour(now);
    if (!dateKey || dateKey === todayKey) {
      const end = new Date(rounded.getTime() + 60 * 60 * 1000);
      return { start: rounded, end };
    }
    const base = parseDateKey(dateKey);
    base.setHours(rounded.getHours(), 0, 0, 0);
    const end = new Date(base.getTime() + 60 * 60 * 1000);
    return { start: base, end };
  }

  // ---------- Toast ----------
  function showToast(message, isError, isWarning) {
    if (window.sfCalendar && typeof window.sfCalendar.showToast === 'function') {
      const variant = isError ? 'error' : (isWarning ? 'warning' : 'success');
      window.sfCalendar.showToast(message, variant);
      return;
    }

    const el = document.createElement('div');
    el.className = isWarning
      ? 'toast align-items-center sf-cal-toast-warning'
      : `toast align-items-center border-0 ${isError ? 'text-bg-danger' : 'text-bg-success'}`;
    el.setAttribute('role', isError ? 'alert' : 'status');
    el.setAttribute('aria-live', isError ? 'assertive' : 'polite');
    el.setAttribute('aria-atomic', 'true');

    const flex = document.createElement('div');
    flex.className = 'd-flex';

    const body = document.createElement('div');
    body.className = 'toast-body';
    body.textContent = message;

    const close = document.createElement('button');
    close.type = 'button';
    close.className = isWarning ? 'btn-close me-2 m-auto' : 'btn-close btn-close-white me-2 m-auto';
    close.setAttribute('data-bs-dismiss', 'toast');
    close.setAttribute('aria-label', 'Đóng');

    flex.appendChild(body);
    flex.appendChild(close);
    el.appendChild(flex);
    toastsEl.appendChild(el);

    const instance = new bootstrap.Toast(el, { autohide: !isError, delay: 4000 });
    el.addEventListener('hidden.bs.toast', () => el.remove());
    instance.show();
  }

  // ---------- SubjectPicker bridge ----------
  function getPicker() {
    const root = subjectWrapEl.querySelector('[data-sf-subject-picker]');
    return root && root.__sfPicker ? root.__sfPicker : null;
  }

  function setSubjectId(subjectId) {
    const id = subjectId || '';
    const hidden = subjectWrapEl.querySelector('[data-sf-subject-value]');
    if (hidden) {
      hidden.value = id;
    }
    const picker = getPicker();
    if (picker) {
      picker.selectedId = id;
      picker.hidden.value = id;
      picker.close(true);
      picker.say('');
    }
  }

  function getSubjectId() {
    const hidden = subjectWrapEl.querySelector('[data-sf-subject-value]');
    const val = hidden ? hidden.value.trim() : '';
    return val || null;
  }

  function isSubjectPickerBusy() {
    const subjectInput = subjectWrapEl.querySelector('[data-sf-subject-input]');
    return Boolean(subjectInput && subjectInput.getAttribute('aria-busy') === 'true');
  }

  // Chan Enter trong SubjectPicker lam tu submit form (AC 11), ke ca khi trinh duyet/IME phat keypress rieng voi keydown.
  function suppressSubjectEnter(e) {
    if (e.key === 'Enter') {
      e.preventDefault();
      suppressSubjectSubmitUntil = Date.now() + 300;
    }
  }

  subjectWrapEl.addEventListener('keydown', suppressSubjectEnter);
  subjectWrapEl.addEventListener('keypress', suppressSubjectEnter);

  // ---------- Validation & errors ----------
  function setFieldError(input, errorEl, message) {
    if (!input || !errorEl) {
      return;
    }
    if (message) {
      input.classList.add('is-invalid');
      input.setAttribute('aria-invalid', 'true');
      errorEl.textContent = message;
      errorEl.hidden = false;
    } else {
      input.classList.remove('is-invalid');
      input.removeAttribute('aria-invalid');
      errorEl.textContent = '';
    }
  }

  function clearErrors() {
    formErrorEl.textContent = '';
    formErrorEl.hidden = true;
    setFieldError(titleInput, titleErrorEl, '');
    setFieldError(startInput, startErrorEl, '');
    setFieldError(endInput, endErrorEl, '');
    setFieldError(startDateInput, startDateErrorEl, '');
    setFieldError(endDateInput, endDateErrorEl, '');
    setFieldError(noteInput, noteErrorEl, '');
    setRruleError('');
    subjectErrorEl.textContent = '';
    subjectErrorEl.hidden = true;
    const subjectInput = subjectWrapEl.querySelector('[data-sf-subject-input]');
    if (subjectInput) {
      subjectInput.classList.remove('is-invalid');
      subjectInput.removeAttribute('aria-invalid');
    }
  }

  function setFormError(message) {
    formErrorEl.textContent = message;
    formErrorEl.hidden = !message;
  }

  function setSavingState(isBusy) {
    saving = isBusy;
    saveBtn.disabled = isBusy;
    const spinner = saveBtn.querySelector('.spinner-border');
    if (spinner) {
      spinner.hidden = !isBusy;
    }
  }

  function setDeletingState(isBusy) {
    deleting = isBusy;
    deleteConfirmBtn.disabled = isBusy;
    const spinner = deleteConfirmBtn.querySelector('.spinner-border');
    if (spinner) {
      spinner.hidden = !isBusy;
    }
  }

  function syncAllDayVisibility(preserveDate) {
    const isAllDay = allDayInput.checked;
    if (preserveDate) {
      if (isAllDay) {
        const sKey = startInput.value ? startInput.value.slice(0, 10) : toDateInputValue(new Date());
        const eKey = endInput.value ? endInput.value.slice(0, 10) : sKey;
        startDateInput.value = sKey;
        endDateInput.value = eKey >= sKey ? eKey : sKey;
      } else {
        const sKey = startDateInput.value || toDateInputValue(new Date());
        const range = defaultTimedRangeForDateKey(sKey);
        startInput.value = toDateTimeLocalValue(range.start);
        endInput.value = toDateTimeLocalValue(range.end);
      }
    }

    timeFieldsEl.hidden = isAllDay;
    dateFieldsEl.hidden = !isAllDay;
    startInput.required = !isAllDay;
    endInput.required = !isAllDay;
    startDateInput.required = isAllDay;
    endDateInput.required = isAllDay;
    captureCurrentDuration();
    scheduleOverlapCheck();
  }

  function formatTimeShort(date) {
    return `${pad2(date.getHours())}:${pad2(date.getMinutes())}`;
  }

  function captureCurrentDuration() {
    if (allDayInput.checked) {
      if (startDateInput.value && endDateInput.value && endDateInput.value >= startDateInput.value) {
        const sDate = parseDateKey(startDateInput.value);
        const eDate = parseDateKey(endDateInput.value);
        const days = Math.round((eDate.getTime() - sDate.getTime()) / (24 * 60 * 60 * 1000));
        if (days >= 0) {
          lastAllDaySpanDays = days;
        }
      }
      return;
    }

    if (startInput.value && endInput.value) {
      const s = new Date(startInput.value);
      const e = new Date(endInput.value);
      if (!Number.isNaN(s.getTime()) && !Number.isNaN(e.getTime()) && e.getTime() > s.getTime()) {
        lastTimedDurationMs = e.getTime() - s.getTime();
      }
    }
  }

  function hideOverlapWarning() {
    if (overlapFetchTimer) {
      clearTimeout(overlapFetchTimer);
      overlapFetchTimer = null;
    }
    if (overlapAbortController) {
      overlapAbortController.abort();
      overlapAbortController = null;
    }
    if (overlapWarnEl) {
      overlapWarnEl.hidden = true;
    }
    if (overlapWarnTextEl) {
      overlapWarnTextEl.textContent = '';
    }
  }

  function findOverlapsInList(occurrences, startMs, endMs) {
    if (!Array.isArray(occurrences)) {
      return [];
    }
    return occurrences.filter((occ) => {
      if (!occ || occ.allDay) {
        return false;
      }
      if (editingId && String(occ.eventId) === String(editingId)) {
        return false;
      }
      const occStart = Date.parse(occ.startUtc);
      const occEnd = Date.parse(occ.endUtc);
      if (Number.isNaN(occStart) || Number.isNaN(occEnd)) {
        return false;
      }
      return startMs < occEnd && occStart < endMs;
    });
  }

  function renderOverlapWarning(matches) {
    if (!overlapWarnEl || !overlapWarnTextEl) {
      return;
    }
    if (!matches || matches.length === 0) {
      overlapWarnEl.hidden = true;
      overlapWarnTextEl.textContent = '';
      return;
    }

    const preview = matches.slice(0, 2).map((occ) => {
      const s = new Date(occ.startUtc);
      const e = new Date(occ.endUtc);
      return `${occ.title} (${formatTimeShort(s)} – ${formatTimeShort(e)})`;
    });
    const extra = matches.length > 2 ? ` và ${matches.length - 2} sự kiện khác` : '';
    overlapWarnTextEl.textContent = `Khung giờ này trùng với ${preview.join(', ')}${extra}. Bạn vẫn có thể lưu.`;
    overlapWarnEl.hidden = false;
  }

  function scheduleOverlapCheck() {
    if (overlapFetchTimer) {
      clearTimeout(overlapFetchTimer);
      overlapFetchTimer = null;
    }
    if (overlapAbortController) {
      overlapAbortController.abort();
      overlapAbortController = null;
    }

    if (allDayInput.checked || !startInput.value || !endInput.value) {
      hideOverlapWarning();
      return;
    }

    const s = new Date(startInput.value);
    const e = new Date(endInput.value);
    if (Number.isNaN(s.getTime()) || Number.isNaN(e.getTime()) || e.getTime() <= s.getTime()) {
      hideOverlapWarning();
      return;
    }

    const startMs = s.getTime();
    const endMs = e.getTime();
    const loadedRange = window.sfCalendar && typeof window.sfCalendar.getLoadedRange === 'function'
      ? window.sfCalendar.getLoadedRange()
      : null;

    if (loadedRange && startMs >= loadedRange.startMs && endMs <= loadedRange.endMs && typeof window.sfCalendar.getLoadedOccurrences === 'function') {
      renderOverlapWarning(findOverlapsInList(window.sfCalendar.getLoadedOccurrences(), startMs, endMs));
      return;
    }

    overlapFetchTimer = window.setTimeout(async () => {
      overlapFetchTimer = null;
      overlapAbortController = new AbortController();
      const { signal } = overlapAbortController;
      const queryStart = new Date(startMs - 24 * 60 * 60 * 1000).toISOString();
      const queryEnd = new Date(endMs + 24 * 60 * 60 * 1000).toISOString();
      try {
        const query = new URLSearchParams({ start: queryStart, end: queryEnd });
        const response = await fetch(`${eventsUrl}?${query.toString()}`, {
          method: 'GET',
          headers: { Accept: 'application/json' },
          signal
        });
        if (!response.ok) {
          return;
        }
        const items = await response.json();
        renderOverlapWarning(findOverlapsInList(items, startMs, endMs));
      } catch {
        // Bo qua loi mang/abort cho canh bao mem
      }
    }, 200);
  }

  // ---------- Open modals ----------
  function openCreateModal(options) {
    editingId = null;
    returnFocusEl = options.triggerEl || document.activeElement;
    clearErrors();
    modalTitleEl.textContent = 'Thêm lịch';

    titleInput.value = '';
    noteInput.value = '';
    setSubjectId(null);

    if (options.allDay) {
      allDayInput.checked = true;
      startDateInput.value = options.startDate;
      endDateInput.value = options.endDate || options.startDate;
      syncAllDayVisibility(false);
      resetRecurrenceForCreate(options.startDate);
    } else {
      allDayInput.checked = false;
      startInput.value = toDateTimeLocalValue(options.start);
      endInput.value = toDateTimeLocalValue(options.end);
      lastTimedDurationMs = Math.max(15 * 60 * 1000, options.end.getTime() - options.start.getTime());
      syncAllDayVisibility(false);
      resetRecurrenceForCreate(toDateInputValue(options.start));
    }

    modal.show();
  }

  async function openEditModal(eventId, triggerEl) {
    editingId = eventId;
    returnFocusEl = triggerEl || document.activeElement;
    clearErrors();
    modalTitleEl.textContent = 'Sửa sự kiện';
    setSavingState(true);

    try {
      const response = await fetch(`${crudUrl}/${encodeURIComponent(eventId)}`, {
        method: 'GET',
        headers: { Accept: 'application/json' }
      });

      if (response.status === 404) {
        showToast('Sự kiện không còn tồn tại.', true);
        if (window.sfCalendar) {
          window.sfCalendar.refetchEvents();
        }
        return;
      }

      if (!response.ok) {
        throw new Error('http ' + response.status);
      }

      const ev = await response.json();
      titleInput.value = ev.title || '';
      noteInput.value = ev.note || '';
      setSubjectId(ev.subjectId || null);

      if (ev.allDay) {
        allDayInput.checked = true;
        const startKey = String(ev.startUtc).slice(0, 10);
        const endKeyExclusive = String(ev.endUtc).slice(0, 10);
        const endKeyInclusive = endKeyExclusive > startKey ? addDaysToKey(endKeyExclusive, -1) : startKey;
        startDateInput.value = startKey;
        endDateInput.value = endKeyInclusive;
        syncAllDayVisibility(false);
        populateRecurrenceFromRrule(ev.rrule || null, startKey);
      } else {
        allDayInput.checked = false;
        const startDateObj = new Date(ev.startUtc);
        const endDateObj = new Date(ev.endUtc);
        startInput.value = toDateTimeLocalValue(startDateObj);
        endInput.value = toDateTimeLocalValue(endDateObj);
        lastTimedDurationMs = Math.max(15 * 60 * 1000, endDateObj.getTime() - startDateObj.getTime());
        syncAllDayVisibility(false);
        populateRecurrenceFromRrule(ev.rrule || null, toDateInputValue(startDateObj));
      }

      modal.show();
    } catch {
      showToast('Không tải được chi tiết sự kiện. Hãy kiểm tra kết nối rồi thử lại.', true);
    } finally {
      setSavingState(false);
    }
  }

  function openDeleteConfirm(occ, triggerEl) {
    deletingEvent = occ;
    returnFocusEl = triggerEl || document.activeElement;
    if (occ && occ.recurring) {
      deleteTitleEl.textContent = 'Xóa cả chuỗi sự kiện lặp?';
      deleteMsgEl.textContent = `Xóa toàn bộ chuỗi sự kiện lặp "${occ.title}"? Sửa hoặc xóa sẽ áp dụng cho toàn bộ chuỗi lặp.`;
    } else {
      deleteTitleEl.textContent = 'Xóa sự kiện?';
      deleteMsgEl.textContent = `Bạn có chắc muốn xóa "${occ.title}"?`;
    }
    setDeletingState(false);
    deleteModal.show();
  }

  // ---------- Build & validate payload ----------
  function validateAndBuildPayload() {
    clearErrors();
    let firstInvalid = null;
    const markFirst = (el) => {
      if (!firstInvalid && el) {
        firstInvalid = el;
      }
    };

    const rawTitle = titleInput.value;
    const trimmedTitle = rawTitle.trim();
    if (!trimmedTitle) {
      setFieldError(titleInput, titleErrorEl, 'Tiêu đề không được để trống.');
      markFirst(titleInput);
    } else if (trimmedTitle.length > 200) {
      setFieldError(titleInput, titleErrorEl, 'Tiêu đề tối đa 200 ký tự.');
      markFirst(titleInput);
    }

    const rawNote = noteInput.value;
    const trimmedNote = rawNote.trim();
    if (trimmedNote.length > 2000) {
      setFieldError(noteInput, noteErrorEl, 'Ghi chú tối đa 2.000 ký tự.');
      markFirst(noteInput);
    }

    const isAllDay = allDayInput.checked;
    let startUtc = null;
    let endUtc = null;

    if (isAllDay) {
      const sDate = startDateInput.value;
      const eDate = endDateInput.value;
      if (!sDate) {
        setFieldError(startDateInput, startDateErrorEl, 'Chọn ngày bắt đầu.');
        markFirst(startDateInput);
      }
      if (!eDate) {
        setFieldError(endDateInput, endDateErrorEl, 'Chọn ngày kết thúc.');
        markFirst(endDateInput);
      }
      if (sDate && eDate) {
        if (eDate < sDate) {
          setFieldError(endDateInput, endDateErrorEl, 'Ngày kết thúc phải cùng ngày hoặc sau ngày bắt đầu.');
          markFirst(endDateInput);
        } else {
          startUtc = `${sDate}T00:00:00Z`;
          endUtc = `${addDaysToKey(eDate, 1)}T00:00:00Z`;
        }
      }
    } else {
      const sVal = startInput.value;
      const eVal = endInput.value;
      const sParsed = sVal ? new Date(sVal) : null;
      const eParsed = eVal ? new Date(eVal) : null;

      if (!sParsed || Number.isNaN(sParsed.getTime())) {
        setFieldError(startInput, startErrorEl, 'Chọn giờ bắt đầu.');
        markFirst(startInput);
      }
      if (!eParsed || Number.isNaN(eParsed.getTime())) {
        setFieldError(endInput, endErrorEl, 'Chọn giờ kết thúc.');
        markFirst(endInput);
      }
      if (sParsed && eParsed && !Number.isNaN(sParsed.getTime()) && !Number.isNaN(eParsed.getTime())) {
        if (eParsed.getTime() <= sParsed.getTime()) {
          setFieldError(endInput, endErrorEl, 'Giờ kết thúc phải sau giờ bắt đầu.');
          markFirst(endInput);
        } else {
          startUtc = sParsed.toISOString();
          endUtc = eParsed.toISOString();
        }
      }
    }

    let rrule = null;
    if (repeatMode === 'weekly') {
      const days = getSelectedByDays();
      const startKey = getCurrentStartDateKey();
      if (days.length === 0) {
        setRruleError('Chọn ít nhất một thứ trong tuần.');
        markFirst(weekdayBtns[0] || repeatOptionsEl);
      } else if (repeatEndMode === 'until') {
        const untilVal = repeatUntilInput ? repeatUntilInput.value : '';
        if (!untilVal) {
          setRruleError('Chọn ngày kết thúc lặp.');
          markFirst(repeatUntilInput);
        } else if (untilVal < startKey) {
          setRruleError('Ngày kết thúc lặp không được trước ngày bắt đầu sự kiện.');
          markFirst(repeatUntilInput);
        } else if (diffDaysBetweenKeys(startKey, untilVal) > 730) {
          setRruleError('Chuỗi lặp tối đa 730 ngày (2 năm) kể từ ngày bắt đầu.');
          markFirst(repeatUntilInput);
        } else {
          rrule = `FREQ=WEEKLY;BYDAY=${days.join(',')};UNTIL=${untilVal.replace(/-/g, '')}T235959Z`;
        }
      } else {
        const rawCount = repeatCountInput ? repeatCountInput.value.trim() : '';
        const count = Number(rawCount);
        if (!/^\d+$/.test(rawCount) || !Number.isInteger(count) || count < 1 || count > 200) {
          setRruleError('Số buổi lặp phải từ 1 đến 200.');
          markFirst(repeatCountInput);
        } else {
          rrule = `FREQ=WEEKLY;BYDAY=${days.join(',')};COUNT=${count}`;
        }
      }
    }

    if (firstInvalid) {
      firstInvalid.focus();
      return null;
    }

    return {
      title: trimmedTitle,
      startUtc,
      endUtc,
      allDay: isAllDay,
      subjectId: getSubjectId(),
      rrule,
      note: trimmedNote || null
    };
  }

  function applyServerValidationErrors(problem) {
    const errors = problem && problem.errors ? problem.errors : null;
    if (!errors) {
      setFormError((problem && (problem.detail || problem.title)) || 'Dữ liệu không hợp lệ.');
      return;
    }

    const isAllDay = allDayInput.checked;
    let firstEl = null;
    const remember = (el) => {
      if (!firstEl && el) {
        firstEl = el;
      }
    };

    if (errors.title && errors.title[0]) {
      setFieldError(titleInput, titleErrorEl, errors.title[0]);
      remember(titleInput);
    }
    if (errors.startUtc && errors.startUtc[0]) {
      if (isAllDay) {
        setFieldError(startDateInput, startDateErrorEl, errors.startUtc[0]);
        remember(startDateInput);
      } else {
        setFieldError(startInput, startErrorEl, errors.startUtc[0]);
        remember(startInput);
      }
    }
    if (errors.endUtc && errors.endUtc[0]) {
      if (isAllDay) {
        setFieldError(endDateInput, endDateErrorEl, errors.endUtc[0]);
        remember(endDateInput);
      } else {
        setFieldError(endInput, endErrorEl, errors.endUtc[0]);
        remember(endInput);
      }
    }
    if (errors.subjectId && errors.subjectId[0]) {
      subjectErrorEl.textContent = errors.subjectId[0];
      subjectErrorEl.hidden = false;
      const subjectInput = subjectWrapEl.querySelector('[data-sf-subject-input]');
      if (subjectInput) {
        subjectInput.classList.add('is-invalid');
        subjectInput.setAttribute('aria-invalid', 'true');
        remember(subjectInput);
      }
    }
    if (errors.rrule && errors.rrule[0]) {
      setRruleError(errors.rrule[0]);
      remember(repeatEndMode === 'count' ? repeatCountInput : repeatUntilInput);
    }
    if (errors.note && errors.note[0]) {
      setFieldError(noteInput, noteErrorEl, errors.note[0]);
      remember(noteInput);
    }

    if (!firstEl) {
      setFormError((problem && (problem.detail || problem.title)) || 'Dữ liệu không hợp lệ.');
    } else {
      firstEl.focus();
    }
  }

  // ---------- Submit & Delete ----------
  form.addEventListener('submit', async (e) => {
    e.preventDefault();
    if (saving || Date.now() < suppressSubjectSubmitUntil || isSubjectPickerBusy()) {
      return;
    }

    const payload = validateAndBuildPayload();
    if (!payload) {
      return;
    }

    setSavingState(true);
    const isEdit = Boolean(editingId);
    const url = isEdit ? `${crudUrl}/${encodeURIComponent(editingId)}` : crudUrl;
    const method = isEdit ? 'PUT' : 'POST';

    try {
      const response = await fetch(url, {
        method,
        headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
        body: JSON.stringify(payload)
      });

      if (response.ok) {
        let savedEvent = null;
        try {
          savedEvent = await response.json();
        } catch {
          savedEvent = null;
        }
        const savedId = (savedEvent && savedEvent.id) || editingId;
        const savedDateKey = payload.allDay
          ? String(payload.startUtc).slice(0, 10)
          : toDateInputValue(new Date(payload.startUtc));
        modal.hide();
        let hasOverlap = false;
        if (window.sfCalendar) {
          if (typeof window.sfCalendar.refreshSubjects === 'function') {
            window.sfCalendar.refreshSubjects();
          }
          if (typeof window.sfCalendar.focusDateAsync === 'function') {
            const occurrences = await window.sfCalendar.focusDateAsync(savedDateKey);
            hasOverlap = Boolean(savedId && occurrences.some((o) => o.eventId === savedId && o.overlaps));
          } else if (typeof window.sfCalendar.focusDate === 'function') {
            window.sfCalendar.focusDate(savedDateKey);
          } else {
            window.sfCalendar.refetchEvents();
          }
        }
        showToast(hasOverlap ? 'Đã lưu, có trùng giờ' : 'Đã lưu', false, hasOverlap);
        return;
      }

      let problem = null;
      try {
        problem = await response.json();
      } catch {
        problem = null;
      }

      if (response.status === 400) {
        applyServerValidationErrors(problem);
        return;
      }

      if (response.status === 422) {
        setFormError((problem && problem.detail) || 'Đã đạt tối đa 2.000 sự kiện. Hãy xóa bớt sự kiện cũ.');
        return;
      }

      if (response.status === 404) {
        setFormError('Sự kiện không còn tồn tại.');
        if (window.sfCalendar) {
          window.sfCalendar.refetchEvents();
        }
        return;
      }

      showToast((problem && (problem.detail || problem.title)) || 'Lưu thất bại do lỗi máy chủ. Hãy thử lại.', true);
    } catch {
      showToast('Không thể lưu sự kiện do mất kết nối mạng. Dữ liệu đã nhập vẫn được giữ.', true);
    } finally {
      setSavingState(false);
    }
  });

  deleteConfirmBtn.addEventListener('click', async () => {
    if (deleting || !deletingEvent) {
      return;
    }

    setDeletingState(true);
    const id = deletingEvent.eventId;
    const wasRecurring = Boolean(deletingEvent.recurring);

    try {
      const response = await fetch(`${crudUrl}/${encodeURIComponent(id)}`, {
        method: 'DELETE',
        headers: { Accept: 'application/json' }
      });

      if (response.status === 204 || response.status === 404) {
        deleteModal.hide();
        deletingEvent = null;
        if (window.sfCalendar) {
          if (typeof window.sfCalendar.closeQuickView === 'function') {
            window.sfCalendar.closeQuickView();
          }
          window.sfCalendar.refetchEvents();
        }
        showToast(wasRecurring ? 'Đã xóa cả chuỗi lặp' : 'Đã xóa', false);
        return;
      }

      showToast('Xóa thất bại do lỗi máy chủ. Hãy thử lại.', true);
    } catch {
      showToast('Không thể xóa sự kiện do mất kết nối mạng. Hãy thử lại.', true);
    } finally {
      setDeletingState(false);
    }
  });

  // ---------- Wire triggers ----------
  allDayInput.addEventListener('change', () => {
    clearErrors();
    syncAllDayVisibility(true);
  });

  function handleStartTimeChanged() {
    if (!startInput.value || !/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}$/.test(startInput.value)) {
      return;
    }
    const newStart = new Date(startInput.value);
    if (Number.isNaN(newStart.getTime())) {
      return;
    }
    if (lastTimedDurationMs > 0) {
      endInput.value = toDateTimeLocalValue(new Date(newStart.getTime() + lastTimedDurationMs));
    }
    scheduleOverlapCheck();
  }

  startInput.addEventListener('change', handleStartTimeChanged);
  startInput.addEventListener('input', handleStartTimeChanged);

  endInput.addEventListener('change', () => {
    captureCurrentDuration();
    scheduleOverlapCheck();
  });
  endInput.addEventListener('input', () => {
    captureCurrentDuration();
    scheduleOverlapCheck();
  });

  startDateInput.addEventListener('change', () => {
    if (!startDateInput.value) {
      return;
    }
    endDateInput.value = addDaysToKey(startDateInput.value, lastAllDaySpanDays);
  });

  endDateInput.addEventListener('change', () => {
    captureCurrentDuration();
  });

  repeatModeBtns.forEach((btn) => {
    btn.addEventListener('click', () => {
      setRruleError('');
      setRepeatMode(btn.dataset.sfRepeatMode, true);
    });
  });

  weekdayBtns.forEach((btn) => {
    btn.addEventListener('click', () => {
      setRruleError('');
      const pressed = btn.getAttribute('aria-pressed') === 'true';
      btn.setAttribute('aria-pressed', pressed ? 'false' : 'true');
    });
  });

  repeatEndBtns.forEach((btn) => {
    btn.addEventListener('click', () => {
      setRruleError('');
      setRepeatEndMode(btn.dataset.sfRepeatEnd);
    });
  });

  if (addTopBtn) {
    addTopBtn.addEventListener('click', () => {
      const targetKey = window.sfCalendar && typeof window.sfCalendar.getDefaultCreateDateKey === 'function'
        ? window.sfCalendar.getDefaultCreateDateKey()
        : null;
      const range = defaultTimedRangeForDateKey(targetKey);
      openCreateModal({ allDay: false, start: range.start, end: range.end, triggerEl: addTopBtn });
    });
  }

  if (addDayBtn) {
    addDayBtn.addEventListener('click', () => {
      const selectedKey = window.sfCalendar ? window.sfCalendar.getSelectedDateKey() : null;
      const range = defaultTimedRangeForDateKey(selectedKey);
      openCreateModal({ allDay: false, start: range.start, end: range.end, triggerEl: addDayBtn });
    });
  }

  if (qvEditBtn) {
    qvEditBtn.addEventListener('click', () => {
      const occ = window.sfCalendar ? window.sfCalendar.getActiveQuickViewOccurrence() : null;
      const triggerEl = window.sfCalendar ? window.sfCalendar.getQuickViewTriggerEl() : qvEditBtn;
      if (!occ) {
        return;
      }
      if (window.sfCalendar) {
        window.sfCalendar.closeQuickView();
      }
      openEditModal(occ.eventId, triggerEl);
    });
  }

  if (qvDeleteBtn) {
    qvDeleteBtn.addEventListener('click', () => {
      const occ = window.sfCalendar ? window.sfCalendar.getActiveQuickViewOccurrence() : null;
      const triggerEl = window.sfCalendar ? window.sfCalendar.getQuickViewTriggerEl() : qvDeleteBtn;
      if (!occ) {
        return;
      }
      if (window.sfCalendar) {
        window.sfCalendar.closeQuickView();
      }
      openDeleteConfirm(occ, triggerEl);
    });
  }

  app.addEventListener('sf:calendar-select', (e) => {
    const detail = e.detail;
    if (!detail) {
      return;
    }
    if (detail.viewType === 'dayGridMonth') {
      const startKey = detail.startStr.slice(0, 10);
      const endKeyExclusive = detail.endStr.slice(0, 10);
      const endKeyInclusive = addDaysToKey(endKeyExclusive, -1);
      // Chon 1 ngay trong Thang la bam chon ngay cho bang chi tiet (US-11); keo nhieu ngay thi mo form Ca ngay (AC 1).
      if (endKeyInclusive > startKey) {
        openCreateModal({ allDay: true, startDate: startKey, endDate: endKeyInclusive, triggerEl: document.activeElement });
      }
      return;
    }

    if (detail.allDay) {
      const startKey = detail.startStr.slice(0, 10);
      const endKeyInclusive = addDaysToKey(detail.endStr.slice(0, 10), -1);
      openCreateModal({ allDay: true, startDate: startKey, endDate: endKeyInclusive >= startKey ? endKeyInclusive : startKey, triggerEl: document.activeElement });
    } else {
      // Bam mot o gio trong Tuan/Ngay (mac dinh 30 phut) thi mo rong thanh 1 gio (AC 1); keo khoang dai hon thi giu nguyen.
      const durationMs = detail.end.getTime() - detail.start.getTime();
      const end = durationMs <= 30 * 60 * 1000
        ? new Date(detail.start.getTime() + 60 * 60 * 1000)
        : detail.end;
      openCreateModal({ allDay: false, start: detail.start, end, triggerEl: document.activeElement });
    }
  });

  app.addEventListener('sf:calendar-day-dblclick', (e) => {
    const detail = e.detail;
    if (!detail || !detail.dateKey) {
      return;
    }
    openCreateModal({ allDay: true, startDate: detail.dateKey, endDate: detail.dateKey, triggerEl: detail.triggerEl });
  });

  // ---------- Keyboard & focus management ----------
  modalEl.addEventListener('shown.bs.modal', () => {
    titleInput.focus();
  });

  modalEl.addEventListener('hidden.bs.modal', () => {
    hideOverlapWarning();
    if (returnFocusEl && typeof returnFocusEl.focus === 'function' && document.contains(returnFocusEl)) {
      returnFocusEl.focus();
    }
  });

  deleteModalEl.addEventListener('shown.bs.modal', () => {
    deleteCancelBtn.focus();
  });

  deleteModalEl.addEventListener('hidden.bs.modal', () => {
    if (returnFocusEl && typeof returnFocusEl.focus === 'function' && document.contains(returnFocusEl)) {
      returnFocusEl.focus();
    }
  });

  const initialParams = new URLSearchParams(window.location.search);
  if (initialParams.get('add') === '1') {
    initialParams.delete('add');
    const nextSearch = initialParams.toString();
    const cleanUrl = `${window.location.pathname}${nextSearch ? `?${nextSearch}` : ''}${window.location.hash}`;
    window.history.replaceState({}, '', cleanUrl);
    const targetKey = window.sfCalendar && typeof window.sfCalendar.getDefaultCreateDateKey === 'function'
      ? window.sfCalendar.getDefaultCreateDateKey()
      : null;
    const range = defaultTimedRangeForDateKey(targetKey);
    openCreateModal({ allDay: false, start: range.start, end: range.end, triggerEl: addTopBtn });
  }
})();
