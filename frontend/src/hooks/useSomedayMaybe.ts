import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useQuery as usePowerSyncQuery } from '@powersync/react'
import type { SomedayMaybeItemDto, CreateSomedayMaybeItemDto, UpdateSomedayMaybeItemDto, CreateActionItemDto } from '@/types'

const API_URL = '/api/someday-maybe'

// Transform database row to SomedayMaybeItemDto
function rowToSomedayMaybeItemDto(row: Record<string, unknown>): SomedayMaybeItemDto {
  return {
    id: row.id as number,
    title: row.title as string,
    description: row.description as string | undefined,
    category: row.category as string | undefined,
    reviewDate: row.reviewDate as string | undefined,
    createdAt: row.createdAt as string,
    modifiedAt: row.modifiedAt as string | undefined,
  }
}

/**
 * Hook to fetch all someday/maybe items.
 */
export function useSomedayMaybeItems(category?: string, searchTerm?: string) {
  let sql = 'SELECT * FROM someday_maybe_items'
  const params: unknown[] = []

  const conditions: string[] = []
  if (category) {
    conditions.push('category = ?')
    params.push(category)
  }
  if (searchTerm) {
    conditions.push('(title LIKE ? OR description LIKE ?)')
    params.push(`%${searchTerm}%`, `%${searchTerm}%`)
  }

  if (conditions.length > 0) {
    sql += ' WHERE ' + conditions.join(' AND ')
  }

  sql += ' ORDER BY modifiedAt DESC, createdAt DESC'

  const { data, isLoading, error } = usePowerSyncQuery<Record<string, unknown>>(sql, params)

  return {
    items: data?.map(rowToSomedayMaybeItemDto) ?? [],
    isLoading,
    error,
  }
}

/**
 * Hook to fetch distinct categories.
 */
export function useSomedayMaybeCategories() {
  const { data, isLoading, error } = usePowerSyncQuery<Record<string, unknown>>(
    'SELECT DISTINCT category FROM someday_maybe_items WHERE category IS NOT NULL ORDER BY category'
  )

  return {
    categories: data?.map((row) => row.category as string).filter(Boolean) ?? [],
    isLoading,
    error,
  }
}

/**
 * Hook to fetch a single someday/maybe item by ID.
 */
export function useSomedayMaybeItem(id: number) {
  const { data, isLoading, error } = usePowerSyncQuery<Record<string, unknown>>(
    'SELECT * FROM someday_maybe_items WHERE id = ?',
    [id]
  )

  return {
    item: data?.[0] ? rowToSomedayMaybeItemDto(data[0]) : null,
    isLoading,
    error,
  }
}

/**
 * Hook to create a new someday/maybe item.
 */
export function useCreateSomedayMaybeItem() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (dto: CreateSomedayMaybeItemDto) => {
      const response = await fetch(API_URL, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(dto),
      })
      if (!response.ok) throw new Error('Failed to create someday/maybe item')
      return response.json()
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['someday-maybe'] })
    },
  })
}

/**
 * Hook to update a someday/maybe item.
 */
export function useUpdateSomedayMaybeItem() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (dto: UpdateSomedayMaybeItemDto) => {
      const response = await fetch(`${API_URL}/${dto.id}`, {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(dto),
      })
      if (!response.ok) throw new Error('Failed to update someday/maybe item')
      return response.json()
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['someday-maybe'] })
    },
  })
}

/**
 * Hook to delete a someday/maybe item.
 */
export function useDeleteSomedayMaybeItem() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (id: number) => {
      const response = await fetch(`${API_URL}/${id}`, {
        method: 'DELETE',
      })
      if (!response.ok) throw new Error('Failed to delete someday/maybe item')
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['someday-maybe'] })
    },
  })
}

/**
 * Hook to convert a someday/maybe item to an action.
 */
export function useConvertToAction() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async ({ id, actionData }: { id: number; actionData?: Partial<CreateActionItemDto> }) => {
      const response = await fetch(`${API_URL}/${id}/convert-to-action`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(actionData ?? {}),
      })
      if (!response.ok) throw new Error('Failed to convert to action')
      return response.json()
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['someday-maybe'] })
      queryClient.invalidateQueries({ queryKey: ['actions'] })
    },
  })
}
