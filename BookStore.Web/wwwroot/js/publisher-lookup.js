async function loadOptions(baseUrl, filter, select, info) {
    const name = filter.value.trim();
    if (name.length < 2) {
        info.textContent = 'Wpisz co najmniej 2 znaki.';
        return;
    }

    const url = baseUrl + '?name=' + encodeURIComponent(name) + '&limit=20';
    const response = await fetch(url, { headers: { 'Accept': 'application/json' } });
    if (response.status === 401) {
        info.textContent = 'Sesja wygasła - zaloguj się ponownie.';
        return;
    }
    if (!response.ok) {
        info.textContent = 'Błąd serwera: HTTP ' + response.status;
        return;
    }

    const items = await response.json();

    if (select.multiple) {
        const kept = Array.from(select.selectedOptions).map(o => new Option(o.text, o.value, true, true));
        const keptIds = new Set(kept.map(o => o.value));
        select.replaceChildren(...kept);
        for (const item of items) {
            if (!keptIds.has(String(item.id))) {
                select.add(new Option(item.name, item.id));
            }
        }
    } else {
        select.replaceChildren(new Option('-- brak --', ''));
        for (const item of items) {
            select.add(new Option(item.name, item.id));
        }
    }

    info.textContent = items.length === 0
        ? 'Brak wyników pasujących do filtra.'
        : 'Znaleziono: ' + items.length + '. Wybierz z listy.';
}

document.querySelectorAll('[data-lookup]').forEach(box => {
    const baseUrl = box.dataset.lookupUrl;
    const filter = box.querySelector('[data-lookup-filter]');
    const select = box.querySelector('select');
    const info = box.querySelector('[data-lookup-info]');
    const run = () => loadOptions(baseUrl, filter, select, info);

    box.querySelector('[data-lookup-button]').addEventListener('click', run);
    filter.addEventListener('keydown', e => {
        if (e.key === 'Enter') {
            e.preventDefault();
            run();
        }
    });

    let timer;
    filter.addEventListener('input', () => {
        clearTimeout(timer);
        timer = setTimeout(run, 300);
    });
});
