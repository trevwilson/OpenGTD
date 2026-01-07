import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useQuery as usePowerSyncQuery } from '@powersync/react'
import type { ContextDto, CreateContextDto, UpdateContextDto } from '@/types'

const API_URL = '/api/contexts'

// Transform database row to ContextDto
function rowToContextDto(row: Record<string, unknown>): ContextDto {
  return {
    id: row.id as number,
    name: row.name as string,
    displayName: row.displayName as string,
    description: row.description as string | undefined,
    icon: row.icon as string | undefined,
    isActive: Boolean(row.isActive),
    sortOrder: row.sortOrder as number,
  }
}

/**
 * Hook to fetch all contexts.
 */
export function useContexts(activeOnly = false) {
  let sql = 'SELECT * FROM contexts'
  const params: unknown[] = []

  if (activeOnly) {
    sql += ' WHERE isActive = 1'
  }

  sql += ' ORDER BY sortOrder, name'

  const { data, isLoading, error } = usePowerSyncQuery<Record<string, unknown>>(sql, params)

  return {
    contexts: data?.map(rowToContextDto) ?? [],
    isLoading,
    error,
  }
}

/**
 * Hook to fetch active contexts only.
 */
export function useActiveContexts() {
  return useContexts(true)
}

/**
 * Hook to fetch a single context by ID.
 */
export function useContext(id: number) {
  const { data, isLoading, error } = usePowerSyncQuery<Record<string, unknown>>(
    'SELECT * FROM contexts WHERE id = ?',
    [id]
  )

  return {
    context: data?.[0] ? rowToContextDto(data[0]) : null,
    isLoading,
    error,
  }
}

/**
 * Hook to create a new context.
 */
export function useCreateContext() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (dto: CreateContextDto) => {
      const response = await fetch(API_URL, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(dto),
      })
      if (!response.ok) throw new Error('Failed to create context')
      return response.json()
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['contexts'] })
    },
  })
}

/**
 * Hook to update an existing context.
 */
export function useUpdateContext() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (dto: UpdateContextDto) => {
      const response = await fetch(`${API_URL}/${dto.id}`, {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(dto),
      })
      if (!response.ok) throw new Error('Failed to update context')
      return response.json()
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['contexts'] })
    },
  })
}

/**
 * Hook to delete a context.
 */
export function useDeleteContext() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (id: number) => {
      const response = await fetch(`${API_URL}/${id}`, {
        method: 'DELETE',
      })
      if (!response.ok) throw new Error('Failed to delete context')
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['contexts'] })
    },
  })
}
