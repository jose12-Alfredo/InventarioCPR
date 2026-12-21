// Asks before a link or «atrás» discards what was typed. Enhanced navigation replaces the page without consulting the
// component, so NavigationLock never hears about it. This file loads before Blazor: its listeners must run first.
(function () {
    if (window.cprUnsavedChanges) return;
    window.cprUnsavedChanges = true;
    let accepted; // The mark whose loss was already accepted: asked once per draft, not once per step.

    const mark = () => document.querySelector('[data-unsaved-changes]');
    const samePage = (a, b) => a.origin === b.origin && a.pathname === b.pathname && a.search === b.search;
    const here = pending => new URL(pending.dataset.unsavedChanges, document.baseURI);

    function discard(pending) {
        if (pending === accepted) return true;
        if (!window.confirm('Hay cambios sin guardar. ¿Quiere descartarlos?')) return false;
        accepted = pending;
        return true;
    }

    window.addEventListener('click', event => {
        const pending = mark();
        if (!pending || event.button || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
        const link = event.target instanceof Element ? event.target.closest('a[href]') : null;
        if (!link || (link.target && link.target !== '_self') || link.hasAttribute('download')) return;
        // A jump within the page («Saltar al contenido») loses nothing.
        if (link.getAttribute('href').startsWith('#')) return;
        const target = new URL(link.href, document.baseURI);
        // Another site is asked about by the browser itself; the same page keeps the draft.
        if (target.origin !== location.origin || samePage(target, location)) return;
        if (discard(pending)) return;
        event.preventDefault();
        event.stopImmediatePropagation();
        document.querySelectorAll('details[data-app-disclosure][open]').forEach(menu => { menu.open = false; });
    }, true);

    window.addEventListener('popstate', event => {
        const pending = mark();
        if (!pending || samePage(here(pending), location) || discard(pending)) return;
        // The address has already changed and cannot be held back: put the page's own entry on top again.
        event.stopImmediatePropagation();
        const y = scrollY;
        history.pushState(null, '', here(pending));
        requestAnimationFrame(() => requestAnimationFrame(() => window.scrollTo({ top: y, behavior: 'instant' })));
    }, true);

    // Pages outside Blazor (account, users) load in full: do not ask a second time.
    window.addEventListener('beforeunload', event => {
        const pending = mark();
        if (pending && pending === accepted) event.stopImmediatePropagation();
    }, true);

    document.addEventListener('input', () => { accepted = undefined; }, true);
})();
