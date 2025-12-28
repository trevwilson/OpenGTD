/**
 * Shared keyboard handler for forms and modals.
 * Provides global keyboard shortcuts with configurable key mappings.
 */

class FormKeyboardHandler {
    constructor() {
        /** @type {DotNetObjectReference|null} */
        this.dotNetRef = null;
        this.isRegistered = false;
        this.boundHandleKeyDown = this.handleKeyDown.bind(this);
        /** @type {Set<string>} */
        this.shortcuts = new Set();
        this.instanceId = null;
    }

    /**
     * Registers the keyboard handler with a Blazor component reference.
     * @param {DotNetObjectReference} dotNetRef - Reference to the Blazor component
     * @param {string[]} shortcuts - Array of single-key shortcuts to handle (e.g., ['a', 'c', 'p'])
     * @param {string} instanceId - Unique identifier for this registration (for debugging)
     */
    register(dotNetRef, shortcuts = [], instanceId = 'unknown') {
        console.log(`[FormKeyboard] Registering handler for ${instanceId}`);

        // Clean up any existing handler
        if (this.isRegistered) {
            this.unregister();
        }

        this.dotNetRef = dotNetRef;
        this.shortcuts = new Set(shortcuts.map(s => s.toLowerCase()));
        this.instanceId = instanceId;
        document.addEventListener('keydown', this.boundHandleKeyDown);
        this.isRegistered = true;
    }

    /**
     * Unregisters the keyboard handler and cleans up references.
     */
    unregister() {
        console.log(`[FormKeyboard] Unregistering handler for ${this.instanceId}`);

        document.removeEventListener('keydown', this.boundHandleKeyDown);
        this.dotNetRef = null;
        this.shortcuts.clear();
        this.isRegistered = false;
        this.instanceId = null;
    }

    /**
     * Handles keydown events and forwards relevant ones to Blazor.
     * @param {KeyboardEvent} e - The keyboard event
     */
    handleKeyDown(e) {
        if (!this.dotNetRef) {
            return;
        }

        // Always allow Escape to propagate (closes pickers/modals)
        if (e.key === 'Escape') {
            e.preventDefault();
            this.invokeBlazor('HandleKeyPress', e.key, e.ctrlKey, e.shiftKey, e.altKey);
            return;
        }

        // Check if focus is in an input element - if so, don't intercept most keys
        const activeElement = document.activeElement;
        const isInputFocused = activeElement && (
            activeElement.tagName === 'INPUT' ||
            activeElement.tagName === 'TEXTAREA' ||
            activeElement.tagName === 'SELECT' ||
            activeElement.isContentEditable
        );

        if (isInputFocused) {
            // Only intercept Enter in inputs for form submission handling
            if (e.key === 'Enter' && !e.shiftKey) {
                // Ctrl+Enter = submit form
                if (e.ctrlKey) {
                    e.preventDefault();
                    this.invokeBlazor('HandleKeyPress', 'Ctrl+Enter', true, false, false);
                    return;
                }
                // Let the component decide if it wants to handle plain Enter
                this.invokeBlazor('HandleInputEnter', activeElement.id || '', activeElement.value || '');
            }
            return;
        }

        const key = e.key.toLowerCase();

        // Ctrl+Enter for submit (when not in input)
        if (e.key === 'Enter' && e.ctrlKey) {
            e.preventDefault();
            this.invokeBlazor('HandleKeyPress', 'Ctrl+Enter', true, false, false);
            return;
        }

        // Single-key shortcuts (only if no modifiers except shift)
        if (this.shortcuts.has(key) && !e.ctrlKey && !e.altKey && !e.metaKey) {
            e.preventDefault();
            this.invokeBlazor('HandleKeyPress', e.key, e.ctrlKey, e.shiftKey, e.altKey);
            return;
        }

        // Enter key for confirmation
        if (e.key === 'Enter' && !e.shiftKey) {
            e.preventDefault();
            this.invokeBlazor('HandleKeyPress', e.key, e.ctrlKey, e.shiftKey, e.altKey);
            return;
        }

        // Tab navigation
        if (e.key === 'Tab') {
            // Let Blazor handle tab navigation for pickers
            this.invokeBlazor('HandleKeyPress', e.key, e.ctrlKey, e.shiftKey, e.altKey);
            // Don't prevent default - allow natural tab flow when not in picker
            return;
        }

        // Arrow keys for picker navigation
        if (e.key === 'ArrowUp' || e.key === 'ArrowDown') {
            // Let Blazor decide if it needs these
            this.invokeBlazor('HandleKeyPress', e.key, e.ctrlKey, e.shiftKey, e.altKey);
            return;
        }

        // Help key
        if (e.key === '?') {
            e.preventDefault();
            this.invokeBlazor('HandleKeyPress', e.key, e.ctrlKey, e.shiftKey, e.altKey);
            return;
        }
    }

    /**
     * Invokes a method on the Blazor component.
     * @param {string} methodName - The name of the method to invoke
     * @param {...any} args - Arguments to pass to the method
     */
    invokeBlazor(methodName, ...args) {
        if (!this.dotNetRef) {
            console.warn('[FormKeyboard] No dotNetRef available');
            return;
        }

        try {
            this.dotNetRef.invokeMethodAsync(methodName, ...args)
                .catch(err => {
                    // Silently ignore disposal errors (component unmounted)
                    if (!err.message?.includes('disposed')) {
                        console.error('[FormKeyboard] Error invoking Blazor:', err);
                    }
                });
        } catch (err) {
            console.error('[FormKeyboard] Exception invoking Blazor:', err);
        }
    }

    /**
     * Focuses an element by ID.
     * @param {string} elementId - The ID of the element to focus
     */
    focusElement(elementId) {
        const element = document.getElementById(elementId);
        if (element) {
            element.focus();
            // Select text in inputs
            if (element.tagName === 'INPUT' && element.type === 'text') {
                element.select();
            }
        }
    }

    /**
     * Blurs (unfocuses) the currently active element.
     */
    blurActiveElement() {
        if (document.activeElement && document.activeElement !== document.body) {
            document.activeElement.blur();
        }
    }
}

// Initialize global namespace and handler
window.GTD = window.GTD || {};
window.GTD.formKeyboard = new FormKeyboardHandler();

console.log('[FormKeyboard] Script loaded');
