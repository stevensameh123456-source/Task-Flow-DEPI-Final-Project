/* TaskFlow - Kanban board: drag and drop through the workflow + real-time updates (SignalR) */
(function () {
    'use strict';

    var page = document.getElementById('kanbanPage');
    if (!page) return;

    var projectId = parseInt(page.dataset.projectId, 10);
    var me = page.dataset.me;
    var host = document.getElementById('lanesHost');
    var tokenInput = page.querySelector('input[name="__RequestVerificationToken"]');
    var token = tokenInput ? tokenInput.value : '';
    var statusNames = ['To Do', 'In Progress', 'Review', 'Done'];
    var dragged = null;

    // ---------------------------------------------------------------- server calls
    function post(url, data) {
        var body = new URLSearchParams(data || {});
        return fetch(url, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/x-www-form-urlencoded',
                'X-Requested-With': 'XMLHttpRequest',
                'RequestVerificationToken': token
            },
            body: body.toString(),
            credentials: 'same-origin'
        }).then(function (response) {
            return response.json().catch(function () { return { ok: false, message: 'Unexpected answer from the server.' }; });
        });
    }

    function refresh() {
        return fetch('/Board/Lanes/' + projectId, { headers: { 'X-Requested-With': 'XMLHttpRequest' }, credentials: 'same-origin' })
            .then(function (response) { return response.ok ? response.text() : Promise.reject(); })
            .then(function (html) { host.innerHTML = html; applyFilters(); })
            .catch(function () { /* the next change refreshes again */ });
    }

    function move(taskId, status) {
        return post('/Board/Move', { taskId: taskId, newStatus: status }).then(function (result) {
            if (!result.ok) {
                window.tfToast(result.message || 'This move is not allowed.', 'danger');
            } else {
                window.tfToast('Moved to ' + statusNames[status] + '.', 'success');
                if (result.automations && result.automations.length) {
                    window.tfToast('Automation: ' + result.automations.join(' • '), 'info');
                }
                setHistoryButtons(true);
            }
            return refresh();
        });
    }

    function setHistoryButtons(canUndo) {
        var undo = document.getElementById('undoBtn');
        if (undo && canUndo) { undo.disabled = false; undo.title = 'Undo the last change'; }
    }

    // ---------------------------------------------------------------- drag and drop (event delegation: survives refreshes)
    host.addEventListener('dragstart', function (e) {
        var card = e.target.closest('.kanban-card');
        if (!card || card.getAttribute('draggable') !== 'true') return;
        dragged = card;
        card.classList.add('dragging');
        e.dataTransfer.effectAllowed = 'move';
        e.dataTransfer.setData('text/plain', card.dataset.taskId);
        var allowed = (card.dataset.allowed || '').split(',');
        host.querySelectorAll('.kanban-column').forEach(function (col) {
            col.classList.toggle('drop-ok', allowed.indexOf(col.dataset.status) !== -1);
        });
    });

    host.addEventListener('dragend', function () {
        if (dragged) dragged.classList.remove('dragging');
        dragged = null;
        host.querySelectorAll('.kanban-column').forEach(function (col) { col.classList.remove('drag-over', 'drop-ok'); });
    });

    function allowedHere(col) {
        return dragged && (dragged.dataset.allowed || '').split(',').indexOf(col.dataset.status) !== -1;
    }

    host.addEventListener('dragover', function (e) {
        var col = e.target.closest('.kanban-column');
        if (!col || !dragged) return;
        if (allowedHere(col)) { e.preventDefault(); col.classList.add('drag-over'); }
    });

    host.addEventListener('dragleave', function (e) {
        var col = e.target.closest('.kanban-column');
        if (col && !col.contains(e.relatedTarget)) col.classList.remove('drag-over');
    });

    host.addEventListener('drop', function (e) {
        var col = e.target.closest('.kanban-column');
        if (!col || !dragged) return;
        e.preventDefault();
        var taskId = dragged.dataset.taskId;
        var from = parseInt(dragged.dataset.status, 10);
        var to = parseInt(col.dataset.status, 10);
        col.classList.remove('drag-over');
        if (from === to) return;
        if (!allowedHere(col)) {
            window.tfToast('A task cannot go from ' + statusNames[from] + ' to ' + statusNames[to] + '.', 'danger');
            return;
        }
        move(taskId, to);
    });

    // the "..." menu of a card (works on touch screens too)
    host.addEventListener('click', function (e) {
        var item = e.target.closest('[data-move]');
        if (!item) return;
        var card = item.closest('.kanban-card');
        if (card) move(card.dataset.taskId, parseInt(item.dataset.move, 10));
    });

    // ---------------------------------------------------------------- undo / redo
    function history(url) {
        post(url).then(function (result) {
            if (result.ok) {
                window.tfToast(result.message, 'success');
                if (result.automations && result.automations.length) window.tfToast('Automation: ' + result.automations.join(' • '), 'info');
                window.location.reload();
            } else {
                window.tfToast(result.message || 'Nothing to do.', 'info');
            }
        });
    }
    var undoBtn = document.getElementById('undoBtn');
    var redoBtn = document.getElementById('redoBtn');
    if (undoBtn) undoBtn.addEventListener('click', function () { history('/Board/Undo'); });
    if (redoBtn) redoBtn.addEventListener('click', function () { history('/Board/Redo'); });

    // ---------------------------------------------------------------- filters
    var search = document.getElementById('kanbanSearch');
    var assignee = document.getElementById('kanbanAssignee');

    function applyFilters() {
        var text = search ? search.value.trim().toLowerCase() : '';
        var who = assignee ? assignee.value : '';
        host.querySelectorAll('.kanban-card').forEach(function (card) {
            var ok = (!text || (card.dataset.search || '').indexOf(text) !== -1) &&
                (!who || (who === 'me' && card.dataset.assignee === me) || (who === 'none' && !card.dataset.assignee));
            card.classList.toggle('d-none', !ok);
        });
        host.querySelectorAll('.kanban-column').forEach(function (col) {
            var visible = col.querySelectorAll('.kanban-card:not(.d-none)').length;
            var counter = col.querySelector('.kanban-column-count');
            if (counter) counter.textContent = visible;
        });
    }
    if (search) search.addEventListener('input', applyFilters);
    if (assignee) assignee.addEventListener('change', applyFilters);

    // ---------------------------------------------------------------- real time (SignalR)
    var dot = document.getElementById('liveDot');
    function live(state) { if (dot) { dot.classList.toggle('on', state); dot.classList.toggle('off', !state); } }

    var timer = null;
    if (window.signalR) {
        var connection = new signalR.HubConnectionBuilder().withUrl('/kanbanHub').withAutomaticReconnect().build();

        connection.on('TaskChanged', function () {
            if (dragged) return;                    // never replace the board while somebody drags a card
            clearTimeout(timer);
            timer = setTimeout(refresh, 250);       // several changes at once = one refresh
        });
        connection.onreconnecting(function () { live(false); });
        connection.onreconnected(function () { live(true); connection.invoke('JoinProject', projectId); refresh(); });
        connection.onclose(function () { live(false); });

        connection.start()
            .then(function () { return connection.invoke('JoinProject', projectId); })
            .then(function () { live(true); })
            .catch(function () { live(false); });
    }
})();
