import { useState, useCallback, useEffect } from 'react'
import { useQuery, useStatus, usePowerSync } from '@powersync/react'
import { isElectron, getElectronToken } from '@/lib/electron'
import { createRowComparator } from '@/lib/powersync'

// Use configured API URL for admin endpoints
const BASE_API_URL = import.meta.env.VITE_API_URL || '/api'
const API_URL = `${BASE_API_URL}/admin`
const API_KEY = import.meta.env.VITE_API_KEY || ''
const SKIP_AUTH = import.meta.env.VITE_SKIP_AUTH === 'true'

// Helper to get auth token from Clerk (web) or stored token (Electron)
async function getAuthToken(): Promise<string | null> {
  if (isElectron()) {
    const token = await getElectronToken()
    return token ?? null
  }
  return await window.Clerk?.session?.getToken() ?? null
}

// Helper to build headers with authentication
async function getHeaders(contentType?: string): Promise<HeadersInit> {
  const headers: Record<string, string> = {}

  // Use API key in skip-auth mode, otherwise use Bearer token
  if (SKIP_AUTH) {
    if (API_KEY) {
      headers['X-API-Key'] = API_KEY
    }
  } else {
    const token = await getAuthToken()
    if (token) {
      headers['Authorization'] = `Bearer ${token}`
    }
  }

  if (contentType) {
    headers['Content-Type'] = contentType
  }
  return headers
}

/**
 * Statistics about database entity counts.
 */
export interface DatabaseStats {
  /** Total number of inbox items. */
  inboxItems: number
  /** Number of unprocessed inbox items. */
  unprocessedInboxItems: number
  /** Total number of projects. */
  projects: number
  /** Number of active (non-completed/cancelled) projects. */
  activeProjects: number
  /** Total number of action items. */
  actionItems: number
  /** Number of active (non-completed/cancelled) actions. */
  activeActions: number
  /** Number of actions marked as next actions. */
  nextActions: number
  /** Total number of someday/maybe items. */
  somedayMaybeItems: number
  /** Total number of reference items. */
  referenceItems: number
  /** Total number of tags. */
  tags: number
  /** Total number of task dependencies. */
  taskDependencies: number
}

export type SeedOption = 'minimal' | 'comprehensive' | 'uitesting' | 'loadtesting' | 'none'

/**
 * Hook to fetch database statistics.
 */
export function useDatabaseStats() {
  const [stats, setStats] = useState<DatabaseStats | null>(null)
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState<Error | null>(null)

  const refetch = useCallback(async () => {
    setIsLoading(true)
    setError(null)
    try {
      const response = await fetch(`${API_URL}/stats`, { headers: await getHeaders() })
      if (!response.ok) throw new Error('Failed to fetch database stats')
      setStats(await response.json())
    } catch (e) {
      setError(e instanceof Error ? e : new Error('Unknown error'))
    } finally {
      setIsLoading(false)
    }
  }, [])

  useEffect(() => {
    void refetch()
  }, [refetch])

  return {
    stats,
    isLoading,
    error,
    refetch,
  }
}

// Status enum values from backend
const PROJECT_STATUS_ACTIVE = 0
const ACTION_STATUS_ACTIVE = 0

/**
 * Hook to fetch database statistics from local PowerSync database.
 * Returns reactive counts that update when sync occurs.
 */

// Stats comparator - use JSON serialization of all counts
const statsComparator = createRowComparator<{
  inboxItems: number
  projects: number
  activeProjects: number
  actionItems: number
  activeActions: number
  nextActions: number
  somedayMaybeItems: number
  referenceItems: number
  tags: number
  taskDependencies: number
}>((item) => JSON.stringify(item))

export function useLocalDatabaseStats() {
  const { data, isLoading, error } = useQuery<{
    inboxItems: number
    projects: number
    activeProjects: number
    actionItems: number
    activeActions: number
    nextActions: number
    somedayMaybeItems: number
    referenceItems: number
    tags: number
    taskDependencies: number
  }>(
    `SELECT
      (SELECT COUNT(*) FROM InboxItems) as inboxItems,
      (SELECT COUNT(*) FROM Projects) as projects,
      (SELECT COUNT(*) FROM Projects WHERE status = ${PROJECT_STATUS_ACTIVE}) as activeProjects,
      (SELECT COUNT(*) FROM ActionItems) as actionItems,
      (SELECT COUNT(*) FROM ActionItems WHERE status = ${ACTION_STATUS_ACTIVE}) as activeActions,
      (SELECT COUNT(*) FROM ActionItems WHERE isNextAction = 1 AND status = ${ACTION_STATUS_ACTIVE}) as nextActions,
      (SELECT COUNT(*) FROM SomedayMaybeItems) as somedayMaybeItems,
      (SELECT COUNT(*) FROM ReferenceItems) as referenceItems,
      (SELECT COUNT(*) FROM Tags) as tags,
      (SELECT COUNT(*) FROM TaskDependencies) as taskDependencies`,
    [],
    { rowComparator: statsComparator }
  )

  const row = data[0]
  // eslint-disable-next-line @typescript-eslint/no-unnecessary-condition -- defensive runtime check
  const stats: DatabaseStats | null = row
    ? {
        inboxItems: row.inboxItems,
        unprocessedInboxItems: row.inboxItems, // All inbox items are unprocessed
        projects: row.projects,
        activeProjects: row.activeProjects,
        actionItems: row.actionItems,
        activeActions: row.activeActions,
        nextActions: row.nextActions,
        somedayMaybeItems: row.somedayMaybeItems,
        referenceItems: row.referenceItems,
        tags: row.tags,
        taskDependencies: row.taskDependencies,
      }
    : null

  return {
    stats,
    isLoading,
    error: error ? new Error(String(error)) : null,
  }
}

/**
 * PowerSync synchronization status information.
 */
export interface SyncStatusInfo {
  /** Whether currently connected to PowerSync service. */
  connected: boolean
  /** Whether currently attempting to connect. */
  connecting: boolean
  /** Whether initial sync has completed. */
  hasSynced: boolean | undefined
  /** Timestamp of last successful sync. */
  lastSyncedAt: Date | undefined
  /** Whether currently downloading changes from server. */
  downloading: boolean
  /** Whether currently uploading local changes. */
  uploading: boolean
  /** Error message if download failed. */
  downloadError: string | undefined
  /** Error message if upload failed. */
  uploadError: string | undefined
  /** Number of local changes waiting to be uploaded. */
  pendingUploads: number
}

/**
 * Hook to get PowerSync sync status information.
 * Provides connection status, sync state, errors, and pending upload count.
 */
export function useSyncStatus(): SyncStatusInfo {
  const status = useStatus()
  const db = usePowerSync()
  const [pendingUploads, setPendingUploads] = useState(0)

  // Check for pending uploads periodically
  useEffect(() => {
    let mounted = true

    async function checkPending() {
      try {
        const batch = await db.getCrudBatch(1000)
        if (mounted) {
          setPendingUploads(batch?.crud.length ?? 0)
        }
      } catch {
        // Ignore errors - just means we can't check pending count
      }
    }

    void checkPending()
    const interval = setInterval(() => void checkPending(), 2000)

    return () => {
      mounted = false
      clearInterval(interval)
    }
  }, [db])

  // PowerSync Cloud may report connected=false even when synced
  // Use hasSynced as a more reliable indicator
  const isConnected = status.connected || status.hasSynced === true
  const isConnecting = status.connecting && !status.hasSynced

  return {
    connected: isConnected,
    connecting: isConnecting,
    hasSynced: status.hasSynced,
    lastSyncedAt: status.lastSyncedAt,
    downloading: status.dataFlowStatus.downloading ?? false,
    uploading: status.dataFlowStatus.uploading ?? false,
    downloadError: status.dataFlowStatus.downloadError?.message,
    uploadError: status.dataFlowStatus.uploadError?.message,
    pendingUploads,
  }
}

/**
 * Hook to seed the database with test data.
 */
export function useSeedDatabase() {
  const [isPending, setIsPending] = useState(false)
  const [error, setError] = useState<Error | null>(null)

  const mutate = async (option: SeedOption) => {
    setIsPending(true)
    setError(null)
    try {
      const response = await fetch(`${API_URL}/seed/${option}`, {
        method: 'POST',
        headers: await getHeaders(),
      })
      if (!response.ok) throw new Error(`Failed to seed database with ${option} data`)
      return response.json() as Promise<{ message: string }>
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
 * Hook to clear all database data.
 */
export function useClearDatabase() {
  const [isPending, setIsPending] = useState(false)
  const [error, setError] = useState<Error | null>(null)

  const mutate = async () => {
    setIsPending(true)
    setError(null)
    try {
      const response = await fetch(`${API_URL}/clear`, {
        method: 'POST',
        headers: await getHeaders(),
      })
      if (!response.ok) throw new Error('Failed to clear database')
      return response.json() as Promise<{ message: string }>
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
 * Hook to reset the database and seed with new data.
 */
export function useResetAndSeed() {
  const [isPending, setIsPending] = useState(false)
  const [error, setError] = useState<Error | null>(null)

  const mutate = async (option: SeedOption) => {
    setIsPending(true)
    setError(null)
    try {
      const response = await fetch(`${API_URL}/reset/${option}`, {
        method: 'POST',
        headers: await getHeaders(),
      })
      if (!response.ok) throw new Error(`Failed to reset and seed with ${option} data`)
      return response.json() as Promise<{ message: string }>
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
 * Hook to export the database to JSON.
 */
export function useExportDatabase() {
  const [isPending, setIsPending] = useState(false)
  const [error, setError] = useState<Error | null>(null)

  const mutate = async () => {
    setIsPending(true)
    setError(null)
    try {
      const response = await fetch(`${API_URL}/export`, { headers: await getHeaders() })
      if (!response.ok) throw new Error('Failed to export database')
      const json = await response.text()

      // Trigger download
      const blob = new Blob([json], { type: 'application/json' })
      const url = URL.createObjectURL(blob)
      const a = document.createElement('a')
      a.href = url
      a.download = `opengtd-database-${new Date().toISOString().replace(/[:.]/g, '-')}.json`
      document.body.appendChild(a)
      a.click()
      document.body.removeChild(a)
      URL.revokeObjectURL(url)

      return { message: 'Database exported successfully' }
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
 * Hook to import database from JSON.
 */
export function useImportDatabase() {
  const [isPending, setIsPending] = useState(false)
  const [error, setError] = useState<Error | null>(null)

  const mutate = async (jsonData: string) => {
    setIsPending(true)
    setError(null)
    try {
      const response = await fetch(`${API_URL}/import`, {
        method: 'POST',
        headers: await getHeaders('application/json'),
        body: jsonData,
      })
      if (!response.ok) throw new Error('Failed to import database')
      return response.json() as Promise<{ message: string }>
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
