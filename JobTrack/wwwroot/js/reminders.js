(() => {
    const popup = document.querySelector('#reminders');
    const form = popup.querySelector('form');
    const link = popup.querySelector('a');
    const enable = document.querySelector('#notify');
    const permission = document.querySelector('#permission');
    let busy = false;
    let lastAlert;

    function showPermission() {
        if (!enable || !('Notification' in window)) return;
        enable.hidden = Notification.permission !== 'default';
        permission.textContent = Notification.permission === 'denied'
            ? 'Desktop alerts are blocked. In-app pop-ups still work.'
            : Notification.permission === 'granted' ? 'Desktop alerts enabled.' : '';
    }

    showPermission();
    enable?.addEventListener('click', async () => {
        await Notification.requestPermission();
        showPermission();
    });

    async function refresh() {
        if (busy) return;
        busy = true;
        try {
            const response = await fetch(popup.dataset.url);
            if (!response.ok) return;
            const [task] = await response.json();
            popup.hidden = !task;
            if (!task) {
                lastAlert = undefined;
                return;
            }
            form.elements.namedItem('id').value = task.id;
            link.textContent = task.role + ' · ' + task.company;
            const key = task.id + '-' + task.reminderAt;
            if (lastAlert !== key && 'Notification' in window && Notification.permission === 'granted') {
                lastAlert = key;
                const notice = new Notification('Application reminder', { body: link.textContent, tag: key });
                notice.onclick = () => { window.focus(); notice.close(); };
            }
        } catch {
            // Keep the in-app alert available when desktop alerts or the server are unavailable.
        } finally {
            busy = false;
        }
    }

    form.addEventListener('submit', async event => {
        event.preventDefault();
        if (busy) return;
        busy = true;
        const error = popup.querySelector('small');
        error.hidden = true;
        try {
            const data = new FormData(form);
            data.set('snooze', event.submitter.value);
            const response = await fetch(form.action, { method: 'POST', body: data });
            if (!response.ok) throw new Error();
            const { next } = await response.json();
            const input = document.querySelector('#ReminderAt');
            if (input && document.querySelector('#Id').value === data.get('id')
                && input.value === input.defaultValue) {
                input.value = input.defaultValue = next?.slice(0, 16) || '';
            }
            const row = document.querySelector('[data-task="' + data.get('id') + '"] .reminder-date');
            if (row) row.textContent = data.get('snooze') === 'true' ? 'Snoozed for 10 min' : 'Set reminder';
            popup.hidden = true;
        } catch {
            error.hidden = false;
        } finally {
            busy = false;
        }
        if (popup.hidden) refresh();
    });

    window.addEventListener('focus', refresh);
    setInterval(refresh, 15000);
    refresh();
})();
