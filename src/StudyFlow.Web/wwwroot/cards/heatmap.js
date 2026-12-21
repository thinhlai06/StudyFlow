/*
  US-41: Ban do nhiet on the kieu Anki (Review Heatmap) tren trang /the.
  - Chi dung DOM API va textContent, khong chen chuoi HTML.
  - Dong bo theo mui gio nguoi dung tu API GET /api/review/heatmap?year=YYYY.
  - Ho tro ban phim voi roving tabindex (1 diem Tab + phim mui ten / Home / End) va AbortController khi chuyen nam nhanh.
*/
(function () {
    'use strict';

    var root = document.querySelector('[data-sf-heatmap]');
    if (!root) { return; }

    var LOADING_DELAY_MS = 250;
    var WEEKDAYS_VI = ['Chủ Nhật', 'Thứ Hai', 'Thứ Ba', 'Thứ Tư', 'Thứ Năm', 'Thứ Sáu', 'Thứ Bảy'];
    var DEFAULT_TOOLTIP = 'Di chuột hoặc chọn một ô để xem số lượt ôn trong ngày.';

    var stateEls = root.querySelectorAll('[data-sf-hm-state]');
    var todaySummaryEl = document.getElementById('sf-heatmap-today-summary');
    var prevBtn = document.getElementById('sf-heatmap-prev');
    var todayYearBtn = document.getElementById('sf-heatmap-today-year');
    var yearLabelEl = document.getElementById('sf-heatmap-year-label');
    var nextBtn = document.getElementById('sf-heatmap-next');
    var retryBtn = document.getElementById('sf-heatmap-retry');
    var scrollEl = root.querySelector('.sf-heatmap-scroll');
    var monthsEl = document.getElementById('sf-heatmap-months');
    var gridEl = document.getElementById('sf-heatmap-grid');
    var tooltipEl = document.getElementById('sf-heatmap-tooltip');
    var avgEl = document.getElementById('sf-hm-avg');
    var learnedEl = document.getElementById('sf-hm-learned');
    var longestEl = document.getElementById('sf-hm-longest');
    var currentEl = document.getElementById('sf-hm-current');

    var currentData = null;
    var lastRequestedYear = null;
    var activeCells = [];
    var activeIndex = 0;
    var requestSeq = 0;
    var abortController = null;

    function showState(name) {
        for (var i = 0; i < stateEls.length; i++) {
            stateEls[i].hidden = stateEls[i].getAttribute('data-sf-hm-state') !== name;
        }
    }

    function pad2(n) {
        return n < 10 ? '0' + n : String(n);
    }

    function isoDate(year, monthIndex, day) {
        return year + '-' + pad2(monthIndex + 1) + '-' + pad2(day);
    }

    function formatCellLabel(year, monthIndex, day, weekdayJs, count) {
        var dayName = WEEKDAYS_VI[weekdayJs] || '';
        var dateLabel = pad2(day) + '/' + pad2(monthIndex + 1) + '/' + year;
        if (count > 0) {
            return dayName + ', ' + dateLabel + ': ' + count + ' lượt ôn thẻ';
        }
        return dayName + ', ' + dateLabel + ': chưa ôn thẻ nào';
    }

    function updateNav(year, minYear, maxYear) {
        yearLabelEl.textContent = String(year);
        prevBtn.disabled = year <= minYear;
        nextBtn.disabled = year >= maxYear;
        todayYearBtn.disabled = year === maxYear;
        todayYearBtn.setAttribute(
            'aria-label',
            year === maxYear
                ? 'Đang xem năm hiện tại ' + year
                : 'Quay về năm hiện tại ' + maxYear);
    }

    function updateSummaryAndStats(data) {
        if (data.todayReviewed > 0) {
            todaySummaryEl.textContent = 'Đã ôn ' + data.todayReviewed + ' lượt thẻ hôm nay';
        } else {
            todaySummaryEl.textContent = 'Chưa ôn thẻ nào hôm nay';
        }

        avgEl.textContent = data.dailyAverage + ' thẻ';
        avgEl.classList.toggle('is-accent', data.dailyAverage > 0);

        learnedEl.textContent = data.daysLearnedPercent + '%';
        learnedEl.classList.toggle('is-accent', data.daysLearnedPercent > 0);

        longestEl.textContent = data.longestStreak + ' ngày';
        longestEl.classList.toggle('is-accent', data.longestStreak > 0);

        currentEl.textContent = data.currentStreak + ' ngày';
        currentEl.classList.toggle('is-accent', data.currentStreak > 0);
        currentEl.classList.toggle('is-muted', data.currentStreak === 0);
    }

    function setActiveCell(index, moveFocus) {
        if (activeCells.length === 0) { return; }
        var clamped = Math.max(0, Math.min(activeCells.length - 1, index));
        if (activeCells[activeIndex]) {
            activeCells[activeIndex].tabIndex = -1;
        }
        activeIndex = clamped;
        var next = activeCells[activeIndex];
        next.tabIndex = 0;
        if (moveFocus) {
            next.focus();
            tooltipEl.textContent = next.getAttribute('aria-label') || DEFAULT_TOOLTIP;
        }
    }

    function scrollCellIntoHorizontalView(cell) {
        if (!scrollEl || !cell) { return; }
        if (scrollEl.scrollWidth <= scrollEl.clientWidth) {
            scrollEl.scrollLeft = 0;
            return;
        }
        var target = cell.offsetLeft - scrollEl.clientWidth + 96;
        scrollEl.scrollLeft = Math.max(0, Math.min(scrollEl.scrollWidth - scrollEl.clientWidth, target));
    }

    function renderGrid(data) {
        var dayMap = Object.create(null);
        if (Array.isArray(data.days)) {
            for (var i = 0; i < data.days.length; i++) {
                var item = data.days[i];
                dayMap[item.date] = item;
            }
        }

        var year = data.year;
        var jan1 = new Date(Date.UTC(year, 0, 1));
        var dec31 = new Date(Date.UTC(year, 11, 31));
        // Thu 2 = 0 .. Chu Nhat = 6
        var startOffset = (jan1.getUTCDay() + 6) % 7;
        var totalDays = Math.round((dec31.getTime() - jan1.getTime()) / 86400000) + 1;
        var totalCells = startOffset + totalDays;
        var totalWeeks = Math.ceil(totalCells / 7);

        gridEl.replaceChildren();
        monthsEl.replaceChildren();
        monthsEl.style.setProperty('--sf-hm-weeks', String(totalWeeks));
        activeCells = [];

        for (var p = 0; p < startOffset; p++) {
            var pad = document.createElement('span');
            pad.className = 'sf-heatmap-pad';
            pad.setAttribute('aria-hidden', 'true');
            gridEl.appendChild(pad);
        }

        var monthFirstWeek = Object.create(null);
        var todayIso = data.today || '';
        var todayIndex = -1;

        for (var offset = 0; offset < totalDays; offset++) {
            var d = new Date(Date.UTC(year, 0, 1 + offset));
            var m = d.getUTCMonth();
            var dayNum = d.getUTCDate();
            var weekCol = Math.floor((startOffset + offset) / 7) + 1;

            if (monthFirstWeek[m] === undefined) {
                monthFirstWeek[m] = weekCol;
            }

            var key = isoDate(year, m, dayNum);
            var entry = dayMap[key];
            var count = entry ? entry.count : 0;
            var level = entry ? entry.level : 0;
            var label = formatCellLabel(year, m, dayNum, d.getUTCDay(), count);

            var cell = document.createElement('button');
            cell.type = 'button';
            cell.className = 'sf-heatmap-cell';
            cell.tabIndex = -1;
            if (key === todayIso) {
                cell.classList.add('is-today');
                cell.setAttribute('aria-current', 'date');
                todayIndex = offset;
            }
            cell.setAttribute('data-level', String(level));
            cell.setAttribute('data-date', key);
            cell.setAttribute('aria-label', label);
            cell.setAttribute('title', label);

            (function (cellIdx, cellLabel) {
                cell.addEventListener('mouseenter', function () {
                    tooltipEl.textContent = cellLabel;
                });
                cell.addEventListener('focus', function () {
                    setActiveCell(cellIdx, false);
                    tooltipEl.textContent = cellLabel;
                });
                cell.addEventListener('click', function () {
                    setActiveCell(cellIdx, false);
                    tooltipEl.textContent = cellLabel;
                });
            })(offset, label);

            activeCells.push(cell);
            gridEl.appendChild(cell);
        }

        for (var month = 0; month < 12; month++) {
            if (monthFirstWeek[month] === undefined) { continue; }
            var labelSpan = document.createElement('span');
            labelSpan.className = 'sf-heatmap-month';
            labelSpan.style.gridColumn = String(monthFirstWeek[month]);
            labelSpan.textContent = 'Th' + (month + 1);
            monthsEl.appendChild(labelSpan);
        }

        var initialIndex = todayIndex >= 0 ? todayIndex : activeCells.length - 1;
        activeIndex = 0;
        setActiveCell(initialIndex, false);
        tooltipEl.textContent = DEFAULT_TOOLTIP;

        return todayIndex >= 0 ? activeCells[todayIndex] : null;
    }

    function load(year, showSkeleton) {
        var seq = ++requestSeq;
        lastRequestedYear = year;
        if (abortController && typeof abortController.abort === 'function') {
            abortController.abort();
        }
        abortController = typeof AbortController === 'function' ? new AbortController() : null;

        if (currentData && typeof year === 'number') {
            updateNav(year, currentData.minYear, currentData.maxYear);
        }
        root.setAttribute('aria-busy', 'true');

        var timer = null;
        if (showSkeleton) {
            timer = setTimeout(function () {
                if (seq === requestSeq) { showState('loading'); }
            }, LOADING_DELAY_MS);
        }

        var url = '/api/review/heatmap' + (year ? '?year=' + encodeURIComponent(year) : '');
        var opts = { headers: { 'Accept': 'application/json' } };
        if (abortController) {
            opts.signal = abortController.signal;
        }

        return fetch(url, opts)
            .then(function (response) {
                if (!response.ok) { throw new Error('http ' + response.status); }
                return response.json();
            })
            .then(function (data) {
                clearTimeout(timer);
                if (seq !== requestSeq) { return; }
                currentData = data;
                lastRequestedYear = data.year;
                root.removeAttribute('aria-busy');
                updateNav(data.year, data.minYear, data.maxYear);
                updateSummaryAndStats(data);
                var todayCell = renderGrid(data);
                showState('ready');
                if (todayCell) {
                    scrollCellIntoHorizontalView(todayCell);
                } else if (scrollEl) {
                    scrollEl.scrollLeft = 0;
                }
            })
            .catch(function (err) {
                clearTimeout(timer);
                if (seq !== requestSeq || (err && err.name === 'AbortError')) { return; }
                root.removeAttribute('aria-busy');
                todaySummaryEl.textContent = 'Không tải được thống kê ôn thẻ';
                showState('error');
            });
    }

    function stepYear(delta) {
        if (!currentData) { return; }
        var baseYear = typeof lastRequestedYear === 'number' ? lastRequestedYear : currentData.year;
        var nextYear = Math.max(currentData.minYear, Math.min(currentData.maxYear, baseYear + delta));
        if (nextYear === baseYear) { return; }
        load(nextYear, false);
    }

    prevBtn.addEventListener('click', function () { stepYear(-1); });
    nextBtn.addEventListener('click', function () { stepYear(1); });

    todayYearBtn.addEventListener('click', function () {
        if (!currentData) { return; }
        var baseYear = typeof lastRequestedYear === 'number' ? lastRequestedYear : currentData.year;
        if (baseYear === currentData.maxYear) { return; }
        load(currentData.maxYear, false);
    });

    retryBtn.addEventListener('click', function () {
        load(lastRequestedYear, true);
    });

    gridEl.addEventListener('mouseleave', function () {
        if (!gridEl.contains(document.activeElement)) {
            tooltipEl.textContent = DEFAULT_TOOLTIP;
        }
    });

    gridEl.addEventListener('focusout', function (e) {
        if (!gridEl.contains(e.relatedTarget)) {
            tooltipEl.textContent = DEFAULT_TOOLTIP;
        }
    });

    gridEl.addEventListener('keydown', function (e) {
        if (activeCells.length === 0) { return; }
        var delta = 0;
        if (e.key === 'ArrowRight') { delta = 7; }
        else if (e.key === 'ArrowLeft') { delta = -7; }
        else if (e.key === 'ArrowDown') { delta = 1; }
        else if (e.key === 'ArrowUp') { delta = -1; }
        else if (e.key === 'Home') { e.preventDefault(); setActiveCell(0, true); return; }
        else if (e.key === 'End') { e.preventDefault(); setActiveCell(activeCells.length - 1, true); return; }
        else { return; }

        e.preventDefault();
        setActiveCell(activeIndex + delta, true);
    });

    document.addEventListener('sf:decks-changed', function () {
        load(lastRequestedYear, false);
    });

    load(null, true);
})();
