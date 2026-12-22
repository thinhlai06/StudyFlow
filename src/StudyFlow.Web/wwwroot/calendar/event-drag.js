/*
  US-12b: Keo tha va keo canh doi gio su kien tren trang /lich; canh bao trung gio khong chan.
  - Luon GET /api/events/{id} roi PUT lai toan bo noi dung voi gio moi de giu nguyen mon hoc, ghi chu va cac truong khac.
  - Doi giua ca ngay va co gio: ca ngay -> o gio dai 1 gio; co gio -> ca ngay dung 1 ngay ("ngay troi noi" 00:00:00Z).
  - Loi mang / 404 / 4xx / 5xx: goi info.revert() va hien toast loi tieng Viet khong tu tat (khong lo thong bao ky thuat tieng Anh).
*/
(() => {
  'use strict';

  const app = document.getElementById('sf-calendar-app');
  if (!app) {
    return;
  }

  const crudUrl = app.dataset.crudUrl || '/api/events';
  const savingIds = new Set();

  function pad2(n) {
    return String(n).padStart(2, '0');
  }

  function toLocalDateKey(date) {
    return `${date.getFullYear()}-${pad2(date.getMonth() + 1)}-${pad2(date.getDate())}`;
  }

  function parseDateKey(key) {
    const parts = String(key).split('-').map(Number);
    return new Date(parts[0], parts[1] - 1, parts[2]);
  }

  function addDaysToKey(key, deltaDays) {
    const d = parseDateKey(key);
    d.setDate(d.getDate() + deltaDays);
    return toLocalDateKey(d);
  }

  function extractDateKey(fcEvent, useEnd) {
    const rawStr = useEnd ? fcEvent.endStr : fcEvent.startStr;
    if (rawStr && rawStr.length >= 10) {
      return rawStr.slice(0, 10);
    }
    const rawDate = useEnd ? fcEvent.end : fcEvent.start;
    return rawDate ? toLocalDateKey(rawDate) : null;
  }

  function computeUpdatedSchedule(info) {
    const ev = info.event;
    const oldEv = info.oldEvent;
    const wasAllDay = Boolean(oldEv && oldEv.allDay);
    const nowAllDay = Boolean(ev.allDay);

    // TH 1: tha su kien co gio len khu ca ngay -> ca ngay dung 1 ngay (ngay troi noi).
    if (!wasAllDay && nowAllDay) {
      const startKey = extractDateKey(ev, false);
      if (!startKey) {
        return null;
      }
      const endKey = addDaysToKey(startKey, 1);
      return {
        allDay: true,
        startUtc: `${startKey}T00:00:00Z`,
        endUtc: `${endKey}T00:00:00Z`
      };
    }

    // TH 2: tha su kien tu khu ca ngay xuong o gio -> su kien co gio dai 1 gio.
    if (wasAllDay && !nowAllDay) {
      if (!ev.start) {
        return null;
      }
      const start = ev.start;
      const end = new Date(start.getTime() + 60 * 60 * 1000);
      return {
        allDay: false,
        startUtc: start.toISOString(),
        endUtc: end.toISOString()
      };
    }

    // TH 3: ca ngay -> ca ngay (keo sang ngay khac hoac keo canh doi so ngay).
    if (nowAllDay) {
      const startKey = extractDateKey(ev, false);
      if (!startKey) {
        return null;
      }
      let endKey = extractDateKey(ev, true);
      if (!endKey || endKey <= startKey) {
        endKey = addDaysToKey(startKey, 1);
      }
      return {
        allDay: true,
        startUtc: `${startKey}T00:00:00Z`,
        endUtc: `${endKey}T00:00:00Z`
      };
    }

    // TH 4: co gio -> co gio (keo o Tuan/Ngay/Thang hoac keo canh duoi doi do dai).
    if (!ev.start) {
      return null;
    }
    let end = ev.end;
    if (!end) {
      const fallbackDuration = oldEv && oldEv.start && oldEv.end
        ? Math.max(60 * 60 * 1000, oldEv.end.getTime() - oldEv.start.getTime())
        : 60 * 60 * 1000;
      end = new Date(ev.start.getTime() + fallbackDuration);
    }

    return {
      allDay: false,
      startUtc: ev.start.toISOString(),
      endUtc: end.toISOString()
    };
  }

  function notify(message, variant) {
    if (window.sfCalendar && typeof window.sfCalendar.showToast === 'function') {
      window.sfCalendar.showToast(message, variant);
    }
  }

  async function persistScheduleChange(info) {
    if (!info || !info.event || typeof info.revert !== 'function') {
      return;
    }

    const occ = info.event.extendedProps && info.event.extendedProps.occurrence;
    const eventId = (occ && occ.eventId) || info.event.id;
    if (!eventId || savingIds.has(eventId)) {
      info.revert();
      return;
    }

    const schedule = computeUpdatedSchedule(info);
    if (!schedule) {
      info.revert();
      notify('Không xác định được thời gian mới của sự kiện. Đã hoàn lại vị trí cũ.', 'error');
      return;
    }

    savingIds.add(eventId);
    const encodedId = encodeURIComponent(eventId);

    try {
      const getResponse = await fetch(`${crudUrl}/${encodedId}`, {
        method: 'GET',
        headers: { Accept: 'application/json' }
      });

      if (getResponse.status === 404) {
        info.revert();
        notify('Sự kiện không còn tồn tại. Đã hoàn lại vị trí cũ.', 'error');
        if (window.sfCalendar && typeof window.sfCalendar.refetchEvents === 'function') {
          window.sfCalendar.refetchEvents();
        }
        return;
      }

      if (!getResponse.ok) {
        info.revert();
        notify('Không đọc được dữ liệu sự kiện từ máy chủ. Đã hoàn lại vị trí cũ.', 'error');
        return;
      }

      const existing = await getResponse.json();
      const isRecurring = Boolean(existing.rrule);
      let finalSchedule = schedule;

      // US-14: keo tha/keo gian mot buoi lap -> doi gio/thoi luong tren su kien goc (giu nguyen ngay bat dau goc).
      if (isRecurring) {
        if (schedule.allDay) {
          const origStartKey = existing.allDay
            ? String(existing.startUtc).slice(0, 10)
            : toLocalDateKey(new Date(existing.startUtc));
          const draggedStartKey = String(schedule.startUtc).slice(0, 10);
          const draggedEndKey = String(schedule.endUtc).slice(0, 10);
          const sDate = parseDateKey(draggedStartKey);
          const eDate = parseDateKey(draggedEndKey);
          const spanDays = Math.max(1, Math.round((Date.UTC(eDate.getFullYear(), eDate.getMonth(), eDate.getDate()) - Date.UTC(sDate.getFullYear(), sDate.getMonth(), sDate.getDate())) / (24 * 60 * 60 * 1000)));
          finalSchedule = {
            allDay: true,
            startUtc: `${origStartKey}T00:00:00Z`,
            endUtc: `${addDaysToKey(origStartKey, spanDays)}T00:00:00Z`
          };
        } else {
          const origStartKey = existing.allDay
            ? String(existing.startUtc).slice(0, 10)
            : toLocalDateKey(new Date(existing.startUtc));
          const origDate = parseDateKey(origStartKey);
          const newStartLocal = new Date(schedule.startUtc);
          const newEndLocal = new Date(schedule.endUtc);
          const durationMs = Math.max(15 * 60 * 1000, newEndLocal.getTime() - newStartLocal.getTime());
          origDate.setHours(newStartLocal.getHours(), newStartLocal.getMinutes(), 0, 0);
          finalSchedule = {
            allDay: false,
            startUtc: origDate.toISOString(),
            endUtc: new Date(origDate.getTime() + durationMs).toISOString()
          };
        }
      }

      const putPayload = {
        title: existing.title,
        startUtc: finalSchedule.startUtc,
        endUtc: finalSchedule.endUtc,
        allDay: finalSchedule.allDay,
        subjectId: existing.subjectId ?? null,
        planId: existing.planId ?? null,
        rrule: existing.rrule ?? null,
        note: existing.note ?? null
      };

      const putResponse = await fetch(`${crudUrl}/${encodedId}`, {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
        body: JSON.stringify(putPayload)
      });

      if (putResponse.status === 404) {
        info.revert();
        notify('Sự kiện không còn tồn tại. Đã hoàn lại vị trí cũ.', 'error');
        if (window.sfCalendar && typeof window.sfCalendar.refetchEvents === 'function') {
          window.sfCalendar.refetchEvents();
        }
        return;
      }

      if (!putResponse.ok) {
        info.revert();
        notify('Không lưu được thời gian mới của sự kiện. Đã hoàn lại vị trí cũ.', 'error');
        return;
      }

      let hasOverlap = false;
      if (window.sfCalendar) {
        if (typeof window.sfCalendar.refetchEventsAsync === 'function') {
          const occurrences = await window.sfCalendar.refetchEventsAsync();
          hasOverlap = occurrences.some((o) => o.eventId === eventId && o.overlaps);
        } else if (typeof window.sfCalendar.refetchEvents === 'function') {
          window.sfCalendar.refetchEvents();
        }
      }

      if (isRecurring) {
        if (hasOverlap) {
          notify('Đã cập nhật giờ cho cả chuỗi lặp, có trùng giờ', 'warning');
        } else {
          notify('Đã cập nhật giờ cho cả chuỗi lặp', 'success');
        }
      } else if (hasOverlap) {
        notify('Đã lưu, có trùng giờ', 'warning');
      } else {
        notify('Đã lưu', 'success');
      }
    } catch {
      info.revert();
      const message = navigator.onLine === false
        ? 'Không có kết nối mạng. Đã hoàn lại vị trí cũ.'
        : 'Không kết nối được tới máy chủ. Đã hoàn lại vị trí cũ.';
      notify(message, 'error');
    } finally {
      savingIds.delete(eventId);
    }
  }

  app.addEventListener('sf:calendar-eventdrop', (e) => {
    persistScheduleChange(e.detail);
  });

  app.addEventListener('sf:calendar-eventresize', (e) => {
    persistScheduleChange(e.detail);
  });
})();
