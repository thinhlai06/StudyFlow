/*
  SubjectPicker (US-04): o chon mon dung chung. Markup do ViewComponent sinh ra (Views/Shared/Components/SubjectPicker).
  - Mot kho chung cho ca trang: moi o chon dung lai danh sach da tai, tao mon xong thi moi o thay ngay.
  - Ban phim: mui ten chon, Enter xac nhan, Esc dong. Go ten chua co roi Enter thi tao nhanh va chon luon; ten da co
    (khong phan biet hoa thuong) thi chon mon do, khong tao trung.
  - Ghi du lieu nguoi dung vao DOM chi bang textContent, khong chen chuoi HTML.
  - Ban su kien sf:subject-change (bubbles) tren the .sf-subject-picker, detail: { id, name, colorHex }.
*/
(function () {
    'use strict';

    // 8 mau cua bang mau mon hoc (docs/ux/design-tokens.md), dung thu tu de tao nhanh chon mau.
    var PALETTE = ['#2563EB', '#DB2777', '#059669', '#D97706', '#7C3AED', '#DC2626', '#0891B2', '#65A30D'];
    var NONE_LABEL = 'Không gắn môn';

    function normalizeName(text) {
        return (text || '').normalize('NFC').replace(/\s+/g, ' ').trim();
    }

    function sameName(a, b) {
        return a.toLocaleLowerCase('vi') === b.toLocaleLowerCase('vi');
    }

    // ---------- Kho chung ----------
    var store = {
        items: [],
        state: 'idle', // idle | loading | ready | error
        listeners: [],
        subscribe: function (fn) { this.listeners.push(fn); },
        emit: function () { this.listeners.forEach(function (fn) { fn(); }); },
        load: function (force) {
            var self = this;
            if (this.state === 'loading' || (this.state === 'ready' && !force)) { return; }
            this.state = 'loading';
            this.emit();
            fetch('/api/subjects', { headers: { 'Accept': 'application/json' } })
                .then(function (response) {
                    if (!response.ok) { throw new Error('http ' + response.status); }
                    return response.json();
                })
                .then(function (data) {
                    self.items = data;
                    self.state = 'ready';
                    self.emit();
                })
                .catch(function () {
                    self.state = 'error';
                    self.emit();
                });
        },
        nextColor: function () {
            var used = {};
            this.items.forEach(function (s) { used[s.colorHex] = true; });
            for (var i = 0; i < PALETTE.length; i++) {
                if (!used[PALETTE[i]]) { return PALETTE[i]; }
            }
            return PALETTE[this.items.length % PALETTE.length];
        },
        find: function (name) {
            var wanted = normalizeName(name);
            for (var i = 0; i < this.items.length; i++) {
                if (sameName(this.items[i].name, wanted)) { return this.items[i]; }
            }
            return null;
        },
        // Tra ve Promise<{ subject } hoac { error }>. 409 (trung do hai nguoi cung tao) thi tai lai va dung mon da co.
        create: function (name) {
            var self = this;
            return fetch('/api/subjects', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
                body: JSON.stringify({ name: name, colorHex: this.nextColor() })
            }).then(function (response) {
                if (response.status === 201) {
                    return response.json().then(function (subject) {
                        self.items = self.items.concat([subject]);
                        self.emit();
                        return { subject: subject };
                    });
                }
                if (response.status === 409) {
                    return fetch('/api/subjects', { headers: { 'Accept': 'application/json' } })
                        .then(function (r) { return r.json(); })
                        .then(function (data) {
                            self.items = data;
                            self.emit();
                            var existing = self.find(name);
                            return existing ? { subject: existing } : { error: 'Môn này đã có.' };
                        });
                }
                return response.json().catch(function () { return {}; }).then(function (problem) {
                    var errors = problem && problem.errors;
                    var first = errors && (errors.name || errors.colorHex);
                    return { error: first && first[0] ? first[0] : 'Không tạo được môn. Hãy thử lại.' };
                });
            }).catch(function () {
                return { error: 'Không tạo được môn. Hãy kiểm tra kết nối rồi thử lại.' };
            });
        }
    };

    // ---------- Mot o chon ----------
    function Picker(root) {
        this.root = root;
        this.hidden = root.querySelector('[data-sf-subject-value]');
        this.input = root.querySelector('[data-sf-subject-input]');
        if (this.input) { this.input.setAttribute('spellcheck', 'false'); }
        this.list = root.querySelector('[data-sf-subject-list]');
        this.dot = root.querySelector('[data-sf-subject-dot]');
        this.clearBtn = root.querySelector('[data-sf-subject-clear]');
        this.chevron = root.querySelector('[data-sf-subject-chevron]');
        this.message = root.querySelector('[data-sf-subject-message]');
        this.selectedId = this.hidden.value || '';
        this.options = []; // { kind: 'none' | 'subject' | 'create', subject, name }
        this.active = 0;
        this.open = false;
        this.creating = false;
        this.touched = false;

        var self = this;
        store.subscribe(function () { self.onStore(); });
        this.input.addEventListener('focus', function () { self.openList(true); });
        this.input.addEventListener('click', function () { self.openList(false); });
        this.input.addEventListener('input', function () { self.touched = true; self.openList(false); });
        this.input.addEventListener('keydown', function (e) { self.onKey(e); });
        this.input.addEventListener('blur', function () { self.close(true); });
        this.list.addEventListener('mousedown', function (e) { e.preventDefault(); });
        this.list.addEventListener('click', function (e) { self.onListClick(e); });
        if (this.clearBtn) {
            this.clearBtn.addEventListener('mousedown', function (e) { e.preventDefault(); });
            this.clearBtn.addEventListener('click', function () { self.apply('', null); });
        }
        store.load(false);
        this.paintSelection();
    }

    Picker.prototype.selectedSubject = function () {
        var id = this.selectedId;
        for (var i = 0; i < store.items.length; i++) {
            if (store.items[i].id === id) { return store.items[i]; }
        }
        return null;
    };

    Picker.prototype.paintSelection = function () {
        var subject = this.selectedSubject();
        if (this.selectedId && !subject && store.state === 'ready') {
            // Mon da bi xoa o noi khac: tro ve "Khong gan mon".
            this.selectedId = '';
            this.hidden.value = '';
        }
        if (!this.touched || !this.open) {
            this.input.value = subject ? subject.name : '';
        }
        if (subject) {
            this.dot.hidden = false;
            this.dot.setAttribute('data-subject-color', subject.colorHex);
        } else {
            this.dot.hidden = true;
            this.dot.removeAttribute('data-subject-color');
        }
        if (this.clearBtn) { this.clearBtn.hidden = !subject; }
        if (this.chevron) { this.chevron.hidden = Boolean(subject); }
        this.input.placeholder = store.state === 'loading' && this.selectedId ? 'Đang tải...' : NONE_LABEL;
    };

    Picker.prototype.onStore = function () {
        this.paintSelection();
        if (this.open) { this.render(); }
    };

    Picker.prototype.say = function (text) {
        this.message.textContent = text || '';
        this.message.hidden = !text;
        if (text) { this.input.setAttribute('aria-invalid', 'true'); } else { this.input.removeAttribute('aria-invalid'); }
    };

    Picker.prototype.openList = function (selectAll) {
        this.open = true;
        this.say('');
        if (store.state === 'idle' || store.state === 'error') { store.load(true); }
        if (selectAll) { this.input.select(); }
        this.render();
    };

    Picker.prototype.close = function (revert) {
        this.open = false;
        this.touched = false;
        this.list.hidden = true;
        this.input.setAttribute('aria-expanded', 'false');
        this.input.removeAttribute('aria-activedescendant');
        if (revert) { this.paintSelection(); }
    };

    Picker.prototype.typed = function () {
        return this.touched ? normalizeName(this.input.value) : '';
    };

    Picker.prototype.render = function () {
        var self = this;
        var typed = this.typed();
        var list = this.list;
        while (list.firstChild) { list.removeChild(list.firstChild); }
        this.options = [];

        if (store.state === 'loading' || store.state === 'idle') {
            list.appendChild(note('Đang tải danh sách môn...'));
        } else if (store.state === 'error') {
            var retry = document.createElement('button');
            retry.type = 'button';
            retry.className = 'btn btn-outline-secondary btn-sm';
            retry.textContent = 'Thử lại';
            retry.addEventListener('click', function () { store.load(true); });
            list.appendChild(note('Không tải được danh sách môn.', retry));
        } else {
            this.options.push({ kind: 'none' });
            var needle = typed.toLocaleLowerCase('vi');
            store.items.forEach(function (s) {
                if (!needle || s.name.toLocaleLowerCase('vi').indexOf(needle) !== -1) {
                    self.options.push({ kind: 'subject', subject: s });
                }
            });
            if (typed && !store.find(typed)) {
                this.options.push({ kind: 'create', name: typed });
            }
            if (store.items.length === 0 && !typed) {
                list.appendChild(note('Gõ tên để tạo môn đầu tiên'));
            }
            this.active = this.defaultActive(typed);
            this.options.forEach(function (option, index) { list.appendChild(self.optionElement(option, index)); });
        }

        list.hidden = false;
        this.input.setAttribute('aria-expanded', 'true');
        this.markActive();
    };

    Picker.prototype.defaultActive = function (typed) {
        if (!typed) {
            for (var i = 0; i < this.options.length; i++) {
                var o = this.options[i];
                if (o.kind === 'none' && !this.selectedId) { return i; }
                if (o.kind === 'subject' && o.subject.id === this.selectedId) { return i; }
            }
            return 0;
        }
        for (var j = 0; j < this.options.length; j++) {
            var option = this.options[j];
            if (option.kind === 'subject' && sameName(option.subject.name, typed)) { return j; }
        }
        // Chua co mon trung ten: Enter se tao moi (lua chon cuoi).
        for (var k = 0; k < this.options.length; k++) {
            if (this.options[k].kind === 'create') { return k; }
        }
        return Math.min(1, this.options.length - 1);
    };

    Picker.prototype.optionElement = function (option, index) {
        var li = document.createElement('li');
        li.id = this.input.id + '-opt-' + index;
        li.setAttribute('role', 'option');
        li.className = 'sf-subject-option';
        li.dataset.index = String(index);
        var label = document.createElement('span');

        if (option.kind === 'none') {
            label.textContent = NONE_LABEL;
            li.setAttribute('aria-selected', this.selectedId ? 'false' : 'true');
        } else if (option.kind === 'subject') {
            var dot = document.createElement('span');
            dot.className = 'sf-subject-dot';
            dot.setAttribute('data-subject-color', option.subject.colorHex);
            dot.setAttribute('aria-hidden', 'true');
            li.appendChild(dot);
            label.textContent = option.subject.name;
            li.setAttribute('aria-selected', option.subject.id === this.selectedId ? 'true' : 'false');
        } else {
            li.classList.add('sf-subject-option-create');
            label.textContent = 'Tạo môn "' + option.name + '"';
            li.setAttribute('aria-selected', 'false');
        }
        li.appendChild(label);
        return li;
    };

    function note(text, extra) {
        var li = document.createElement('li');
        li.className = 'sf-subject-note';
        li.setAttribute('role', 'presentation');
        var span = document.createElement('span');
        span.textContent = text;
        li.appendChild(span);
        if (extra) { li.appendChild(extra); }
        return li;
    }

    Picker.prototype.markActive = function () {
        var items = this.list.querySelectorAll('.sf-subject-option');
        for (var i = 0; i < items.length; i++) {
            var on = i === this.active;
            items[i].classList.toggle('is-active', on);
            if (on) {
                this.input.setAttribute('aria-activedescendant', items[i].id);
                if (items[i].scrollIntoView) { items[i].scrollIntoView({ block: 'nearest' }); }
            }
        }
        if (!items.length) { this.input.removeAttribute('aria-activedescendant'); }
    };

    Picker.prototype.onKey = function (e) {
        if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
            e.preventDefault();
            if (!this.open) { this.openList(false); return; }
            if (!this.options.length) { return; }
            var step = e.key === 'ArrowDown' ? 1 : -1;
            this.active = (this.active + step + this.options.length) % this.options.length;
            this.markActive();
        } else if (e.key === 'Enter') {
            e.preventDefault(); // Enter trong o chon khong gui form
            if (this.open && this.options.length) { this.choose(this.options[this.active]); }
        } else if (e.key === 'Escape') {
            if (this.open) {
                e.preventDefault();
                e.stopPropagation(); // dong danh sach truoc, khong dong luon modal chua no
                this.close(true);
            }
        }
    };

    Picker.prototype.onListClick = function (e) {
        var li = e.target.closest('.sf-subject-option');
        if (!li) { return; }
        var option = this.options[Number(li.dataset.index)];
        if (option) { this.choose(option); }
    };

    Picker.prototype.choose = function (option) {
        var self = this;
        if (option.kind === 'none') {
            this.apply('', null);
        } else if (option.kind === 'subject') {
            this.apply(option.subject.id, option.subject);
        } else {
            if (this.creating) { return; }
            this.creating = true;
            this.input.setAttribute('aria-busy', 'true');
            store.create(option.name).then(function (result) {
                self.creating = false;
                self.input.removeAttribute('aria-busy');
                if (result.subject) {
                    self.apply(result.subject.id, result.subject);
                } else {
                    self.say(result.error);
                }
            });
        }
    };

    Picker.prototype.apply = function (id, subject) {
        var changed = id !== this.selectedId;
        this.selectedId = id;
        this.hidden.value = id;
        this.close(false);
        this.input.value = subject ? subject.name : '';
        this.paintSelection();
        if (changed) {
            this.root.dispatchEvent(new CustomEvent('sf:subject-change', {
                bubbles: true,
                detail: { id: id || null, name: subject ? subject.name : null, colorHex: subject ? subject.colorHex : null }
            }));
        }
    };

    Picker.prototype.setValue = function (id) {
        this.selectedId = id || '';
        this.hidden.value = this.selectedId;
        this.touched = false;
        this.say('');
        this.close(true);
    };

    function init() {
        var roots = document.querySelectorAll('[data-sf-subject-picker]');
        for (var i = 0; i < roots.length; i++) {
            if (!roots[i].__sfPicker) { roots[i].__sfPicker = new Picker(roots[i]); }
        }
    }

    window.sfSubjectPicker = { init: init };
    if (document.readyState === 'loading') { document.addEventListener('DOMContentLoaded', init); } else { init(); }
})();
