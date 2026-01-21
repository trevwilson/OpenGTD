import { PowerSyncDatabase, WASQLiteOpenFactory, WASQLiteVFS } from '@powersync/web'
import { AttachmentQueue, AttachmentStorageAdapter } from './attachments'
import { BackendConnector } from './connector'
import { AppSchema } from './schema'

let powerSyncInstance: PowerSyncDatabase | null = null
let attachmentQueueInstance: AttachmentQueue | null = null

/**
 * Check if running in E2E test mode.
 * Detected via URL hash parameter: #/path?e2e=true
 */
function isE2ETestMode(): boolean {
  if (typeof window === 'undefined') return false
  // Check both search params and hash params (for hash router)
  const hashParts = window.location.hash.split('?')
  if (hashParts.length > 1) {
    const hashParams = new URLSearchParams(hashParts[1])
    if (hashParams.get('e2e') === 'true') return true
  }
  const params = new URLSearchParams(window.location.search)
  return params.get('e2e') === 'true'
}

/**
 * Get the singleton PowerSyncDatabase instance, creating and initializing it if it does not exist.
 *
 * When running in E2E test mode, a unique database filename is used to avoid stale state and the instance
 * is configured to enable uploads while skipping live sync downloads. The function also initializes
 * attachment support and the attachment upload queue with error handling that may clean up orphaned attachments.
 *
 * @returns The initialized `PowerSyncDatabase` singleton
 */
export async function getPowerSync(): Promise<PowerSyncDatabase> {
  if (powerSyncInstance) {
    return powerSyncInstance
  }

  const isTestMode = isE2ETestMode()

  // Create the database with our schema
  // In test mode, use unique name to start fresh each test run
  // Enable debugMode in development to log SQL queries on Chrome's Performance timeline
  const isDev = import.meta.env.DEV
  const dbFilename = isTestMode ? `opengtd-e2e-${Date.now()}.db` : 'opengtd.db'

  // Use WASQLiteOpenFactory with OPFSCoopSyncVFS for multi-tab support
  // This uses SharedWorker to coordinate database access across browser tabs
  const enableMultiTabs = typeof SharedWorker !== 'undefined'

  powerSyncInstance = new PowerSyncDatabase({
    schema: AppSchema,
    database: new WASQLiteOpenFactory({
      dbFilename,
      vfs: WASQLiteVFS.OPFSCoopSyncVFS,
      flags: {
        enableMultiTabs,
      },
      debugMode: isDev && !isTestMode,
    }),
    flags: {
      enableMultiTabs,
    },
  })

  if (isTestMode) {
    // E2E mode: Use a connector that uploads to backend API but doesn't sync download
    // Configure PowerSync URL to fail fast so sync stream doesn't block
    const connector = new BackendConnector({
      powerSyncUrl: 'http://0.0.0.0:1' // Invalid URL - sync will fail but uploads work
    })

    // Connect enables uploadData() which makes direct API calls to backend
    // Sync stream will fail to connect (expected) but doesn't block app
    await powerSyncInstance.connect(connector)

    console.log('[E2E] PowerSync in test mode - uploads enabled, sync disabled')
  } else {
    // Normal mode: Full sync connection
    const connector = new BackendConnector()
    await powerSyncInstance.connect(connector)
  }

  // Initialize attachment queue for offline attachment support
  const storage = new AttachmentStorageAdapter()
  attachmentQueueInstance = new AttachmentQueue({
    powersync: powerSyncInstance,
    storage,
    // Use different table name to avoid conflict with our Attachments entity table
    attachmentTableName: 'attachment_queue',
    // Handle upload errors gracefully - stop retrying orphaned attachments
    onUploadError: async (attachment, exception) => {
      const errorMessage = exception instanceof Error ? exception.message : String(exception)
      console.error(`Attachment upload error for ${attachment.id}:`, errorMessage)

      // Check if this is likely an orphaned attachment (parent entity deleted)
      const isOrphanError =
        /foreign key|constraint|not found|404|violates/i.test(errorMessage) ||
        /Upload failed: 4\d\d|Upload failed: 500/.test(errorMessage)

      if (isOrphanError) {
        console.warn(`Stopping retry for orphaned attachment ${attachment.id}`)
        // Clean up the orphaned attachment from the Attachments table
        try {
          await powerSyncInstance!.execute('DELETE FROM Attachments WHERE id = ?', [attachment.id])
          console.log(`Cleaned up orphaned attachment record: ${attachment.id}`)
        } catch (cleanupError) {
          console.error(`Failed to clean up orphaned attachment ${attachment.id}:`, cleanupError)
        }
        return { retry: false }
      }

      // For other errors (e.g., network issues), allow retry
      return { retry: true }
    },
  })
  await attachmentQueueInstance.init()

  return powerSyncInstance
}

/**
 * Get the attachment queue for managing offline attachments.
 * Returns null if PowerSync hasn't been initialized yet.
 */
export function getAttachmentQueue(): AttachmentQueue | null {
  return attachmentQueueInstance
}

/**
 * Close the PowerSync database connection and attachment queue.
 */
export async function closePowerSync(): Promise<void> {
  if (attachmentQueueInstance) {
    await attachmentQueueInstance.clearQueue()
    attachmentQueueInstance = null
  }
  if (powerSyncInstance) {
    await powerSyncInstance.disconnectAndClear()
    powerSyncInstance = null
  }
}