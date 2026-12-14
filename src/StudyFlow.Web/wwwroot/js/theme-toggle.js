// US-09: nut chuyen Sang/Toi o day sidebar, dong bo OS, da tab va fallback khi localStorage bi chan.
(function () {
  'use strict';

  var STORAGE_KEY = 'sf-theme';
  var EVENT_NAME = 'sf:theme-change';
  var hasInMemoryChoice = false;

  function readSavedTheme() {
    try {
      var saved = window.localStorage.getItem(STORAGE_KEY);
      return saved === 'light' || saved === 'dark' ? saved : null;
    } catch (e) {
      return null;
    }
  }

  function saveTheme(theme) {
    try {
      window.localStorage.setItem(STORAGE_KEY, theme);
    } catch (e) {
      // Trinh duyet chan localStorage: van giu trang thai trong bo nho trang hien tai.
    }
  }

  function systemTheme() {
    return window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches
      ? 'dark'
      : 'light';
  }

  function currentTheme() {
    return document.documentElement.getAttribute('data-bs-theme') === 'dark' ? 'dark' : 'light';
  }

  function applyTheme(theme, dispatchEvent) {
    var normalized = theme === 'dark' ? 'dark' : 'light';
    document.documentElement.setAttribute('data-bs-theme', normalized);

    var label = document.querySelector('[data-sf-theme-label]');
    if (label) {
      label.textContent = normalized === 'dark' ? 'Giao diện sáng' : 'Giao diện tối';
    }

    if (dispatchEvent) {
      document.dispatchEvent(new CustomEvent(EVENT_NAME, { detail: { theme: normalized } }));
    }
  }

  var initial = readSavedTheme() || currentTheme();
  applyTheme(initial, false);

  var toggle = document.querySelector('[data-sf-theme-toggle]');
  if (toggle) {
    toggle.addEventListener('click', function () {
      var next = currentTheme() === 'dark' ? 'light' : 'dark';
      hasInMemoryChoice = true;
      saveTheme(next);
      applyTheme(next, true);
    });
  }

  if (window.matchMedia) {
    var mediaQuery = window.matchMedia('(prefers-color-scheme: dark)');
    var onSystemChange = function (event) {
      if (!readSavedTheme() && !hasInMemoryChoice) {
        applyTheme(event.matches ? 'dark' : 'light', true);
      }
    };

    if (typeof mediaQuery.addEventListener === 'function') {
      mediaQuery.addEventListener('change', onSystemChange);
    } else if (typeof mediaQuery.addListener === 'function') {
      mediaQuery.addListener(onSystemChange);
    }
  }

  window.addEventListener('storage', function (event) {
    if (event.key !== STORAGE_KEY && event.key !== null) {
      return;
    }

    var resolved = event.newValue === 'light' || event.newValue === 'dark'
      ? event.newValue
      : systemTheme();
    if (event.newValue !== 'light' && event.newValue !== 'dark') {
      hasInMemoryChoice = false;
    }
    applyTheme(resolved, true);
  });
})();
