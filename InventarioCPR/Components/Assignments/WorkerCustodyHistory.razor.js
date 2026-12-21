const key = 'cpr-worker-history';

// Opening a dossier leaves this page. How the person was being consulted stays in this browser tab only: a search
// can hold a name, so it never travels in the address. The address keeps just the identifier, for «atrás» and reload.
export function watch(root) {
    root?.addEventListener('click', event => {
        const link = event.target.closest('a[data-period]');
        if (!link || event.button || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
        const { worker, search, filter, current, previous, open } = root.dataset;
        try {
            sessionStorage.setItem(key, JSON.stringify({
                worker, search: search ?? null, filter: +filter, current: +current, previous: +previous,
                open: open ? open.split(',') : [], period: link.dataset.period, y: scrollY
            }));
        } catch { /* Without storage the person is still shown again, from the top. */ }
    });
}

export function read(worker) {
    try {
        const saved = JSON.parse(sessionStorage.getItem(key));
        return saved?.worker === worker ? saved : null;
    } catch { return null; }
}

export function show(root, period, y) {
    // Forgotten only once it is on screen: entering a page can start it twice, and the second start needs it too.
    try { sessionStorage.removeItem(key); } catch { }
    const link = [...root.querySelectorAll('a[data-period]')].find(element => element.dataset.period === period);
    if (!link) { root.querySelector('h2')?.focus(); return; }
    link.focus({ preventScroll: true });
    window.scrollTo({ top: y, behavior: 'instant' });
    const box = link.getBoundingClientRect();
    if (box.top < 80 || box.bottom > innerHeight) link.scrollIntoView({ block: 'center', behavior: 'instant' });
}

// The list beside the history scrolls by itself: shows the open person without moving the page.
export function revealCurrent(root) {
    const list = root?.querySelector('.people__list ul'), row = list?.querySelector('a[aria-current]');
    if (!row || list.scrollHeight <= list.clientHeight) return;
    const box = list.getBoundingClientRect(), current = row.getBoundingClientRect();
    if (current.top < box.top || current.bottom > box.bottom) list.scrollTo({ top: list.scrollTop + current.top - box.top - box.height / 3, behavior: 'instant' });
}

// Back in the list, at the same person.
export function backToList(root, person, search) {
    const target = root?.querySelector(`a[data-person="${person}"]`) ?? search;
    target?.focus({ preventScroll: true });
    target?.closest('li')?.scrollIntoView({ block: 'center', behavior: 'instant' });
}
