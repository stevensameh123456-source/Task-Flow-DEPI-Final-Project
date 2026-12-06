/* Live per-user notifications. Notifications are persisted server-side before this event is sent. */
(function () {
    'use strict';
    if (!window.signalR || !document.getElementById('notificationBell')) return;

    var bell = document.getElementById('notificationBell');
    var badge = bell.querySelector('[data-unread-count]');
    var unread = badge ? parseInt(badge.dataset.unreadCount || badge.textContent, 10) || 0 : 0;
    var dropdown = document.getElementById('notificationDropdownMenu');
    var tokenInput = document.querySelector('#notificationAntiforgery input[name="__RequestVerificationToken"]');

    function renderMarkAllRead() {
        var header = dropdown && dropdown.querySelector('.tf-dropdown-head');
        if (!header) return;
        var existing = header.querySelector('form[data-live-mark-all]');
        if (unread <= 0) { if (existing) existing.remove(); return; }
        if (existing) return;
        var form = document.createElement('form');
        form.method = 'post'; form.action = '/Notifications/MarkAllRead';
        form.className = 'm-0'; form.dataset.liveMarkAll = 'true';
        if (tokenInput) {
            var token = document.createElement('input');
            token.type = 'hidden'; token.name = '__RequestVerificationToken'; token.value = tokenInput.value;
            form.appendChild(token);
        }
        var button = document.createElement('button');
        button.type = 'submit'; button.className = 'btn btn-link btn-sm p-0 text-decoration-none';
        button.textContent = 'Mark all read';
        form.appendChild(button); header.appendChild(form);
    }

    function renderCount() {
        if (!badge && unread > 0) {
            badge = document.createElement('span');
            badge.className = 'tf-badge-count';
            badge.dataset.unreadCount = '0';
            bell.appendChild(badge);
        }
        if (!badge) return;
        badge.dataset.unreadCount = String(unread);
        badge.textContent = unread > 9 ? '9+' : String(unread);
        badge.hidden = unread <= 0;
        renderMarkAllRead();
    }

    var connection = new signalR.HubConnectionBuilder()
        .withUrl('/notificationHub')
        .withAutomaticReconnect()
        .build();

    connection.on('NotificationReceived', function (notification) {
        unread = Number.isInteger(notification && notification.unreadCount) ? notification.unreadCount : unread + 1;
        renderCount();
        if (typeof window.tfToast === 'function') {
            var message = notification && notification.message ? notification.message : 'You have a new notification.';
            window.tfToast(message, 'info');
        }
        if (dropdown && notification && notification.id) {
            var empty = dropdown.querySelector('.p-4.text-center.text-muted.small');
            if (empty) empty.remove();
            var form = document.createElement('form');
            form.method = 'post';
            form.action = '/Notifications/Open';
            form.className = 'tf-notif-form';
            var id = document.createElement('input');
            id.type = 'hidden'; id.name = 'id'; id.value = String(notification.id);
            form.appendChild(id);
            if (tokenInput) {
                var token = document.createElement('input');
                token.type = 'hidden'; token.name = '__RequestVerificationToken'; token.value = tokenInput.value;
                form.appendChild(token);
            }
            var button = document.createElement('button');
            button.type = 'submit'; button.className = 'dropdown-item tf-notif unread';
            var dot = document.createElement('i'); dot.className = 'fa-solid fa-circle-dot text-primary';
            var text = document.createElement('span');
            var strong = document.createElement('b'); strong.textContent = notification.message || 'New notification';
            var time = document.createElement('small'); time.textContent = 'Just now';
            text.appendChild(strong); text.appendChild(time); button.appendChild(dot); button.appendChild(text); form.appendChild(button);
            var seeAll = dropdown.querySelector('a[href="/Notifications"], a[href="/Notifications/Index"]');
            dropdown.insertBefore(form, seeAll || null);
        }
        document.dispatchEvent(new CustomEvent('taskflow:notification', { detail: notification }));
    });

    connection.on('UnreadCountChanged', function (payload) {
        if (payload && Number.isInteger(payload.unreadCount)) {
            unread = payload.unreadCount;
            renderCount();
        }
    });

    connection.start().catch(function (error) {
        console.warn('TaskFlow notification connection could not start.', error);
    });
})();
