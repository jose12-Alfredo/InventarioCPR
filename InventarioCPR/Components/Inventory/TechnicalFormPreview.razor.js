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

export function openDetail(panel, list, callback) {
    if (!panel || !list) return;
    if (detailState?.panel === panel && panel.open) return;
    if (detailState) closeDetail(detailState.panel, detailState.list);

    const selectedTrigger = findSelectedTrigger(list);
    detailState = {
        panel,
        list,
        callback,
        previousFocus: selectedTrigger || document.activeElement,
        equipmentId: selectedTrigger?.dataset.equipmentId ?? selectedTrigger?.dataset.equipmentMenu,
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

function findSelectedTrigger(list) {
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
    const currentTrigger = [...list.querySelectorAll('[data-equipment-id]')].find(element => element.dataset.equipmentId === id && visible(element))
        ?? [...list.querySelectorAll('[data-equipment-menu]')].find(element => element.dataset.equipmentMenu === id && visible(element));
    const previousFocus = currentTrigger || detailState.previousFocus;
    detailState = undefined;
    if (previousFocus?.isConnected && previousFocus.getClientRects().length) requestAnimationFrame(() => previousFocus.focus?.());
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
    // Native popovers otherwise default to the viewport center on short displays.
    function positionColumns() {
        const rect = trigger.getBoundingClientRect();
        const gap = 6, edge = 10;
        const top = Math.max(0, bar?.getBoundingClientRect().bottom ?? 0);
        const below = innerHeight - rect.bottom - gap - edge;
        const above = rect.top - top - gap - edge;
        if (rect.bottom <= top || rect.top >= innerHeight) {
            if (columns.matches(':popover-open')) columns.hidePopover();
            return;
        }
        // Use the full mobile panel if there isn't room for the heading and options.
        if (Math.max(above, below) < 180) {
            columns.removeAttribute('data-anchored');
            return;
        }
        columns.style.setProperty('--columns-right', (document.documentElement.clientWidth - rect.right) + 'px');
        columns.style.setProperty('--columns-top', below >= above ? (rect.bottom + gap) + 'px' : 'auto');
        columns.style.setProperty('--columns-bottom', below < above ? (innerHeight - rect.top + gap) + 'px' : 'auto');
        columns.style.setProperty('--columns-space', Math.max(above, below) + 'px');
        columns.toggleAttribute('data-anchored', true);
    }
    function opening(event) {
        if (event.newState === 'open') positionColumns();
    }
    function opened(event) {
        if (event.newState === 'open') columns.scrollTop = 0;
    }
    columns.addEventListener('beforetoggle', opening);
    columns.addEventListener('toggle', opened);
    let previous, frame;
    function update() {
        frame = null;
        if (columns.matches(':popover-open')) positionColumns();
        const table = list.querySelector('.inv-table');
        if (!table || !table.offsetWidth) return;
        const box = table.getBoundingClientRect();
        const offset = (bar?.getBoundingClientRect().bottom ?? 0) - box.top;
        const limit = box.height - table.tHead.getBoundingClientRect().height;
        table.tHead.style.setProperty('--header-offset', Math.max(0,Math.min(offset,limit)) + 'px');
    }
    const schedule = () => { if (!frame) frame = requestAnimationFrame(update); };
    const observer = new ResizeObserver(() => {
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
        columns.removeEventListener('beforetoggle', opening);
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
