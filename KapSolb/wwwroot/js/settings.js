(function () {
    // ---------- Done button on the pop-up ----------
    var done = document.getElementById('savedDone');
    if (done) {
        done.addEventListener('click', function () {
            var m = document.getElementById('savedModal');
            if (m) m.remove();
        });
    }

    var form = document.getElementById('settingsForm');
    var sel = document.getElementById('triviaSelect');
    if (!form || !sel) return;

    // ---------- Trivia topics ----------
    document.getElementById('triviaRename').addEventListener('click', function () {
        var opt = sel.options[sel.selectedIndex];
        if (!opt) return;
        var name = prompt('Rename topic:', opt.text);
        if (name && name.trim()) { opt.text = name.trim(); opt.value = name.trim(); }
    });

    document.getElementById('triviaAdd').addEventListener('click', function () {
        var name = prompt('New trivia topic:');
        if (name && name.trim()) {
            var opt = new Option(name.trim(), name.trim());
            sel.add(opt);
            sel.value = opt.value;
        }
    });

    document.getElementById('triviaDelete').addEventListener('click', function () {
        if (sel.options.length <= 1) { alert('Keep at least one topic.'); return; }
        var opt = sel.options[sel.selectedIndex];
        if (confirm('Delete "' + opt.text + '"?')) sel.remove(sel.selectedIndex);
    });

    form.addEventListener('submit', function () {
        form.querySelectorAll('.topic-hidden').forEach(function (e) { e.remove(); });
        Array.from(sel.options).forEach(function (o) {
            var h = document.createElement('input');
            h.type = 'hidden';
            h.name = 'TriviaTopics';
            h.value = o.value;
            h.className = 'topic-hidden';
            form.appendChild(h);
        });
    });

    // ---------- Admin staff ----------
    var list = document.getElementById('staffList');

    function setBadge(btn, active) {
        btn.textContent = active ? 'ACTIVE' : 'INACTIVE';
        btn.classList.toggle('on', active);
        btn.classList.toggle('off', !active);
    }

    list.addEventListener('click', function (e) {
        var btn = e.target.closest('.staff-badge');
        if (!btn) return;
        var hidden = btn.parentElement.querySelector('.staff-active');
        var nowActive = hidden.value !== 'true';
        hidden.value = nowActive ? 'true' : 'false';
        setBadge(btn, nowActive);
    });

    document.getElementById('staffAdd').addEventListener('click', function () {
        var name = prompt('Full name of the new admin:');
        if (!name || !name.trim()) return;
        var role = prompt('Role (e.g. Clinic Staff):', 'Clinic Staff') || 'Staff';
        var i = list.children.length;

        var row = document.createElement('div');
        row.className = 'staff-row';

        var label = document.createElement('span');
        var b = document.createElement('b');
        b.textContent = name.trim();
        var em = document.createElement('em');
        em.textContent = '(' + role.trim() + ')';
        label.appendChild(b);
        label.appendChild(document.createTextNode(' '));
        label.appendChild(em);
        row.appendChild(label);

        [['Name', name.trim()], ['Role', role.trim()]].forEach(function (p) {
            var h = document.createElement('input');
            h.type = 'hidden';
            h.name = 'AdminStaff[' + i + '].' + p[0];
            h.value = p[1];
            row.appendChild(h);
        });

        var active = document.createElement('input');
        active.type = 'hidden';
        active.className = 'staff-active';
        active.name = 'AdminStaff[' + i + '].Active';
        active.value = 'true';
        row.appendChild(active);

        var badge = document.createElement('button');
        badge.type = 'button';
        badge.className = 'staff-badge';
        setBadge(badge, true);
        row.appendChild(badge);

        list.appendChild(row);
    });

    // ---------- Low-stock slider + / - ----------
    var num = document.getElementById('stockNum');
    var range = document.getElementById('stockRange');

    function clamp(v) { return Math.max(1, Math.min(100, v || 1)); }

    range.addEventListener('input', function () { num.value = range.value; });
    num.addEventListener('input', function () { range.value = clamp(parseInt(num.value, 10)); });
    document.getElementById('stockMinus').addEventListener('click', function () {
        num.value = clamp((parseInt(num.value, 10) || 1) - 1);
        range.value = num.value;
    });
    document.getElementById('stockPlus').addEventListener('click', function () {
        num.value = clamp((parseInt(num.value, 10) || 1) + 1);
        range.value = num.value;
    });
})();