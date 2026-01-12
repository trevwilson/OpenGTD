import { useRef, useState } from 'react'
import type { Attachment } from '@/types'
import { useUploadAttachment, useDeleteAttachment } from './useAttachments'

interface AttachmentListProps {
  attachments: Attachment[]
  label?: string
  showEmpty?: boolean
  // Entity IDs - set one to enable upload for that entity type
  inboxItemId?: string
  actionItemId?: string
  projectId?: string
  referenceItemId?: string
  somedayMaybeItemId?: string
  onDelete?: (attachment: Attachment) => void
}

function formatFileSize(bytes: number): string {
  const sizes = ['B', 'KB', 'MB', 'GB']
  if (bytes === 0) return '0 B'
  const i = Math.floor(Math.log(bytes) / Math.log(1024))
  return `${(bytes / Math.pow(1024, i)).toFixed(1)} ${sizes[i]}`
}

export function AttachmentList({
  attachments,
  label,
  showEmpty = false,
  inboxItemId,
  actionItemId,
  projectId,
  referenceItemId,
  somedayMaybeItemId,
  onDelete,
}: AttachmentListProps) {
  const fileInputRef = useRef<HTMLInputElement>(null)
  const uploadAttachment = useUploadAttachment()
  const deleteAttachment = useDeleteAttachment()
  const [isUploading, setIsUploading] = useState(false)

  const allowUpload = !!(inboxItemId || actionItemId || projectId || referenceItemId || somedayMaybeItemId)

  // Hide completely if no attachments and not showing empty state and no upload allowed
  if (attachments.length === 0 && !showEmpty && !allowUpload) {
    return null
  }

  const handleFileSelect = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const files = e.target.files
    if (!files || files.length === 0) return

    setIsUploading(true)
    try {
      for (const file of Array.from(files)) {
        if (file.size > 512 * 1024 * 1024) {
          console.warn(`Skipping file ${file.name}: exceeds 512MB limit`)
          continue
        }

        await uploadAttachment.mutateAsync({
          file,
          inboxItemId,
          actionItemId,
          projectId,
          referenceItemId,
          somedayMaybeItemId,
        })
      }
    } finally {
      setIsUploading(false)
      // Reset the input so the same file can be selected again
      if (fileInputRef.current) {
        fileInputRef.current.value = ''
      }
    }
  }

  const handleDelete = async (attachment: Attachment) => {
    await deleteAttachment.mutateAsync(attachment.id)
    onDelete?.(attachment)
  }

  return (
    <div className="attachment-list">
      {(label || allowUpload) && (
        <div className="attachment-list-header">
          {label && <div className="attachment-list-label">{label}</div>}
          {allowUpload && (
            <label className="attachment-upload-btn ir-btn ir-btn-ghost ir-btn-sm">
              <input
                ref={fileInputRef}
                type="file"
                multiple
                accept="*/*"
                style={{ display: 'none' }}
                onChange={handleFileSelect}
              />
              <svg
                width="14"
                height="14"
                viewBox="0 0 24 24"
                fill="none"
                stroke="currentColor"
                strokeWidth="2"
                strokeLinecap="round"
                strokeLinejoin="round"
              >
                <path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4" />
                <polyline points="17 8 12 3 7 8" />
                <line x1="12" y1="3" x2="12" y2="15" />
              </svg>
              Add File
            </label>
          )}
        </div>
      )}

      {isUploading && (
        <div className="attachment-uploading">
          <span className="ir-spinner ir-spinner-sm" /> Uploading...
        </div>
      )}

      {attachments.length === 0 && showEmpty && <div className="attachment-list-empty">No attachments</div>}

      {attachments.map((attachment) => (
        <div key={attachment.id} className="attachment-item">
          <a
            href={`/api/attachments/${attachment.id}/download`}
            className="attachment-link"
            target="_blank"
            rel="noopener noreferrer"
            download={attachment.fileName}
          >
            <span className="attachment-icon">&#x1F4CE;</span>
            <span className="attachment-name">{attachment.fileName}</span>
            {attachment.fileSize && <span className="attachment-size">{formatFileSize(attachment.fileSize)}</span>}
          </a>
          <button
            type="button"
            className="attachment-delete ir-btn ir-btn-ghost ir-btn-sm ir-btn-icon"
            title="Delete attachment"
            onClick={() => handleDelete(attachment)}
          >
            <svg
              width="14"
              height="14"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              strokeWidth="2"
              strokeLinecap="round"
              strokeLinejoin="round"
            >
              <polyline points="3 6 5 6 21 6" />
              <path d="M19 6v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6m3 0V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2" />
            </svg>
          </button>
        </div>
      ))}
    </div>
  )
}

export default AttachmentList
