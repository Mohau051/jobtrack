const dial = document.querySelector('.dial');
const display = document.querySelector('#clock');
const ring = document.querySelector('#ring');
const elapsed = document.querySelector('#elapsed');
const minutes = document.querySelector('#minutes');
const presets = document.querySelectorAll('[data-minutes]');
const target = Number(dial.dataset.target);
const deadline = Date.now() + Number(dial.dataset.remaining);
const running = dial.dataset.mode === 'running';

function clockText(seconds) {
    const pad = n => String(n).padStart(2, '0');
    return pad(Math.floor(seconds / 60)) + ':' + pad(seconds % 60);
}

function render() {
    if (minutes) {
        display.textContent = minutes.validity.valid ? clockText(minutes.valueAsNumber * 60) : '--:--';
        for (const button of presets) {
            button.setAttribute('aria-pressed', button.dataset.minutes === minutes.value);
        }
        return;
    }
    const left = Math.max(0, running ? deadline - Date.now() : Number(dial.dataset.remaining));
    const seconds = Math.ceil(left / 1000);
    display.textContent = clockText(seconds);
    elapsed.textContent = clockText(target - seconds);
    ring.style.strokeDashoffset = 100 * (1 - left / (target * 1000));
    document.title = display.textContent + ' · JobTrack';
    if (running && !seconds) {
        document.querySelector('#mode').textContent = 'Session complete';
        location.reload();
    }
}

for (const time of document.querySelectorAll('[data-start]')) {
    time.textContent = new Date(Number(time.dataset.start)).toLocaleString(undefined,
        {dateStyle: 'medium', timeStyle: 'short'});
}
for (const button of presets) {
    button.onclick = () => {
        minutes.value = button.dataset.minutes;
        render();
    };
}
minutes?.addEventListener('input', render);
render();
if (running) setInterval(render, 250);
window.addEventListener('pageshow', event => {
    if (event.persisted) location.reload();
});
