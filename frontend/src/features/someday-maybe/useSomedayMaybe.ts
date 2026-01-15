import { useState } from 'react'
import { usePowerSync, useQuery } from '@powersync/react'
import { defaultRowComparator, createRowComparator } from '@/lib/powersync'
import type { SomedayMaybeItem, CreateSomedayMaybeItem, UpdateSomedayMaybeItem, CreateActionItem } from '@/types'

interface SomedayMaybeRow {
  id: string
  title: string
  description: string | null
  category: string | null
  reviewDate: string | null
  createdAt: string | null
  modifiedAt: string | null
}

function mapRowToDto(row: SomedayMaybeRow): SomedayMaybeItem {
  return {
    id: row.id,
    title: row.title,
    description: row.description ?? undefined,
    category: row.category ?? undefined,
    reviewDate: row.reviewDate ?? undefined,
    createdAt: row.createdAt ?? new Date().toISOString(),
    modifiedAt: row.modifiedAt ?? undefined,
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

  const { data, isLoading, error } = useQuery<SomedayMaybeRow>(query, params, {
    rowComparator: defaultRowComparator,
  })

  const items: SomedayMaybeItem[] = data.map(mapRowToDto)

  return {
    items,
    isLoading,
    error,
  }
}

/**
 * Hook to fetch distinct categories.
 */
// Category comparator uses the category value itself as the key
const categoryComparator = createRowComparator<{ category: string }>((item) => item.category)

export function useSomedayMaybeCategories() {
  const { data, isLoading, error } = useQuery<{ category: string }>(
    `SELECT DISTINCT category FROM SomedayMaybeItems
     WHERE category IS NOT NULL AND category != ''
     ORDER BY category ASC`,
    [],
    { rowComparator: categoryComparator }
  )

  const categories: string[] = data.map((row) => row.category)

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

  const { data, isLoading, error } = useQuery<SomedayMaybeRow>(
    `SELECT * FROM SomedayMaybeItems
     WHERE reviewDate IS NOT NULL AND reviewDate <= ?
     ORDER BY reviewDate ASC`,
    [today],
    { rowComparator: defaultRowComparator }
  )

  const items: SomedayMaybeItem[] = data.map(mapRowToDto)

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
  const { data, isLoading, error } = useQuery<SomedayMaybeRow>(
    'SELECT * FROM SomedayMaybeItems WHERE id = ?',
    [id],
    { rowComparator: defaultRowComparator }
  )

  const item: SomedayMaybeItem | null = data[0] ? mapRowToDto(data[0]) : null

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

  const mutate = async (dto: CreateSomedayMaybeItem) => {
    setIsPending(true)
    try {
      const id = crypto.randomUUID()
      const now = new Date().toISOString()
      await db.execute(
        `INSERT INTO SomedayMaybeItems (id, title, description, category, reviewDate, createdAt, modifiedAt) VALUES (?, ?, ?, ?, ?, ?, ?)`,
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

  const mutate = async (dto: UpdateSomedayMaybeItem) => {
    setIsPending(true)
    try {
      const now = new Date().toISOString()
      await db.execute(
        `UPDATE SomedayMaybeItems SET title = ?, description = ?, category = ?, reviewDate = ?, modifiedAt = ? WHERE id = ?`,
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
 * Performs the conversion locally via PowerSync for offline-first support.
 */
export function useConvertToAction() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async ({ id, actionData }: { id: string; actionData?: Partial<CreateActionItem> }) => {
    setIsPending(true)
    try {
      // 1. Get the someday/maybe item
      const items = await db.getAll<SomedayMaybeRow>(
        'SELECT * FROM SomedayMaybeItems WHERE id = ?',
        [id]
      )
      const item = items[0]
      // eslint-disable-next-line @typescript-eslint/no-unnecessary-condition -- defensive runtime check
      if (!item) throw new Error('Someday/Maybe item not found')

      // 2. Create the action item with data from someday/maybe + any overrides
      const actionId = crypto.randomUUID()
      const now = new Date().toISOString()
      await db.execute(
        `INSERT INTO ActionItems (id, title, description, status, priority, contextId, projectId, energyLevel, estimatedMinutes, startDate, dueDate, deadline, isNextAction, createdAt)
         VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)`,
        [
          actionId,
          item.title,
          item.description ?? null,
          0, // status = Active
          actionData?.priority ?? 2, // default Normal priority
          actionData?.contextId ?? null,
          actionData?.projectId ?? null,
          actionData?.energyLevel ?? null,
          actionData?.estimatedMinutes ?? null,
          actionData?.startDate ?? null,
          actionData?.dueDate ?? null,
          actionData?.deadline ?? null,
          actionData?.isNextAction ? 1 : 0,
          now
        ]
      )

      // 3. Delete the someday/maybe item
      await db.execute('DELETE FROM SomedayMaybeItems WHERE id = ?', [id])

      return { id: actionId }
    } finally {
      setIsPending(false)
    }
  }

  return {
    mutate,
    mutateAsync: mutate,
    isPending,
  }
}
