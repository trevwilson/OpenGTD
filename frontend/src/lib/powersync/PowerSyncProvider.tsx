import { PowerSyncContext } from '@powersync/react'
import { PowerSyncDatabase } from '@powersync/web'
import { type ReactNode, useEffect, useState } from 'react'
import { getPowerSync } from './client'

interface PowerSyncProviderProps {
  children: ReactNode
}

export function PowerSyncProvider({ children }: PowerSyncProviderProps) {
  const [db, setDb] = useState<PowerSyncDatabase | null>(null)
  const [error, setError] = useState<Error | null>(null)

  useEffect(() => {
    let mounted = true

    async function init() {
      try {
        const database = await getPowerSync()
        if (mounted) {
          setDb(database)
        }
      } catch (err) {
        if (mounted) {
          setError(err instanceof Error ? err : new Error('Failed to initialize PowerSync'))
        }
      }
    }

    init()

    return () => {
      mounted = false
    }
  }, [])

  if (error) {
    return (
      <div className="flex items-center justify-center min-h-screen bg-ir-bg text-ir-danger">
        <div className="text-center p-4">
          <h1 className="text-xl font-semibold mb-2">Database Error</h1>
          <p className="text-ir-text-secondary">{error.message}</p>
        </div>
      </div>
    )
  }

  if (!db) {
    return (
      <div className="flex items-center justify-center min-h-screen bg-ir-bg text-ir-text">
        <div className="text-center">
          <div className="ir-spinner ir-spinner-lg mx-auto mb-4" />
          <p className="text-ir-text-secondary">Initializing database...</p>
        </div>
      </div>
    )
  }

  return <PowerSyncContext.Provider value={db}>{children}</PowerSyncContext.Provider>
}
