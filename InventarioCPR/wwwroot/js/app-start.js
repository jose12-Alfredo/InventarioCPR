// Start the real Blazor circuit only after confirming that the page's session
// still exists. iOS can restore authenticated HTML after its session is gone.
(function () {
    if (window.cprStartup) return;
    const state = window.cprStartup = { started: false, transport: 'negotiated' };
    const requiresAuthentication = document.body.dataset.authRequired === 'true';
    let checking;
    let sessionController;
    let pageHidden = false;
    let starting;
    let startRequested = false;
    let pageGeneration = 0;

    function showFailure(message, login) {
        const panel = document.getElementById('blazor-error-ui');
        if (!panel) return;
        let description = panel.querySelector('[data-startup-description]');
        if (!description) {
            // Replace only the original text node, keeping the existing actions.
            for (const node of [...panel.childNodes])
                if (node.nodeType === Node.TEXT_NODE) node.textContent = '';
            description = document.createElement('span');
            description.dataset.startupDescription = '';
            panel.prepend(description);
        }
        description.textContent = message + ' ';
        const reload = panel.querySelector('.reload');
        if (reload) {
            reload.textContent = login ? 'Iniciar sesión' : 'Volver a cargar';
            reload.href = login ? new URL('acceso?ReturnUrl=' +
                encodeURIComponent(location.pathname + location.search), document.baseURI).href : location.href;
        }
        panel.setAttribute('role', 'alert');
        panel.style.display = 'block';
    }

    async function sessionValid() {
        if (!requiresAuthentication) return true;
        if (checking) return checking;
        checking = (async function () {
            const controller = new AbortController();
            sessionController = controller;
            const timer = setTimeout(() => controller.abort(), 15000);
            try {
                const response = await fetch(new URL('_session', document.baseURI), {
                    credentials: 'same-origin', cache: 'no-store', redirect: 'error', signal: controller.signal
                });
                if (response.status === 401) return false;
                if (response.status !== 204) throw new Error('Session check unavailable');
                return true;
            } finally { clearTimeout(timer); if (sessionController === controller) sessionController = undefined; }
        })();
        try { return await checking; } finally { checking = undefined; }
    }

    async function checkRestoredSession() {
        if (!state.started || pageHidden || document.visibilityState !== 'visible') return;
        try {
            if (!await sessionValid())
                showFailure('La sesión ya no está activa. Inicie sesión para continuar; no se han enviado los cambios pendientes.', true);
        } catch { /* A network interruption is handled by Blazor's reconnection UI. */ }
    }

    window.addEventListener('pagehide', () => { pageHidden = true; pageGeneration++; sessionController?.abort(); });
    window.addEventListener('pageshow', event => {
        pageHidden = false;
        if (event.persisted) {
            if (state.started) checkRestoredSession();
            else Promise.resolve(starting).then(start);
        }
    });
    document.addEventListener('visibilitychange', checkRestoredSession);

    function start() {
        if (state.started || pageHidden) return Promise.resolve();
        if (starting) return starting;
        if (startRequested) {
            showFailure('La conexión inicial se interrumpió. Vuelva a cargar para iniciar una conexión nueva.', false);
            return Promise.resolve();
        }
        starting = startCore().finally(() => { starting = undefined; });
        return starting;
    }

    async function startCore() {
        const generation = pageGeneration;
        try {
            const valid = await sessionValid();
            if (pageHidden || generation !== pageGeneration) return;
            if (!valid) {
                // No interactive form has started yet, so there is no user draft to discard.
                location.replace(new URL('acceso?ReturnUrl=' +
                    encodeURIComponent(location.pathname + location.search), document.baseURI).href);
                return;
            }
            const options = {};
            // Use SignalR's supported negotiation/fallback on every platform.
            // The iOS render-batch failure was an invalid DOM attribute, not a
            // reason to force a different transport for all Apple devices.
            startRequested = true;
            await Blazor.start(options);
            state.started = true;
        } catch {
            if (pageHidden || generation !== pageGeneration) return;
            try {
                if (!await sessionValid()) {
                    showFailure('La sesión ya no está activa. Inicie sesión para continuar.', true);
                    return;
                }
            } catch { }
            showFailure('No se pudo iniciar la conexión interactiva. Compruebe la conexión y vuelva a cargar.', false);
        }
    }
    start();
})();
