// Shell disclosures (navigation drawer and user menu) are native <details>: they open and close without
// this script. It only adds what <details> lacks: close with Escape, with a click outside or on the scrim,
// after following a link, and keep a single one open. Focus returns to the summary that opened it.
(function () {
    if (window.cprShell) return;
    window.cprShell = true;
    const selector = 'details[data-app-disclosure]';

    function close(details, restoreFocus) {
        if (!details.open) return;
        details.open = false;
        if (restoreFocus) details.querySelector(':scope > summary')?.focus();
    }

    document.addEventListener('toggle', event => {
        const details = event.target;
        if (!(details instanceof HTMLDetailsElement) || !details.matches(selector) || !details.open) return;
        document.querySelectorAll(selector).forEach(other => { if (other !== details) close(other, false); });
        document.documentElement.classList.toggle('has-open-drawer', details.matches('.app-drawer'));
    }, true);

    document.addEventListener('toggle', event => {
        const details = event.target;
        if (details instanceof HTMLDetailsElement && details.matches('.app-drawer') && !details.open)
            document.documentElement.classList.remove('has-open-drawer');
    }, true);

    document.addEventListener('keydown', event => {
        if (event.key !== 'Escape') return;
        const open = document.querySelector(selector + '[open]');
        if (open) { event.preventDefault(); close(open, true); }
    });

    // «Saltar al contenido»: the page's base address would turn #main-content into a trip to Inicio.
    document.addEventListener('click', event => {
        const skip = event.target instanceof Element ? event.target.closest('a.skip-link[href="#main-content"]') : null;
        const main = skip && document.getElementById('main-content');
        if (!main) return;
        event.preventDefault();
        event.stopImmediatePropagation();
        main.focus({ preventScroll: true });
        main.scrollIntoView({ block: 'start' });
    }, true);

    document.addEventListener('click', event => {
        const target = event.target instanceof Element ? event.target : null;
        document.querySelectorAll(selector + '[open]').forEach(details => {
            if (!target) return;
            if (target.closest('[data-disclosure-close]') && details.contains(target)) { close(details, false); return; }
            if (target.closest('a[href]') && details.contains(target)) { close(details, false); return; }
            if (!details.contains(target)) close(details, false);
        });
    });

    // Enhanced navigation replaces the page without a reload: never carry an open drawer to the next page.
    window.Blazor?.addEventListener?.('enhancedload', () => {
        document.querySelectorAll(selector + '[open]').forEach(details => close(details, false));
        document.documentElement.classList.remove('has-open-drawer');
    });
})();
