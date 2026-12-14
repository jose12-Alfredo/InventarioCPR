export function focus(id) {
    const element = document.getElementById(id);
    if (element) { element.scrollIntoView({block: "center"}); element.focus({preventScroll: true}); }
}
export function confirmDiscard() { return window.confirm("Hay cambios sin guardar. ¿Quiere descartarlos?"); }
export function rememberEditorFocus(dialog, opener) { dialog.pendingReturnFocus = opener || document.activeElement; }
export function showEditor(dialog) {
    // Razor does not support :preventDefault for oncancel. Emitting that
    // directive literally is rejected by strict DOM implementations (iOS).
    // Cancel the native close synchronously; the .NET handler decides whether
    // to close after the unsaved-change confirmation has completed.
    if (!dialog.dataset.cancelGuardBound) {
        dialog.addEventListener("cancel", event => event.preventDefault());
        dialog.dataset.cancelGuardBound = "true";
    }
    if (!dialog.open) { dialog.returnFocus = dialog.pendingReturnFocus || document.activeElement; dialog.pendingReturnFocus = null; dialog.showModal(); }
    dialog.querySelector("input:not([readonly]):not([type=hidden]),select:not([disabled])")?.focus();
}
export function closeEditor(dialog) { if (dialog.open) dialog.close(); dialog.returnFocus?.focus(); }
if (!window.cprOptionKeyboard) {
    window.cprOptionKeyboard = true;
    document.addEventListener("keydown", event => {
        if (event.key === "Enter" && event.target.matches("[data-option-label]")) {
            event.preventDefault();
            event.target.closest("fieldset").querySelector("[data-add-option]")?.click();
        }
    });
}
// Scrolls a list (not the page) so its selected item is visible, e.g. the category tree.
export function reveal(list) {
    const item = list?.querySelector('[aria-pressed="true"]');
    if (!item) return;
    const box = list.getBoundingClientRect(), row = item.getBoundingClientRect();
    if (row.top < box.top) list.scrollTop -= box.top - row.top + 8;
    else if (row.bottom > box.bottom) list.scrollTop += row.bottom - box.bottom + 8;
}
