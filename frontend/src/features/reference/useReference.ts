import { usePowerSync, useQuery as usePowerSyncQuery } from '@powersync/react'
import { useState } from 'react'
import type { ReferenceItemDto, CreateReferenceItemDto, UpdateReferenceItemDto, TagDto } from '@/types'

interface ReferenceItemRow {
  id: string
  title: string
  description: string | null
  url: string | null
  sourceDescription: string | null
  createdAt: string | null
  updatedAt: string | null
}

interface TagRow {
  id: string
  name: string
  description: string | null
}

interface ReferenceTagRow {
  referenceItemId: string
  tagId: string
  tagName: string
}

/**
 * Hook to fetch all reference items with their tags.
 */
export function useReferenceItems(searchTerm?: string, tag?: string) {
  // Build query with optional search filter
  let query = 'SELECT * FROM ReferenceItems'
  const params: string[] = []

  if (searchTerm) {
    query += ' WHERE (title LIKE ? OR description LIKE ?)'
    params.push(`%${searchTerm}%`, `%${searchTerm}%`)
  }

  query += ' ORDER BY createdAt DESC'

  const { data: itemsData, isLoading: itemsLoading, error: itemsError } = usePowerSyncQuery<ReferenceItemRow>(query, params)

  // Get all reference-tag associations with tag names
  const { data: tagsData } = usePowerSyncQuery<ReferenceTagRow>(
    `SELECT rt.referenceItemId, rt.tagId, t.name as tagName
     FROM ReferenceTags rt
     JOIN Tags t ON rt.tagId = t.id`
  )

  // Build a map of item ID to tag names
  const tagsByItem = new Map<string, string[]>()
  for (const row of tagsData ?? []) {
    const existing = tagsByItem.get(row.referenceItemId) ?? []
    existing.push(row.tagName)
    tagsByItem.set(row.referenceItemId, existing)
  }

  // Filter by tag if specified
  let filteredItems = itemsData ?? []
  if (tag) {
    filteredItems = filteredItems.filter((item) => {
      const itemTags = tagsByItem.get(item.id) ?? []
      return itemTags.includes(tag)
    })
  }

  const items: ReferenceItemDto[] = filteredItems.map((row) => ({
    id: row.id,
    title: row.title,
    description: row.description ?? undefined,
    url: row.url ?? undefined,
    tags: tagsByItem.get(row.id) ?? [],
    sourceDescription: row.sourceDescription ?? undefined,
    createdAt: row.createdAt ?? new Date().toISOString(),
    modifiedAt: row.updatedAt ?? undefined,
  }))

  return {
    items,
    isLoading: itemsLoading,
    error: itemsError,
  }
}

/**
 * Hook to fetch a single reference item by ID.
 */
export function useReferenceItem(id: string) {
  const { data: itemData, isLoading, error } = usePowerSyncQuery<ReferenceItemRow>(
    'SELECT * FROM ReferenceItems WHERE id = ?',
    [id]
  )

  const { data: tagsData } = usePowerSyncQuery<ReferenceTagRow>(
    `SELECT rt.referenceItemId, rt.tagId, t.name as tagName
     FROM ReferenceTags rt
     JOIN Tags t ON rt.tagId = t.id
     WHERE rt.referenceItemId = ?`,
    [id]
  )

  const item: ReferenceItemDto | null = itemData?.[0]
    ? {
        id: itemData[0].id,
        title: itemData[0].title,
        description: itemData[0].description ?? undefined,
        url: itemData[0].url ?? undefined,
        tags: (tagsData ?? []).map((t) => t.tagName),
        sourceDescription: itemData[0].sourceDescription ?? undefined,
        createdAt: itemData[0].createdAt ?? new Date().toISOString(),
        modifiedAt: itemData[0].updatedAt ?? undefined,
      }
    : null

  return {
    item,
    isLoading,
    error,
  }
}

/**
 * Hook to fetch all tags with their reference counts.
 */
export function useTags() {
  const { data, isLoading, error } = usePowerSyncQuery<TagRow & { referenceCount: number }>(
    `SELECT t.*, COUNT(rt.referenceItemId) as referenceCount
     FROM Tags t
     LEFT JOIN ReferenceTags rt ON t.id = rt.tagId
     GROUP BY t.id
     ORDER BY t.name ASC`
  )

  const tags: TagDto[] = (data ?? []).map((row) => ({
    id: row.id,
    name: row.name,
    description: row.description ?? undefined,
    referenceCount: row.referenceCount,
  }))

  return {
    tags,
    isLoading,
    error,
  }
}

/**
 * Hook to create a new reference item.
 * Writes directly to PowerSync, which syncs to backend.
 */
export function useCreateReferenceItem() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (dto: CreateReferenceItemDto) => {
    setIsPending(true)
    try {
      const id = crypto.randomUUID()
      const now = new Date().toISOString()
      await db.execute(
        `INSERT INTO ReferenceItems (id, title, description, url, sourceDescription, createdAt, updatedAt) VALUES (?, ?, ?, ?, ?, ?, ?)`,
        [id, dto.title, dto.description ?? null, dto.url ?? null, null, now, now]
      )
      return { id }
    } finally {
      setIsPending(false)
    }
  }

  return { mutate, mutateAsync: mutate, isPending }
}

/**
 * Hook to update a reference item.
 * Writes directly to PowerSync, which syncs to backend.
 */
export function useUpdateReferenceItem() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (dto: UpdateReferenceItemDto) => {
    setIsPending(true)
    try {
      const now = new Date().toISOString()
      await db.execute(
        `UPDATE ReferenceItems SET title = ?, description = ?, url = ?, updatedAt = ? WHERE id = ?`,
        [dto.title ?? '', dto.description ?? null, dto.url ?? null, now, dto.id]
      )
      return { id: dto.id }
    } finally {
      setIsPending(false)
    }
  }

  return { mutate, mutateAsync: mutate, isPending }
}

/**
 * Hook to delete a reference item.
 * Deletes directly from PowerSync, which syncs to backend.
 */
export function useDeleteReferenceItem() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (id: string) => {
    setIsPending(true)
    try {
      await db.execute(`DELETE FROM ReferenceItems WHERE id = ?`, [id])
    } finally {
      setIsPending(false)
    }
  }

  return { mutate, mutateAsync: mutate, isPending }
}
