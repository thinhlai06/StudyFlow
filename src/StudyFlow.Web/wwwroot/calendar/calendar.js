(() => {
  'use strict';

  const app = document.getElementById('sf-calendar-app');
  if (!app || typeof FullCalendar === 'undefined') {
    return;
  }

  const eventsUrl = app.dataset.eventsUrl || '/api/calendar/events';
  const subjectsUrl = app.dataset.subjectsUrl || '/api/subjects';
  const layoutEl = document.getElementById('sf-cal-layout');
  const rootEl = document.getElementById('sf-cal-root');
  const titleEl = document.querySelector('.sf-page-title');
  const prevBtn = document.getElementById('sf-cal-prev');
  const nextBtn = document.getElementById('sf-cal-next');
  const todayBtn = document.getElementById('sf-cal-today');
  const drawerToggleBtn = document.getElementById('sf-cal-drawer-toggle');
  const viewButtons = Array.from(document.querySelectorAll('[data-sf-view]'));
  const skeletonEl = document.getElementById('sf-cal-skeleton');
  const errorEl = document.getElementById('sf-cal-error');
  const errorTextEl = document.getElementById('sf-cal-error-text');
  const retryBtn = document.getElementById('sf-cal-retry');

  const filterBarEl = document.getElementById('sf-cal-filter-bar');
  const filterChipsEl = document.getElementById('sf-cal-subject-filters');

  const miniTitleEl = document.getElementById('sf-cal-mini-title');
  const miniPrevBtn = document.getElementById('sf-cal-mini-prev');
  const miniNextBtn = document.getElementById('sf-cal-mini-next');
  const miniGridEl = document.getElementById('sf-cal-mini-grid');

  const dayAgendaEl = document.getElementById('sf-cal-day-agenda');
  const dayTitleEl = document.getElementById('sf-cal-day-title');
  const dayCountEl = document.getElementById('sf-cal-day-count');
  const dayListEl = document.getElementById('sf-cal-day-list');
  const dayEmptyEl = document.getElementById('sf-cal-day-empty');
  const dayAddLabelEl = document.getElementById('sf-cal-day-add-label');

  const qvEl = document.getElementById('sf-cal-quickview');
  const qvCloseBtn = document.getElementById('sf-cal-qv-close');
  const qvDotEl = document.getElementById('sf-cal-qv-dot');
  const qvTitleEl = document.getElementById('sf-cal-qv-title');
  const qvTimeEl = document.getElementById('sf-cal-qv-time');
  const qvRepeatRowEl = document.getElementById('sf-cal-qv-repeat-row');
  const qvRepeatEl = document.getElementById('sf-cal-qv-repeat');
  const qvSeriesNoteEl = document.getElementById('sf-cal-qv-series-note');
  const qvSubjectDotEl = document.getElementById('sf-cal-qv-subject-dot');
  const qvSubjectEl = document.getElementById('sf-cal-qv-subject');
  const qvNoteRowEl = document.getElementById('sf-cal-qv-note-row');
  const qvNoteEl = document.getElementById('sf-cal-qv-note');
  const qvOverlapEl = document.getElementById('sf-cal-qv-overlap');
  const overlapIconTpl = document.getElementById('sf-cal-overlap-icon-tpl');
  const repeatIconTpl = document.getElementById('sf-cal-repeat-icon-tpl');
  const toastsEl = document.getElementById('sf-cal-toasts');

  if (titleEl) {
    titleEl.setAttribute('aria-live', 'polite');
  }

  const WEEKDAYS_VI = ['Chủ Nhật', 'Thứ Hai', 'Thứ Ba', 'Thứ Tư', 'Thứ Năm', 'Thứ Sáu', 'Thứ Bảy'];
  const NO_SUBJECT_KEY = '__none__';

  let allOccurrences = [];
  let subjectsCatalog = [];
  const hiddenSubjectKeys = new Set();
  let cachedRangeKey = null;
  let cachedRangeBounds = null;
  let useCachedEvents = false;

  let selectedDateKey = toLocalDateKey(new Date());
  let miniMonthCursor = new Date(new Date().getFullYear(), new Date().getMonth(), 1);
  let drawerOpen = window.innerWidth >= 1200;
  let loadingTimer = null;
  let activeFetchController = null;
  let activeQuickViewOccurrence = null;
  let quickViewTriggerEl = null;
  let pendingFetchResolvers = [];

  function pad2(n) {
    return String(n).padStart(2, '0');
  }

  function toLocalDateKey(date) {
    return `${date.getFullYear()}-${pad2(date.getMonth() + 1)}-${pad2(date.getDate())}`;
  }

  function parseDateKey(key) {
    const [y, m, d] = key.split('-').map(Number);
    return new Date(y, m - 1, d);
  }

  function addDaysToKey(key, deltaDays) {
    const d = parseDateKey(key);
    d.setDate(d.getDate() + deltaDays);
    return toLocalDateKey(d);
  }

  function formatTime(date) {
    return `${pad2(date.getHours())}:${pad2(date.getMinutes())}`;
  }

  function subjectKeyOf(occ) {
    return occ && occ.subjectId ? String(occ.subjectId) : NO_SUBJECT_KEY;
  }

  function getVisibleOccurrences() {
    if (hiddenSubjectKeys.size === 0) {
      return allOccurrences;
    }
    return allOccurrences.filter((occ) => !hiddenSubjectKeys.has(subjectKeyOf(occ)));
  }

  function formatRangeTitle(view) {
    const type = view.type;
    if (type === 'dayGridMonth') {
      const mid = view.currentStart;
      return `Tháng ${mid.getMonth() + 1}, ${mid.getFullYear()}`;
    }

    if (type === 'timeGridDay') {
      const d = view.currentStart;
      return `${WEEKDAYS_VI[d.getDay()]}, ${d.getDate()} tháng ${d.getMonth() + 1}, ${d.getFullYear()}`;
    }

    const start = view.currentStart;
    const end = new Date(view.currentEnd.getTime() - 1);
    if (start.getFullYear() === end.getFullYear() && start.getMonth() === end.getMonth()) {
      return `${start.getDate()} – ${end.getDate()} tháng ${start.getMonth() + 1}, ${start.getFullYear()}`;
    }
    if (start.getFullYear() === end.getFullYear()) {
      return `${start.getDate()} tháng ${start.getMonth() + 1} – ${end.getDate()} tháng ${end.getMonth() + 1}, ${start.getFullYear()}`;
    }
    return `${start.getDate()}/${start.getMonth() + 1}/${start.getFullYear()} – ${end.getDate()}/${end.getMonth() + 1}/${end.getFullYear()}`;
  }

  function showLoadingDelayed() {
    clearTimeout(loadingTimer);
    loadingTimer = window.setTimeout(() => {
      skeletonEl.hidden = false;
    }, 300);
  }

  function hideLoading() {
    clearTimeout(loadingTimer);
    loadingTimer = null;
    skeletonEl.hidden = true;
  }

  function showError(message) {
    errorTextEl.textContent = message;
    errorEl.hidden = false;
  }

  function hideError() {
    errorEl.hidden = true;
  }

  function resolvePendingFetch(items) {
    if (pendingFetchResolvers.length === 0) {
      return;
    }
    const resolvers = pendingFetchResolvers;
    pendingFetchResolvers = [];
    resolvers.forEach((resolve) => resolve(items));
  }

  function cloneOverlapIcon(decorative) {
    if (!overlapIconTpl || !overlapIconTpl.content || !overlapIconTpl.content.firstElementChild) {
      return null;
    }
    const icon = overlapIconTpl.content.firstElementChild.cloneNode(true);
    icon.classList.add('sf-cal-event-overlap-icon');
    if (decorative) {
      icon.removeAttribute('role');
      icon.removeAttribute('aria-label');
      icon.setAttribute('aria-hidden', 'true');
    } else {
      icon.setAttribute('title', 'Trùng giờ');
    }
    return icon;
  }

  function cloneRepeatIcon(decorative) {
    if (!repeatIconTpl || !repeatIconTpl.content || !repeatIconTpl.content.firstElementChild) {
      return null;
    }
    const icon = repeatIconTpl.content.firstElementChild.cloneNode(true);
    icon.classList.add('sf-cal-event-repeat-icon');
    if (decorative) {
      icon.removeAttribute('role');
      icon.removeAttribute('aria-label');
      icon.setAttribute('aria-hidden', 'true');
    } else {
      icon.setAttribute('title', 'Lặp hàng tuần');
    }
    return icon;
  }

  const BYDAY_LABELS_VI = {
    MO: 'T2',
    TU: 'T3',
    WE: 'T4',
    TH: 'T5',
    FR: 'T6',
    SA: 'T7',
    SU: 'CN'
  };

  function formatRruleVi(rrule) {
    if (!rrule || typeof rrule !== 'string') {
      return 'Lặp hàng tuần';
    }
    const parts = {};
    rrule.split(';').forEach((seg) => {
      const idx = seg.indexOf('=');
      if (idx > 0) {
        parts[seg.slice(0, idx)] = seg.slice(idx + 1);
      }
    });
    const days = parts.BYDAY
      ? parts.BYDAY.split(',').map((code) => BYDAY_LABELS_VI[code] || code).filter(Boolean)
      : [];
    const dayText = days.length > 0 ? ` vào ${days.join(', ')}` : '';
    if (parts.UNTIL && /^\d{8}T\d{6}Z$/.test(parts.UNTIL)) {
      const y = parts.UNTIL.slice(0, 4);
      const m = parts.UNTIL.slice(4, 6);
      const d = parts.UNTIL.slice(6, 8);
      return `Hàng tuần${dayText} đến ${d}/${m}/${y}`;
    }
    if (parts.COUNT && /^\d+$/.test(parts.COUNT)) {
      return `Hàng tuần${dayText} (${parts.COUNT} buổi)`;
    }
    return days.length > 0 ? `Lặp hàng tuần (${days.join(', ')})` : 'Lặp hàng tuần';
  }

  function showToast(message, variant) {
    if (!toastsEl || typeof bootstrap === 'undefined') {
      return;
    }
    const isError = variant === 'error';
    const isWarning = variant === 'warning';
    const el = document.createElement('div');
    if (isWarning) {
      el.className = 'toast align-items-center sf-cal-toast-warning';
    } else {
      el.className = `toast align-items-center border-0 ${isError ? 'text-bg-danger' : 'text-bg-success'}`;
    }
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

  function toFullCalendarEvent(item) {
    const classNames = item.overlaps
      ? ['sf-cal-event', 'sf-cal-event--overlap']
      : ['sf-cal-event'];
    const fcId = item.recurring ? `${item.eventId}::${item.startUtc}` : item.eventId;

    if (item.allDay) {
      return {
        id: fcId,
        title: item.title,
        start: String(item.startUtc).slice(0, 10),
        end: String(item.endUtc).slice(0, 10),
        allDay: true,
        classNames,
        extendedProps: { occurrence: item }
      };
    }

    return {
      id: fcId,
      title: item.title,
      start: item.startUtc,
      end: item.endUtc,
      allDay: false,
      classNames,
      extendedProps: { occurrence: item }
    };
  }

  function occursOnDateKey(occ, dateKey) {
    if (occ.allDay) {
      const startKey = String(occ.startUtc).slice(0, 10);
      const endKey = String(occ.endUtc).slice(0, 10);
      if (startKey === endKey) {
        return dateKey === startKey;
      }
      return dateKey >= startKey && dateKey < endKey;
    }

    const dayStart = parseDateKey(dateKey);
    const dayEnd = new Date(dayStart.getFullYear(), dayStart.getMonth(), dayStart.getDate() + 1);
    const evStart = new Date(occ.startUtc);
    const evEnd = new Date(occ.endUtc);

    return evStart < dayEnd && (evEnd > dayStart || (evStart.getTime() === evEnd.getTime() && evStart >= dayStart));
  }

  function formatOccurrenceTimeShort(occ) {
    if (occ.allDay) {
      return 'Cả ngày';
    }
    const start = new Date(occ.startUtc);
    const end = new Date(occ.endUtc);
    return `${formatTime(start)} – ${formatTime(end)}`;
  }

  function formatOccurrenceTimeFull(occ) {
    if (occ.allDay) {
      const startKey = String(occ.startUtc).slice(0, 10);
      const endKey = String(occ.endUtc).slice(0, 10);
      const lastKey = endKey > startKey ? addDaysToKey(endKey, -1) : startKey;
      const startDate = parseDateKey(startKey);
      if (lastKey === startKey) {
        return `Cả ngày · ${WEEKDAYS_VI[startDate.getDay()]}, ${startDate.getDate()} tháng ${startDate.getMonth() + 1}, ${startDate.getFullYear()}`;
      }
      const lastDate = parseDateKey(lastKey);
      return `Cả ngày · ${startDate.getDate()}/${startDate.getMonth() + 1}/${startDate.getFullYear()} – ${lastDate.getDate()}/${lastDate.getMonth() + 1}/${lastDate.getFullYear()}`;
    }

    const start = new Date(occ.startUtc);
    const end = new Date(occ.endUtc);
    const sameDay = toLocalDateKey(start) === toLocalDateKey(end);
    if (sameDay) {
      return `${WEEKDAYS_VI[start.getDay()]}, ${start.getDate()} tháng ${start.getMonth() + 1}, ${start.getFullYear()} · ${formatTime(start)} – ${formatTime(end)}`;
    }
    return `${formatTime(start)} ${start.getDate()}/${start.getMonth() + 1}/${start.getFullYear()} – ${formatTime(end)} ${end.getDate()}/${end.getMonth() + 1}/${end.getFullYear()}`;
  }

  function applyColorAttr(el, colorHex) {
    if (!el) {
      return;
    }
    if (colorHex) {
      el.setAttribute('data-subject-color', colorHex);
    } else {
      el.setAttribute('data-subject-color', '');
    }
  }

  // ---------- Bo loc mon hoc phia client ----------
  function buildFilterItems() {
    const map = new Map();
    subjectsCatalog.forEach((subj) => {
      if (subj && subj.id) {
        map.set(String(subj.id), {
          key: String(subj.id),
          name: subj.name || 'Môn học',
          colorHex: subj.colorHex || null
        });
      }
    });

    let hasNoSubject = false;
    allOccurrences.forEach((occ) => {
      if (occ.subjectId) {
        const key = String(occ.subjectId);
        if (!map.has(key)) {
          map.set(key, {
            key,
            name: occ.subjectName || 'Môn học',
            colorHex: occ.colorHex || null
          });
        }
      } else {
        hasNoSubject = true;
      }
    });

    const items = Array.from(map.values());
    if (hasNoSubject) {
      items.push({ key: NO_SUBJECT_KEY, name: 'Không gắn môn', colorHex: null });
    }
    return items;
  }

  function renderSubjectFilters() {
    if (!filterBarEl || !filterChipsEl) {
      return;
    }
    const items = buildFilterItems();
    filterChipsEl.textContent = '';
    filterBarEl.hidden = false;

    if (items.length === 0) {
      filterChipsEl.hidden = true;
      return;
    }

    filterChipsEl.hidden = false;
    if (hiddenSubjectKeys.size > 0) {
      const resetBtn = document.createElement('button');
      resetBtn.type = 'button';
      resetBtn.className = 'sf-chip';
      resetBtn.setAttribute('aria-pressed', 'false');
      resetBtn.textContent = 'Hiện tất cả';
      resetBtn.addEventListener('click', () => {
        hiddenSubjectKeys.clear();
        renderSubjectFilters();
        applyClientFilter();
      });
      filterChipsEl.appendChild(resetBtn);
    }

    items.forEach((item) => {
      const btn = document.createElement('button');
      btn.type = 'button';
      btn.className = 'sf-chip';
      btn.dataset.sfSubjectFilter = item.key;
      const active = !hiddenSubjectKeys.has(item.key);
      btn.setAttribute('aria-pressed', active ? 'true' : 'false');
      applyColorAttr(btn, item.colorHex);

      const dot = document.createElement('span');
      dot.className = 'sf-cal-chip-dot';
      dot.setAttribute('aria-hidden', 'true');

      const label = document.createElement('span');
      label.textContent = item.name;

      btn.appendChild(dot);
      btn.appendChild(label);
      btn.addEventListener('click', () => {
        if (hiddenSubjectKeys.has(item.key)) {
          hiddenSubjectKeys.delete(item.key);
          btn.setAttribute('aria-pressed', 'true');
        } else {
          hiddenSubjectKeys.add(item.key);
          btn.setAttribute('aria-pressed', 'false');
        }
        applyClientFilter();
      });

      filterChipsEl.appendChild(btn);
    });
  }

  function applyClientFilter() {
    if (activeQuickViewOccurrence && hiddenSubjectKeys.has(subjectKeyOf(activeQuickViewOccurrence))) {
      closeQuickView(false);
    }
    if (cachedRangeKey) {
      useCachedEvents = true;
      calendar.refetchEvents();
    } else {
      renderDayDots();
      renderMiniMonth();
      renderDayPanel();
    }
  }

  async function refreshSubjects() {
    try {
      const response = await fetch(subjectsUrl, {
        method: 'GET',
        headers: { Accept: 'application/json' }
      });
      if (!response.ok) {
        return;
      }
      const list = await response.json();
      subjectsCatalog = Array.isArray(list) ? list : [];
      renderSubjectFilters();
    } catch {
      // Khong chan lich neu khong tai duoc danh sach mon
    }
  }

  // ---------- Ngan phai thu gon & Mini-Month ----------
  function setDrawerOpen(nextOpen) {
    drawerOpen = Boolean(nextOpen);
    layoutEl.dataset.drawerOpen = drawerOpen ? 'true' : 'false';
    if (drawerToggleBtn) {
      drawerToggleBtn.setAttribute('aria-pressed', drawerOpen ? 'true' : 'false');
    }
    window.requestAnimationFrame(() => {
      calendar.updateSize();
    });
  }

  function renderMiniMonth() {
    if (!miniTitleEl || !miniGridEl) {
      return;
    }

    const year = miniMonthCursor.getFullYear();
    const month = miniMonthCursor.getMonth();
    miniTitleEl.textContent = `Tháng ${month + 1}, ${year}`;

    const firstOfMonth = new Date(year, month, 1);
    const startOffset = (firstOfMonth.getDay() + 6) % 7; // Thu Hai = 0
    const gridStart = new Date(year, month, 1 - startOffset);

    const lastOfMonth = new Date(year, month + 1, 0);
    const totalCells = startOffset + lastOfMonth.getDate() > 35 ? 42 : 35;
    const todayKey = toLocalDateKey(new Date());
    const visibleEvents = getVisibleOccurrences();

    miniGridEl.textContent = '';

    for (let i = 0; i < totalCells; i += 1) {
      const d = new Date(gridStart.getFullYear(), gridStart.getMonth(), gridStart.getDate() + i);
      const key = toLocalDateKey(d);
      const isOther = d.getMonth() !== month;
      const isToday = key === todayKey;
      const isSelected = key === selectedDateKey;
      const hasEvents = visibleEvents.some((occ) => occursOnDateKey(occ, key));

      const btn = document.createElement('button');
      btn.type = 'button';
      btn.className = 'sf-cal-mini-day';
      if (isOther) {
        btn.classList.add('sf-cal-mini-day--other');
      }
      if (isToday) {
        btn.classList.add('sf-cal-mini-day--today');
      } else if (isSelected) {
        btn.classList.add('sf-cal-mini-day--selected');
      }

      btn.setAttribute('aria-label', `Ngày ${d.getDate()} tháng ${d.getMonth() + 1}, ${d.getFullYear()}`);
      if (isSelected) {
        btn.setAttribute('aria-current', 'date');
      }

      const num = document.createElement('span');
      num.textContent = String(d.getDate());
      btn.appendChild(num);

      if (hasEvents) {
        const dot = document.createElement('span');
        dot.className = 'sf-cal-mini-dot';
        dot.setAttribute('aria-hidden', 'true');
        btn.appendChild(dot);
      }

      btn.addEventListener('click', () => {
        selectedDateKey = key;
        miniMonthCursor = new Date(d.getFullYear(), d.getMonth(), 1);
        closeQuickView(false);
        calendar.gotoDate(d);
        updateSelectedDayHighlight();
        renderMiniMonth();
        renderDayPanel();
      });

      miniGridEl.appendChild(btn);
    }
  }

  // ---------- Inspector: Xem nhanh su kien (trong ngan phai) ----------
  function populateQuickView(occ) {
    applyColorAttr(qvDotEl, occ.colorHex);
    qvTitleEl.textContent = occ.title;
    qvTimeEl.textContent = formatOccurrenceTimeFull(occ);

    applyColorAttr(qvSubjectDotEl, occ.colorHex);
    qvSubjectEl.textContent = occ.subjectName || 'Không gắn môn';

    if (qvOverlapEl) {
      qvOverlapEl.hidden = !occ.overlaps;
    }

    if (qvRepeatRowEl && qvRepeatEl) {
      if (occ.recurring) {
        qvRepeatEl.textContent = formatRruleVi(occ.rrule);
        qvRepeatRowEl.hidden = false;
      } else {
        qvRepeatEl.textContent = '';
        qvRepeatRowEl.hidden = true;
      }
    }

    if (qvSeriesNoteEl) {
      qvSeriesNoteEl.hidden = !occ.recurring;
    }

    if (occ.note && occ.note.trim().length > 0) {
      qvNoteEl.textContent = occ.note;
      qvNoteRowEl.hidden = false;
    } else {
      qvNoteEl.textContent = '';
      qvNoteRowEl.hidden = true;
    }
  }

  function positionQuickView(triggerEl) {
    if (!qvEl) {
      return;
    }

    const margin = 12;
    const gap = 10;
    const vw = window.innerWidth;
    const vh = window.innerHeight;
    const qvRect = qvEl.getBoundingClientRect();
    const width = qvRect.width || 320;
    const height = qvRect.height || 240;

    let left = Math.round((vw - width) / 2);
    let top = Math.round((vh - height) / 2);

    if (triggerEl && typeof triggerEl.getBoundingClientRect === 'function') {
      const rect = triggerEl.getBoundingClientRect();
      if (rect.width > 0 || rect.height > 0) {
        if (rect.right + gap + width <= vw - margin) {
          left = Math.round(rect.right + gap);
        } else if (rect.left - gap - width >= margin) {
          left = Math.round(rect.left - gap - width);
        } else {
          left = Math.round(rect.left + (rect.width - width) / 2);
        }
        top = Math.round(rect.top);
      }
    }

    left = Math.max(margin, Math.min(left, vw - width - margin));
    top = Math.max(margin, Math.min(top, vh - height - margin));

    qvEl.style.left = `${left}px`;
    qvEl.style.top = `${top}px`;
  }

  function openQuickView(occ, triggerEl) {
    if (!occ || !qvEl) {
      return;
    }

    activeQuickViewOccurrence = occ;
    quickViewTriggerEl = triggerEl || document.activeElement;

    populateQuickView(occ);
    qvEl.hidden = false;
    positionQuickView(quickViewTriggerEl);

    app.dispatchEvent(new CustomEvent('sf:calendar-quickview', {
      detail: { occurrence: occ, triggerEl: quickViewTriggerEl }
    }));

    if (qvCloseBtn) {
      qvCloseBtn.focus();
    }
  }

  function closeQuickView(restoreFocus = true) {
    const hadQuickView = Boolean(activeQuickViewOccurrence);
    activeQuickViewOccurrence = null;
    if (qvEl) {
      qvEl.hidden = true;
    }
    if (restoreFocus && hadQuickView && quickViewTriggerEl && typeof quickViewTriggerEl.focus === 'function' && document.contains(quickViewTriggerEl)) {
      quickViewTriggerEl.focus();
    }
  }

  function syncActiveQuickViewAfterFetch() {
    if (!activeQuickViewOccurrence) {
      return;
    }
    const visible = getVisibleOccurrences();
    const updated = visible.find((o) => o.eventId === activeQuickViewOccurrence.eventId && o.startUtc === activeQuickViewOccurrence.startUtc)
      || visible.find((o) => o.eventId === activeQuickViewOccurrence.eventId);
    if (!updated) {
      closeQuickView(false);
      return;
    }
    activeQuickViewOccurrence = updated;
    populateQuickView(updated);
  }

  // ---------- Day dots & Danh sach ngay ----------
  function renderDayDots() {
    const visibleEvents = getVisibleOccurrences();
    const dayCells = rootEl.querySelectorAll('.fc-daygrid-day[data-date]');
    dayCells.forEach((cell) => {
      const dateKey = cell.getAttribute('data-date');
      const topEl = cell.querySelector('.fc-daygrid-day-top');
      if (!topEl || !dateKey) {
        return;
      }

      let dotsEl = topEl.querySelector('.sf-cal-day-dots');
      if (!dotsEl) {
        dotsEl = document.createElement('span');
        dotsEl.className = 'sf-cal-day-dots';
        dotsEl.setAttribute('aria-hidden', 'true');
        topEl.appendChild(dotsEl);
      }

      dotsEl.textContent = '';
      const dayEvents = visibleEvents.filter((occ) => occursOnDateKey(occ, dateKey)).slice(0, 3);
      dayEvents.forEach((occ) => {
        const dot = document.createElement('span');
        dot.className = 'sf-cal-day-dot';
        applyColorAttr(dot, occ.colorHex);
        dotsEl.appendChild(dot);
      });
    });
  }

  function updateSelectedDayHighlight() {
    const dayCells = rootEl.querySelectorAll('.fc-daygrid-day[data-date]');
    dayCells.forEach((cell) => {
      cell.classList.toggle('sf-cal-day-selected', cell.getAttribute('data-date') === selectedDateKey);
    });
  }

  function renderDayPanel() {
    const d = parseDateKey(selectedDateKey);
    const todayKey = toLocalDateKey(new Date());
    const suffix = selectedDateKey === todayKey ? ' (hôm nay)' : '';
    dayTitleEl.textContent = `Ngày ${d.getDate()} tháng ${d.getMonth() + 1}${suffix}`;
    if (dayAddLabelEl) {
      dayAddLabelEl.textContent = `Thêm lịch ngày ${d.getDate()}/${d.getMonth() + 1}`;
    }

    const dayEvents = getVisibleOccurrences().filter((occ) => occursOnDateKey(occ, selectedDateKey));
    dayListEl.textContent = '';

    if (dayEvents.length === 0) {
      dayCountEl.textContent = 'Trống';
      dayListEl.hidden = true;
      dayEmptyEl.hidden = false;
      return;
    }

    dayCountEl.textContent = `${dayEvents.length} lịch`;
    dayEmptyEl.hidden = true;
    dayListEl.hidden = false;

    dayEvents.forEach((occ) => {
      const li = document.createElement('li');
      const btn = document.createElement('button');
      btn.type = 'button';
      btn.className = occ.overlaps ? 'sf-cal-day-item sf-cal-day-item--overlap' : 'sf-cal-day-item';
      applyColorAttr(btn, occ.colorHex);

      const bar = document.createElement('span');
      bar.className = 'sf-cal-day-bar';
      bar.setAttribute('aria-hidden', 'true');

      const body = document.createElement('div');
      body.className = 'sf-cal-day-body';

      const head = document.createElement('div');
      head.className = 'sf-cal-day-ev-head';

      const titleWrap = document.createElement('div');
      titleWrap.className = 'sf-cal-day-ev-title-wrap';

      const title = document.createElement('div');
      title.className = 'sf-cal-day-ev-title';
      title.textContent = occ.title;
      titleWrap.appendChild(title);

      if (occ.recurring) {
        const repIcon = cloneRepeatIcon(false);
        if (repIcon) {
          titleWrap.appendChild(repIcon);
        }
      }

      head.appendChild(titleWrap);

      if (occ.overlaps) {
        const badge = document.createElement('span');
        badge.className = 'sf-cal-overlap-badge';
        const icon = cloneOverlapIcon(true);
        if (icon) {
          badge.appendChild(icon);
        }
        const badgeText = document.createElement('span');
        badgeText.textContent = 'Trùng giờ';
        badge.appendChild(badgeText);
        head.appendChild(badge);
      }

      const time = document.createElement('div');
      time.className = 'sf-cal-day-ev-time';
      time.textContent = occ.subjectName
        ? `${formatOccurrenceTimeShort(occ)} · ${occ.subjectName}`
        : formatOccurrenceTimeShort(occ);

      body.appendChild(head);
      body.appendChild(time);
      btn.appendChild(bar);
      btn.appendChild(body);
      btn.addEventListener('click', () => openQuickView(occ, btn));

      li.appendChild(btn);
      dayListEl.appendChild(li);
    });
  }

  function syncToolbar(view) {
    if (titleEl) {
      titleEl.textContent = formatRangeTitle(view);
    }
    layoutEl.dataset.view = view.type;

    viewButtons.forEach((btn) => {
      const selected = btn.dataset.sfView === view.type;
      btn.setAttribute('aria-pressed', selected ? 'true' : 'false');
    });
  }

  function getTimeGridHeight() {
    return Math.max(560, window.innerHeight - 230);
  }

  function applyViewHeight(viewType) {
    if (viewType === 'dayGridMonth' || viewType === 'listWeek') {
      if (calendar.getOption('height') !== 'auto') {
        calendar.setOption('height', 'auto');
      }
      return;
    }

    const targetHeight = getTimeGridHeight();
    if (calendar.getOption('height') !== targetHeight) {
      calendar.setOption('height', targetHeight);
    }
  }

  const calendar = new FullCalendar.Calendar(rootEl, {
    locale: 'vi',
    firstDay: 1,
    timeZone: 'local',
    initialView: 'dayGridMonth',
    headerToolbar: false,
    height: 'auto',
    editable: true,
    eventStartEditable: true,
    eventDurationEditable: true,
    selectable: true,
    selectMirror: true,
    unselectAuto: true,
    slotEventOverlap: false,
    eventMinHeight: 24,
    dayMaxEvents: 3,
    moreLinkContent(arg) {
      return `+${arg.num} khác`;
    },
    nowIndicator: true,
    scrollTime: '07:00:00',
    slotLabelFormat: { hour: '2-digit', minute: '2-digit', hour12: false },
    eventTimeFormat: { hour: '2-digit', minute: '2-digit', hour12: false },
    views: {
      listWeek: {
        noEventsText: 'Tuần này chưa có lịch học'
      }
    },
    events(fetchInfo, successCallback, failureCallback) {
      const rangeKey = `${fetchInfo.start.toISOString()}|${fetchInfo.end.toISOString()}`;
      if (useCachedEvents && cachedRangeKey === rangeKey) {
        useCachedEvents = false;
        successCallback(getVisibleOccurrences().map(toFullCalendarEvent));
        renderDayDots();
        updateSelectedDayHighlight();
        renderMiniMonth();
        renderDayPanel();
        return;
      }
      useCachedEvents = false;

      if (activeFetchController) {
        activeFetchController.abort();
      }
      activeFetchController = new AbortController();
      const { signal } = activeFetchController;

      hideError();
      showLoadingDelayed();

      const query = new URLSearchParams({
        start: fetchInfo.start.toISOString(),
        end: fetchInfo.end.toISOString()
      });

      fetch(`${eventsUrl}?${query.toString()}`, {
        method: 'GET',
        headers: { Accept: 'application/json' },
        signal
      })
        .then(async (response) => {
          if (!response.ok) {
            const serverError = new Error('http');
            serverError.userMessage = response.status >= 500
              ? 'Máy chủ đang gặp sự cố, chưa tải được lịch. Hãy thử lại.'
              : `Không tải được dữ liệu lịch (máy chủ trả mã ${response.status}). Hãy thử lại.`;
            throw serverError;
          }
          return response.json();
        })
        .then((items) => {
          hideLoading();
          cachedRangeKey = rangeKey;
          cachedRangeBounds = {
            startMs: fetchInfo.start.getTime(),
            endMs: fetchInfo.end.getTime()
          };
          allOccurrences = Array.isArray(items) ? items : [];
          renderSubjectFilters();
          successCallback(getVisibleOccurrences().map(toFullCalendarEvent));
          renderDayDots();
          updateSelectedDayHighlight();
          renderMiniMonth();
          renderDayPanel();
          syncActiveQuickViewAfterFetch();
          resolvePendingFetch(allOccurrences);
        })
        .catch((err) => {
          if (err && err.name === 'AbortError') {
            return;
          }
          hideLoading();
          cachedRangeKey = null;
          cachedRangeBounds = null;
          allOccurrences = [];
          let message;
          if (err && typeof err.userMessage === 'string') {
            message = err.userMessage;
          } else if (navigator.onLine === false) {
            message = 'Không có kết nối mạng. Hãy kiểm tra kết nối rồi thử lại.';
          } else {
            message = 'Không kết nối được tới máy chủ. Hãy kiểm tra kết nối rồi thử lại.';
          }
          showError(message);
          failureCallback(err);
          renderDayDots();
          renderMiniMonth();
          renderDayPanel();
          resolvePendingFetch([]);
        });
    },
    datesSet(info) {
      closeQuickView(false);
      syncToolbar(info.view);
      applyViewHeight(info.view.type);
      const anchor = info.view.currentStart;
      miniMonthCursor = new Date(anchor.getFullYear(), anchor.getMonth(), 1);
      renderMiniMonth();
      if (info.view.type === 'dayGridMonth') {
        renderDayDots();
        updateSelectedDayHighlight();
        renderDayPanel();
      } else if (info.view.type === 'timeGridWeek' || info.view.type === 'timeGridDay') {
        renderDayPanel();
        window.requestAnimationFrame(() => {
          calendar.scrollToTime('07:00:00');
        });
      } else {
        renderDayPanel();
      }
    },
    dateClick(info) {
      selectedDateKey = info.dateStr.slice(0, 10);
      closeQuickView(false);
      updateSelectedDayHighlight();
      renderMiniMonth();
      renderDayPanel();

      app.dispatchEvent(new CustomEvent('sf:calendar-dateclick', {
        detail: {
          viewType: info.view.type,
          date: info.date,
          dateStr: info.dateStr,
          allDay: info.allDay,
          triggerEl: info.dayEl
        }
      }));
    },
    select(info) {
      app.dispatchEvent(new CustomEvent('sf:calendar-select', {
        detail: {
          viewType: info.view.type,
          start: info.start,
          end: info.end,
          startStr: info.startStr,
          endStr: info.endStr,
          allDay: info.allDay
        }
      }));
      calendar.unselect();
    },
    eventClick(info) {
      info.jsEvent.preventDefault();
      openQuickView(info.event.extendedProps.occurrence, info.el);
    },
    eventDrop(info) {
      app.dispatchEvent(new CustomEvent('sf:calendar-eventdrop', { detail: info }));
    },
    eventResize(info) {
      app.dispatchEvent(new CustomEvent('sf:calendar-eventresize', { detail: info }));
    },
    eventContent(arg) {
      const occ = arg.event.extendedProps.occurrence;

      if (arg.view.type === 'listWeek') {
        const row = document.createElement('div');
        row.className = 'sf-cal-list-row';

        const titleSpan = document.createElement('span');
        titleSpan.className = 'sf-cal-list-title';
        titleSpan.textContent = occ ? occ.title : arg.event.title;
        row.appendChild(titleSpan);

        const meta = document.createElement('span');
        meta.className = 'sf-cal-list-meta';

        if (occ && occ.recurring) {
          const repIcon = cloneRepeatIcon(false);
          if (repIcon) {
            meta.appendChild(repIcon);
          }
        }

        if (occ && occ.subjectName) {
          const subj = document.createElement('span');
          subj.textContent = occ.subjectName;
          meta.appendChild(subj);
        }

        if (occ && occ.recurring) {
        const repIcon = cloneRepeatIcon(false);
        if (repIcon) {
          meta.appendChild(repIcon);
        }
      }

      if (occ && occ.overlaps) {
          const badge = document.createElement('span');
          badge.className = 'sf-cal-overlap-badge';
          const icon = cloneOverlapIcon(true);
          if (icon) {
            badge.appendChild(icon);
          }
          const badgeText = document.createElement('span');
          badgeText.textContent = 'Trùng giờ';
          badge.appendChild(badgeText);
          meta.appendChild(badge);
        }

        if (meta.childNodes.length > 0) {
          row.appendChild(meta);
        }

        return { domNodes: [row] };
      }

      const hasTime = !arg.event.allDay && Boolean(arg.timeText);
      const wrap = document.createElement('div');
      wrap.className = hasTime
        ? 'sf-cal-event-inner sf-cal-event-inner--timed'
        : 'sf-cal-event-inner';

      const meta = document.createElement('span');
      meta.className = 'sf-cal-event-meta';

      const dot = document.createElement('span');
      dot.className = 'sf-cal-event-dot';
      dot.setAttribute('aria-hidden', 'true');
      meta.appendChild(dot);

      if (hasTime) {
        const timeEl = document.createElement('span');
        timeEl.className = 'sf-cal-event-time';
        timeEl.textContent = arg.timeText;
        meta.appendChild(timeEl);
      }

      if (occ && occ.recurring) {
        const repIcon = cloneRepeatIcon(false);
        if (repIcon) {
          meta.appendChild(repIcon);
        }
      }

      if (occ && occ.overlaps) {
        const warnIcon = cloneOverlapIcon(false);
        if (warnIcon) {
          meta.appendChild(warnIcon);
        }
      }

      wrap.appendChild(meta);

      const titleSpan = document.createElement('span');
      titleSpan.className = 'sf-cal-event-title';
      titleSpan.textContent = occ ? occ.title : arg.event.title;
      wrap.appendChild(titleSpan);

      return { domNodes: [wrap] };
    },
    eventDidMount(info) {
      const occ = info.event.extendedProps.occurrence;
      applyColorAttr(info.el, occ ? occ.colorHex : null);
      info.el.setAttribute('tabindex', '0');
      info.el.setAttribute('role', 'button');
      info.el.addEventListener('keydown', (e) => {
        if (e.key === 'Enter' || e.key === ' ') {
          e.preventDefault();
          openQuickView(occ, info.el);
        }
      });
    }
  });

  if (prevBtn) {
    prevBtn.addEventListener('click', () => calendar.prev());
  }
  if (nextBtn) {
    nextBtn.addEventListener('click', () => calendar.next());
  }
  if (todayBtn) {
    todayBtn.addEventListener('click', () => {
      const now = new Date();
      selectedDateKey = toLocalDateKey(now);
      miniMonthCursor = new Date(now.getFullYear(), now.getMonth(), 1);
      closeQuickView(false);
      calendar.today();
      updateSelectedDayHighlight();
      renderMiniMonth();
      renderDayPanel();
    });
  }

  if (drawerToggleBtn) {
    drawerToggleBtn.addEventListener('click', () => {
      setDrawerOpen(!drawerOpen);
    });
  }

  if (miniPrevBtn) {
    miniPrevBtn.addEventListener('click', () => {
      miniMonthCursor = new Date(miniMonthCursor.getFullYear(), miniMonthCursor.getMonth() - 1, 1);
      renderMiniMonth();
    });
  }

  if (miniNextBtn) {
    miniNextBtn.addEventListener('click', () => {
      miniMonthCursor = new Date(miniMonthCursor.getFullYear(), miniMonthCursor.getMonth() + 1, 1);
      renderMiniMonth();
    });
  }

  if (qvCloseBtn) {
    qvCloseBtn.addEventListener('click', () => closeQuickView(true));
  }

  if (qvEl) {
    qvEl.addEventListener('keydown', (e) => {
      if (e.key === 'Escape') {
        e.preventDefault();
        closeQuickView(true);
      }
    });
  }

  document.addEventListener('pointerdown', (e) => {
    if (!activeQuickViewOccurrence || !qvEl || qvEl.hidden) {
      return;
    }
    const target = e.target;
    if (qvEl.contains(target) || (target && target.closest && (target.closest('.fc-event') || target.closest('.sf-cal-day-item')))) {
      return;
    }
    closeQuickView(false);
  });

  window.addEventListener('resize', () => {
    if (activeQuickViewOccurrence && qvEl && !qvEl.hidden) {
      positionQuickView(quickViewTriggerEl);
    }
  });

  viewButtons.forEach((btn) => {
    btn.addEventListener('click', () => {
      const viewName = btn.dataset.sfView;
      if (viewName) {
        calendar.changeView(viewName);
      }
    });
  });

  if (retryBtn) {
    retryBtn.addEventListener('click', () => calendar.refetchEvents());
  }

  rootEl.addEventListener('dblclick', (e) => {
    if (calendar.view.type !== 'dayGridMonth') {
      return;
    }
    const dayCell = e.target.closest('.fc-daygrid-day[data-date]');
    if (!dayCell || e.target.closest('.fc-event')) {
      return;
    }
    const dateKey = dayCell.getAttribute('data-date');
    if (dateKey) {
      app.dispatchEvent(new CustomEvent('sf:calendar-day-dblclick', {
        detail: { dateKey, triggerEl: dayCell }
      }));
    }
  });

  function getDefaultCreateDateKey() {
    const view = calendar.view;
    if (!view) {
      return selectedDateKey;
    }
    if (view.type === 'timeGridDay') {
      return toLocalDateKey(view.currentStart);
    }
    const activeStartKey = toLocalDateKey(view.activeStart);
    const activeEndKey = toLocalDateKey(view.activeEnd);
    if (selectedDateKey >= activeStartKey && selectedDateKey < activeEndKey) {
      return selectedDateKey;
    }
    const todayKey = toLocalDateKey(new Date());
    if (todayKey >= activeStartKey && todayKey < activeEndKey) {
      return todayKey;
    }
    return toLocalDateKey(view.currentStart);
  }

  function focusDate(dateKey) {
    if (dateKey) {
      selectedDateKey = dateKey;
      const d = parseDateKey(dateKey);
      miniMonthCursor = new Date(d.getFullYear(), d.getMonth(), 1);
      const view = calendar.view;
      if (view) {
        const activeStartKey = toLocalDateKey(view.activeStart);
        const activeEndKey = toLocalDateKey(view.activeEnd);
        if (dateKey < activeStartKey || dateKey >= activeEndKey) {
          calendar.gotoDate(d);
        }
      }
      updateSelectedDayHighlight();
      renderMiniMonth();
      renderDayPanel();
    }
    calendar.refetchEvents();
  }

  function refetchEventsAsync() {
    return new Promise((resolve) => {
      pendingFetchResolvers.push(resolve);
      calendar.refetchEvents();
    });
  }

  function focusDateAsync(dateKey) {
    return new Promise((resolve) => {
      pendingFetchResolvers.push(resolve);
      focusDate(dateKey);
    });
  }

  window.sfCalendar = {
    refetchEvents: () => calendar.refetchEvents(),
    refetchEventsAsync,
    refreshSubjects,
    focusDate,
    focusDateAsync,
    showToast,
    getSelectedDateKey: () => selectedDateKey,
    getDefaultCreateDateKey,
    getActiveQuickViewOccurrence: () => activeQuickViewOccurrence,
    getQuickViewTriggerEl: () => quickViewTriggerEl,
    getLoadedOccurrences: () => allOccurrences.slice(),
    getLoadedRange: () => cachedRangeBounds,
    closeQuickView: () => closeQuickView(false)
  };

  document.addEventListener('keydown', (e) => {
    if (e.key === 'Escape') {
      if (activeQuickViewOccurrence) {
        e.preventDefault();
        closeQuickView(true);
        return;
      }
      if (drawerOpen && window.innerWidth < 1200) {
        e.preventDefault();
        setDrawerOpen(false);
        if (drawerToggleBtn) { drawerToggleBtn.focus(); }
        return;
      }
    }
    if (e.ctrlKey || e.metaKey || e.altKey || e.isComposing) {
      return;
    }
    const target = e.target;
    if (target && (target.tagName === 'INPUT' || target.tagName === 'TEXTAREA' || target.tagName === 'SELECT' || target.isContentEditable)) {
      return;
    }
    if (document.querySelector('.modal.show')) {
      return;
    }
    const key = e.key.toLowerCase();
    if (key === 't') {
      e.preventDefault();
      if (todayBtn) { todayBtn.click(); }
    } else if (key === 'n') {
      e.preventDefault();
      const addBtn = document.getElementById('sf-cal-add-btn');
      if (addBtn) { addBtn.click(); }
    } else if (e.key === 'ArrowLeft') {
      e.preventDefault();
      calendar.prev();
    } else if (e.key === 'ArrowRight') {
      e.preventDefault();
      calendar.next();
    }
  });

  setDrawerOpen(drawerOpen);
  refreshSubjects();
  calendar.render();
})();
