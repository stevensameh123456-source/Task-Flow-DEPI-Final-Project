(function () {
    'use strict';

    var body = document.body;

    // ---------- theme ----------
    var themeBtn = document.getElementById('tfThemeBtn');
    if (themeBtn) {
        themeBtn.addEventListener('click', function () {
            var root = document.documentElement;
            var next = root.getAttribute('data-bs-theme') === 'dark' ? 'light' : 'dark';
            root.setAttribute('data-bs-theme', next);
            try { localStorage.setItem('tf-theme', next); } catch (e) { }
        });
    }

    // ---------- mobile sidebar ----------
    var menuBtn = document.getElementById('tfMenuBtn');
    var backdrop = document.getElementById('tfBackdrop');
    if (menuBtn) menuBtn.addEventListener('click', function () { body.classList.toggle('tf-sidebar-open'); });
    if (backdrop) backdrop.addEventListener('click', function () { body.classList.remove('tf-sidebar-open'); });

    // ---------- toasts ----------
    function showToasts() {
        document.querySelectorAll('.tf-toasts .toast').forEach(function (el) {
            if (!el.dataset.shown) { el.dataset.shown = '1'; new bootstrap.Toast(el).show(); }
        });
    }
    showToasts();

    /** window.tfToast('Saved', 'success' | 'info' | 'danger') : used by the Kanban script */
    window.tfToast = function (message, type) {
        var css = type || 'info';
        var icon = css === 'success' ? 'fa-circle-check' : css === 'danger' ? 'fa-circle-exclamation' : 'fa-circle-info';
        var el = document.createElement('div');
        el.className = 'toast tf-toast tf-toast-' + css;
        el.setAttribute('role', 'alert');
        el.dataset.bsDelay = css === 'danger' ? '9000' : '5000';
        var row = document.createElement('div');
        row.className = 'd-flex align-items-start gap-3 p-3';
        row.innerHTML = '<i class="fa-solid ' + icon + ' mt-1"></i><div class="flex-grow-1"></div><button type="button" class="btn-close" data-bs-dismiss="toast" aria-label="Close"></button>';
        row.children[1].textContent = message;   // textContent: a message can never inject HTML
        el.appendChild(row);
        document.querySelector('.tf-toasts').appendChild(el);
        el.addEventListener('hidden.bs.toast', function () { el.remove(); });
        new bootstrap.Toast(el).show();
    };

    // ---------- forms with data-confirm ----------
    document.addEventListener('submit', function (e) {
        var message = e.target.getAttribute && e.target.getAttribute('data-confirm');
        if (message && !window.confirm(message)) e.preventDefault();
    }, true);

    // ---------- [data-toggle="#id"] shows / hides an element ----------
    document.addEventListener('click', function (e) {
        var btn = e.target.closest('[data-toggle]');
        if (!btn) return;
        var target = document.querySelector(btn.getAttribute('data-toggle'));
        if (target) target.classList.toggle('d-none');
    });

    // ---------- [data-copy="#input"] copies the value ----------
    document.addEventListener('click', function (e) {
        var btn = e.target.closest('[data-copy]');
        if (!btn) return;
        var input = document.querySelector(btn.getAttribute('data-copy'));
        if (!input) return;
        input.select();
        (navigator.clipboard ? navigator.clipboard.writeText(input.value) : Promise.resolve(document.execCommand('copy')))
            .then(function () { window.tfToast('Copied to the clipboard.', 'success'); });
    });

    // ---------- running timers: [data-start="ISO date"] ----------
    function pad(n) { return String(n).padStart(2, '0'); }
    function tick() {
        document.querySelectorAll('.tf-timer-clock[data-start]').forEach(function (el) {
            var seconds = Math.max(0, Math.floor((Date.now() - new Date(el.dataset.start).getTime()) / 1000));
            el.textContent = pad(Math.floor(seconds / 3600)) + ':' + pad(Math.floor(seconds / 60) % 60) + ':' + pad(seconds % 60);
        });
    }
    tick();
    setInterval(tick, 1000);
})();
