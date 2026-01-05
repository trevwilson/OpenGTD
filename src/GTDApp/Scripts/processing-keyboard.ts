/**
 * Processing page keyboard handler.
 * Uses Alt+key modifier system for zero ambiguity between commands and typing.
 *
 * Keyboard model:
 * - Alt+1-6: Select destination (Action, Project, Delegate, Reference, Someday, Trash)
 * - Alt+letter: Open field dropdown or focus text input
 * - Alt+Enter: Confirm processing
 * - Escape: Close dropdown / blur input / close help
 * - Plain typing: Goes to focused input, or does nothing if no input focused
 * - ?: Toggle help (no modifier needed, only when not in input)
 */

import { DotNet } from './types.js';

class ProcessingKeyboard {
    private dotNetRef: DotNet.DotNetObject | null = null;
    private isRegistered = false;
    private boundHandleKeyDown: (e: KeyboardEvent) => void;

    constructor() {
        this.boundHandleKeyDown = this.handleKeyDown.bind(this);
    }

    /**
     * Registers the keyboard handler with a Blazor component reference.
     */
    register(dotNetRef: DotNet.DotNetObject): void {
        console.log('[ProcessingKeyboard] Registering Alt+key keyboard handler');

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
    unregister(): void {
        console.log('[ProcessingKeyboard] Unregistering keyboard handler');

        document.removeEventListener('keydown', this.boundHandleKeyDown);
        this.dotNetRef = null;
        this.isRegistered = false;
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
     * Checks if focus is in a rich select dropdown search input.
     */
    private isInRichSelectSearch(): boolean {
        const activeElement = document.activeElement;
        return activeElement?.classList?.contains('ir-rich-select-search-input') ?? false;
    }

    /**
     * Handles keydown events and forwards relevant ones to Blazor.
     */
    private handleKeyDown(e: KeyboardEvent): void {
        if (!this.dotNetRef) {
            return;
        }

        const key = e.key;
        const keyLower = key.toLowerCase();

        // === ESCAPE: Always handle (close dropdown/modal, blur input) ===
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

        // === ALT+KEY COMMANDS ===
        if (e.altKey && !e.ctrlKey && !e.metaKey) {
            // Alt+Enter: Confirm processing
            if (key === 'Enter') {
                e.preventDefault();
                this.invokeBlazor('HandleKeyPress', 'Alt+Enter', false, e.shiftKey, true);
                return;
            }

            // Alt+1-6: Destinations
            if (['1', '2', '3', '4', '5', '6'].includes(key)) {
                e.preventDefault();
                this.invokeBlazor('HandleKeyPress', `Alt+${key}`, false, e.shiftKey, true);
                return;
            }

            // Alt+letter: Field navigation
            // H=Headline, D=Description, C=Context, P=Project, T=Time, E=Energy,
            // N=NextAction, I=prIority, U=dUe, S=Start, L=deadLine, W=What(outcome), F=First action
            const fieldKeys = ['h', 'd', 'c', 'p', 't', 'e', 'n', 'i', 'u', 's', 'l', 'w', 'f'];
            if (fieldKeys.includes(keyLower)) {
                e.preventDefault();
                this.invokeBlazor('HandleKeyPress', `Alt+${keyLower.toUpperCase()}`, false, e.shiftKey, true);
                return;
            }

            // Alt+Z: Undo (future feature)
            if (keyLower === 'z') {
                e.preventDefault();
                this.invokeBlazor('HandleKeyPress', 'Alt+Z', false, e.shiftKey, true);
                return;
            }
        }

        // === ARROW KEYS: For dropdown navigation (only when in rich select) ===
        if (key === 'ArrowUp' || key === 'ArrowDown') {
            if (this.isInRichSelectSearch()) {
                // Let the dropdown handle this - forward to Blazor
                // Don't prevent default here, the component will handle it
                return;
            }
        }

        // === ENTER in text inputs ===
        if (key === 'Enter' && this.isInTextInput() && !e.altKey) {
            // In single-line inputs, Enter might blur. In textarea, it adds newline.
            // Let default behavior handle this
            return;
        }

        // All other keys: do nothing special, let them go to focused elements naturally
    }

    /**
     * Invokes a method on the Blazor component.
     */
    private invokeBlazor(methodName: string, ...args: unknown[]): void {
        if (!this.dotNetRef) {
            console.warn('[ProcessingKeyboard] No dotNetRef available');
            return;
        }

        try {
            this.dotNetRef.invokeMethodAsync<void>(methodName, ...args)
                .catch((err: Error) => {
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
window.GTD.processingKeyboard = new ProcessingKeyboard();

console.log('[ProcessingKeyboard] Alt+key script loaded');
