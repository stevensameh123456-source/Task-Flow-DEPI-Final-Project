(function () {
    'use strict';
    const form = document.getElementById('loginForm');
    const email = document.getElementById('Email');
    const password = document.getElementById('Password');
    const loginBtn = document.getElementById('loginBtn');
    const themeBtn = document.getElementById('themeToggle');
    const toggleBtn = document.getElementById('togglePassword');

    function setError(input, msg) {
        const box = document.querySelector('.tf-error[data-for="' + input.id + '"]');
        input.classList.toggle('is-invalid', !!msg);
        if (box) box.textContent = msg || '';
        return !msg;
    }

    if (themeBtn) themeBtn.addEventListener('click', function () {
        const root = document.documentElement;
        const t = root.getAttribute('data-bs-theme') === 'dark' ? 'light' : 'dark';
        root.setAttribute('data-bs-theme', t);
        try { localStorage.setItem('tf-theme', t); } catch (e) { }
    });

    if (toggleBtn) toggleBtn.addEventListener('click', function () {
        const show = password.type === 'password';
        password.type = show ? 'text' : 'password';
        this.querySelector('i').className = show ? 'fa-regular fa-eye-slash' : 'fa-regular fa-eye';
    });

    function validateEmail() {
        const v = email.value.trim();
        if (!v) return setError(email, 'Email address is required.');
        if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(v)) return setError(email, 'Please enter a valid email address.');
        return setError(email, '');
    }
    function validatePassword() {
        return password.value ? setError(password, '') : setError(password, 'Password is required.');
    }

    email.addEventListener('blur', validateEmail);
    password.addEventListener('blur', validatePassword);

    form.addEventListener('submit', function (e) {
        const ok = validateEmail() & validatePassword();
        if (!ok) { e.preventDefault(); return; }
        loginBtn.querySelector('.btn-text').classList.add('d-none');
        loginBtn.querySelector('.btn-loading').classList.remove('d-none');
        loginBtn.disabled = true;
    });

    window.addEventListener('pageshow', function () {
        loginBtn.disabled = false;
        loginBtn.querySelector('.btn-text').classList.remove('d-none');
        loginBtn.querySelector('.btn-loading').classList.add('d-none');
    });
})();
