/**
 * Processing page keyboard handler.
 * Provides global keyboard shortcuts for rapid inbox processing.
 */

class ProcessingKeyboard {
    constructor() {
        /** @type {DotNetObjectReference|null} */
        this.dotNetRef = null;
        this.isRegistered = false;
        this.boundHandleKeyDown = this.handleKeyDown.bind(this);
    }

    /**
     * Registers the keyboard handler with a Blazor component reference.
     * @param {DotNetObjectReference} dotNetRef - Reference to the Blazor component
     */
    register(dotNetRef) {
        console.log('[ProcessingKeyboard] Registering keyboard handler');

        // Clean up any existing handler
        if (this.isRegistered) {
            this.unregister();
        }

        this.dotNetRef = dotNetRef;
        document.addEventListener('keydown', this.boundHandleKeyDown);
        this.isRegistered = true;
    }

    /**
     * Unregisters the keyboard handler and cleans up references.
     */
    unregister() {
        console.log('[ProcessingKeyboard] Unregistering keyboard handler');

        document.removeEventListener('keydown', this.boundHandleKeyDown);
        this.dotNetRef = null;
        this.isRegistered = false;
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

        // Check if focus is in an input element - if so, don't intercept
        const activeElement = document.activeElement;
        const isInputFocused = activeElement && (
            activeElement.tagName === 'INPUT' ||
            activeElement.tagName === 'TEXTAREA' ||
            activeElement.tagName === 'SELECT' ||
            activeElement.isContentEditable
        );

        if (isInputFocused) {
            // Only intercept Enter in inputs for form submission handling
            if (e.key === 'Enter' && !e.ctrlKey && !e.shiftKey) {
                // Let the component decide if it wants to handle this
                this.invokeBlazor('HandleInputEnter', activeElement.id || '', activeElement.value || '');
            }
            return;
        }

        // Global shortcuts - prevent default browser behavior
        const key = e.key.toLowerCase();

        // Single-key shortcuts (destinations + action details)
        const singleKeyShortcuts = ['a', 'p', 'd', 'r', 's', 'x', 'c', 'o', 't', 'n', 'i', 'u', 'w', 'f', 'e', 'b', 'l', '?'];

        if (singleKeyShortcuts.includes(key) && !e.ctrlKey && !e.altKey && !e.metaKey) {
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

        // Ctrl+Z for undo (future feature)
        if (e.key === 'z' && e.ctrlKey && !e.shiftKey && !e.altKey) {
            e.preventDefault();
            this.invokeBlazor('HandleKeyPress', 'Ctrl+Z', true, false, false);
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
            console.warn('[ProcessingKeyboard] No dotNetRef available');
            return;
        }

        try {
            this.dotNetRef.invokeMethodAsync(methodName, ...args)
                .catch(err => {
                    // Silently ignore disposal errors (component unmounted)
                    if (!err.message?.includes('disposed')) {
                        console.error('[ProcessingKeyboard] Error invoking Blazor:', err);
                    }
                });
        } catch (err) {
            console.error('[ProcessingKeyboard] Exception invoking Blazor:', err);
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
window.GTD.processingKeyboard = new ProcessingKeyboard();

console.log('[ProcessingKeyboard] Script loaded');
