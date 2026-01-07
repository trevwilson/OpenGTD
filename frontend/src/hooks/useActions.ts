import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useQuery as usePowerSyncQuery } from '@powersync/react'
import type {
  ActionItemDto,
  CreateActionItemDto,
  UpdateActionItemDto,
  ActionFilterDto,
} from '@/types'
import { ActionItemStatus, Priority } from '@/types'

const API_URL = '/api/actions'

// Transform database row to ActionItemDto
function rowToActionDto(row: Record<string, unknown>): ActionItemDto {
  return {
    id: row.id as number,
    title: row.title as string,
    description: row.description as string | undefined,
    contextId: row.contextId as number | undefined,
    contextName: row.contextName as string | undefined,
    projectId: row.projectId as number | undefined,
    projectTitle: row.projectTitle as string | undefined,
    status: row.status as ActionItemStatus,
    priority: (row.priority as Priority) ?? Priority.None,
    energyLevel: row.energyLevel as number | undefined,
    estimatedMinutes: row.estimatedMinutes as number | undefined,
    startDate: row.startDate as string | undefined,
    dueDate: row.dueDate as string | undefined,
    deadline: row.deadline as string | undefined,
    isNextAction: Boolean(row.isNextAction),
    createdAt: row.createdAt as string,
    completedAt: row.completedAt as string | undefined,
    prerequisites: [],
    dependents: [],
    isBlocked: false,
  }
}

/**
 * Hook to fetch all actions with optional filters.
 * Uses PowerSync for offline-first data access.
 */
export function useActions(filters?: ActionFilterDto) {
  // Build the SQL query based on filters
  let sql = 'SELECT * FROM actions WHERE 1=1'
  const params: unknown[] = []

  if (filters?.status !== undefined) {
    sql += ' AND status = ?'
    params.push(filters.status)
  }
  if (filters?.contextId !== undefined) {
    sql += ' AND contextId = ?'
    params.push(filters.contextId)
  }
  if (filters?.projectId !== undefined) {
    sql += ' AND projectId = ?'
    params.push(filters.projectId)
  }
  if (filters?.priority !== undefined) {
    sql += ' AND priority = ?'
    params.push(filters.priority)
  }
  if (filters?.searchTerm) {
    sql += ' AND (title LIKE ? OR description LIKE ?)'
    params.push(`%${filters.searchTerm}%`, `%${filters.searchTerm}%`)
  }

  sql += ' ORDER BY priority DESC, createdAt DESC'

  const { data, isLoading, error } = usePowerSyncQuery<Record<string, unknown>>(sql, params)

  return {
    actions: data?.map(rowToActionDto) ?? [],
    isLoading,
    error,
  }
}

/**
 * Hook to fetch next actions (active, unblocked actions).
 */
export function useNextActions() {
  return useActions({ status: ActionItemStatus.Active, showBlocked: false })
}

/**
 * Hook to fetch a single action by ID.
 */
export function useAction(id: number) {
  const { data, isLoading, error } = usePowerSyncQuery<Record<string, unknown>>(
    'SELECT * FROM actions WHERE id = ?',
    [id]
  )

  return {
    action: data?.[0] ? rowToActionDto(data[0]) : null,
    isLoading,
    error,
  }
}

/**
 * Hook to create a new action.
 */
export function useCreateAction() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (dto: CreateActionItemDto) => {
      const response = await fetch(API_URL, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(dto),
      })
      if (!response.ok) throw new Error('Failed to create action')
      return response.json()
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['actions'] })
    },
  })
}

/**
 * Hook to update an existing action.
 */
export function useUpdateAction() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (dto: UpdateActionItemDto) => {
      const response = await fetch(`${API_URL}/${dto.id}`, {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(dto),
      })
      if (!response.ok) throw new Error('Failed to update action')
      return response.json()
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['actions'] })
    },
  })
}

/**
 * Hook to complete an action.
 */
export function useCompleteAction() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (id: number) => {
      const response = await fetch(`${API_URL}/${id}/complete`, {
        method: 'POST',
      })
      if (!response.ok) throw new Error('Failed to complete action')
      return response.json()
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['actions'] })
    },
  })
}

/**
 * Hook to delete an action.
 */
export function useDeleteAction() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (id: number) => {
      const response = await fetch(`${API_URL}/${id}`, {
        method: 'DELETE',
      })
      if (!response.ok) throw new Error('Failed to delete action')
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['actions'] })
    },
  })
}
