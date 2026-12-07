// Dat data-bs-theme truoc khi ve trang de khong bi nhay mau. Nut chuyen Sang/Toi la US-09.
(function () {
  var saved = null;
  try { saved = window.localStorage.getItem('sf-theme'); } catch (e) { /* bo qua */ }
  var theme = saved === 'light' || saved === 'dark'
    ? saved
    : (window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light');
  document.documentElement.setAttribute('data-bs-theme', theme);
})();
