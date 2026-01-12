import { describe, it, expect } from 'vitest'
import { calculateProjectStatusFlags } from './projectUtils'
import type { ProjectActionCounts } from './projectUtils'

describe('calculateProjectStatusFlags', () => {
  describe('hasNoNextActions', () => {
    it('returns true when project has active actions but no next actions', () => {
      const counts: ProjectActionCounts = {
        actionItemCount: 5,
        completedActionItemCount: 0,
        nextActionCount: 0,
        activeActionCount: 5,
        waitingActionCount: 0,
      }
      expect(calculateProjectStatusFlags(counts).hasNoNextActions).toBe(true)
    })

    it('returns false when project has next actions', () => {
      const counts: ProjectActionCounts = {
        actionItemCount: 5,
        completedActionItemCount: 0,
        nextActionCount: 2,
        activeActionCount: 5,
        waitingActionCount: 0,
      }
      expect(calculateProjectStatusFlags(counts).hasNoNextActions).toBe(false)
    })

    it('returns false when project has no active actions', () => {
      const counts: ProjectActionCounts = {
        actionItemCount: 5,
        completedActionItemCount: 5,
        nextActionCount: 0,
        activeActionCount: 0,
        waitingActionCount: 0,
      }
      expect(calculateProjectStatusFlags(counts).hasNoNextActions).toBe(false)
    })

    it('returns false for empty project', () => {
      const counts: ProjectActionCounts = {
        actionItemCount: 0,
        completedActionItemCount: 0,
        nextActionCount: 0,
        activeActionCount: 0,
        waitingActionCount: 0,
      }
      expect(calculateProjectStatusFlags(counts).hasNoNextActions).toBe(false)
    })

    it('returns true when only one active action with no next action', () => {
      const counts: ProjectActionCounts = {
        actionItemCount: 1,
        completedActionItemCount: 0,
        nextActionCount: 0,
        activeActionCount: 1,
        waitingActionCount: 0,
      }
      expect(calculateProjectStatusFlags(counts).hasNoNextActions).toBe(true)
    })
  })

  describe('hasNoIncompleteActions', () => {
    it('returns true when all actions are completed', () => {
      const counts: ProjectActionCounts = {
        actionItemCount: 10,
        completedActionItemCount: 10,
        nextActionCount: 0,
        activeActionCount: 0,
        waitingActionCount: 0,
      }
      expect(calculateProjectStatusFlags(counts).hasNoIncompleteActions).toBe(true)
    })

    it('returns false when some actions are incomplete', () => {
      const counts: ProjectActionCounts = {
        actionItemCount: 10,
        completedActionItemCount: 9,
        nextActionCount: 0,
        activeActionCount: 1,
        waitingActionCount: 0,
      }
      expect(calculateProjectStatusFlags(counts).hasNoIncompleteActions).toBe(false)
    })

    it('returns true for empty project (0 actions)', () => {
      const counts: ProjectActionCounts = {
        actionItemCount: 0,
        completedActionItemCount: 0,
        nextActionCount: 0,
        activeActionCount: 0,
        waitingActionCount: 0,
      }
      expect(calculateProjectStatusFlags(counts).hasNoIncompleteActions).toBe(true)
    })

    it('returns false when no actions are completed', () => {
      const counts: ProjectActionCounts = {
        actionItemCount: 5,
        completedActionItemCount: 0,
        nextActionCount: 2,
        activeActionCount: 5,
        waitingActionCount: 0,
      }
      expect(calculateProjectStatusFlags(counts).hasNoIncompleteActions).toBe(false)
    })

    it('returns true when single action is completed', () => {
      const counts: ProjectActionCounts = {
        actionItemCount: 1,
        completedActionItemCount: 1,
        nextActionCount: 0,
        activeActionCount: 0,
        waitingActionCount: 0,
      }
      expect(calculateProjectStatusFlags(counts).hasNoIncompleteActions).toBe(true)
    })
  })

  describe('hasOnlyWaitingActions', () => {
    it('returns true when project has waiting actions but no active actions', () => {
      const counts: ProjectActionCounts = {
        actionItemCount: 3,
        completedActionItemCount: 0,
        nextActionCount: 0,
        activeActionCount: 0,
        waitingActionCount: 3,
      }
      expect(calculateProjectStatusFlags(counts).hasOnlyWaitingActions).toBe(true)
    })

    it('returns false when project has both waiting and active actions', () => {
      const counts: ProjectActionCounts = {
        actionItemCount: 5,
        completedActionItemCount: 0,
        nextActionCount: 1,
        activeActionCount: 2,
        waitingActionCount: 3,
      }
      expect(calculateProjectStatusFlags(counts).hasOnlyWaitingActions).toBe(false)
    })

    it('returns false when project has no waiting actions', () => {
      const counts: ProjectActionCounts = {
        actionItemCount: 5,
        completedActionItemCount: 0,
        nextActionCount: 2,
        activeActionCount: 5,
        waitingActionCount: 0,
      }
      expect(calculateProjectStatusFlags(counts).hasOnlyWaitingActions).toBe(false)
    })

    it('returns false for empty project', () => {
      const counts: ProjectActionCounts = {
        actionItemCount: 0,
        completedActionItemCount: 0,
        nextActionCount: 0,
        activeActionCount: 0,
        waitingActionCount: 0,
      }
      expect(calculateProjectStatusFlags(counts).hasOnlyWaitingActions).toBe(false)
    })

    it('returns true when single waiting action with no active actions', () => {
      const counts: ProjectActionCounts = {
        actionItemCount: 1,
        completedActionItemCount: 0,
        nextActionCount: 0,
        activeActionCount: 0,
        waitingActionCount: 1,
      }
      expect(calculateProjectStatusFlags(counts).hasOnlyWaitingActions).toBe(true)
    })
  })

  describe('combined scenarios', () => {
    it('handles project with mixed action states', () => {
      const counts: ProjectActionCounts = {
        actionItemCount: 10,
        completedActionItemCount: 3,
        nextActionCount: 2,
        activeActionCount: 4,
        waitingActionCount: 3,
      }
      const flags = calculateProjectStatusFlags(counts)
      expect(flags.hasNoNextActions).toBe(false) // has 2 next actions
      expect(flags.hasNoIncompleteActions).toBe(false) // 7 incomplete
      expect(flags.hasOnlyWaitingActions).toBe(false) // has 4 active actions
    })

    it('handles fully completed project', () => {
      const counts: ProjectActionCounts = {
        actionItemCount: 20,
        completedActionItemCount: 20,
        nextActionCount: 0,
        activeActionCount: 0,
        waitingActionCount: 0,
      }
      const flags = calculateProjectStatusFlags(counts)
      expect(flags.hasNoNextActions).toBe(false) // no active actions to mark
      expect(flags.hasNoIncompleteActions).toBe(true) // all completed
      expect(flags.hasOnlyWaitingActions).toBe(false) // no waiting actions
    })

    it('handles stalled project (active actions, no next actions, waiting)', () => {
      const counts: ProjectActionCounts = {
        actionItemCount: 8,
        completedActionItemCount: 2,
        nextActionCount: 0,
        activeActionCount: 3,
        waitingActionCount: 3,
      }
      const flags = calculateProjectStatusFlags(counts)
      expect(flags.hasNoNextActions).toBe(true) // needs attention
      expect(flags.hasNoIncompleteActions).toBe(false)
      expect(flags.hasOnlyWaitingActions).toBe(false) // has active actions too
    })

    it('handles blocked project (only waiting actions)', () => {
      const counts: ProjectActionCounts = {
        actionItemCount: 5,
        completedActionItemCount: 0,
        nextActionCount: 0,
        activeActionCount: 0,
        waitingActionCount: 5,
      }
      const flags = calculateProjectStatusFlags(counts)
      expect(flags.hasNoNextActions).toBe(false) // no active actions
      expect(flags.hasNoIncompleteActions).toBe(false) // 5 incomplete
      expect(flags.hasOnlyWaitingActions).toBe(true) // blocked on others
    })
  })
})
