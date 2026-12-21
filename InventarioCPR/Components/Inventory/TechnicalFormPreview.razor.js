let formPreviousFocus;
let formPreviousOverflow;
let detailState;

export function openForm(dialog, callback) {
    if (!dialog || dialog.open) return;
    formPreviousFocus = document.activeElement;
    formPreviousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    if (!dialog.dataset.cancelBound) {
        dialog.addEventListener('cancel', event => {
            event.preventDefault();
            callback.invokeMethodAsync('OnDialogCancelAsync');
        });
        dialog.addEventListener('keydown', event => {
            if (event.key !== 'Tab' || event.target.closest('dialog') !== dialog) return;
            const controls = [...dialog.querySelectorAll('button, a[href], input, select, textarea, summary, [tabindex]')]
                .filter(element => !element.disabled && element.tabIndex >= 0 && element.getClientRects().length);
            const first = controls[0], last = controls.at(-1);
            if (!first) return;
            if (event.shiftKey && document.activeElement === first) { event.preventDefault(); last.focus(); }
            else if (!event.shiftKey && document.activeElement === last) { event.preventDefault(); first.focus(); }
        });
        dialog.dataset.cancelBound = 'true';
    }
    const tabs = dialog.querySelector('.technical-preview__tabs');
    if (tabs && !tabs.dataset.keyboardBound) {
        tabs.addEventListener('keydown', event => {
            if (['ArrowRight', 'ArrowLeft', 'Home', 'End'].includes(event.key)) event.preventDefault();
        });
        tabs.dataset.keyboardBound = 'true';
    }
    dialog.showModal();
    const updateViewport = () => {
        if (!dialog.open || !window.visualViewport) return;
        dialog.style.setProperty('--dialog-viewport-height', `${window.visualViewport.height}px`);
        dialog.style.setProperty('--dialog-viewport-top', `${window.visualViewport.offsetTop}px`);
    };
    dialog._updateViewport = updateViewport;
    window.visualViewport?.addEventListener('resize', updateViewport);
    window.visualViewport?.addEventListener('scroll', updateViewport);
    updateViewport();
    requestAnimationFrame(() => focusCode(dialog));
}

export function closeForm(dialog) {
    if (!dialog?.open) return;
    window.visualViewport?.removeEventListener('resize', dialog._updateViewport);
    window.visualViewport?.removeEventListener('scroll', dialog._updateViewport);
    dialog.close();
    document.body.style.overflow = formPreviousOverflow ?? '';
    formPreviousFocus?.focus?.();
}


export function disposeInventoryLayout(list) {
    if (detailState?.list === list) closeDetail(detailState.panel, list);
}

export function openDetail(panel, list, callback, fromHistory) {
    if (!panel || !list) return;
    if (detailState?.panel === panel && panel.open) return;
    if (detailState) closeDetail(detailState.panel, detailState.list);

    const selectedTrigger = findSelectedTrigger(list, fromHistory);
    detailState = {
        panel,
        list,
        callback,
        previousFocus: selectedTrigger || document.activeElement,
        equipmentId: selectedTrigger?.dataset.equipmentId ?? selectedTrigger?.dataset.equipmentMenu ?? selectedTrigger?.dataset.equipmentHistory,
        fromHistory,
        previousOverflow: document.body.style.overflow
    };
    detailState.onKeyDown = event => {
        if (event.target.closest('dialog') !== panel) return;
        if (event.key !== 'Tab') return;
        const focusable = [...panel.querySelectorAll('button:not([disabled]), a[href], input:not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])')]
            .filter(element => element.getClientRects().length);
        if (focusable.length === 0) {
            event.preventDefault();
            panel.focus();
            return;
        }
        const first = focusable[0];
        const last = focusable[focusable.length - 1];
        if (event.shiftKey && document.activeElement === first) {
            event.preventDefault();
            last.focus();
        } else if (!event.shiftKey && document.activeElement === last) {
            event.preventDefault();
            first.focus();
        }
    };
    detailState.onCancel = event => {
        if (event.target !== panel) return;
        event.preventDefault();
        callback.invokeMethodAsync('OnDetailCancelAsync');
    };
    detailState.onClick = event => {
        if (event.target !== panel) return;
        const rect = panel.getBoundingClientRect();
        if (event.clientX < rect.left || event.clientX > rect.right || event.clientY < rect.top || event.clientY > rect.bottom)
            callback.invokeMethodAsync('OnDetailCancelAsync');
    };
    detailState.updateViewport = () => panel.style.setProperty('--detail-viewport-height', `${window.visualViewport?.height ?? window.innerHeight}px`);
    detailState.updateViewport();
    window.visualViewport?.addEventListener('resize', detailState.updateViewport);
    panel.addEventListener('keydown', detailState.onKeyDown);
    panel.addEventListener('cancel', detailState.onCancel);
    panel.addEventListener('click', detailState.onClick);
    document.body.style.overflow = 'hidden';
    if (!panel.open) panel.showModal();
    const body = panel.querySelector('.inventory-workbench__detail-body');
    if (body) body.scrollTop = 0;
    panel.querySelector('.inventory-workbench__detail-close')?.focus();
}

// Entering or leaving Asignaciones adds or removes the large photo. General starts at the top; any other section keeps its
// tabs or selector at the top of the view.
export function showDetailSection(panel) {
    const body = panel?.querySelector('.inventory-workbench__detail-body');
    if (!body) return;
    const overview = body.querySelector('.inventory-workbench__detail-overview');
    const general = body.querySelector('.inventory-workbench__detail-section select')?.value === '0';
    body.scrollTop = 0;
    if (overview && !general) body.scrollTop = body.querySelector('.inventory-workbench__detail-nav').getBoundingClientRect().top - body.getBoundingClientRect().top;
}

function findSelectedTrigger(list, fromHistory) {
    if (fromHistory) {
        const history = [...list.querySelectorAll('.is-selected [data-equipment-history]')].find(element => element.getClientRects().length);
        if (history) return history;
    }
    return [...list.querySelectorAll('tbody tr.is-selected .inv-open, tbody tr.is-selected .inv-menu-button, .inventory-workbench__cards li.is-selected [data-equipment-id]')]
        .find(element => element.getClientRects().length);
}

export function closeDetail(panel, list) {
    if (!detailState || detailState.panel !== panel) return;
    window.visualViewport?.removeEventListener('resize', detailState.updateViewport);
    panel.removeEventListener('keydown', detailState.onKeyDown);
    panel.removeEventListener('cancel', detailState.onCancel);
    panel.removeEventListener('click', detailState.onClick);
    if (panel.open) panel.close();
    document.body.style.overflow = detailState.previousOverflow ?? '';
    // The visible "open" control of the same equipment; in the prioritized table only its menu button is shown.
    const id = detailState.equipmentId;
    const visible = element => element.getClientRects().length;
    const currentTrigger = (detailState.fromHistory ? [...list.querySelectorAll('[data-equipment-history]')].find(element => element.dataset.equipmentHistory === id && visible(element)) : null)
        ?? [...list.querySelectorAll('[data-equipment-id]')].find(element => element.dataset.equipmentId === id && visible(element))
        ?? [...list.querySelectorAll('[data-equipment-menu]')].find(element => element.dataset.equipmentMenu === id && visible(element));
    const previousFocus = currentTrigger || detailState.previousFocus;
    detailState = undefined;
    // At once and without scrolling: the list stays exactly where it was, even if the next card is tapped right away.
    if (previousFocus?.isConnected && previousFocus.getClientRects().length) previousFocus.focus?.({ preventScroll: true });
}

export function confirmDiscard(message) {
    return window.confirm(message || 'Hay cambios sin guardar. ¿Desea cerrar el formulario y descartarlos?');
}

export function focusTab(index) {
    const body = document.querySelector('dialog.technical-preview[open] .technical-preview__body--form');
    if (body) body.scrollTop = 0;
    const tab = document.getElementById(`form-tab-${index}`);
    if (tab?.getClientRects().length) tab.focus();
}

export function focusError(dialog) {
    dialog?.querySelector('[role="alert"]')?.focus({ preventScroll: false });
}

export function focusCode(dialog) {
    dialog?.querySelector('#asset-code-mode, #asset-code, #technical-category')?.focus({ preventScroll: false });
}

export function readLegacyColumns(key) {
    try {
        const result = JSON.parse(localStorage.getItem(key));
        return Array.isArray(result) && result.every(v => typeof v === 'string') ? result : null;
    } catch { return null; }
}

// Move the actual header inside the horizontal scrollport. It keeps the table's
// column widths and scrollLeft, while the document owns vertical scrolling.
export function observeFilters(element, callback) {
    if (!element || element._inventoryObserver) return;
    const list = element.closest('.inventory-workbench').querySelector('.inv-list');
    const bar = document.querySelector('.topbar');
    const columns = list.querySelector('#inventory-columns');
    const trigger = list.querySelector('.inv-columns');
    // The columns panel is a side sheet fixed to the right edge (CSS); it only starts at the top of its list.
    function opened(event) {
        const body = columns.querySelector('.inv-columns-body');
        if (event.newState === 'open' && body) body.scrollTop = 0;
        // Safari does not focus a clicked button, so closing would leave focus nowhere: return it to «Columnas».
        const active = document.activeElement;
        if (event.newState === 'closed' && (!active || active === document.body || active.id === 'main-content' || columns.contains(active)))
            trigger.focus({ preventScroll: true });
    }
    columns.addEventListener('toggle', opened);
    let previous, frame;
    function update() {
        frame = null;
        const table = list.querySelector('.inv-table');
        if (!table || !table.offsetWidth) return;
        const box = table.getBoundingClientRect();
        const offset = (bar?.getBoundingClientRect().bottom ?? 0) - box.top;
        const limit = box.height - table.tHead.getBoundingClientRect().height;
        table.tHead.style.setProperty('--header-offset', Math.max(0,Math.min(offset,limit)) + 'px');
    }
    const schedule = () => { if (!frame) frame = requestAnimationFrame(update); };
    const observer = new ResizeObserver(() => {
        // Leaving the page removes the list first: its width is then 0 and the component no longer answers.
        if (!list.isConnected) return;
        const width = list.clientWidth / (parseFloat(getComputedStyle(document.documentElement).fontSize) || 16);
        const view = width < 40 ? 'cards' : width < 62 ? 'tablet' : 'desktop';
        if (view !== previous) {
            previous = view;
            callback.invokeMethodAsync('SetInventoryView', view);
        }
        schedule();
    });
    observer.observe(list);
    observer.observe(trigger);
    window.addEventListener('resize', schedule);
    observer.observe(element);
    if (bar) observer.observe(bar);
    window.addEventListener('scroll', schedule, {passive:true});
    element._inventoryObserver = () => {
        observer.disconnect();
        columns.removeEventListener('toggle', opened);
        window.removeEventListener('resize', schedule);
        window.removeEventListener('scroll', schedule);
        cancelAnimationFrame(frame);
    };
}

export function unobserveFilters(element) {
    element?._inventoryObserver?.();
    if (element) delete element._inventoryObserver;
}
