(() => {
  'use strict';

  const app = document.getElementById('sf-calendar-app');
  if (!app || typeof FullCalendar === 'undefined') {
    return;
  }

  const eventsUrl = app.dataset.eventsUrl || '/api/calendar/events';
  const layoutEl = document.getElementById('sf-cal-layout');
  const rootEl = document.getElementById('sf-cal-root');
  const titleEl = document.getElementById('sf-cal-title');
  const prevBtn = document.getElementById('sf-cal-prev');
  const nextBtn = document.getElementById('sf-cal-next');
  const todayBtn = document.getElementById('sf-cal-today');
  const viewButtons = Array.from(app.querySelectorAll('[data-sf-view]'));
  const skeletonEl = document.getElementById('sf-cal-skeleton');
  const errorEl = document.getElementById('sf-cal-error');
  const errorTextEl = document.getElementById('sf-cal-error-text');
  const retryBtn = document.getElementById('sf-cal-retry');

  const dayTitleEl = document.getElementById('sf-cal-day-title');
  const dayCountEl = document.getElementById('sf-cal-day-count');
  const dayListEl = document.getElementById('sf-cal-day-list');
  const dayEmptyEl = document.getElementById('sf-cal-day-empty');

  const qvModalEl = document.getElementById('sf-cal-quickview');
  const qvDotEl = document.getElementById('sf-cal-qv-dot');
  const qvTitleEl = document.getElementById('sf-cal-qv-title');
  const qvTimeEl = document.getElementById('sf-cal-qv-time');
  const qvSubjectDotEl = document.getElementById('sf-cal-qv-subject-dot');
  const qvSubjectEl = document.getElementById('sf-cal-qv-subject');
  const qvNoteRowEl = document.getElementById('sf-cal-qv-note-row');
  const qvNoteEl = document.getElementById('sf-cal-qv-note');
  const qvOverlapEl = document.getElementById('sf-cal-qv-overlap');
  const overlapIconTpl = document.getElementById('sf-cal-overlap-icon-tpl');
  const toastsEl = document.getElementById('sf-cal-toasts');

  const qvModal = qvModalEl && typeof bootstrap !== 'undefined'
    ? new bootstrap.Modal(qvModalEl)
    : null;

  const WEEKDAYS_VI = ['Chủ Nhật', 'Thứ Hai', 'Thứ Ba', 'Thứ Tư', 'Thứ Năm', 'Thứ Sáu', 'Thứ Bảy'];

  let currentOccurrences = [];
  let selectedDateKey = toLocalDateKey(new Date());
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

    if (item.allDay) {
      return {
        id: item.eventId,
        title: item.title,
        start: String(item.startUtc).slice(0, 10),
        end: String(item.endUtc).slice(0, 10),
        allDay: true,
        classNames,
        extendedProps: { occurrence: item }
      };
    }

    return {
      id: item.eventId,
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
    if (colorHex) {
      el.setAttribute('data-subject-color', colorHex);
    } else {
      el.setAttribute('data-subject-color', '');
    }
  }

  function openQuickView(occ, triggerEl) {
    if (!occ || !qvModal) {
      return;
    }

    activeQuickViewOccurrence = occ;
    quickViewTriggerEl = triggerEl || document.activeElement;

    applyColorAttr(qvDotEl, occ.colorHex);
    qvTitleEl.textContent = occ.title;
    qvTimeEl.textContent = formatOccurrenceTimeFull(occ);

    applyColorAttr(qvSubjectDotEl, occ.colorHex);
    qvSubjectEl.textContent = occ.subjectName || 'Không gắn môn';

    if (qvOverlapEl) {
      qvOverlapEl.hidden = !occ.overlaps;
    }

    if (occ.note && occ.note.trim().length > 0) {
      qvNoteEl.textContent = occ.note;
      qvNoteRowEl.hidden = false;
    } else {
      qvNoteEl.textContent = '';
      qvNoteRowEl.hidden = true;
    }

    app.dispatchEvent(new CustomEvent('sf:calendar-quickview', {
      detail: { occurrence: occ, triggerEl: quickViewTriggerEl }
    }));

    qvModal.show();
  }

  function renderDayDots() {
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
      const dayEvents = currentOccurrences.filter((occ) => occursOnDateKey(occ, dateKey)).slice(0, 3);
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

    const dayEvents = currentOccurrences.filter((occ) => occursOnDateKey(occ, selectedDateKey));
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

      const title = document.createElement('div');
      title.className = 'sf-cal-day-ev-title';
      title.textContent = occ.title;
      head.appendChild(title);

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
      time.textContent = formatOccurrenceTimeShort(occ);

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
    titleEl.textContent = formatRangeTitle(view);
    layoutEl.dataset.view = view.type;

    viewButtons.forEach((btn) => {
      const selected = btn.dataset.sfView === view.type;
      btn.setAttribute('aria-selected', selected ? 'true' : 'false');
      btn.setAttribute('tabindex', selected ? '0' : '-1');
    });
  }

  function getTimeGridHeight() {
    return Math.max(560, window.innerHeight - 260);
  }

  function applyViewHeight(viewType) {
    if (viewType === 'dayGridMonth') {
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
    dayMaxEvents: 3,
    nowIndicator: true,
    scrollTime: '07:00:00',
    slotLabelFormat: { hour: '2-digit', minute: '2-digit', hour12: false },
    eventTimeFormat: { hour: '2-digit', minute: '2-digit', hour12: false },
    events(fetchInfo, successCallback, failureCallback) {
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
          currentOccurrences = Array.isArray(items) ? items : [];
          successCallback(currentOccurrences.map(toFullCalendarEvent));
          renderDayDots();
          updateSelectedDayHighlight();
          renderDayPanel();
          resolvePendingFetch(currentOccurrences);
        })
        .catch((err) => {
          if (err && err.name === 'AbortError') {
            return;
          }
          hideLoading();
          currentOccurrences = [];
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
          renderDayPanel();
          resolvePendingFetch([]);
        });
    },
    datesSet(info) {
      syncToolbar(info.view);
      applyViewHeight(info.view.type);
      if (info.view.type === 'dayGridMonth') {
        renderDayDots();
        updateSelectedDayHighlight();
        renderDayPanel();
      } else {
        window.requestAnimationFrame(() => {
          calendar.scrollToTime('07:00:00');
        });
      }
    },
    dateClick(info) {
      selectedDateKey = info.dateStr.slice(0, 10);
      updateSelectedDayHighlight();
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

  prevBtn.addEventListener('click', () => calendar.prev());
  nextBtn.addEventListener('click', () => calendar.next());
  todayBtn.addEventListener('click', () => {
    selectedDateKey = toLocalDateKey(new Date());
    calendar.today();
    updateSelectedDayHighlight();
    renderDayPanel();
  });

  viewButtons.forEach((btn, index) => {
    btn.addEventListener('click', () => {
      const viewName = btn.dataset.sfView;
      if (viewName) {
        calendar.changeView(viewName);
      }
    });

    btn.addEventListener('keydown', (e) => {
      let nextIndex = null;
      if (e.key === 'ArrowRight') {
        nextIndex = (index + 1) % viewButtons.length;
      } else if (e.key === 'ArrowLeft') {
        nextIndex = (index - 1 + viewButtons.length) % viewButtons.length;
      } else if (e.key === 'Home') {
        nextIndex = 0;
      } else if (e.key === 'End') {
        nextIndex = viewButtons.length - 1;
      }

      if (nextIndex === null) {
        return;
      }

      e.preventDefault();
      const targetBtn = viewButtons[nextIndex];
      targetBtn.focus();
      const viewName = targetBtn.dataset.sfView;
      if (viewName) {
        calendar.changeView(viewName);
      }
    });
  });

  retryBtn.addEventListener('click', () => calendar.refetchEvents());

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
      const view = calendar.view;
      if (view) {
        const activeStartKey = toLocalDateKey(view.activeStart);
        const activeEndKey = toLocalDateKey(view.activeEnd);
        if (dateKey < activeStartKey || dateKey >= activeEndKey) {
          calendar.gotoDate(parseDateKey(dateKey));
        }
      }
      updateSelectedDayHighlight();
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
    focusDate,
    focusDateAsync,
    showToast,
    getSelectedDateKey: () => selectedDateKey,
    getDefaultCreateDateKey,
    getActiveQuickViewOccurrence: () => activeQuickViewOccurrence,
    getQuickViewTriggerEl: () => quickViewTriggerEl,
    closeQuickView: () => { if (qvModal) { qvModal.hide(); } }
  };

  calendar.render();
})();
