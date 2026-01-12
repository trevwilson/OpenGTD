import { useQuery, usePowerSync } from '@powersync/react'
import { defaultRowComparator, createRowComparator } from '@/lib/powersync'
import { useState } from 'react'
import type {
  ActionItem,
  CreateActionItem,
  UpdateActionItem,
  ActionFilter,
  ActionItemStatus,
} from '@/types'

interface ActionItemRow {
  id: string
  title: string
  description: string | null
  status: number
  priority: number
  contextId: string | null
  projectId: string | null
  energyLevel: number | null
  estimatedMinutes: number | null
  startDate: string | null
  dueDate: string | null
  deadline: string | null
  isNextAction: number
  completedAt: string | null
  createdAt: string | null
  // From JOINs
  contextName: string | null
  projectTitle: string | null
}

interface TaskDependencyRow {
  dependentTaskId: string
  prerequisiteTaskId: string
  prerequisiteTitle: string | null
  dependentTitle: string | null
}

function mapRowToDto(row: ActionItemRow, deps: { prerequisites: TaskDependencyRow[], dependents: TaskDependencyRow[] }): ActionItem {
  const prerequisites = deps.prerequisites.map(d => ({
    dependentTaskId: d.dependentTaskId,
    dependentTaskTitle: '',
    prerequisiteTaskId: d.prerequisiteTaskId,
    prerequisiteTaskTitle: d.prerequisiteTitle ?? '',
    createdAt: '',
  }))

  const dependents = deps.dependents.map(d => ({
    dependentTaskId: d.dependentTaskId,
    dependentTaskTitle: d.dependentTitle ?? '',
    prerequisiteTaskId: d.prerequisiteTaskId,
    prerequisiteTaskTitle: '',
    createdAt: '',
  }))

  // An action is blocked if any prerequisite is not completed
  const isBlocked = prerequisites.length > 0 // Simplified - would need status check

  return {
    id: row.id,
    title: row.title,
    description: row.description ?? undefined,
    contextId: row.contextId ?? undefined,
    contextName: row.contextName ?? undefined,
    projectId: row.projectId ?? undefined,
    projectTitle: row.projectTitle ?? undefined,
    status: row.status as ActionItemStatus,
    priority: row.priority as ActionItem['priority'],
    energyLevel: (row.energyLevel ?? undefined) as ActionItem['energyLevel'],
    estimatedMinutes: row.estimatedMinutes ?? undefined,
    startDate: row.startDate ?? undefined,
    dueDate: row.dueDate ?? undefined,
    deadline: row.deadline ?? undefined,
    isNextAction: row.isNextAction === 1,
    createdAt: row.createdAt ?? new Date().toISOString(),
    completedAt: row.completedAt ?? undefined,
    prerequisites,
    dependents,
    isBlocked,
  }
}

/**
 * Hook to fetch all actions with optional filters.
 * Uses PowerSync for reactive local queries.
 */
export function useActions(filters?: ActionFilter) {
  let query = `
    SELECT
      a.*,
      c.name as contextName,
      p.title as projectTitle
    FROM ActionItems a
    LEFT JOIN Contexts c ON a.contextId = c.id
    LEFT JOIN Projects p ON a.projectId = p.id
    WHERE 1=1
  `
  const params: (string | number)[] = []

  if (filters?.status !== undefined) {
    query += ' AND a.status = ?'
    params.push(filters.status)
  }
  if (filters?.contextId !== undefined) {
    query += ' AND a.contextId = ?'
    params.push(filters.contextId)
  }
  if (filters?.projectId !== undefined) {
    query += ' AND a.projectId = ?'
    params.push(filters.projectId)
  }

  query += ' ORDER BY a.priority DESC, a.createdAt DESC'

  const { data, isLoading, error } = useQuery<ActionItemRow>(query, params, {
    rowComparator: defaultRowComparator,
  })

  // For simplicity, we don't fetch dependencies in the list view
  // They would require additional queries per action
  const actions: ActionItem[] = (data ?? []).map((row) =>
    mapRowToDto(row, { prerequisites: [], dependents: [] })
  )

  return {
    actions,
    isLoading,
    error,
  }
}

/**
 * Hook to fetch next actions (active, unblocked actions).
 */
export function useNextActions() {
  const query = `
    SELECT
      a.*,
      c.name as contextName,
      p.title as projectTitle
    FROM ActionItems a
    LEFT JOIN Contexts c ON a.contextId = c.id
    LEFT JOIN Projects p ON a.projectId = p.id
    WHERE a.status = 0
      AND a.isNextAction = 1
      AND a.id NOT IN (
        SELECT td.dependentTaskId
        FROM TaskDependencies td
        JOIN ActionItems prereq ON td.prerequisiteTaskId = prereq.id
        WHERE prereq.status != 2
      )
    ORDER BY a.priority DESC, a.createdAt DESC
  `

  const { data, isLoading, error } = useQuery<ActionItemRow>(query, [], {
    rowComparator: defaultRowComparator,
  })

  const actions: ActionItem[] = (data ?? []).map((row) =>
    mapRowToDto(row, { prerequisites: [], dependents: [] })
  )

  return {
    actions,
    isLoading,
    error,
  }
}

/**
 * Hook to fetch a single action by ID with full dependencies.
 */
export function useAction(id: string) {
  const { data: actionData, isLoading: actionLoading, error: actionError } = useQuery<ActionItemRow>(
    `SELECT
      a.*,
      c.name as contextName,
      p.title as projectTitle
    FROM ActionItems a
    LEFT JOIN Contexts c ON a.contextId = c.id
    LEFT JOIN Projects p ON a.projectId = p.id
    WHERE a.id = ?`,
    [id],
    { rowComparator: defaultRowComparator }
  )

  const dependencyComparator = createRowComparator<TaskDependencyRow>(
    (item) => `${item.dependentTaskId}-${item.prerequisiteTaskId}`
  )

  const { data: prereqData } = useQuery<TaskDependencyRow>(
    `SELECT td.*, prereq.title as prerequisiteTitle
     FROM TaskDependencies td
     JOIN ActionItems prereq ON td.prerequisiteTaskId = prereq.id
     WHERE td.dependentTaskId = ?`,
    [id],
    { rowComparator: dependencyComparator }
  )

  const { data: depData } = useQuery<TaskDependencyRow>(
    `SELECT td.*, dep.title as dependentTitle
     FROM TaskDependencies td
     JOIN ActionItems dep ON td.dependentTaskId = dep.id
     WHERE td.prerequisiteTaskId = ?`,
    [id],
    { rowComparator: dependencyComparator }
  )

  const action: ActionItem | null = actionData?.[0]
    ? mapRowToDto(actionData[0], {
        prerequisites: [...(prereqData ?? [])],
        dependents: [...(depData ?? [])],
      })
    : null

  return {
    action,
    isLoading: actionLoading,
    error: actionError,
  }
}

/**
 * Hook to create a new action.
 */
export function useCreateAction() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (dto: CreateActionItem) => {
    setIsPending(true)
    try {
      const id = crypto.randomUUID()
      const now = new Date().toISOString()
      await db.execute(
        `INSERT INTO ActionItems (id, title, description, status, priority, contextId, projectId, energyLevel, estimatedMinutes, startDate, dueDate, deadline, isNextAction, createdAt)
         VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)`,
        [id, dto.title, dto.description ?? null, 0, dto.priority ?? 2, dto.contextId ?? null, dto.projectId ?? null,
         dto.energyLevel ?? null, dto.estimatedMinutes ?? null, dto.startDate ?? null, dto.dueDate ?? null,
         dto.deadline ?? null, dto.isNextAction ? 1 : 0, now]
      )
      return { id }
    } finally {
      setIsPending(false)
    }
  }

  return { mutate, mutateAsync: mutate, isPending }
}

/**
 * Hook to update an existing action.
 */
export function useUpdateAction() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (dto: UpdateActionItem) => {
    setIsPending(true)
    try {
      await db.execute(
        `UPDATE ActionItems SET
           title = ?,
           description = ?,
           status = ?,
           priority = ?,
           contextId = ?,
           projectId = ?,
           energyLevel = ?,
           estimatedMinutes = ?,
           startDate = ?,
           dueDate = ?,
           deadline = ?,
           isNextAction = ?
         WHERE id = ?`,
        [dto.title, dto.description ?? null, dto.status ?? 0, dto.priority ?? 2,
         dto.contextId ?? null, dto.projectId ?? null, dto.energyLevel ?? null,
         dto.estimatedMinutes ?? null, dto.startDate ?? null, dto.dueDate ?? null,
         dto.deadline ?? null, dto.isNextAction ? 1 : 0, dto.id]
      )
      return { id: dto.id }
    } finally {
      setIsPending(false)
    }
  }

  return { mutate, mutateAsync: mutate, isPending }
}

/**
 * Hook to complete an action.
 */
export function useCompleteAction() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (id: string) => {
    setIsPending(true)
    try {
      const now = new Date().toISOString()
      await db.execute(
        `UPDATE ActionItems SET status = 2, completedAt = ? WHERE id = ?`,
        [now, id]
      )
    } finally {
      setIsPending(false)
    }
  }

  return { mutate, mutateAsync: mutate, isPending }
}

/**
 * Hook to delete an action.
 */
export function useDeleteAction() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (id: string) => {
    setIsPending(true)
    try {
      await db.execute(`DELETE FROM ActionItems WHERE id = ?`, [id])
    } finally {
      setIsPending(false)
    }
  }

  return { mutate, mutateAsync: mutate, isPending }
}

/**
 * Hook to toggle an action's isNextAction flag.
 */
export function useToggleNextAction() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (id: string, isNextAction: boolean) => {
    setIsPending(true)
    try {
      await db.execute(
        `UPDATE ActionItems SET isNextAction = ? WHERE id = ?`,
        [isNextAction ? 1 : 0, id]
      )
    } finally {
      setIsPending(false)
    }
  }

  return { mutate, mutateAsync: mutate, isPending }
}
