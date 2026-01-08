import { useQuery as usePowerSyncQuery } from '@powersync/react'
import type { SomedayMaybeItemDto, CreateSomedayMaybeItemDto, UpdateSomedayMaybeItemDto, CreateActionItemDto } from '@/types'

const API_URL = '/api/someday-maybe'

interface SomedayMaybeRow {
  id: number
  title: string
  description: string | null
  category: string | null
  reviewDate: string | null
  createdAt: string | null
  updatedAt: string | null
}

function mapRowToDto(row: SomedayMaybeRow): SomedayMaybeItemDto {
  return {
    id: row.id,
    title: row.title,
    description: row.description ?? undefined,
    category: row.category ?? undefined,
    reviewDate: row.reviewDate ?? undefined,
    createdAt: row.createdAt ?? new Date().toISOString(),
    modifiedAt: row.updatedAt ?? undefined,
  }
}

/**
 * Hook to fetch all someday/maybe items with optional category filter.
 */
export function useSomedayMaybeItems(category?: string) {
  let query = 'SELECT * FROM SomedayMaybeItems'
  const params: string[] = []

  if (category) {
    query += ' WHERE category = ?'
    params.push(category)
  }

  query += ' ORDER BY createdAt DESC'

  const { data, isLoading, error } = usePowerSyncQuery<SomedayMaybeRow>(query, params)

  const items: SomedayMaybeItemDto[] = (data ?? []).map(mapRowToDto)

  return {
    items,
    isLoading,
    error,
  }
}

/**
 * Hook to fetch distinct categories.
 */
export function useSomedayMaybeCategories() {
  const { data, isLoading, error } = usePowerSyncQuery<{ category: string }>(
    `SELECT DISTINCT category FROM SomedayMaybeItems
     WHERE category IS NOT NULL AND category != ''
     ORDER BY category ASC`
  )

  const categories: string[] = (data ?? []).map((row) => row.category)

  return {
    categories,
    isLoading,
    error,
  }
}

/**
 * Hook to fetch items due for review.
 */
export function useSomedayMaybeItemsDueForReview() {
  const today = new Date().toISOString().split('T')[0]

  const { data, isLoading, error } = usePowerSyncQuery<SomedayMaybeRow>(
    `SELECT * FROM SomedayMaybeItems
     WHERE reviewDate IS NOT NULL AND reviewDate <= ?
     ORDER BY reviewDate ASC`,
    [today]
  )

  const items: SomedayMaybeItemDto[] = (data ?? []).map(mapRowToDto)

  return {
    items,
    isLoading,
    error,
  }
}

/**
 * Hook to fetch a single someday/maybe item by ID.
 */
export function useSomedayMaybeItem(id: number) {
  const { data, isLoading, error } = usePowerSyncQuery<SomedayMaybeRow>(
    'SELECT * FROM SomedayMaybeItems WHERE id = ?',
    [id]
  )

  const item: SomedayMaybeItemDto | null = data?.[0] ? mapRowToDto(data[0]) : null

  return {
    item,
    isLoading,
    error,
  }
}

/**
 * Hook to create a new someday/maybe item.
 */
export function useCreateSomedayMaybeItem() {
  const mutate = async (dto: CreateSomedayMaybeItemDto) => {
    const response = await fetch(API_URL, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(dto),
    })
    if (!response.ok) throw new Error('Failed to create someday/maybe item')
    return response.json()
  }

  return {
    mutate,
    mutateAsync: mutate,
    isPending: false,
  }
}

/**
 * Hook to update a someday/maybe item.
 */
export function useUpdateSomedayMaybeItem() {
  const mutate = async (dto: UpdateSomedayMaybeItemDto) => {
    const response = await fetch(`${API_URL}/${dto.id}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(dto),
    })
    if (!response.ok) throw new Error('Failed to update someday/maybe item')
    return response.json()
  }

  return {
    mutate,
    mutateAsync: mutate,
    isPending: false,
  }
}

/**
 * Hook to delete a someday/maybe item.
 */
export function useDeleteSomedayMaybeItem() {
  const mutate = async (id: number) => {
    const response = await fetch(`${API_URL}/${id}`, {
      method: 'DELETE',
    })
    if (!response.ok) throw new Error('Failed to delete someday/maybe item')
  }

  return {
    mutate,
    mutateAsync: mutate,
    isPending: false,
  }
}

/**
 * Hook to convert a someday/maybe item to an action.
 */
export function useConvertToAction() {
  const mutate = async ({ id, actionData }: { id: number; actionData?: Partial<CreateActionItemDto> }) => {
    const response = await fetch(`${API_URL}/${id}/convert-to-action`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(actionData ?? {}),
    })
    if (!response.ok) throw new Error('Failed to convert to action')
    return response.json()
  }

  return {
    mutate,
    mutateAsync: mutate,
    isPending: false,
  }
}
