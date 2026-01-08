import { useQuery as usePowerSyncQuery } from '@powersync/react'
import type { InboxItemDto, CreateInboxItemDto } from '@/types'

const API_URL = '/api/inbox'

interface InboxItemRow {
  id: number
  title: string
  description: string | null
  type: string | null
  sourcePath: string | null
  capturedAt: string | null
  createdAt: string | null
}

/**
 * Hook to fetch all inbox items from local PowerSync database.
 * Results are reactive and update when sync occurs.
 */
export function useInboxItems() {
  const { data, isLoading, error } = usePowerSyncQuery<InboxItemRow>(
    'SELECT * FROM InboxItems ORDER BY capturedAt DESC'
  )

  const items: InboxItemDto[] = (data ?? []).map((row) => ({
    id: row.id,
    title: row.title,
    description: row.description ?? undefined,
    type: row.type ?? 'Note',
    capturedAt: row.capturedAt ?? row.createdAt ?? new Date().toISOString(),
    sourcePath: row.sourcePath ?? undefined,
    attachmentCount: 0, // TODO: Join with attachments table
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
export function useInboxCount() {
  const { data, isLoading, error } = usePowerSyncQuery<{ count: number }>(
    'SELECT COUNT(*) as count FROM InboxItems'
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
export function useInboxItem(id: number) {
  const { data, isLoading, error } = usePowerSyncQuery<InboxItemRow>(
    'SELECT * FROM InboxItems WHERE id = ?',
    [id]
  )

  const item: InboxItemDto | null = data?.[0]
    ? {
        id: data[0].id,
        title: data[0].title,
        description: data[0].description ?? undefined,
        type: data[0].type ?? 'Note',
        capturedAt: data[0].capturedAt ?? data[0].createdAt ?? new Date().toISOString(),
        sourcePath: data[0].sourcePath ?? undefined,
        attachmentCount: 0,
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
 * Calls the backend API, which then syncs via PowerSync.
 */
export function useCreateInboxItem() {
  const mutate = async (dto: CreateInboxItemDto) => {
    const response = await fetch(API_URL, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(dto),
    })
    if (!response.ok) throw new Error('Failed to create inbox item')
    return response.json()
  }

  return {
    mutate,
    mutateAsync: mutate,
    isPending: false,
  }
}

/**
 * Hook to delete an inbox item.
 */
export function useDeleteInboxItem() {
  const mutate = async (id: number) => {
    const response = await fetch(`${API_URL}/${id}`, {
      method: 'DELETE',
    })
    if (!response.ok) throw new Error('Failed to delete inbox item')
  }

  return {
    mutate,
    mutateAsync: mutate,
    isPending: false,
  }
}
