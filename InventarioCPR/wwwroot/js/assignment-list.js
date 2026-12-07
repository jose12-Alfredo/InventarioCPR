const lists = new WeakMap();

export function connect(root, component) {
    const state = { observer: null, mutation: null, button: null, inFlight: false };
    lists.set(root, state);
    if (typeof window.IntersectionObserver === 'function') {
        state.observer = new IntersectionObserver(async entries => {
            const button = state.button;
            if (!button || button.disabled || root.hidden || state.inFlight ||
                !entries.some(entry => entry.target === button && entry.isIntersecting)) return;
            state.inFlight = true;
            try { await component.invokeMethodAsync('LoadMoreAsync'); }
            catch { /* The manual button remains available on a live circuit. */ }
            finally { state.inFlight = false; }
        });
        const bind = () => {
            const button = root.querySelector('[data-load-more]');
            if (state.button === button) return;
            state.observer.disconnect();
            state.button = button;
            if (button) state.observer.observe(button);
        };
        state.mutation = new MutationObserver(bind);
        state.mutation.observe(root, { childList: true, subtree: true });
        bind();
    }
}

function findAction(root, id) {
    return [...root.querySelectorAll('[data-equipment-id]')].find(item => item.dataset.equipmentId === id && item.getClientRects().length);
}

export function remember(root, id) {
    const state = lists.get(root);
    if (state) state.position = { id, top: findAction(root, id)?.getBoundingClientRect().top };
}

export function focusFirstResult(root) {
    requestAnimationFrame(() => {
        const action = [...root.querySelectorAll('[data-equipment-id]')].find(el => el.getClientRects().length && !el.disabled);
        action?.scrollIntoView({block: 'center', behavior: 'instant'});
        action?.focus({ preventScroll: true });
    });
}

export function focusResult(root, id) {
    requestAnimationFrame(() => {
        const action = !root.hidden && findAction(root, id);
        if (!action || action.disabled) return;
        action.scrollIntoView({ block: 'center', behavior: 'instant' });
        action.focus({ preventScroll: true });
    });
}

export function restore(root) {
    const state = lists.get(root);
    const position = state?.position;
    if (!position) return;
    state.position = null;
    requestAnimationFrame(() => requestAnimationFrame(() => {
        if (root.hidden) return;
        const action = findAction(root, position.id);
        if (action && !action.disabled) {
            const top = Math.min(window.innerHeight - 60,
                Math.max(position.top ?? 0, (document.querySelector('.topbar')?.getBoundingClientRect().bottom ?? 0) + 8));
            window.scrollBy({ top: action.getBoundingClientRect().top - top, behavior: 'instant' });
            action.focus({ preventScroll: true });
            if (document.activeElement !== action) action.focus();
        } else {
            const search = root.querySelector('input[type="search"]');
            search?.scrollIntoView({block: 'center', behavior: 'instant'});
            search?.focus({ preventScroll: true });
        }
    }));
}

export function disconnect(root) {
    const state = lists.get(root);
    state?.observer?.disconnect();
    state?.mutation?.disconnect();
    lists.delete(root);
}
