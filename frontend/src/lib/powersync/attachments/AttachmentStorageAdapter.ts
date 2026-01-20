import type { StorageAdapter, EncodingType } from '@powersync/attachments'
import { isElectron, getElectronToken } from '@/lib/electron'

const DB_NAME = 'opengtd-attachments'
const DB_VERSION = 1
const STORE_NAME = 'files'
const API_URL = '/api/attachments'
const SKIP_AUTH = import.meta.env.VITE_SKIP_AUTH === 'true'
const API_KEY = import.meta.env.VITE_API_KEY || ''

// Get auth headers for API requests
async function getAuthHeaders(): Promise<Record<string, string>> {
  const headers: Record<string, string> = {}
  if (SKIP_AUTH) {
    if (API_KEY) {
      headers['X-API-Key'] = API_KEY
    }
  } else {
    if (isElectron()) {
      const token = await getElectronToken()
      if (token) {
        headers['Authorization'] = `Bearer ${token}`
      }
    } else {
      const clerkToken = await window.Clerk?.session?.getToken()
      if (clerkToken) {
        headers['Authorization'] = `Bearer ${clerkToken}`
      }
    }
  }
  return headers
}

/**
 * Storage adapter for PowerSync attachments.
 * Handles both local storage (IndexedDB) and remote storage (API).
 */
export class AttachmentStorageAdapter implements StorageAdapter {
  private dbPromise: Promise<IDBDatabase> | null = null
  private storageDir = 'attachments/'

  private async getDb(): Promise<IDBDatabase> {
    if (!this.dbPromise) {
      this.dbPromise = new Promise((resolve, reject) => {
        const request = indexedDB.open(DB_NAME, DB_VERSION)

        request.onerror = () => reject(request.error)
        request.onsuccess = () => resolve(request.result)

        request.onupgradeneeded = (event) => {
          const db = (event.target as IDBOpenDBRequest).result
          if (!db.objectStoreNames.contains(STORE_NAME)) {
            db.createObjectStore(STORE_NAME, { keyPath: 'path' })
          }
        }
      })
    }
    return this.dbPromise
  }

  getUserStorageDirectory(): string {
    return this.storageDir
  }

  /**
   * Upload file to remote server.
   * Called by PowerSync when syncing attachments.
   */
  async uploadFile(
    filePath: string,
    data: ArrayBuffer,
    options?: { mediaType?: string }
  ): Promise<void> {
    // Extract attachment ID from file path (e.g., "attachments/abc-123.jpg" -> "abc-123")
    const filename = filePath.split('/').pop() || filePath
    const attachmentId = filename.split('.')[0]

    // Create a File object from the ArrayBuffer
    const blob = new Blob([data], { type: options?.mediaType || 'application/octet-stream' })
    const file = new File([blob], filename, { type: options?.mediaType })

    const formData = new FormData()
    formData.append('file', file)
    formData.append('attachmentId', attachmentId)

    const response = await fetch(`${API_URL}/upload-sync`, {
      method: 'POST',
      headers: await getAuthHeaders(),
      body: formData,
    })

    if (!response.ok) {
      const text = await response.text()
      throw new Error(`Upload failed: ${response.status} ${text}`)
    }
  }

  /**
   * Download file from remote server.
   * Called by PowerSync when syncing attachments.
   */
  async downloadFile(filePath: string): Promise<Blob> {
    // Extract attachment ID from file path
    const filename = filePath.split('/').pop() || filePath
    const attachmentId = filename.split('.')[0]

    const response = await fetch(`${API_URL}/${attachmentId}/download`, {
      headers: await getAuthHeaders(),
    })

    if (!response.ok) {
      throw new Error(`Download failed: ${response.status}`)
    }

    return response.blob()
  }

  /**
   * Write file to local IndexedDB storage.
   */
  async writeFile(
    fileUri: string,
    base64Data: string,
    options?: { encoding?: EncodingType }
  ): Promise<void> {
    const db = await this.getDb()
    const data =
      options?.encoding === 'base64'
        ? this.base64ToArrayBuffer(base64Data)
        : new TextEncoder().encode(base64Data)

    return new Promise((resolve, reject) => {
      const tx = db.transaction(STORE_NAME, 'readwrite')
      const store = tx.objectStore(STORE_NAME)
      const request = store.put({ path: fileUri, data })

      request.onerror = () => reject(request.error)
      request.onsuccess = () => resolve()
    })
  }

  /**
   * Read file from local IndexedDB storage.
   */
  async readFile(
    fileUri: string,
    _options?: { encoding?: EncodingType; mediaType?: string }
  ): Promise<ArrayBuffer> {
    const db = await this.getDb()

    return new Promise((resolve, reject) => {
      const tx = db.transaction(STORE_NAME, 'readonly')
      const store = tx.objectStore(STORE_NAME)
      const request = store.get(fileUri)

      request.onerror = () => reject(request.error)
      request.onsuccess = () => {
        if (!request.result) {
          reject(new Error(`File not found: ${fileUri}`))
          return
        }
        resolve(request.result.data)
      }
    })
  }

  /**
   * Delete file from local IndexedDB storage.
   */
  async deleteFile(uri: string, _options?: { filename?: string }): Promise<void> {
    const db = await this.getDb()

    return new Promise((resolve, reject) => {
      const tx = db.transaction(STORE_NAME, 'readwrite')
      const store = tx.objectStore(STORE_NAME)
      const request = store.delete(uri)

      request.onerror = () => reject(request.error)
      request.onsuccess = () => resolve()
    })
  }

  /**
   * Check if file exists in local IndexedDB storage.
   */
  async fileExists(fileUri: string): Promise<boolean> {
    const db = await this.getDb()

    return new Promise((resolve, reject) => {
      const tx = db.transaction(STORE_NAME, 'readonly')
      const store = tx.objectStore(STORE_NAME)
      const request = store.getKey(fileUri)

      request.onerror = () => reject(request.error)
      request.onsuccess = () => resolve(request.result !== undefined)
    })
  }

  /**
   * Make directory - no-op for IndexedDB (flat storage).
   */
  async makeDir(_uri: string): Promise<void> {
    // IndexedDB is flat, no directories needed
  }

  /**
   * Copy file within local IndexedDB storage.
   */
  async copyFile(sourceUri: string, targetUri: string): Promise<void> {
    const data = await this.readFile(sourceUri)
    const db = await this.getDb()

    return new Promise((resolve, reject) => {
      const tx = db.transaction(STORE_NAME, 'readwrite')
      const store = tx.objectStore(STORE_NAME)
      const request = store.put({ path: targetUri, data })

      request.onerror = () => reject(request.error)
      request.onsuccess = () => resolve()
    })
  }

  private base64ToArrayBuffer(base64: string): ArrayBuffer {
    const binaryString = atob(base64)
    const bytes = new Uint8Array(binaryString.length)
    for (let i = 0; i < binaryString.length; i++) {
      bytes[i] = binaryString.charCodeAt(i)
    }
    return bytes.buffer
  }
}
