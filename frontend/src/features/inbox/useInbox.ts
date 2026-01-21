import { useState } from 'react'
import { usePowerSync, useQuery } from '@powersync/react'
import { defaultRowComparator, createRowComparator } from '@/lib/powersync'
import type { InboxItem } from '@/types'
import { InboxItemType } from '@/types'

interface InboxItemRow {
  id: string
  title: string
  description: string | null
  type: number | null
  sourcePath: string | null
  capturedAt: string | null
  createdAt: string | null
  attachmentCount?: number
  // Quick capture suggestions (parsed by backend)
  suggestedContextId: string | null
  suggestedProjectId: string | null
  pendingProjectName: string | null
  suggestedPriority: number | null
  suggestedTimeMinutes: number | null
  suggestedDueDate: string | null
  suggestedDestination: number | null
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

  const items: InboxItem[] = data.map((row) => ({
    id: row.id,
    title: row.title,
    description: row.description ?? undefined,
    type: (row.type ?? InboxItemType.Note) as InboxItem['type'],
    capturedAt: row.capturedAt ?? row.createdAt ?? new Date().toISOString(),
    sourcePath: row.sourcePath ?? undefined,
    attachmentCount: row.attachmentCount ?? 0,
    createdAt: row.createdAt ?? new Date().toISOString(),
    // Quick capture suggestions (parsed by backend)
    suggestedContextId: row.suggestedContextId ?? undefined,
    suggestedProjectId: row.suggestedProjectId ?? undefined,
    pendingProjectName: row.pendingProjectName ?? undefined,
    suggestedPriority: (row.suggestedPriority ?? undefined) as InboxItem['suggestedPriority'],
    suggestedTimeMinutes: row.suggestedTimeMinutes ?? undefined,
    suggestedDueDate: row.suggestedDueDate ?? undefined,
    suggestedDestination: (row.suggestedDestination ?? undefined) as InboxItem['suggestedDestination'],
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
    count: data[0]?.count ?? 0,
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

  const item: InboxItem | null = data[0]
    ? {
        id: data[0].id,
        title: data[0].title,
        description: data[0].description ?? undefined,
        type: (data[0].type ?? InboxItemType.Note) as InboxItem['type'],
        capturedAt: data[0].capturedAt ?? data[0].createdAt ?? new Date().toISOString(),
        sourcePath: data[0].sourcePath ?? undefined,
        attachmentCount: data[0].attachmentCount ?? 0,
        createdAt: data[0].createdAt ?? new Date().toISOString(),
        // Quick capture suggestions (parsed by backend)
        suggestedContextId: data[0].suggestedContextId ?? undefined,
        suggestedProjectId: data[0].suggestedProjectId ?? undefined,
        pendingProjectName: data[0].pendingProjectName ?? undefined,
        suggestedPriority: (data[0].suggestedPriority ?? undefined) as InboxItem['suggestedPriority'],
        suggestedTimeMinutes: data[0].suggestedTimeMinutes ?? undefined,
        suggestedDueDate: data[0].suggestedDueDate ?? undefined,
        suggestedDestination: (data[0].suggestedDestination ?? undefined) as InboxItem['suggestedDestination'],
      }
    : null

  return {
    item,
    isLoading,
    error,
  }
}

/**
 * Input for creating an inbox item with pre-parsed metadata.
 * For offline-first support, parsing happens on the frontend.
 */
export interface CreateInboxItemInput {
  /** Raw title (or cleaned title if parsing was done) */
  title: string
  /** Raw title before parsing (stored for reference) */
  rawTitle?: string
  description?: string
  /** Pre-parsed metadata from frontend */
  suggestedContextId?: string
  suggestedProjectId?: string
  pendingProjectName?: string
  suggestedPriority?: number
  suggestedTimeMinutes?: number
  suggestedDueDate?: string
  suggestedDestination?: number
}

/**
 * Hook to create a new inbox item.
 * Writes directly to PowerSync for offline-first support.
 * Parsed metadata is stored locally - no backend round-trip needed.
 */
export function useCreateInboxItem() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (input: CreateInboxItemInput) => {
    setIsPending(true)
    try {
      const id = crypto.randomUUID()
      const now = new Date().toISOString()
      await db.execute(
        `INSERT INTO InboxItems (
          id, title, rawTitle, description, type, capturedAt, createdAt,
          suggestedContextId, suggestedProjectId, pendingProjectName,
          suggestedPriority, suggestedTimeMinutes, suggestedDueDate, suggestedDestination
        ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)`,
        [
          id,
          input.title,
          input.rawTitle ?? null,
          input.description ?? null,
          InboxItemType.Note,
          now,
          now,
          input.suggestedContextId ?? null,
          input.suggestedProjectId ?? null,
          input.pendingProjectName ?? null,
          input.suggestedPriority ?? null,
          input.suggestedTimeMinutes ?? null,
          input.suggestedDueDate ?? null,
          input.suggestedDestination ?? null,
        ]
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
