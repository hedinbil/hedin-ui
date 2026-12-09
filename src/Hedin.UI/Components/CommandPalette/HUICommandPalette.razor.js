// Command palette helpers for HUICommandPalette and HUICommandPaletteButton.
// One document-level Ctrl K / Cmd K listener is shared by every palette button; the first button that registers owns it.

let hotkeyOwner = null; // { id, dotnet }
let nextId = 1;
let lastFocus = null;

function isHotkey(e) {
    return (e.ctrlKey || e.metaKey) && !e.altKey && !e.shiftKey && (e.key === 'k' || e.key === 'K');
}

function onDocumentKeyDown(e) {
    if (!hotkeyOwner || !isHotkey(e)) return;
    // Suppress the browser's own Ctrl K (address-bar search).
    e.preventDefault();
    e.stopPropagation();
    rememberFocus();
    hotkeyOwner.dotnet.invokeMethodAsync('OpenFromHotkey').catch(() => { });
}

/** Registers the Ctrl K / Cmd K listener. Returns an id to pass to unregisterHotkey, or 0 when another palette owns it. */
export function registerHotkey(dotnet) {
    if (hotkeyOwner) return 0;
    hotkeyOwner = { id: nextId++, dotnet };
    document.addEventListener('keydown', onDocumentKeyDown, true);
    return hotkeyOwner.id;
}

export function unregisterHotkey(id) {
    if (!hotkeyOwner || hotkeyOwner.id !== id) return;
    document.removeEventListener('keydown', onDocumentKeyDown, true);
    hotkeyOwner = null;
}

/** True on Apple platforms, where the shortcut hint should read ⌘K. */
export function isMac() {
    const platform = navigator.userAgentData?.platform || navigator.platform || '';
    return /mac|iphone|ipad|ipod/i.test(platform);
}

/** Remembers the focused element, so focus can go back to it when the palette closes. */
export function rememberFocus() {
    const active = document.activeElement;
    if (active && active !== document.body && !active.closest('.hui-command-palette')) {
        lastFocus = active;
    }
}

export function restoreFocus() {
    const el = lastFocus;
    lastFocus = null;
    if (!el || typeof el.focus !== 'function') return;

    // The dialog is removed after its result completes, which can drop focus to <body>. Apply again once it is gone,
    // unless the user has already moved focus somewhere else.
    const apply = () => {
        const active = document.activeElement;
        if (el.isConnected && (!active || active === document.body || active.closest('.hui-command-palette'))) {
            el.focus();
        }
    };
    apply();
    requestAnimationFrame(() => setTimeout(apply, 0));
}

/**
 * Stops ↑, ↓ and Enter from moving the caret or submitting, so the component can use them for the result list.
 * Tab is kept from moving focus while a "Search …" row is selected (data-tab-scope), and Esc inside a scope
 * (data-scoped) leaves the scope instead of reaching the dialog, which would close it.
 * Blazor cannot prevent the default for some keys only. Returns a handle with dispose().
 */
export function attachInput(input, dotnet) {
    if (!input) return null;
    const handler = e => {
        if (e.key === 'ArrowUp' || e.key === 'ArrowDown' || e.key === 'Enter') {
            e.preventDefault();
        } else if (e.key === 'Tab' && !e.shiftKey && input.dataset.tabScope === 'true') {
            e.preventDefault();
        } else if (e.key === 'Escape' && input.dataset.scoped === 'true') {
            e.preventDefault();
            e.stopPropagation();
            dotnet?.invokeMethodAsync('ExitScopeFromKey').catch(() => { });
        }
    };
    input.addEventListener('keydown', handler);
    return {
        dispose: () => input.removeEventListener('keydown', handler)
    };
}

/** Sets the input's text and puts the caret at the end. */
export function setValue(input, value) {
    if (!input) return;
    input.value = value ?? '';
    const end = input.value.length;
    input.setSelectionRange?.(end, end);
}

export function scrollIntoView(id) {
    const el = id ? document.getElementById(id) : null;
    if (el) el.scrollIntoView({ block: 'nearest' });
}
