import { usePowerSync, useQuery } from '@powersync/react'
import { useState, useEffect } from 'react'
import type { Attachment } from '@/types'
import { getAttachmentQueue } from '@/lib/powersync/client'
import { defaultRowComparator } from '@/lib/powersync'
import type { AttachmentQueue } from '@/lib/powersync/attachments'

interface AttachmentRow {
  id: string
  fileName: string
  filePath: string
  type: number | null
  mimeType: string | null
  fileSize: number | null
  notes: string | null
  createdAt: string | null
}

function mapRowToDto(row: AttachmentRow): Attachment {
  return {
    id: row.id,
    fileName: row.fileName,
    filePath: row.filePath,
    type: row.type?.toString() ?? 'File',
    mimeType: row.mimeType ?? undefined,
    fileSize: row.fileSize ?? undefined,
    notes: row.notes ?? undefined,
    createdAt: row.createdAt ?? new Date().toISOString(),
  }
}

/**
 * Hook to fetch attachments for an inbox item from local PowerSync database.
 */
export function useInboxAttachments(inboxItemId: string | undefined) {
  const { data, isLoading, error } = useQuery<AttachmentRow>(
    inboxItemId
      ? `SELECT * FROM Attachments WHERE inboxItemId = ? ORDER BY createdAt DESC`
      : `SELECT * FROM Attachments WHERE 1 = 0`, // No results when no ID
    inboxItemId ? [inboxItemId] : [],
    { rowComparator: defaultRowComparator }
  )

  return {
    attachments: (data ?? []).map(mapRowToDto),
    isLoading,
    error,
  }
}

/**
 * Hook to fetch attachments for an action item from local PowerSync database.
 */
export function useActionAttachments(actionItemId: string | undefined) {
  const { data, isLoading, error } = useQuery<AttachmentRow>(
    actionItemId
      ? `SELECT * FROM Attachments WHERE actionItemId = ? ORDER BY createdAt DESC`
      : `SELECT * FROM Attachments WHERE 1 = 0`,
    actionItemId ? [actionItemId] : [],
    { rowComparator: defaultRowComparator }
  )

  return {
    attachments: (data ?? []).map(mapRowToDto),
    isLoading,
    error,
  }
}

/**
 * Hook to fetch attachments for a project from local PowerSync database.
 */
export function useProjectAttachments(projectId: string | undefined) {
  const { data, isLoading, error } = useQuery<AttachmentRow>(
    projectId
      ? `SELECT * FROM Attachments WHERE projectId = ? ORDER BY createdAt DESC`
      : `SELECT * FROM Attachments WHERE 1 = 0`,
    projectId ? [projectId] : [],
    { rowComparator: defaultRowComparator }
  )

  return {
    attachments: (data ?? []).map(mapRowToDto),
    isLoading,
    error,
  }
}

/**
 * Hook to fetch attachments for a reference item from local PowerSync database.
 */
export function useReferenceAttachments(referenceItemId: string | undefined) {
  const { data, isLoading, error } = useQuery<AttachmentRow>(
    referenceItemId
      ? `SELECT * FROM Attachments WHERE referenceItemId = ? ORDER BY createdAt DESC`
      : `SELECT * FROM Attachments WHERE 1 = 0`,
    referenceItemId ? [referenceItemId] : [],
    { rowComparator: defaultRowComparator }
  )

  return {
    attachments: (data ?? []).map(mapRowToDto),
    isLoading,
    error,
  }
}

/**
 * Hook to fetch attachments for a someday/maybe item from local PowerSync database.
 */
export function useSomedayMaybeAttachments(somedayMaybeItemId: string | undefined) {
  const { data, isLoading, error } = useQuery<AttachmentRow>(
    somedayMaybeItemId
      ? `SELECT * FROM Attachments WHERE somedayMaybeItemId = ? ORDER BY createdAt DESC`
      : `SELECT * FROM Attachments WHERE 1 = 0`,
    somedayMaybeItemId ? [somedayMaybeItemId] : [],
    { rowComparator: defaultRowComparator }
  )

  return {
    attachments: (data ?? []).map(mapRowToDto),
    isLoading,
    error,
  }
}

export interface UploadAttachmentParams {
  file: File
  inboxItemId?: string
  actionItemId?: string
  projectId?: string
  referenceItemId?: string
  somedayMaybeItemId?: string
}

export interface UploadAttachmentResult {
  id: string
  fileName: string
  fileSize: number
  mimeType: string
}

/**
 * Hook to upload a file attachment with offline support.
 *
 * Files are stored locally in IndexedDB first, then synced to the server
 * when online. The attachment metadata is created in PowerSync immediately,
 * allowing offline viewing of "pending" attachments.
 */
export function useUploadAttachment() {
  const [isPending, setIsPending] = useState(false)
  const [error, setError] = useState<Error | null>(null)
  const [attachmentQueue, setAttachmentQueue] = useState<AttachmentQueue | null>(null)

  // Get attachment queue (may be null if PowerSync not yet initialized)
  useEffect(() => {
    const queue = getAttachmentQueue()
    setAttachmentQueue(queue)
  }, [])

  const mutate = async (params: UploadAttachmentParams): Promise<UploadAttachmentResult> => {
    setIsPending(true)
    setError(null)
    try {
      if (!attachmentQueue) {
        throw new Error('Attachment queue not initialized')
      }

      // Save attachment locally and queue for upload
      const { attachmentId } = await attachmentQueue.saveAttachment(params.file, {
        inboxItemId: params.inboxItemId,
        actionItemId: params.actionItemId,
        projectId: params.projectId,
        referenceItemId: params.referenceItemId,
        somedayMaybeItemId: params.somedayMaybeItemId,
      })

      return {
        id: attachmentId,
        fileName: params.file.name,
        fileSize: params.file.size,
        mimeType: params.file.type || 'application/octet-stream',
      }
    } catch (e) {
      const err = e instanceof Error ? e : new Error('Unknown error')
      setError(err)
      throw err
    } finally {
      setIsPending(false)
    }
  }

  return {
    mutate,
    mutateAsync: mutate,
    isPending,
    error,
    isOfflineReady: attachmentQueue !== null,
  }
}

/**
 * Hook to delete an attachment.
 * Deletes directly from PowerSync, which syncs to backend.
 */
export function useDeleteAttachment() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (id: string) => {
    setIsPending(true)
    try {
      await db.execute(`DELETE FROM Attachments WHERE id = ?`, [id])
    } finally {
      setIsPending(false)
    }
  }

  return { mutate, mutateAsync: mutate, isPending }
}
