import { useState } from 'react'
import { useQuery, usePowerSync } from '@powersync/react'
import { defaultRowComparator } from '@/lib/powersync'
import type {
  RecurrencePattern,
  CreateRecurrencePattern,
  UpdateRecurrencePattern,
} from '@/types'
import { mapRecurrenceRowToPattern, type RecurrencePatternRow } from './recurrenceUtils'

/**
 * Hook to fetch all recurrence patterns.
 */
export function useRecurrencePatterns() {
  const query = `
    SELECT
      r.*,
      c.name as templateContextName,
      p.title as templateProjectTitle
    FROM RecurrencePatterns r
    LEFT JOIN Contexts c ON r.templateContextId = c.id
    LEFT JOIN Projects p ON r.templateProjectId = p.id
    ORDER BY r.isActive DESC, r.createdAt DESC
  `

  const { data, isLoading, error } = useQuery<RecurrencePatternRow>(query, [], {
    rowComparator: defaultRowComparator,
  })

  const patterns: RecurrencePattern[] = data.map(mapRecurrenceRowToPattern)

  return {
    patterns,
    isLoading,
    error,
  }
}

/**
 * Hook to fetch active recurrence patterns only.
 */
export function useActiveRecurrencePatterns() {
  const query = `
    SELECT
      r.*,
      c.name as templateContextName,
      p.title as templateProjectTitle
    FROM RecurrencePatterns r
    LEFT JOIN Contexts c ON r.templateContextId = c.id
    LEFT JOIN Projects p ON r.templateProjectId = p.id
    WHERE r.isActive = 1
    ORDER BY r.createdAt DESC
  `

  const { data, isLoading, error } = useQuery<RecurrencePatternRow>(query, [], {
    rowComparator: defaultRowComparator,
  })

  const patterns: RecurrencePattern[] = data.map(mapRecurrenceRowToPattern)

  return {
    patterns,
    isLoading,
    error,
  }
}

/**
 * Hook to fetch a single recurrence pattern by ID.
 */
export function useRecurrencePattern(id: string) {
  const query = `
    SELECT
      r.*,
      c.name as templateContextName,
      p.title as templateProjectTitle
    FROM RecurrencePatterns r
    LEFT JOIN Contexts c ON r.templateContextId = c.id
    LEFT JOIN Projects p ON r.templateProjectId = p.id
    WHERE r.id = ?
  `

  const { data, isLoading, error } = useQuery<RecurrencePatternRow>(query, [id], {
    rowComparator: defaultRowComparator,
  })

  const pattern: RecurrencePattern | null = data[0] ? mapRecurrenceRowToPattern(data[0]) : null

  return {
    pattern,
    isLoading,
    error,
  }
}

/**
 * Hook to fetch recurrence pattern for an action item.
 */
export function useActionRecurrencePattern(actionId: string) {
  const query = `
    SELECT
      r.*,
      c.name as templateContextName,
      p.title as templateProjectTitle
    FROM RecurrencePatterns r
    LEFT JOIN Contexts c ON r.templateContextId = c.id
    LEFT JOIN Projects p ON r.templateProjectId = p.id
    JOIN ActionItems a ON a.recurrencePatternId = r.id
    WHERE a.id = ?
  `

  const { data, isLoading, error } = useQuery<RecurrencePatternRow>(query, [actionId], {
    rowComparator: defaultRowComparator,
  })

  const pattern: RecurrencePattern | null = data[0] ? mapRecurrenceRowToPattern(data[0]) : null

  return {
    pattern,
    isLoading,
    error,
  }
}

/**
 * Hook to create a new recurrence pattern with its first action instance.
 */
export function useCreateRecurrencePattern() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (dto: CreateRecurrencePattern) => {
    setIsPending(true)
    try {
      const patternId = crypto.randomUUID()
      const actionId = crypto.randomUUID()
      const now = new Date().toISOString()
      const firstOccurrence = dto.firstOccurrenceDate ?? new Date().toISOString().split('T')[0]

      // Create both pattern and first action in a single atomic transaction
      await db.writeTransaction(async (tx) => {
        // Create the recurrence pattern
        await tx.execute(
          `INSERT INTO RecurrencePatterns (
            id, type, frequency, fixedInterval, daysOfWeek, dayOfMonth, weekOfMonth, monthOfYear,
            intervalValue, intervalUnit, startTime, endDate, maxOccurrences, occurrenceCount, isActive,
            templateTitle, templateDescription, templateContextId, templateProjectId,
            templatePriority, templateEnergyLevel, templateEstimatedMinutes, templateIsNextAction,
            currentActionItemId, createdAt
          ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)`,
          [
            patternId, dto.type, dto.frequency ?? null, dto.fixedInterval ?? 1,
            dto.daysOfWeek ?? null, dto.dayOfMonth ?? null, dto.weekOfMonth ?? null, dto.monthOfYear ?? null,
            dto.intervalValue ?? null, dto.intervalUnit ?? null, dto.startTime ?? null, dto.endDate ?? null,
            dto.maxOccurrences ?? null, 1, 1,
            dto.templateTitle, dto.templateDescription ?? null, dto.templateContextId ?? null, dto.templateProjectId ?? null,
            dto.templatePriority ?? 2, dto.templateEnergyLevel ?? null, dto.templateEstimatedMinutes ?? null,
            dto.templateIsNextAction ? 1 : 0, actionId, now
          ]
        )

        // Create the first action instance
        await tx.execute(
          `INSERT INTO ActionItems (
            id, title, description, status, priority, contextId, projectId,
            energyLevel, estimatedMinutes, startDate, isNextAction, recurrencePatternId, createdAt
          ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)`,
          [
            actionId, dto.templateTitle, dto.templateDescription ?? null, 0,
            dto.templatePriority ?? 2, dto.templateContextId ?? null, dto.templateProjectId ?? null,
            dto.templateEnergyLevel ?? null, dto.templateEstimatedMinutes ?? null,
            firstOccurrence, dto.templateIsNextAction ? 1 : 0, patternId, now
          ]
        )
      })

      return { id: patternId, actionId }
    } finally {
      setIsPending(false)
    }
  }

  return { mutate, mutateAsync: mutate, isPending }
}

/**
 * Hook to update an existing recurrence pattern.
 */
export function useUpdateRecurrencePattern() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (id: string, dto: UpdateRecurrencePattern) => {
    setIsPending(true)
    try {
      await db.execute(
        `UPDATE RecurrencePatterns SET
          type = ?,
          frequency = ?,
          fixedInterval = ?,
          daysOfWeek = ?,
          dayOfMonth = ?,
          weekOfMonth = ?,
          monthOfYear = ?,
          intervalValue = ?,
          intervalUnit = ?,
          startTime = ?,
          endDate = ?,
          maxOccurrences = ?,
          templateTitle = ?,
          templateDescription = ?,
          templateContextId = ?,
          templateProjectId = ?,
          templatePriority = ?,
          templateEnergyLevel = ?,
          templateEstimatedMinutes = ?,
          templateIsNextAction = ?
        WHERE id = ?`,
        [
          dto.type, dto.frequency ?? null, dto.fixedInterval ?? 1,
          dto.daysOfWeek ?? null, dto.dayOfMonth ?? null, dto.weekOfMonth ?? null, dto.monthOfYear ?? null,
          dto.intervalValue ?? null, dto.intervalUnit ?? null, dto.startTime ?? null, dto.endDate ?? null,
          dto.maxOccurrences ?? null,
          dto.templateTitle, dto.templateDescription ?? null, dto.templateContextId ?? null, dto.templateProjectId ?? null,
          dto.templatePriority ?? 2, dto.templateEnergyLevel ?? null, dto.templateEstimatedMinutes ?? null,
          dto.templateIsNextAction ? 1 : 0, id
        ]
      )
      return { id }
    } finally {
      setIsPending(false)
    }
  }

  return { mutate, mutateAsync: mutate, isPending }
}

/**
 * Hook to deactivate a recurrence pattern (stop future occurrences).
 */
export function useDeactivateRecurrencePattern() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (id: string) => {
    setIsPending(true)
    try {
      await db.execute(
        `UPDATE RecurrencePatterns SET isActive = 0 WHERE id = ?`,
        [id]
      )
    } finally {
      setIsPending(false)
    }
  }

  return { mutate, mutateAsync: mutate, isPending }
}

/**
 * Hook to reactivate a recurrence pattern.
 */
export function useReactivateRecurrencePattern() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (id: string) => {
    setIsPending(true)
    try {
      await db.execute(
        `UPDATE RecurrencePatterns SET isActive = 1 WHERE id = ?`,
        [id]
      )
    } finally {
      setIsPending(false)
    }
  }

  return { mutate, mutateAsync: mutate, isPending }
}

/**
 * Hook to make an existing action recurring by creating a pattern and linking it.
 */
export function useMakeActionRecurring() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (actionId: string, dto: CreateRecurrencePattern) => {
    setIsPending(true)
    try {
      const patternId = crypto.randomUUID()
      const now = new Date().toISOString()

      // Create pattern and link action atomically
      await db.writeTransaction(async (tx) => {
        // Create the recurrence pattern linked to the existing action
        await tx.execute(
          `INSERT INTO RecurrencePatterns (
            id, type, frequency, fixedInterval, daysOfWeek, dayOfMonth, weekOfMonth, monthOfYear,
            intervalValue, intervalUnit, startTime, endDate, maxOccurrences, occurrenceCount, isActive,
            templateTitle, templateDescription, templateContextId, templateProjectId,
            templatePriority, templateEnergyLevel, templateEstimatedMinutes, templateIsNextAction,
            currentActionItemId, createdAt
          ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)`,
          [
            patternId, dto.type, dto.frequency ?? null, dto.fixedInterval ?? 1,
            dto.daysOfWeek ?? null, dto.dayOfMonth ?? null, dto.weekOfMonth ?? null, dto.monthOfYear ?? null,
            dto.intervalValue ?? null, dto.intervalUnit ?? null, dto.startTime ?? null, dto.endDate ?? null,
            dto.maxOccurrences ?? null, 1, 1,
            dto.templateTitle, dto.templateDescription ?? null, dto.templateContextId ?? null, dto.templateProjectId ?? null,
            dto.templatePriority ?? 2, dto.templateEnergyLevel ?? null, dto.templateEstimatedMinutes ?? null,
            dto.templateIsNextAction ? 1 : 0, actionId, now
          ]
        )

        // Link the existing action to the pattern
        await tx.execute(
          `UPDATE ActionItems SET recurrencePatternId = ? WHERE id = ?`,
          [patternId, actionId]
        )
      })

      return { patternId }
    } finally {
      setIsPending(false)
    }
  }

  return { mutate, mutateAsync: mutate, isPending }
}

/**
 * Hook to remove recurrence from an action (unlink and deactivate pattern).
 */
export function useRemoveActionRecurrence() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (actionId: string, patternId: string) => {
    setIsPending(true)
    try {
      // Unlink action and deactivate pattern atomically
      await db.writeTransaction(async (tx) => {
        // Unlink the action from the pattern
        await tx.execute(
          `UPDATE ActionItems SET recurrencePatternId = NULL WHERE id = ?`,
          [actionId]
        )

        // Deactivate the pattern (don't delete - keep for history)
        await tx.execute(
          `UPDATE RecurrencePatterns SET isActive = 0, currentActionItemId = NULL WHERE id = ?`,
          [patternId]
        )
      })
    } finally {
      setIsPending(false)
    }
  }

  return { mutate, mutateAsync: mutate, isPending }
}

/**
 * Hook to delete a recurrence pattern.
 */
export function useDeleteRecurrencePattern() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (id: string) => {
    setIsPending(true)
    try {
      // Clear FK references and delete pattern atomically
      await db.writeTransaction(async (tx) => {
        // First, clear the recurrence pattern reference from any action items
        await tx.execute(
          `UPDATE ActionItems SET recurrencePatternId = NULL WHERE recurrencePatternId = ?`,
          [id]
        )
        // Then delete the pattern
        await tx.execute(`DELETE FROM RecurrencePatterns WHERE id = ?`, [id])
      })
    } finally {
      setIsPending(false)
    }
  }

  return { mutate, mutateAsync: mutate, isPending }
}
