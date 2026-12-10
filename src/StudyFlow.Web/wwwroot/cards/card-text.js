/*
  Hien thi noi dung van ban thuan cua the (US-22, dung lai o US-24b).
  - Ho tro: xuong dong, **dam** (cap tren cung mot dong, khong long nhau), danh sach (- muc hoac * muc).
  - Tuyet doi CHI dung createElement / createTextNode / textContent; KHONG chen chuoi HTML.
  - Moi ky tu nhu <script>, <img ...> hien nguyen van nhu chu.
*/
(function (global) {
    'use strict';

    function appendInline(parent, line) {
        var i = 0;
        while (i < line.length) {
            var open = line.indexOf('**', i);
            if (open === -1) {
                parent.appendChild(document.createTextNode(line.slice(i)));
                break;
            }
            var close = line.indexOf('**', open + 2);
            if (close === -1) {
                parent.appendChild(document.createTextNode(line.slice(i)));
                break;
            }
            if (open > i) {
                parent.appendChild(document.createTextNode(line.slice(i, open)));
            }
            if (close === open + 2) {
                parent.appendChild(document.createTextNode('****'));
                i = close + 2;
                continue;
            }
            var strong = document.createElement('strong');
            strong.textContent = line.slice(open + 2, close);
            parent.appendChild(strong);
            i = close + 2;
        }
    }

    function isListLine(line) {
        return line.indexOf('- ') === 0 || line.indexOf('* ') === 0;
    }

    function renderCardText(container, text) {
        if (!container) { return; }
        while (container.firstChild) {
            container.removeChild(container.firstChild);
        }

        if (!text) { return; }

        var lines = String(text).replace(/\r\n/g, '\n').replace(/\r/g, '\n').split('\n');
        var listEl = null;

        function flushList() {
            if (listEl) {
                container.appendChild(listEl);
                listEl = null;
            }
        }

        for (var i = 0; i < lines.length; i++) {
            var line = lines[i];
            if (isListLine(line)) {
                if (!listEl) {
                    listEl = document.createElement('ul');
                    listEl.className = 'sf-card-text-list';
                }
                var li = document.createElement('li');
                appendInline(li, line.slice(2));
                listEl.appendChild(li);
            } else {
                flushList();
                var p = document.createElement('p');
                p.className = 'sf-card-text-line';
                if (line.length === 0) {
                    p.appendChild(document.createElement('br'));
                } else {
                    appendInline(p, line);
                }
                container.appendChild(p);
            }
        }

        flushList();
    }

    global.renderCardText = renderCardText;
    global.sfCardText = { renderCardText: renderCardText };
})(window);
