/**
 * Dropdown positioning utilities.
 * Determines whether dropdowns should open above or below their trigger.
 */

export interface PositionInfo {
    shouldFlipUp: boolean;
    spaceAbove: number;
    spaceBelow: number;
}

interface DropdownPositionUtils {
    shouldFlipUp: (triggerElement: Element | null, panelHeight: number) => boolean;
    getPositionInfo: (triggerElement: Element | null) => PositionInfo;
}

declare global {
    interface Window {
        DropdownPosition: DropdownPositionUtils;
    }
}

const DropdownPosition: DropdownPositionUtils = {
    /**
     * Determines if a dropdown panel should flip to open above its trigger.
     * @param triggerElement - The trigger element (button, input, etc.)
     * @param panelHeight - Estimated height of the dropdown panel in pixels
     * @returns True if panel should open above, false for below
     */
    shouldFlipUp(triggerElement: Element | null, panelHeight: number): boolean {
        if (!triggerElement) return false;

        const rect = triggerElement.getBoundingClientRect();
        const viewportHeight = window.innerHeight;
        const spaceBelow = viewportHeight - rect.bottom;
        const spaceAbove = rect.top;

        // Flip up if not enough space below but enough above
        // Add a small buffer (20px) to avoid edge cases
        return spaceBelow < panelHeight + 20 && spaceAbove > panelHeight + 20;
    },

    /**
     * Gets the position info for a dropdown relative to its trigger.
     * @param triggerElement - The trigger element
     * @returns Position info with space measurements
     */
    getPositionInfo(triggerElement: Element | null): PositionInfo {
        if (!triggerElement) {
            return { shouldFlipUp: false, spaceAbove: 0, spaceBelow: 0 };
        }

        const rect = triggerElement.getBoundingClientRect();
        const viewportHeight = window.innerHeight;

        return {
            shouldFlipUp: false, // Will be calculated by caller with panel height
            spaceAbove: rect.top,
            spaceBelow: viewportHeight - rect.bottom
        };
    }
};

window.DropdownPosition = DropdownPosition;
