/**
 * Dropdown positioning utilities.
 * Determines whether dropdowns should open above or below their trigger.
 */
const DropdownPosition = {
    /**
     * Determines if a dropdown panel should flip to open above its trigger.
     * @param triggerElement - The trigger element (button, input, etc.)
     * @param panelHeight - Estimated height of the dropdown panel in pixels
     * @returns True if panel should open above, false for below
     */
    shouldFlipUp(triggerElement, panelHeight) {
        if (!triggerElement)
            return false;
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
    getPositionInfo(triggerElement) {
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
export {};
//# sourceMappingURL=dropdown-position.js.map