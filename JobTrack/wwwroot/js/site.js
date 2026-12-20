const jobs = document.querySelector('#jobs');
if (jobs) {
    const rows = Array.from(jobs.rows);
    const query = document.querySelector('#query');
    const stage = document.querySelector('#stage');
    const sort = document.querySelector('#sort');

    function refresh() {
        const term = query.value.trim().toLowerCase();
        const ordered = rows.slice();
        if (sort.value === 'old') ordered.reverse();
        if (sort.value === 'time') ordered.sort((a, b) => b.dataset.time - a.dataset.time);
        let count = 0;
        for (const row of ordered) {
            const text = row.cells[0].querySelector('div').textContent;
            row.hidden = (stage.value && row.dataset.status !== stage.value)
                || !text.toLowerCase().includes(term);
            if (!row.hidden) count++;
            jobs.append(row);
        }
        document.querySelector('#count').textContent = count;
        document.querySelector('#missing').hidden = count > 0 || rows.length === 0;
    }

    query.addEventListener('input', refresh);
    stage.addEventListener('change', refresh);
    sort.addEventListener('change', refresh);
    document.querySelector('#reset').onclick = () => {
        query.value = stage.value = '';
        refresh();
    };
    document.querySelector('#confirm').addEventListener('show.bs.modal', event => {
        const { id, name } = event.relatedTarget.dataset;
        event.target.querySelector('input[name=id]').value = id;
        event.target.querySelector('strong').textContent = name;
    });
    refresh();
}
