/**
 * Shared keyboard handler for forms and modals.
 * Uses Alt+key modifier system for zero ambiguity between commands and typing.
 * Matches the ProcessPage keyboard model for consistent UX.
 *
 * Keyboard model:
 * - Alt+letter: Field navigation (context, priority, energy, etc.)
 * - Alt+Enter: Confirm/save
 * - Escape: Close modal / blur input
 * - ?: Toggle help (when not in input)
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
     * @param shortcuts - Array of Alt+key shortcuts to handle (e.g., ['c', 'e', 'i'] for Alt+C, Alt+E, Alt+I)
     * @param instanceId - Unique identifier for this registration (for debugging)
     */
    register(dotNetRef: DotNet.DotNetObject, shortcuts: string[] = [], instanceId = 'unknown'): void {
        console.log(`[FormKeyboard] Registering Alt+key handler for ${instanceId}`);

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
     * Checks if the active element is a text input.
     */
    private isInTextInput(): boolean {
        const activeElement = document.activeElement;
        if (!activeElement) return false;
        return (
            activeElement.tagName === 'INPUT' ||
            activeElement.tagName === 'TEXTAREA' ||
            (activeElement instanceof HTMLElement && activeElement.isContentEditable)
        );
    }

    /**
     * Handles keydown events and forwards relevant ones to Blazor.
     * Uses Alt+key modifier system matching ProcessPage.
     */
    private handleKeyDown(e: KeyboardEvent): void {
        if (!this.dotNetRef) {
            return;
        }

        const key = e.key;
        const keyLower = key.toLowerCase();

        // === ESCAPE: Always handle (close modal, blur input) ===
        if (key === 'Escape') {
            e.preventDefault();
            this.invokeBlazor('HandleKeyPress', 'Escape', e.ctrlKey, e.shiftKey, e.altKey);
            return;
        }

        // === HELP: ? key when not in text input ===
        if (key === '?' && !this.isInTextInput()) {
            e.preventDefault();
            this.invokeBlazor('HandleKeyPress', '?', e.ctrlKey, e.shiftKey, e.altKey);
            return;
        }

        // === ALT+KEY COMMANDS (work even when in text inputs) ===
        if (e.altKey && !e.ctrlKey && !e.metaKey) {
            // Alt+Enter: Confirm/save
            if (key === 'Enter') {
                e.preventDefault();
                this.invokeBlazor('HandleKeyPress', 'Alt+Enter', false, e.shiftKey, true);
                return;
            }

            // Alt+letter: Field navigation
            if (this.shortcuts.has(keyLower)) {
                e.preventDefault();
                this.invokeBlazor('HandleKeyPress', `Alt+${keyLower.toUpperCase()}`, false, e.shiftKey, true);
                return;
            }
        }

        // All other keys: let them go to focused elements naturally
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
