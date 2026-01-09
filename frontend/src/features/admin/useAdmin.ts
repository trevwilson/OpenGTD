import { useState, useCallback, useEffect } from 'react'

const API_URL = '/api/admin'

export interface DatabaseStats {
  inboxItems: number
  unprocessedInboxItems: number
  projects: number
  activeProjects: number
  actionItems: number
  activeActions: number
  nextActions: number
  somedayMaybeItems: number
  referenceItems: number
  tags: number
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
      const response = await fetch(`${API_URL}/stats`)
      if (!response.ok) throw new Error('Failed to fetch database stats')
      setStats(await response.json())
    } catch (e) {
      setError(e instanceof Error ? e : new Error('Unknown error'))
    } finally {
      setIsLoading(false)
    }
  }, [])

  useEffect(() => {
    refetch()
  }, [refetch])

  return {
    stats,
    isLoading,
    error,
    refetch,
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
      const response = await fetch(`${API_URL}/export`)
      if (!response.ok) throw new Error('Failed to export database')
      const json = await response.text()

      // Trigger download
      const blob = new Blob([json], { type: 'application/json' })
      const url = URL.createObjectURL(blob)
      const a = document.createElement('a')
      a.href = url
      a.download = `gtdapp-database-${new Date().toISOString().replace(/[:.]/g, '-')}.json`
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
        headers: { 'Content-Type': 'application/json' },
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
