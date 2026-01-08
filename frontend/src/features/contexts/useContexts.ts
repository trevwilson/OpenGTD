import { useQuery as usePowerSyncQuery } from '@powersync/react'
import type { ContextDto, CreateContextDto, UpdateContextDto } from '@/types'

const API_URL = '/api/contexts'

interface ContextRow {
  id: number
  name: string
  displayName: string | null
  description: string | null
  icon: string | null
  isActive: number
  sortOrder: number
}

function mapRowToDto(row: ContextRow): ContextDto {
  return {
    id: row.id,
    name: row.name,
    displayName: row.displayName ?? row.name,
    description: row.description ?? undefined,
    icon: row.icon ?? undefined,
    isActive: row.isActive === 1,
    sortOrder: row.sortOrder,
  }
}

/**
 * Hook to fetch all contexts from local PowerSync database.
 */
export function useContexts(activeOnly = false) {
  let query = 'SELECT * FROM Contexts'
  if (activeOnly) {
    query += ' WHERE isActive = 1'
  }
  query += ' ORDER BY sortOrder ASC, name ASC'

  const { data, isLoading, error } = usePowerSyncQuery<ContextRow>(query)

  const contexts: ContextDto[] = (data ?? []).map(mapRowToDto)

  return {
    contexts,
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
  const { data, isLoading, error } = usePowerSyncQuery<ContextRow>(
    'SELECT * FROM Contexts WHERE id = ?',
    [id]
  )

  const context: ContextDto | null = data?.[0] ? mapRowToDto(data[0]) : null

  return {
    context,
    isLoading,
    error,
  }
}

/**
 * Hook to create a new context.
 */
export function useCreateContext() {
  const mutate = async (dto: CreateContextDto) => {
    const response = await fetch(API_URL, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(dto),
    })
    if (!response.ok) throw new Error('Failed to create context')
    return response.json()
  }

  return {
    mutate,
    mutateAsync: mutate,
    isPending: false,
  }
}

/**
 * Hook to update an existing context.
 */
export function useUpdateContext() {
  const mutate = async (dto: UpdateContextDto) => {
    const response = await fetch(`${API_URL}/${dto.id}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(dto),
    })
    if (!response.ok) throw new Error('Failed to update context')
    return response.json()
  }

  return {
    mutate,
    mutateAsync: mutate,
    isPending: false,
  }
}

/**
 * Hook to delete a context.
 */
export function useDeleteContext() {
  const mutate = async (id: number) => {
    const response = await fetch(`${API_URL}/${id}`, {
      method: 'DELETE',
    })
    if (!response.ok) throw new Error('Failed to delete context')
  }

  return {
    mutate,
    mutateAsync: mutate,
    isPending: false,
  }
}
