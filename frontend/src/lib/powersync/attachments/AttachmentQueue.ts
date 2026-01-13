import { AbstractAttachmentQueue, AttachmentState, EncodingType } from '@powersync/attachments'
import type { AttachmentRecord } from '@powersync/attachments'


/**
 * Attachment queue for syncing file attachments with the backend.
 *
 * Watches the Attachments table in PowerSync for attachment IDs that need syncing.
 * When a new attachment is created locally, it queues it for upload.
 * When an attachment exists on the server but not locally, it queues it for download.
 */
export class AttachmentQueue extends AbstractAttachmentQueue {
  /**
   * Watch for attachment IDs in our Attachments table that need syncing.
   * Returns all attachment IDs so the queue can determine which need upload/download.
   */
  onAttachmentIdsChange(onUpdate: (ids: string[]) => void): void {
    this.powersync.watch(
      `SELECT id FROM Attachments WHERE id IS NOT NULL`,
      [],
      {
        onResult: (result) => {
          const ids = result.rows?._array.map((r: { id: string }) => r.id) ?? []
          onUpdate(ids)
        },
      }
    )
  }

  /**
   * Create a new attachment record for the queue.
   * Called when an attachment ID is found but no queue record exists.
   */
  async newAttachmentRecord(record?: Partial<AttachmentRecord>): Promise<AttachmentRecord> {
    // If we have an ID, try to get metadata from the Attachments table
    if (record?.id) {
      const attachment = await this.powersync.get<{
        id: string
        fileName: string
        mimeType: string | null
        fileSize: number | null
        filePath: string | null
      }>(`SELECT id, fileName, mimeType, fileSize, filePath FROM Attachments WHERE id = ?`, [
        record.id,
      ])

      if (attachment) { // eslint-disable-line @typescript-eslint/no-unnecessary-condition -- get() may throw or return null
        const extension = attachment.fileName.split('.').pop() || ''
        const filename = `${attachment.id}.${extension}`

        // Determine initial state based on whether file exists locally
        // If filePath starts with 'local://', it was created offline and needs upload
        // Otherwise, it exists on server and may need download
        const needsUpload = attachment.filePath?.startsWith('local://') ?? false

        return {
          id: attachment.id,
          filename,
          media_type: attachment.mimeType ?? 'application/octet-stream',
          size: attachment.fileSize ?? undefined,
          state: needsUpload ? AttachmentState.QUEUED_UPLOAD : AttachmentState.QUEUED_DOWNLOAD,
          ...record,
        }
      }
    }

    // Fallback for new attachments without existing record
    const id = record?.id ?? crypto.randomUUID()
    const filename = record?.filename ?? `${id}.bin`

    return {
      id,
      filename,
      media_type: record?.media_type ?? 'application/octet-stream',
      state: AttachmentState.QUEUED_UPLOAD,
      ...record,
    }
  }

  /**
   * Save a new attachment to the queue for uploading.
   * Call this after writing the file to local storage.
   */
  async saveAttachment(
    file: File,
    metadata: {
      inboxItemId?: string
      actionItemId?: string
      projectId?: string
      referenceItemId?: string
      somedayMaybeItemId?: string
    }
  ): Promise<{ attachmentId: string; localUri: string }> {
    const attachmentId = crypto.randomUUID()
    const extension = file.name.split('.').pop() || ''
    const filename = `${attachmentId}.${extension}`
    const localUri = this.getLocalFilePathSuffix(filename)

    // Write file to local storage
    const base64 = await this.fileToBase64(file)
    await this.storage.writeFile(this.getLocalUri(localUri), base64, { encoding: EncodingType.Base64 })

    // Create attachment record in PowerSync (this triggers sync to backend)
    await this.powersync.execute(
      `INSERT INTO Attachments (id, fileName, filePath, type, mimeType, fileSize, inboxItemId, actionItemId, projectId, referenceItemId, somedayMaybeItemId, createdAt, modifiedAt)
       VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)`,
      [
        attachmentId,
        file.name,
        `local://${localUri}`, // Mark as local, will be updated after upload
        0, // AttachmentType.File
        file.type || 'application/octet-stream',
        file.size,
        metadata.inboxItemId ?? null,
        metadata.actionItemId ?? null,
        metadata.projectId ?? null,
        metadata.referenceItemId ?? null,
        metadata.somedayMaybeItemId ?? null,
        new Date().toISOString(),
        new Date().toISOString(),
      ]
    )

    // Queue for upload
    await this.saveToQueue({
      id: attachmentId,
      filename,
      local_uri: localUri,
      size: file.size,
      media_type: file.type || 'application/octet-stream',
      state: AttachmentState.QUEUED_UPLOAD,
    })

    return { attachmentId, localUri }
  }

  private fileToBase64(file: File): Promise<string> {
    return new Promise((resolve, reject) => {
      const reader = new FileReader()
      reader.onload = () => {
        const result = reader.result as string
        // Remove data URL prefix (e.g., "data:image/png;base64,")
        const base64 = result.split(',')[1]
        resolve(base64)
      }
      reader.onerror = () => reject(reader.error)
      reader.readAsDataURL(file)
    })
  }
}
