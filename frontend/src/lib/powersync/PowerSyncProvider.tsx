import { type ReactNode, useEffect, useState } from 'react'
import { PowerSyncContext } from '@powersync/react'
import { type PowerSyncDatabase } from '@powersync/web'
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

    void init()

    return () => {
      mounted = false
    }
  }, [])

  if (error) {
    return (
      <div className="theme-ink-refined ir-fullscreen-message ir-fullscreen-error">
        <div className="ir-fullscreen-content">
          <h1 className="ir-fullscreen-title">Database Error</h1>
          <p className="ir-fullscreen-text">{error.message}</p>
        </div>
      </div>
    )
  }

  if (!db) {
    return (
      <div className="theme-ink-refined ir-fullscreen-message">
        <div className="ir-fullscreen-content">
          <div className="ir-spinner ir-spinner-lg" />
          <p className="ir-fullscreen-text">Initializing database...</p>
        </div>
      </div>
    )
  }

  return <PowerSyncContext.Provider value={db}>{children}</PowerSyncContext.Provider>
}
