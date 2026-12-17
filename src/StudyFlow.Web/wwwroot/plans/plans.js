/*
  US-13: CRUD Ke hoach (/plan) voi tien do tu viec can lam, bo chon 8 mau va xac nhan xoa (keep/delete).
  Chi gan chuoi nguoi dung bang textContent va value.
*/
(() => {
  'use strict';

  const app = document.getElementById('sf-plans-app');
  if (!app || typeof bootstrap === 'undefined') {
    return;
  }

  const apiUrl = app.dataset.api || '/api/plans';
  const subjectsUrl = app.dataset.subjectsApi || '/api/subjects';

  const toolbarEl = document.getElementById('sf-plan-toolbar');
  const countEl = document.getElementById('sf-plan-visible-count');
  const filterButtons = Array.from(app.querySelectorAll('[data-sf-plan-filter]'));
  const loadingEl = app.querySelector('[data-sf-state="loading"]');
  const errorEl = app.querySelector('[data-sf-state="error"]');
  const errorTextEl = document.getElementById('sf-plan-error-text');
  const retryBtn = document.getElementById('sf-plan-retry');
  const emptyEl = app.querySelector('[data-sf-state="empty"]');
  const listSectionEl = app.querySelector('[data-sf-state="list"]');
  const filterEmptyEl = document.getElementById('sf-plan-filter-empty');
  const gridEl = document.getElementById('sf-plan-grid');
  const cardTemplate = document.getElementById('sf-plan-card-template');
  const addBtn = document.getElementById('sf-plan-add-btn');
  const addEmptyBtn = document.getElementById('sf-plan-add-empty');
  const toastsEl = document.getElementById('sf-plan-toasts');

  const modalEl = document.getElementById('sf-plan-modal');
  const modal = bootstrap.Modal.getOrCreateInstance(modalEl);
  const modalTitleEl = document.getElementById('sf-plan-modal-title');
  const form = document.getElementById('sf-plan-form');
  const formErrorEl = document.getElementById('sf-plan-form-error');
  const nameInput = document.getElementById('sf-plan-name');
  const nameErrorEl = document.getElementById('sf-plan-name-error');
  const goalInput = document.getElementById('sf-plan-goal');
  const goalErrorEl = document.getElementById('sf-plan-goal-error');
  const startInput = document.getElementById('sf-plan-start');
  const startErrorEl = document.getElementById('sf-plan-start-error');
  const endInput = document.getElementById('sf-plan-end');
  const endErrorEl = document.getElementById('sf-plan-end-error');
  const colorInputs = Array.from(form.querySelectorAll('input[name="colorHex"]'));
  const colorErrorEl = document.getElementById('sf-plan-color-error');
  const subjectWrapEl = document.getElementById('sf-plan-subject-wrap');
  const subjectErrorEl = document.getElementById('sf-plan-subject-error');
  const saveBtn = document.getElementById('sf-plan-save');

  const deleteModalEl = document.getElementById('sf-plan-delete-modal');
  const deleteModal = bootstrap.Modal.getOrCreateInstance(deleteModalEl);
  const deleteMsgEl = document.getElementById('sf-plan-delete-message');
  const deleteCountEl = document.getElementById('sf-plan-delete-count');
  const deleteAllLabelEl = document.getElementById('sf-plan-delete-all-label');
  const deleteCancelBtn = document.getElementById('sf-plan-delete-cancel');
  const deleteConfirmBtn = document.getElementById('sf-plan-delete-confirm');
  const deleteModeInputs = Array.from(deleteModalEl.querySelectorAll('input[name="deleteTasksMode"]'));

  let plans = [];
  let subjectNames = new Map();
  let activeFilter = 'all';
  let editingId = null;
  let deletingPlan = null;
  let saving = false;
  let deleting = false;
  let loadingTimer = null;
  let returnFocusEl = null;
  let suppressSubjectSubmitUntil = 0;

  function pad2(n) {
    return String(n).padStart(2, '0');
  }

  function todayIso() {
    const d = new Date();
    return `${d.getFullYear()}-${pad2(d.getMonth() + 1)}-${pad2(d.getDate())}`;
  }

  function addDaysIso(iso, delta) {
    const [y, m, d] = iso.split('-').map(Number);
    const next = new Date(y, m - 1, d + delta);
    return `${next.getFullYear()}-${pad2(next.getMonth() + 1)}-${pad2(next.getDate())}`;
  }

  function formatDateVi(iso) {
    if (!iso || iso.length < 10) return '';
    const [y, m, d] = iso.slice(0, 10).split('-');
    return `${d}/${m}/${y}`;
  }

  function showToast(message, isError) {
    if (!toastsEl) return;
    const el = document.createElement('div');
    el.className = `toast align-items-center border-0 ${isError ? 'text-bg-danger' : 'text-bg-success'}`;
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
    close.className = 'btn-close btn-close-white me-2 m-auto';
    close.setAttribute('data-bs-dismiss', 'toast');
    close.setAttribute('aria-label', 'Đóng');

    flex.append(body, close);
    el.appendChild(flex);
    toastsEl.appendChild(el);
    const instance = new bootstrap.Toast(el, { autohide: !isError, delay: 3600 });
    el.addEventListener('hidden.bs.toast', () => el.remove());
    instance.show();
  }

  function setBusy(btn, busy) {
    btn.disabled = busy;
    const spinner = btn.querySelector('.spinner-border');
    if (spinner) spinner.hidden = !busy;
  }

  function setViewState(state) {
    if (loadingEl) loadingEl.hidden = state !== 'loading';
    if (errorEl) errorEl.hidden = state !== 'error';
    if (emptyEl) emptyEl.hidden = state !== 'empty';
    if (listSectionEl) listSectionEl.hidden = state !== 'list';
    if (toolbarEl) toolbarEl.hidden = state !== 'list';
  }

  function isCompleted(plan) {
    return plan.progress.total > 0 && plan.progress.done >= plan.progress.total;
  }

  function matchesFilter(plan) {
    if (activeFilter === 'all') return true;
    if (activeFilter === 'overdue') return Boolean(plan.overdue);
    if (activeFilter === 'done') return isCompleted(plan);
    if (activeFilter === 'active') return !plan.overdue && !isCompleted(plan);
    return true;
  }

  function badgeInfo(plan) {
    if (isCompleted(plan)) return { text: 'Hoàn thành', cls: 'sf-plan-badge--done' };
    if (plan.overdue) return { text: 'Quá hạn', cls: 'sf-plan-badge--overdue' };
    if (plan.daysLeft === 0) return { text: 'Hạn hôm nay', cls: 'sf-plan-badge--soon' };
    if (plan.daysLeft <= 3) return { text: `Còn ${plan.daysLeft} ngày`, cls: 'sf-plan-badge--soon' };
    return { text: `Còn ${plan.daysLeft} ngày`, cls: 'sf-plan-badge--upcoming' };
  }

  function renderCards() {
    if (plans.length === 0) {
      setViewState('empty');
      return;
    }

    setViewState('list');
    const visible = plans.filter(matchesFilter);
    countEl.textContent = `${visible.length} kế hoạch`;
    filterEmptyEl.hidden = visible.length > 0;
    gridEl.textContent = '';

    visible.forEach((plan) => {
      const card = cardTemplate.content.firstElementChild.cloneNode(true);
      card.setAttribute('data-sf-color', plan.colorHex);

      card.querySelector('[data-sf-plan-name]').textContent = plan.name;

      const metaParts = [`${formatDateVi(plan.startDate)} – ${formatDateVi(plan.endDate)}`];
      const subjName = plan.subjectId ? subjectNames.get(plan.subjectId) : null;
      if (subjName) metaParts.unshift(subjName);
      card.querySelector('[data-sf-plan-meta]').textContent = metaParts.join(' · ');

      const badge = card.querySelector('[data-sf-plan-badge]');
      const info = badgeInfo(plan);
      badge.textContent = info.text;
      badge.className = `sf-plan-badge ${info.cls}`;

      const goalEl = card.querySelector('[data-sf-plan-goal]');
      if (plan.goal) {
        goalEl.textContent = plan.goal;
        goalEl.hidden = false;
      } else {
        goalEl.hidden = true;
      }

      const { done, total, percent } = plan.progress;
      card.querySelector('[data-sf-plan-progress-text]').textContent = `${done} / ${total} việc (${percent}%)`;
      const bar = card.querySelector('[data-sf-plan-progressbar]');
      bar.setAttribute('aria-valuenow', String(percent));
      bar.setAttribute('aria-label', `Tiến độ ${plan.name}: ${percent} phần trăm`);
      const fill = card.querySelector('[data-sf-plan-progress-fill]');
      fill.style.width = `${percent}%`;

      card.querySelector('[data-sf-plan-edit]').addEventListener('click', (e) => openEditModal(plan, e.currentTarget));
      card.querySelector('[data-sf-plan-delete]').addEventListener('click', (e) => openDeleteModal(plan, e.currentTarget));

      gridEl.appendChild(card);
    });
  }

  async function loadAll() {
    clearTimeout(loadingTimer);
    loadingTimer = window.setTimeout(() => {
      if (plans.length === 0) setViewState('loading');
    }, 300);

    try {
      const [plansRes, subjectsRes] = await Promise.all([
        fetch(apiUrl, { cache: 'no-store', headers: { Accept: 'application/json' } }),
        fetch(subjectsUrl, { cache: 'no-store', headers: { Accept: 'application/json' } }).catch(() => null),
      ]);

      clearTimeout(loadingTimer);
      if (!plansRes.ok) {
        throw new Error('http');
      }

      const data = await plansRes.json();
      plans = Array.isArray(data) ? data : [];

      if (subjectsRes && subjectsRes.ok) {
        const list = await subjectsRes.json().catch(() => []);
        subjectNames = new Map((Array.isArray(list) ? list : []).map((s) => [s.id, s.name]));
      }

      renderCards();
    } catch {
      clearTimeout(loadingTimer);
      errorTextEl.textContent = 'Không tải được danh sách kế hoạch. Hãy kiểm tra kết nối rồi thử lại.';
      setViewState('error');
    }
  }

  // ---------- SubjectPicker bridge ----------
  function getPicker() {
    const root = subjectWrapEl.querySelector('[data-sf-subject-picker]');
    return root && root.__sfPicker ? root.__sfPicker : null;
  }

  function setSubjectId(subjectId) {
    const id = subjectId || '';
    const hidden = subjectWrapEl.querySelector('[data-sf-subject-value]');
    if (hidden) hidden.value = id;
    const picker = getPicker();
    if (picker) {
      if (typeof picker.setValue === 'function') {
        picker.setValue(id);
      } else {
        picker.selectedId = id;
        picker.hidden.value = id;
        picker.close(true);
      }
    }
  }

  function getSubjectId() {
    const hidden = subjectWrapEl.querySelector('[data-sf-subject-value]');
    return hidden && hidden.value.trim() ? hidden.value.trim() : null;
  }

  function isSubjectPickerBusy() {
    const input = subjectWrapEl.querySelector('[data-sf-subject-input]');
    return Boolean(input && input.getAttribute('aria-busy') === 'true');
  }

  function suppressSubjectEnter(e) {
    if (e.key === 'Enter') {
      e.preventDefault();
      suppressSubjectSubmitUntil = Date.now() + 300;
    }
  }
  subjectWrapEl.addEventListener('keydown', suppressSubjectEnter);
  subjectWrapEl.addEventListener('keypress', suppressSubjectEnter);

  // ---------- Validation ----------
  function setFieldError(input, errorElNode, message) {
    if (!input || !errorElNode) return;
    if (message) {
      input.classList.add('is-invalid');
      input.setAttribute('aria-invalid', 'true');
      errorElNode.textContent = message;
      errorElNode.hidden = false;
    } else {
      input.classList.remove('is-invalid');
      input.removeAttribute('aria-invalid');
      errorElNode.textContent = '';
    }
  }

  function clearErrors() {
    formErrorEl.textContent = '';
    formErrorEl.hidden = true;
    setFieldError(nameInput, nameErrorEl, '');
    setFieldError(goalInput, goalErrorEl, '');
    setFieldError(startInput, startErrorEl, '');
    setFieldError(endInput, endErrorEl, '');
    colorErrorEl.textContent = '';
    colorErrorEl.hidden = true;
    subjectErrorEl.textContent = '';
    subjectErrorEl.hidden = true;
    const subjectInput = subjectWrapEl.querySelector('[data-sf-subject-input]');
    if (subjectInput) {
      subjectInput.classList.remove('is-invalid');
      subjectInput.removeAttribute('aria-invalid');
    }
  }

  function applyServerErrors(problem) {
    const errors = problem && problem.errors ? problem.errors : null;
    if (!errors) {
      formErrorEl.textContent = (problem && (problem.detail || problem.title)) || 'Dữ liệu không hợp lệ.';
      formErrorEl.hidden = false;
      return;
    }
    let first = null;
    const mark = (el) => { if (!first && el) first = el; };
    if (errors.name?.[0]) { setFieldError(nameInput, nameErrorEl, errors.name[0]); mark(nameInput); }
    if (errors.goal?.[0]) { setFieldError(goalInput, goalErrorEl, errors.goal[0]); mark(goalInput); }
    if (errors.startDate?.[0]) { setFieldError(startInput, startErrorEl, errors.startDate[0]); mark(startInput); }
    if (errors.endDate?.[0]) { setFieldError(endInput, endErrorEl, errors.endDate[0]); mark(endInput); }
    if (errors.colorHex?.[0]) { colorErrorEl.textContent = errors.colorHex[0]; colorErrorEl.hidden = false; mark(colorInputs[0]); }
    if (errors.subjectId?.[0]) {
      subjectErrorEl.textContent = errors.subjectId[0];
      subjectErrorEl.hidden = false;
      const subjectInput = subjectWrapEl.querySelector('[data-sf-subject-input]');
      if (subjectInput) { subjectInput.classList.add('is-invalid'); mark(subjectInput); }
    }
    if (!first) {
      formErrorEl.textContent = (problem && (problem.detail || problem.title)) || 'Dữ liệu không hợp lệ.';
      formErrorEl.hidden = false;
    } else {
      first.focus();
    }
  }

  function selectColor(hex) {
    const target = (hex || '#2563EB').toUpperCase();
    const match = colorInputs.find((i) => i.value.toUpperCase() === target) || colorInputs[0];
    if (match) match.checked = true;
  }

  function selectedColor() {
    const checked = colorInputs.find((i) => i.checked);
    return checked ? checked.value : '';
  }

  function openCreateModal(trigger) {
    editingId = null;
    returnFocusEl = trigger || document.activeElement;
    clearErrors();
    modalTitleEl.textContent = 'Tạo kế hoạch';
    nameInput.value = '';
    goalInput.value = '';
    const today = todayIso();
    startInput.value = today;
    endInput.value = addDaysIso(today, 14);
    selectColor('#2563EB');
    setSubjectId(null);
    modal.show();
  }

  function openEditModal(plan, trigger) {
    editingId = plan.id;
    returnFocusEl = trigger || document.activeElement;
    clearErrors();
    modalTitleEl.textContent = 'Sửa kế hoạch';
    nameInput.value = plan.name || '';
    goalInput.value = plan.goal || '';
    startInput.value = plan.startDate || '';
    endInput.value = plan.endDate || '';
    selectColor(plan.colorHex);
    setSubjectId(plan.subjectId || null);
    modal.show();
  }

  function openDeleteModal(plan, trigger) {
    deletingPlan = plan;
    returnFocusEl = trigger || document.activeElement;
    deleteMsgEl.textContent = `Bạn có chắc muốn xóa kế hoạch "${plan.name}"?`;
    const total = plan.progress.total;
    deleteCountEl.textContent = total > 0
      ? `Kế hoạch này đang có ${total} việc gắn vào.`
      : 'Kế hoạch này chưa có việc nào.';
    deleteAllLabelEl.textContent = `Xóa luôn ${total} việc trong kế hoạch`;
    deleteModeInputs.forEach((r) => { r.checked = r.value === 'keep'; });
    setBusy(deleteConfirmBtn, false);
    deleteModal.show();
  }

  form.addEventListener('submit', async (e) => {
    e.preventDefault();
    if (saving || Date.now() < suppressSubjectSubmitUntil || isSubjectPickerBusy()) return;
    clearErrors();

    const payload = {
      name: nameInput.value,
      goal: goalInput.value || null,
      startDate: startInput.value || null,
      endDate: endInput.value || null,
      colorHex: selectedColor(),
      subjectId: getSubjectId(),
    };

    saving = true;
    setBusy(saveBtn, true);
    const isEdit = Boolean(editingId);
    const url = isEdit ? `${apiUrl}/${encodeURIComponent(editingId)}` : apiUrl;
    const method = isEdit ? 'PUT' : 'POST';

    try {
      const res = await fetch(url, {
        method,
        headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
        body: JSON.stringify(payload),
      });

      if (res.ok) {
        modal.hide();
        await loadAll();
        showToast('Đã lưu kế hoạch.', false);
        return;
      }

      const problem = await res.json().catch(() => null);
      if (res.status === 400) {
        applyServerErrors(problem);
        return;
      }
      if (res.status === 404) {
        formErrorEl.textContent = 'Kế hoạch không còn tồn tại.';
        formErrorEl.hidden = false;
        await loadAll();
        return;
      }
      showToast('Lưu thất bại do lỗi máy chủ. Hãy thử lại.', true);
    } catch {
      showToast('Không thể lưu kế hoạch do mất kết nối mạng.', true);
    } finally {
      saving = false;
      setBusy(saveBtn, false);
    }
  });

  deleteConfirmBtn.addEventListener('click', async () => {
    if (deleting || !deletingPlan) return;
    const selectedMode = deleteModeInputs.find((r) => r.checked)?.value || 'keep';
    deleting = true;
    setBusy(deleteConfirmBtn, true);

    try {
      const res = await fetch(`${apiUrl}/${encodeURIComponent(deletingPlan.id)}?tasks=${encodeURIComponent(selectedMode)}`, {
        method: 'DELETE',
        headers: { Accept: 'application/json' },
      });
      if (res.status === 204 || res.status === 404) {
        deleteModal.hide();
        deletingPlan = null;
        await loadAll();
        showToast('Đã xóa kế hoạch.', false);
        return;
      }
      showToast('Xóa thất bại do lỗi máy chủ. Hãy thử lại.', true);
    } catch {
      showToast('Không thể xóa kế hoạch do mất kết nối mạng.', true);
    } finally {
      deleting = false;
      setBusy(deleteConfirmBtn, false);
    }
  });

  filterButtons.forEach((btn) => {
    btn.addEventListener('click', () => {
      activeFilter = btn.dataset.sfPlanFilter || 'all';
      filterButtons.forEach((other) => other.setAttribute('aria-pressed', String(other === btn)));
      renderCards();
    });
  });

  if (addBtn) addBtn.addEventListener('click', (e) => openCreateModal(e.currentTarget));
  if (addEmptyBtn) addEmptyBtn.addEventListener('click', (e) => openCreateModal(e.currentTarget));
  if (retryBtn) retryBtn.addEventListener('click', () => void loadAll());

  modalEl.addEventListener('shown.bs.modal', () => nameInput.focus());
  modalEl.addEventListener('hidden.bs.modal', () => {
    if (returnFocusEl && document.contains(returnFocusEl)) returnFocusEl.focus();
  });
  deleteModalEl.addEventListener('shown.bs.modal', () => deleteCancelBtn.focus());
  deleteModalEl.addEventListener('hidden.bs.modal', () => {
    if (returnFocusEl && document.contains(returnFocusEl)) returnFocusEl.focus();
  });

  void loadAll();
})();
