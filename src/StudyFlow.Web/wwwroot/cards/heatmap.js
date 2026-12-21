/*
  US-41: Ban do nhiet on the kieu Anki (Review Heatmap) tren trang /the.
  - Chi dung DOM API va textContent, khong chen chuoi HTML.
  - Dong bo theo mui gio nguoi dung tu API GET /api/review/heatmap?year=YYYY.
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
    var monthsEl = document.getElementById('sf-heatmap-months');
    var gridEl = document.getElementById('sf-heatmap-grid');
    var tooltipEl = document.getElementById('sf-heatmap-tooltip');
    var avgEl = document.getElementById('sf-hm-avg');
    var learnedEl = document.getElementById('sf-hm-learned');
    var longestEl = document.getElementById('sf-hm-longest');
    var currentEl = document.getElementById('sf-hm-current');

    var selectedYear = null;
    var currentData = null;
    var requestSeq = 0;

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

    function updateNav(data) {
        yearLabelEl.textContent = String(data.year);
        prevBtn.disabled = data.year <= data.minYear;
        nextBtn.disabled = data.year >= data.maxYear;
        todayYearBtn.disabled = data.year === data.maxYear;
        todayYearBtn.setAttribute(
            'aria-label',
            data.year === data.maxYear
                ? 'Đang xem năm hiện tại ' + data.year
                : 'Quay về năm hiện tại ' + data.maxYear);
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

    function renderGrid(data) {
        var dayMap = {};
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

        for (var p = 0; p < startOffset; p++) {
            var pad = document.createElement('span');
            pad.className = 'sf-heatmap-pad';
            pad.setAttribute('aria-hidden', 'true');
            gridEl.appendChild(pad);
        }

        var monthFirstWeek = {};
        var todayIso = data.today || '';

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
            if (key === todayIso) {
                cell.classList.add('is-today');
                cell.setAttribute('aria-current', 'date');
            }
            cell.setAttribute('data-level', String(level));
            cell.setAttribute('data-date', key);
            cell.setAttribute('aria-label', label);
            cell.setAttribute('title', label);
            cell.setAttribute('role', 'gridcell');

            (function (cellLabel) {
                cell.addEventListener('mouseenter', function () {
                    tooltipEl.textContent = cellLabel;
                });
                cell.addEventListener('focus', function () {
                    tooltipEl.textContent = cellLabel;
                });
            })(label);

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

        tooltipEl.textContent = DEFAULT_TOOLTIP;
    }

    function load(year, showSkeleton) {
        var seq = ++requestSeq;
        var timer = null;
        if (showSkeleton) {
            timer = setTimeout(function () {
                if (seq === requestSeq) { showState('loading'); }
            }, LOADING_DELAY_MS);
        }

        var url = '/api/review/heatmap' + (year ? '?year=' + encodeURIComponent(year) : '');
        return fetch(url, { headers: { 'Accept': 'application/json' } })
            .then(function (response) {
                if (!response.ok) { throw new Error('http ' + response.status); }
                return response.json();
            })
            .then(function (data) {
                clearTimeout(timer);
                if (seq !== requestSeq) { return; }
                currentData = data;
                selectedYear = data.year;
                updateNav(data);
                updateSummaryAndStats(data);
                renderGrid(data);
                showState('ready');
            })
            .catch(function () {
                clearTimeout(timer);
                if (seq !== requestSeq) { return; }
                todaySummaryEl.textContent = 'Không tải được thống kê ôn thẻ';
                showState('error');
            });
    }

    prevBtn.addEventListener('click', function () {
        if (!currentData || currentData.year <= currentData.minYear) { return; }
        load(currentData.year - 1, false);
    });

    nextBtn.addEventListener('click', function () {
        if (!currentData || currentData.year >= currentData.maxYear) { return; }
        load(currentData.year + 1, false);
    });

    todayYearBtn.addEventListener('click', function () {
        if (!currentData || currentData.year === currentData.maxYear) { return; }
        load(currentData.maxYear, false);
    });

    retryBtn.addEventListener('click', function () {
        load(selectedYear, true);
    });

    gridEl.addEventListener('mouseleave', function () {
        tooltipEl.textContent = DEFAULT_TOOLTIP;
    });

    document.addEventListener('sf:decks-changed', function () {
        load(selectedYear, false);
    });

    load(null, true);
})();
