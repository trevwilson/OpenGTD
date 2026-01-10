import { usePowerSync, useQuery as usePowerSyncQuery } from '@powersync/react'
import { useState } from 'react'
import type { AttachmentDto } from '@/types'

const API_URL = '/api/attachments'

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

function mapRowToDto(row: AttachmentRow): AttachmentDto {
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
  const { data, isLoading, error } = usePowerSyncQuery<AttachmentRow>(
    inboxItemId
      ? `SELECT * FROM Attachments WHERE inboxItemId = ? ORDER BY createdAt DESC`
      : `SELECT * FROM Attachments WHERE 1 = 0`, // No results when no ID
    inboxItemId ? [inboxItemId] : []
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
  const { data, isLoading, error } = usePowerSyncQuery<AttachmentRow>(
    actionItemId
      ? `SELECT * FROM Attachments WHERE actionItemId = ? ORDER BY createdAt DESC`
      : `SELECT * FROM Attachments WHERE 1 = 0`,
    actionItemId ? [actionItemId] : []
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
  const { data, isLoading, error } = usePowerSyncQuery<AttachmentRow>(
    projectId
      ? `SELECT * FROM Attachments WHERE projectId = ? ORDER BY createdAt DESC`
      : `SELECT * FROM Attachments WHERE 1 = 0`,
    projectId ? [projectId] : []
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
  const { data, isLoading, error } = usePowerSyncQuery<AttachmentRow>(
    referenceItemId
      ? `SELECT * FROM Attachments WHERE referenceItemId = ? ORDER BY createdAt DESC`
      : `SELECT * FROM Attachments WHERE 1 = 0`,
    referenceItemId ? [referenceItemId] : []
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
  const { data, isLoading, error } = usePowerSyncQuery<AttachmentRow>(
    somedayMaybeItemId
      ? `SELECT * FROM Attachments WHERE somedayMaybeItemId = ? ORDER BY createdAt DESC`
      : `SELECT * FROM Attachments WHERE 1 = 0`,
    somedayMaybeItemId ? [somedayMaybeItemId] : []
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

/**
 * Hook to upload a file attachment via REST API.
 * Files are uploaded to the server which stores them and creates the attachment record.
 * PowerSync will then sync the attachment metadata back down.
 */
export function useUploadAttachment() {
  const [isPending, setIsPending] = useState(false)
  const [error, setError] = useState<Error | null>(null)

  const mutate = async (params: UploadAttachmentParams) => {
    setIsPending(true)
    setError(null)
    try {
      const formData = new FormData()
      formData.append('file', params.file)

      if (params.inboxItemId) formData.append('inboxItemId', params.inboxItemId)
      if (params.actionItemId) formData.append('actionItemId', params.actionItemId)
      if (params.projectId) formData.append('projectId', params.projectId)
      if (params.referenceItemId) formData.append('referenceItemId', params.referenceItemId)
      if (params.somedayMaybeItemId) formData.append('somedayMaybeItemId', params.somedayMaybeItemId)

      const response = await fetch(`${API_URL}/upload`, {
        method: 'POST',
        body: formData,
      })

      if (!response.ok) {
        const text = await response.text()
        throw new Error(text || 'Failed to upload attachment')
      }

      return (await response.json()) as AttachmentDto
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
