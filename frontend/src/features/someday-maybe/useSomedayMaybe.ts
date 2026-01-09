import { usePowerSync, useQuery as usePowerSyncQuery } from '@powersync/react'
import { useState } from 'react'
import type { SomedayMaybeItemDto, CreateSomedayMaybeItemDto, UpdateSomedayMaybeItemDto, CreateActionItemDto } from '@/types'

const API_URL = '/api/someday-maybe'

interface SomedayMaybeRow {
  id: string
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
export function useSomedayMaybeItem(id: string) {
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
 * Writes directly to PowerSync, which syncs to backend.
 */
export function useCreateSomedayMaybeItem() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (dto: CreateSomedayMaybeItemDto) => {
    setIsPending(true)
    try {
      const id = crypto.randomUUID()
      const now = new Date().toISOString()
      await db.execute(
        `INSERT INTO SomedayMaybeItems (id, title, description, category, reviewDate, createdAt, updatedAt) VALUES (?, ?, ?, ?, ?, ?, ?)`,
        [id, dto.title, dto.description ?? null, dto.category ?? null, dto.reviewDate ?? null, now, now]
      )
      return { id }
    } finally {
      setIsPending(false)
    }
  }

  return { mutate, mutateAsync: mutate, isPending }
}

/**
 * Hook to update a someday/maybe item.
 * Writes directly to PowerSync, which syncs to backend.
 */
export function useUpdateSomedayMaybeItem() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (dto: UpdateSomedayMaybeItemDto) => {
    setIsPending(true)
    try {
      const now = new Date().toISOString()
      await db.execute(
        `UPDATE SomedayMaybeItems SET title = ?, description = ?, category = ?, reviewDate = ?, updatedAt = ? WHERE id = ?`,
        [dto.title, dto.description ?? null, dto.category ?? null, dto.reviewDate ?? null, now, dto.id]
      )
      return { id: dto.id }
    } finally {
      setIsPending(false)
    }
  }

  return { mutate, mutateAsync: mutate, isPending }
}

/**
 * Hook to delete a someday/maybe item.
 * Deletes directly from PowerSync, which syncs to backend.
 */
export function useDeleteSomedayMaybeItem() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (id: string) => {
    setIsPending(true)
    try {
      await db.execute(`DELETE FROM SomedayMaybeItems WHERE id = ?`, [id])
    } finally {
      setIsPending(false)
    }
  }

  return { mutate, mutateAsync: mutate, isPending }
}

/**
 * Hook to convert a someday/maybe item to an action.
 * Uses fetch() since this requires server-side logic to create the action.
 */
export function useConvertToAction() {
  const mutate = async ({ id, actionData }: { id: string; actionData?: Partial<CreateActionItemDto> }) => {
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
