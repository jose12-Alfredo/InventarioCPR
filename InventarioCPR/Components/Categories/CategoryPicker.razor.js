// Keyboard enhancement for CategoryPicker. Everything else is native: the popover opens and closes
// itself, Escape and outside clicks close it and focus returns to the button. Installed once per page.
const visibleItems = panel => [...panel.querySelectorAll('[data-cp-item]')]
    .filter(item => !item.disabled && item.getClientRects().length);

// The native popover focuses an autofocus element as it opens. Decide before it opens: keyboard and mouse
// go straight to the search; on touch screens the on-screen keyboard only opens when the person asks.
function prepareFocus(trigger, typing) {
    const search = document.getElementById(trigger.getAttribute('popovertarget'))?.querySelector('.category-picker__search-input');
    if (search) search.autofocus = typing;
}

function onPointerdown(event) {
    const trigger = event.target instanceof Element ? event.target.closest('[data-category-picker]') : null;
    if (trigger) prepareFocus(trigger, event.pointerType !== 'touch');
}

function onKeydown(event) {
    const target = event.target;
    if (!(target instanceof HTMLElement)) return;
    if (target.matches('[data-category-picker]')) {
        if (!['Enter', ' ', 'ArrowDown'].includes(event.key) || target.disabled) return;
        prepareFocus(target, true);
        if (event.key !== 'ArrowDown') return;
        event.preventDefault();
        const panel = document.getElementById(target.getAttribute('popovertarget'));
        if (panel && !panel.matches(':popover-open')) panel.showPopover();
        return;
    }
    const panel = target.closest('.category-picker__panel');
    if (!panel) return;
    const inSearch = target.matches('.category-picker__search-input');
    const items = visibleItems(panel);
    const index = items.indexOf(target);
    const group = target.closest('[data-cp-group]');
    const toggle = group?.querySelector('[data-cp-toggle]');
    const expanded = toggle?.getAttribute('aria-expanded') === 'true';
    switch (event.key) {
        case 'Enter':
            // Never choose on Enter from the search: the person picks the category explicitly.
            if (inSearch) { event.preventDefault(); items[0]?.focus(); }
            break;
        case 'ArrowDown':
            event.preventDefault();
            (inSearch ? items[0] : items[Math.min(index + 1, items.length - 1)])?.focus();
            break;
        case 'ArrowUp':
            event.preventDefault();
            if (index <= 0) panel.querySelector('.category-picker__search-input')?.focus();
            else items[index - 1].focus();
            break;
        case 'Home':
        case 'End':
            if (inSearch) return;
            event.preventDefault();
            (event.key === 'Home' ? items[0] : items.at(-1))?.focus();
            break;
        case 'ArrowRight':
            if (inSearch || !group || !target.hasAttribute('data-cp-head')) return;
            event.preventDefault();
            if (!expanded) toggle.click();
            else group.querySelector('.category-picker__sublist [data-cp-item]')?.focus();
            break;
        case 'ArrowLeft':
            if (inSearch || !group) return;
            event.preventDefault();
            if (!target.hasAttribute('data-cp-head')) group.querySelector('[data-cp-head]')?.focus();
            else if (expanded) toggle.click();
            break;
    }
}

// WebKit 26 also cancels the registration dialog when Escape closes a popover inside it, which asks to
// discard the form. Close only the panel and keep the form open.
function onEscape(event) {
    if (event.key !== 'Escape' || !(event.target instanceof Element)) return;
    const trigger = event.target.closest('[data-category-picker]');
    const panel = event.target.closest('.category-picker__panel') ?? (trigger && document.getElementById(trigger.getAttribute('popovertarget')));
    if (!panel?.matches(':popover-open')) return;
    event.preventDefault();
    event.stopPropagation();
    panel.hidePopover();
}

// Not every engine returns focus to the button when the panel closes; never leave it on the page body.
// WebKit 26 places the panel above the field but does not limit its height to the room there, so its top
// can leave the screen. When the open panel does not fit, limit it to the space it really has.
function fitPanel(panel) {
    panel.style.maxHeight = '';
    const gap = 8, view = document.documentElement.clientHeight, box = panel.getBoundingClientRect();
    if (box.top >= gap - 1 && box.bottom <= view - gap + 1) return;
    const field = panel.closest('.category-picker')?.getBoundingClientRect();
    const above = field && box.bottom <= field.top + 1;
    const room = above ? field.top - gap - 6 : view - gap - Math.max(box.top, gap);
    panel.style.maxHeight = `${Math.max(160, Math.floor(room))}px`;
}

function onToggle(event) {
    const panel = event.target;
    if (!(panel instanceof HTMLElement) || !panel.classList.contains('category-picker__panel')) return;
    if (event.newState === 'open') { requestAnimationFrame(() => fitPanel(panel)); return; }
    panel.style.maxHeight = '';
    const active = document.activeElement;
    // A click on another control outside keeps its focus; otherwise focus goes back to the picker.
    if (active && !panel.contains(active) && active.matches('input, select, textarea, button, a[href], summary')) return;
    panel.closest('.category-picker')?.querySelector('.category-picker__trigger')?.focus({ preventScroll: true });
}

// After expanding a main category at the end of the list, bring its subcategories into view once the
// server has drawn them (they appear a moment later).
function revealSubcategories(toggle) {
    const list = document.getElementById(toggle.getAttribute('aria-controls'));
    let tries = 0;
    const reveal = () => {
        if (list && !list.hidden) { list.closest('[data-cp-group]')?.scrollIntoView({ block: 'nearest' }); return; }
        if (++tries < 40) requestAnimationFrame(reveal);
    };
    requestAnimationFrame(reveal);
}

function onClick(event) {
    if (!(event.target instanceof Element)) return;
    // Clearing removes the clear button: keep focus on the picker instead of losing it.
    const clear = event.target.closest('.category-picker__clear');
    clear?.closest('.category-picker')?.querySelector('.category-picker__trigger')?.focus();
    const toggle = event.target.closest('.category-picker__panel [data-cp-toggle]');
    if (toggle?.getAttribute('aria-expanded') === 'false') revealSubcategories(toggle);
}

if (!window.cprCategoryPicker) {
    window.cprCategoryPicker = true;
    document.addEventListener('pointerdown', onPointerdown, true);
    document.addEventListener('keydown', onEscape, true);
    document.addEventListener('toggle', onToggle, true);
    document.addEventListener('keydown', onKeydown);
    document.addEventListener('click', onClick);
}
