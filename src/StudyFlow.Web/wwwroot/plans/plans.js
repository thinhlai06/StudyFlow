/*
  Trang Plan (/plan): bo loc client-side an toan DOM cho cac mau lo trinh (chi dung textContent/hidden).
*/
(function () {
    'use strict';

    var root = document.querySelector('[data-sf-plans]');
    if (!root) { return; }

    var filterButtons = root.querySelectorAll('[data-sf-plan-filter]');
    var cards = root.querySelectorAll('[data-sf-plan-status]');
    var countEl = document.getElementById('sf-plan-visible-count');
    var emptyEl = document.getElementById('sf-plan-filter-empty');

    function applyFilter(filter) {
        var visible = 0;
        for (var i = 0; i < cards.length; i++) {
            var match = filter === 'all' || cards[i].getAttribute('data-sf-plan-status') === filter;
            cards[i].hidden = !match;
            if (match) { visible += 1; }
        }
        for (var j = 0; j < filterButtons.length; j++) {
            var active = filterButtons[j].getAttribute('data-sf-plan-filter') === filter;
            filterButtons[j].setAttribute('aria-selected', active ? 'true' : 'false');
            filterButtons[j].setAttribute('tabindex', active ? '0' : '-1');
        }
        if (countEl) {
            countEl.textContent = visible + ' lộ trình';
        }
        if (emptyEl) {
            emptyEl.hidden = visible > 0;
        }
    }

    for (var i = 0; i < filterButtons.length; i++) {
        (function (index) {
            filterButtons[index].addEventListener('click', function () {
                applyFilter(this.getAttribute('data-sf-plan-filter') || 'all');
            });
            filterButtons[index].addEventListener('keydown', function (e) {
                var next = -1;
                if (e.key === 'ArrowRight') { next = (index + 1) % filterButtons.length; }
                else if (e.key === 'ArrowLeft') { next = (index - 1 + filterButtons.length) % filterButtons.length; }
                else if (e.key === 'Home') { next = 0; }
                else if (e.key === 'End') { next = filterButtons.length - 1; }
                if (next !== -1) {
                    e.preventDefault();
                    applyFilter(filterButtons[next].getAttribute('data-sf-plan-filter') || 'all');
                    filterButtons[next].focus();
                }
            });
        })(i);
    }

    applyFilter('all');
})();
