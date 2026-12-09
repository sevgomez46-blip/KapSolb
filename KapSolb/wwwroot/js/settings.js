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
    if (!form) return;

    // ---------- Low-stock slider + / - ----------
    var num = document.getElementById('stockNum');
    var range = document.getElementById('stockRange');
    var minus = document.getElementById('stockMinus');
    var plus = document.getElementById('stockPlus');

    function clamp(v) { return Math.max(1, Math.min(100, v || 1)); }

    if (num && range) {
        range.addEventListener('input', function () { num.value = range.value; });
        num.addEventListener('input', function () { range.value = clamp(parseInt(num.value, 10)); });
    }
    if (num && range && minus) {
        minus.addEventListener('click', function () {
            num.value = clamp((parseInt(num.value, 10) || 1) - 1);
            range.value = num.value;
        });
    }
    if (num && range && plus) {
        plus.addEventListener('click', function () {
            num.value = clamp((parseInt(num.value, 10) || 1) + 1);
            range.value = num.value;
        });
    }
})();