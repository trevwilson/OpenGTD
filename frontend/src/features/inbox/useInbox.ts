import { usePowerSync, useQuery } from '@powersync/react'
import { useState } from 'react'
import type { InboxItem, CreateInboxItem } from '@/types'
import { InboxItemType } from '@/types'
import { defaultRowComparator, createRowComparator } from '@/lib/powersync'

interface InboxItemRow {
  id: string
  title: string
  description: string | null
  type: number | null
  sourcePath: string | null
  capturedAt: string | null
  createdAt: string | null
  attachmentCount?: number
}

/**
 * Hook to fetch all inbox items from local PowerSync database.
 * Results are reactive and update when sync occurs.
 */
export function useInboxItems() {
  const { data, isLoading, error } = useQuery<InboxItemRow>(
    `SELECT i.*,
      COALESCE((SELECT COUNT(*) FROM Attachments a WHERE a.inboxItemId = i.id), 0) as attachmentCount
    FROM InboxItems i
    ORDER BY i.capturedAt DESC`,
    [],
    { rowComparator: defaultRowComparator }
  )

  const items: InboxItem[] = (data ?? []).map((row) => ({
    id: row.id,
    title: row.title,
    description: row.description ?? undefined,
    type: (row.type ?? InboxItemType.Note) as InboxItem['type'],
    capturedAt: row.capturedAt ?? row.createdAt ?? new Date().toISOString(),
    sourcePath: row.sourcePath ?? undefined,
    attachmentCount: row.attachmentCount ?? 0,
    createdAt: row.createdAt ?? new Date().toISOString(),
  }))

  return {
    items,
    isLoading,
    error,
  }
}

/**
 * Hook to get inbox item count.
 */
// Count comparator uses the count value itself as the key
const countComparator = createRowComparator<{ count: number }>((item) => String(item.count))

export function useInboxCount() {
  const { data, isLoading, error } = useQuery<{ count: number }>(
    'SELECT COUNT(*) as count FROM InboxItems',
    [],
    { rowComparator: countComparator }
  )

  return {
    count: data?.[0]?.count ?? 0,
    isLoading,
    error,
  }
}

/**
 * Hook to fetch a single inbox item by ID.
 */
export function useInboxItem(id: string) {
  const { data, isLoading, error } = useQuery<InboxItemRow>(
    `SELECT i.*,
      COALESCE((SELECT COUNT(*) FROM Attachments a WHERE a.inboxItemId = i.id), 0) as attachmentCount
    FROM InboxItems i
    WHERE i.id = ?`,
    [id],
    { rowComparator: defaultRowComparator }
  )

  const item: InboxItem | null = data?.[0]
    ? {
        id: data[0].id,
        title: data[0].title,
        description: data[0].description ?? undefined,
        type: (data[0].type ?? InboxItemType.Note) as InboxItem['type'],
        capturedAt: data[0].capturedAt ?? data[0].createdAt ?? new Date().toISOString(),
        sourcePath: data[0].sourcePath ?? undefined,
        attachmentCount: data[0].attachmentCount ?? 0,
        createdAt: data[0].createdAt ?? new Date().toISOString(),
      }
    : null

  return {
    item,
    isLoading,
    error,
  }
}

/**
 * Hook to create a new inbox item.
 * Writes directly to PowerSync, which syncs to backend.
 */
export function useCreateInboxItem() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (dto: CreateInboxItem) => {
    setIsPending(true)
    try {
      const id = crypto.randomUUID()
      const now = new Date().toISOString()
      await db.execute(
        `INSERT INTO InboxItems (id, title, description, type, capturedAt, createdAt) VALUES (?, ?, ?, ?, ?, ?)`,
        [id, dto.title, dto.description ?? null, 'Note', now, now]
      )
      return { id }
    } finally {
      setIsPending(false)
    }
  }

  return { mutate, mutateAsync: mutate, isPending }
}

/**
 * Hook to delete an inbox item.
 * Deletes directly from PowerSync, which syncs to backend.
 */
export function useDeleteInboxItem() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (id: string) => {
    setIsPending(true)
    try {
      await db.execute(`DELETE FROM InboxItems WHERE id = ?`, [id])
    } finally {
      setIsPending(false)
    }
  }

  return { mutate, mutateAsync: mutate, isPending }
}
