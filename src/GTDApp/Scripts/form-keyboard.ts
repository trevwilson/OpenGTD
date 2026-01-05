/**
 * Shared keyboard handler for forms and modals.
 * Provides global keyboard shortcuts with configurable key mappings.
 */

import { DotNet } from './types.js';

class FormKeyboardHandler {
    private dotNetRef: DotNet.DotNetObject | null = null;
    private isRegistered = false;
    private boundHandleKeyDown: (e: KeyboardEvent) => void;
    private shortcuts: Set<string> = new Set();
    private instanceId: string | null = null;

    constructor() {
        this.boundHandleKeyDown = this.handleKeyDown.bind(this);
    }

    /**
     * Registers the keyboard handler with a Blazor component reference.
     * @param dotNetRef - Reference to the Blazor component
     * @param shortcuts - Array of single-key shortcuts to handle (e.g., ['a', 'c', 'p'])
     * @param instanceId - Unique identifier for this registration (for debugging)
     */
    register(dotNetRef: DotNet.DotNetObject, shortcuts: string[] = [], instanceId = 'unknown'): void {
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
    unregister(): void {
        console.log(`[FormKeyboard] Unregistering handler for ${this.instanceId}`);

        document.removeEventListener('keydown', this.boundHandleKeyDown);
        this.dotNetRef = null;
        this.shortcuts.clear();
        this.isRegistered = false;
        this.instanceId = null;
    }

    /**
     * Handles keydown events and forwards relevant ones to Blazor.
     */
    private handleKeyDown(e: KeyboardEvent): void {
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
        const isInputFocused = activeElement instanceof HTMLElement && (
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
                const inputElement = activeElement as HTMLInputElement;
                this.invokeBlazor('HandleInputEnter', inputElement.id || '', inputElement.value || '');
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
     */
    private invokeBlazor(methodName: string, ...args: unknown[]): void {
        if (!this.dotNetRef) {
            console.warn('[FormKeyboard] No dotNetRef available');
            return;
        }

        try {
            this.dotNetRef.invokeMethodAsync<void>(methodName, ...args)
                .catch((err: Error) => {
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
     */
    focusElement(elementId: string): void {
        const element = document.getElementById(elementId);
        if (element) {
            element.focus();
            // Select text in inputs
            if (element instanceof HTMLInputElement && element.type === 'text') {
                element.select();
            }
        }
    }

    /**
     * Blurs (unfocuses) the currently active element.
     */
    blurActiveElement(): void {
        const activeElement = document.activeElement;
        if (activeElement instanceof HTMLElement && activeElement !== document.body) {
            activeElement.blur();
        }
    }
}

// Initialize global namespace and handler
window.GTD = window.GTD || {} as Window['GTD'];
window.GTD.formKeyboard = new FormKeyboardHandler();

console.log('[FormKeyboard] Script loaded');
