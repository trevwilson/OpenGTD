import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'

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
  const { data, isLoading, error, refetch } = useQuery({
    queryKey: ['admin', 'stats'],
    queryFn: async () => {
      const response = await fetch(`${API_URL}/stats`)
      if (!response.ok) throw new Error('Failed to fetch database stats')
      return response.json() as Promise<DatabaseStats>
    },
  })

  return {
    stats: data ?? null,
    isLoading,
    error,
    refetch,
  }
}

/**
 * Hook to seed the database with test data.
 */
export function useSeedDatabase() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (option: SeedOption) => {
      const response = await fetch(`${API_URL}/seed/${option}`, {
        method: 'POST',
      })
      if (!response.ok) throw new Error(`Failed to seed database with ${option} data`)
      return response.json() as Promise<{ message: string }>
    },
    onSuccess: () => {
      queryClient.invalidateQueries()
    },
  })
}

/**
 * Hook to clear all database data.
 */
export function useClearDatabase() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async () => {
      const response = await fetch(`${API_URL}/clear`, {
        method: 'POST',
      })
      if (!response.ok) throw new Error('Failed to clear database')
      return response.json() as Promise<{ message: string }>
    },
    onSuccess: () => {
      queryClient.invalidateQueries()
    },
  })
}

/**
 * Hook to reset the database and seed with new data.
 */
export function useResetAndSeed() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (option: SeedOption) => {
      const response = await fetch(`${API_URL}/reset/${option}`, {
        method: 'POST',
      })
      if (!response.ok) throw new Error(`Failed to reset and seed with ${option} data`)
      return response.json() as Promise<{ message: string }>
    },
    onSuccess: () => {
      queryClient.invalidateQueries()
    },
  })
}

/**
 * Hook to export the database to JSON.
 */
export function useExportDatabase() {
  return useMutation({
    mutationFn: async () => {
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
    },
  })
}

/**
 * Hook to import database from JSON.
 */
export function useImportDatabase() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (jsonData: string) => {
      const response = await fetch(`${API_URL}/import`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: jsonData,
      })
      if (!response.ok) throw new Error('Failed to import database')
      return response.json() as Promise<{ message: string }>
    },
    onSuccess: () => {
      queryClient.invalidateQueries()
    },
  })
}
