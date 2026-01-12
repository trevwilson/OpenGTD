/**
 * Input for calculating project status flags based on action item counts.
 */
export interface ProjectActionCounts {
  actionItemCount: number
  completedActionItemCount: number
  nextActionCount: number
  activeActionCount: number
  waitingActionCount: number
}

/**
 * Calculated status flags for a project.
 */
export interface ProjectStatusFlags {
  /** True if project has active actions but none are marked as next actions */
  hasNoNextActions: boolean
  /** True if all action items are completed (or there are none) */
  hasNoIncompleteActions: boolean
  /** True if project has waiting actions but no active actions */
  hasOnlyWaitingActions: boolean
}

/**
 * Calculate project status flags from action item counts.
 *
 * These flags help identify projects that need attention during weekly review:
 * - hasNoNextActions: Active project with no clear next step
 * - hasNoIncompleteActions: Project may be ready to close
 * - hasOnlyWaitingActions: Project is blocked, waiting on others
 */
export function calculateProjectStatusFlags(counts: ProjectActionCounts): ProjectStatusFlags {
  return {
    hasNoNextActions: counts.nextActionCount === 0 && counts.activeActionCount > 0,
    hasNoIncompleteActions: counts.actionItemCount === counts.completedActionItemCount,
    hasOnlyWaitingActions: counts.waitingActionCount > 0 && counts.activeActionCount === 0,
  }
}
