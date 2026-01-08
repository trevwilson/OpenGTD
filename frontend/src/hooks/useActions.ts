import { useQuery as usePowerSyncQuery } from '@powersync/react'
import type {
  ActionItemDto,
  CreateActionItemDto,
  UpdateActionItemDto,
  ActionFilterDto,
  ActionItemStatus,
} from '@/types'

const API_URL = '/api/actions'

interface ActionItemRow {
  id: number
  title: string
  description: string | null
  status: number
  priority: number
  contextId: number | null
  projectId: number | null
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
  dependentTaskId: number
  prerequisiteTaskId: number
  prerequisiteTitle: string | null
  dependentTitle: string | null
}

function mapRowToDto(row: ActionItemRow, deps: { prerequisites: TaskDependencyRow[], dependents: TaskDependencyRow[] }): ActionItemDto {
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
    priority: row.priority,
    energyLevel: row.energyLevel ?? undefined,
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
export function useActions(filters?: ActionFilterDto) {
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

  const { data, isLoading, error } = usePowerSyncQuery<ActionItemRow>(query, params)

  // For simplicity, we don't fetch dependencies in the list view
  // They would require additional queries per action
  const actions: ActionItemDto[] = (data ?? []).map((row) =>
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

  const { data, isLoading, error } = usePowerSyncQuery<ActionItemRow>(query)

  const actions: ActionItemDto[] = (data ?? []).map((row) =>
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
export function useAction(id: number) {
  const { data: actionData, isLoading: actionLoading, error: actionError } = usePowerSyncQuery<ActionItemRow>(
    `SELECT
      a.*,
      c.name as contextName,
      p.title as projectTitle
    FROM ActionItems a
    LEFT JOIN Contexts c ON a.contextId = c.id
    LEFT JOIN Projects p ON a.projectId = p.id
    WHERE a.id = ?`,
    [id]
  )

  const { data: prereqData } = usePowerSyncQuery<TaskDependencyRow>(
    `SELECT td.*, prereq.title as prerequisiteTitle
     FROM TaskDependencies td
     JOIN ActionItems prereq ON td.prerequisiteTaskId = prereq.id
     WHERE td.dependentTaskId = ?`,
    [id]
  )

  const { data: depData } = usePowerSyncQuery<TaskDependencyRow>(
    `SELECT td.*, dep.title as dependentTitle
     FROM TaskDependencies td
     JOIN ActionItems dep ON td.dependentTaskId = dep.id
     WHERE td.prerequisiteTaskId = ?`,
    [id]
  )

  const action: ActionItemDto | null = actionData?.[0]
    ? mapRowToDto(actionData[0], {
        prerequisites: prereqData ?? [],
        dependents: depData ?? [],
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
  const mutate = async (dto: CreateActionItemDto) => {
    const response = await fetch(API_URL, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(dto),
    })
    if (!response.ok) throw new Error('Failed to create action')
    return response.json()
  }

  return {
    mutate,
    mutateAsync: mutate,
    isPending: false,
  }
}

/**
 * Hook to update an existing action.
 */
export function useUpdateAction() {
  const mutate = async (dto: UpdateActionItemDto) => {
    const response = await fetch(`${API_URL}/${dto.id}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(dto),
    })
    if (!response.ok) throw new Error('Failed to update action')
    return response.json()
  }

  return {
    mutate,
    mutateAsync: mutate,
    isPending: false,
  }
}

/**
 * Hook to complete an action.
 */
export function useCompleteAction() {
  const mutate = async (id: number) => {
    const response = await fetch(`${API_URL}/${id}/complete`, {
      method: 'POST',
    })
    if (!response.ok) throw new Error('Failed to complete action')
  }

  return {
    mutate,
    mutateAsync: mutate,
    isPending: false,
  }
}

/**
 * Hook to delete an action.
 */
export function useDeleteAction() {
  const mutate = async (id: number) => {
    const response = await fetch(`${API_URL}/${id}`, {
      method: 'DELETE',
    })
    if (!response.ok) throw new Error('Failed to delete action')
  }

  return {
    mutate,
    mutateAsync: mutate,
    isPending: false,
  }
}
