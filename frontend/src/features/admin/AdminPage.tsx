import { useState, useRef, type ChangeEvent } from 'react'
import { IrPageWrapper, IrHeader, IrButton, IrAlert, IrSpinner } from '@/components/ir'
import {
  useDatabaseStats,
  useLocalDatabaseStats,
  useSyncStatus,
  useSeedDatabase,
  useClearDatabase,
  useResetAndSeed,
  useExportDatabase,
  useImportDatabase,
  type SeedOption,
} from './useAdmin'

export function AdminPage() {
  const { stats: backendStats, isLoading: backendLoading, refetch } = useDatabaseStats()
  const { stats: localStats, isLoading: localLoading } = useLocalDatabaseStats()
  const syncStatus = useSyncStatus()
  const seedMutation = useSeedDatabase()
  const clearMutation = useClearDatabase()
  const resetMutation = useResetAndSeed()
  const exportMutation = useExportDatabase()
  const importMutation = useImportDatabase()

  const [message, setMessage] = useState<{ text: string; isError: boolean } | null>(null)
  const [selectedFile, setSelectedFile] = useState<File | null>(null)
  const fileInputRef = useRef<HTMLInputElement>(null)

  const isOperating =
    seedMutation.isPending ||
    clearMutation.isPending ||
    resetMutation.isPending ||
    exportMutation.isPending ||
    importMutation.isPending

  const handleSeed = async (option: SeedOption) => {
    setMessage(null)
    try {
      await seedMutation.mutateAsync(option)
      setMessage({ text: `${option} seed data added successfully!`, isError: false })
      void refetch()
    } catch {
      setMessage({ text: `Failed to seed with ${option} data`, isError: true })
    }
  }

  const handleClear = async () => {
    setMessage(null)
    try {
      await clearMutation.mutateAsync()
      setMessage({ text: 'Database cleared successfully!', isError: false })
      void refetch()
    } catch {
      setMessage({ text: 'Failed to clear database', isError: true })
    }
  }

  const handleReset = async (option: SeedOption) => {
    setMessage(null)
    try {
      await resetMutation.mutateAsync(option)
      const label = option === 'none' ? 'empty state' : `${option} data`
      setMessage({ text: `Database reset and seeded with ${label}!`, isError: false })
      void refetch()
    } catch {
      setMessage({ text: `Failed to reset and seed with ${option}`, isError: true })
    }
  }

  const handleExport = async () => {
    setMessage(null)
    try {
      await exportMutation.mutateAsync()
      setMessage({ text: 'Database exported successfully!', isError: false })
    } catch {
      setMessage({ text: 'Failed to export database', isError: true })
    }
  }

  const handleFileSelect = (e: ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0]
    setSelectedFile(file ?? null)
  }

  const handleImport = async () => {
    if (!selectedFile) return
    setMessage(null)
    try {
      const text = await selectedFile.text()
      await importMutation.mutateAsync(text)
      setMessage({ text: 'Database imported successfully!', isError: false })
      setSelectedFile(null)
      if (fileInputRef.current) fileInputRef.current.value = ''
      void refetch()
    } catch {
      setMessage({ text: 'Failed to import database', isError: true })
    }
  }

  return (
    <IrPageWrapper>
      <IrHeader title="Seed Data Management" subtitle="Manage test data for development and manual testing" />

      {backendLoading && localLoading ? (
        <div className="ir-loading">
          <IrSpinner />
          <span className="ir-loading-text">Loading database statistics...</span>
        </div>
      ) : (
        <>
          {message && (
            <div style={{ marginBottom: '1.5rem' }}>
              <IrAlert
                variant={message.isError ? 'danger' : 'success'}
                title={message.isError ? 'Error' : 'Success'}
              >
                {message.text}
              </IrAlert>
            </div>
          )}

          {/* Sync Status */}
          <div className="ir-section">
            <h2 className="ir-section-title">Sync Status</h2>
            <div className="ir-admin-stats">
              <div className="ir-admin-stat">
                <div className="ir-admin-stat-label">Connection</div>
                <div
                  className="ir-admin-stat-value"
                  style={{
                    color: syncStatus.connected
                      ? 'var(--ir-success)'
                      : syncStatus.connecting
                        ? 'var(--ir-warning)'
                        : 'var(--ir-danger)',
                  }}
                >
                  {syncStatus.connected ? 'Connected' : syncStatus.connecting ? 'Connecting...' : 'Disconnected'}
                </div>
              </div>
              <div className="ir-admin-stat">
                <div className="ir-admin-stat-label">Sync State</div>
                <div className="ir-admin-stat-value">
                  {syncStatus.downloading ? 'Downloading' : syncStatus.uploading ? 'Uploading' : 'Idle'}
                </div>
                <div className="ir-admin-stat-sub">
                  {syncStatus.hasSynced === undefined
                    ? 'Loading...'
                    : syncStatus.hasSynced
                      ? 'Initial sync complete'
                      : 'Never synced'}
                </div>
              </div>
              <div className="ir-admin-stat">
                <div className="ir-admin-stat-label">Last Sync</div>
                <div className="ir-admin-stat-value">
                  {syncStatus.lastSyncedAt ? syncStatus.lastSyncedAt.toLocaleTimeString() : 'Never'}
                </div>
                <div className="ir-admin-stat-sub">
                  {syncStatus.lastSyncedAt ? syncStatus.lastSyncedAt.toLocaleDateString() : '-'}
                </div>
              </div>
              <div className="ir-admin-stat">
                <div className="ir-admin-stat-label">Pending Uploads</div>
                <div
                  className="ir-admin-stat-value"
                  style={{ color: syncStatus.pendingUploads > 0 ? 'var(--ir-warning)' : undefined }}
                >
                  {syncStatus.pendingUploads}
                </div>
                <div className="ir-admin-stat-sub">local changes to push</div>
              </div>
            </div>

            {/* Sync Errors */}
            {(syncStatus.downloadError || syncStatus.uploadError) && (
              <div style={{ marginTop: '1rem' }}>
                {syncStatus.downloadError && (
                  <IrAlert variant="danger" title="Download Error">
                    {syncStatus.downloadError}
                  </IrAlert>
                )}
                {syncStatus.uploadError && (
                  <IrAlert variant="danger" title="Upload Error">
                    {syncStatus.uploadError}
                  </IrAlert>
                )}
              </div>
            )}
          </div>

          {/* Database Statistics */}
          <div className="ir-section">
            <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: '1rem' }}>
              <h2 className="ir-section-title" style={{ margin: 0, border: 'none', padding: 0 }}>
                Current Database Statistics
              </h2>
              <IrButton variant="ghost" size="small" onClick={() => refetch()}>
                Refresh Backend
              </IrButton>
            </div>

            {/* Local (PowerSync) Stats */}
            <h3 style={{ color: 'var(--ir-text)', fontSize: '0.875rem', marginBottom: '0.5rem', fontWeight: 500 }}>
              Local (PowerSync SQLite)
            </h3>
            <div className="ir-admin-stats" style={{ marginBottom: '1.5rem' }}>
              <div className="ir-admin-stat">
                <div className="ir-admin-stat-label">Inbox Items</div>
                <div className="ir-admin-stat-value">{localStats?.inboxItems ?? 0}</div>
                <div className="ir-admin-stat-sub">{localStats?.unprocessedInboxItems ?? 0} unprocessed</div>
              </div>
              <div className="ir-admin-stat">
                <div className="ir-admin-stat-label">Projects</div>
                <div className="ir-admin-stat-value">{localStats?.projects ?? 0}</div>
                <div className="ir-admin-stat-sub">{localStats?.activeProjects ?? 0} active</div>
              </div>
              <div className="ir-admin-stat">
                <div className="ir-admin-stat-label">Action Items</div>
                <div className="ir-admin-stat-value">{localStats?.actionItems ?? 0}</div>
                <div className="ir-admin-stat-sub">
                  {localStats?.activeActions ?? 0} active, {localStats?.nextActions ?? 0} next
                </div>
              </div>
              <div className="ir-admin-stat">
                <div className="ir-admin-stat-label">Someday/Maybe</div>
                <div className="ir-admin-stat-value">{localStats?.somedayMaybeItems ?? 0}</div>
              </div>
              <div className="ir-admin-stat">
                <div className="ir-admin-stat-label">References</div>
                <div className="ir-admin-stat-value">{localStats?.referenceItems ?? 0}</div>
              </div>
              <div className="ir-admin-stat">
                <div className="ir-admin-stat-label">Tags</div>
                <div className="ir-admin-stat-value">{localStats?.tags ?? 0}</div>
              </div>
            </div>

            {/* Backend (PostgreSQL) Stats */}
            <h3 style={{ color: 'var(--ir-muted)', fontSize: '0.875rem', marginBottom: '0.5rem', fontWeight: 500 }}>
              Backend (PostgreSQL)
            </h3>
            <div className="ir-admin-stats">
              <div className="ir-admin-stat">
                <div className="ir-admin-stat-label">Inbox Items</div>
                <div className="ir-admin-stat-value">{backendStats?.inboxItems ?? 0}</div>
                <div className="ir-admin-stat-sub">{backendStats?.unprocessedInboxItems ?? 0} unprocessed</div>
              </div>
              <div className="ir-admin-stat">
                <div className="ir-admin-stat-label">Projects</div>
                <div className="ir-admin-stat-value">{backendStats?.projects ?? 0}</div>
                <div className="ir-admin-stat-sub">{backendStats?.activeProjects ?? 0} active</div>
              </div>
              <div className="ir-admin-stat">
                <div className="ir-admin-stat-label">Action Items</div>
                <div className="ir-admin-stat-value">{backendStats?.actionItems ?? 0}</div>
                <div className="ir-admin-stat-sub">
                  {backendStats?.activeActions ?? 0} active, {backendStats?.nextActions ?? 0} next
                </div>
              </div>
              <div className="ir-admin-stat">
                <div className="ir-admin-stat-label">Someday/Maybe</div>
                <div className="ir-admin-stat-value">{backendStats?.somedayMaybeItems ?? 0}</div>
              </div>
              <div className="ir-admin-stat">
                <div className="ir-admin-stat-label">References</div>
                <div className="ir-admin-stat-value">{backendStats?.referenceItems ?? 0}</div>
              </div>
              <div className="ir-admin-stat">
                <div className="ir-admin-stat-label">Tags</div>
                <div className="ir-admin-stat-value">{backendStats?.tags ?? 0}</div>
              </div>
            </div>
          </div>

          {/* Seed Data Options */}
          <div className="ir-section">
            <h2 className="ir-section-title">Seed Data Options</h2>
            <div className="ir-admin-grid">
              <div className="ir-admin-card">
                <h3 className="ir-admin-card-title">Minimal</h3>
                <p className="ir-admin-card-desc">
                  Basic test data: 3 inbox items, 1 project with 2 actions. Good for quick testing.
                </p>
                <IrButton onClick={() => handleSeed('minimal')} disabled={isOperating}>
                  Seed Minimal
                </IrButton>
              </div>
              <div className="ir-admin-card">
                <h3 className="ir-admin-card-title">Comprehensive</h3>
                <p className="ir-admin-card-desc">
                  Multiple projects, dependencies, contexts, statuses, references, and tags.
                </p>
                <IrButton onClick={() => handleSeed('comprehensive')} disabled={isOperating}>
                  Seed Comprehensive
                </IrButton>
              </div>
              <div className="ir-admin-card ir-admin-card-accent">
                <h3 className="ir-admin-card-title ir-text-accent">UI Testing</h3>
                <p className="ir-admin-card-desc">
                  Maximum variety: 40 inbox items, 30+ tasks with all priorities, deadlines, contexts, energy levels.
                </p>
                <IrButton variant="info" onClick={() => handleSeed('uitesting')} disabled={isOperating}>
                  Seed UI Testing
                </IrButton>
              </div>
              <div className="ir-admin-card ir-admin-card-warning">
                <h3 className="ir-admin-card-title ir-text-warning">Load Testing</h3>
                <p className="ir-admin-card-desc">
                  High volume: 500 inbox, 50 projects, 1000 actions, 200 someday/maybe, 200 reference items.
                </p>
                <IrButton variant="warning" onClick={() => handleSeed('loadtesting')} disabled={isOperating}>
                  Seed Load Testing
                </IrButton>
              </div>
              <div className="ir-admin-card ir-admin-card-danger">
                <h3 className="ir-admin-card-title ir-text-danger">Clear All</h3>
                <p className="ir-admin-card-desc">
                  Removes all data (except default contexts). Cannot be undone!
                </p>
                <IrButton variant="danger" onClick={handleClear} disabled={isOperating}>
                  Clear Database
                </IrButton>
              </div>
            </div>
          </div>

          {/* Reset and Seed */}
          <div className="ir-section">
            <h2 className="ir-section-title">Reset and Seed</h2>
            <p style={{ color: 'var(--ir-muted)', fontSize: '0.875rem', marginBottom: '1rem' }}>
              Clear all existing data and seed with a fresh dataset. This is the recommended way to start fresh.
            </p>
            <div className="ir-admin-actions">
              <IrButton variant="warning" onClick={() => handleReset('minimal')} disabled={isOperating}>
                Reset & Seed Minimal
              </IrButton>
              <IrButton variant="warning" onClick={() => handleReset('comprehensive')} disabled={isOperating}>
                Reset & Seed Comprehensive
              </IrButton>
              <IrButton variant="info" onClick={() => handleReset('uitesting')} disabled={isOperating}>
                Reset & Seed UI Testing
              </IrButton>
              <IrButton variant="warning" onClick={() => handleReset('loadtesting')} disabled={isOperating}>
                Reset & Seed Load Testing
              </IrButton>
            </div>
            <div style={{ marginTop: '0.75rem' }}>
              <IrButton variant="ghost" onClick={() => handleReset('none')} disabled={isOperating}>
                Reset to Empty (No Seed Data)
              </IrButton>
            </div>
          </div>

          {/* Save/Load Database State */}
          <div className="ir-section">
            <h2 className="ir-section-title">Save/Load Database State</h2>
            <p style={{ color: 'var(--ir-muted)', fontSize: '0.875rem', marginBottom: '1rem' }}>
              Export your current database state to a JSON file, or import a previously saved state. Useful for
              preserving specific test scenarios.
            </p>
            <div className="ir-admin-grid" style={{ gridTemplateColumns: 'repeat(2, 1fr)' }}>
              <div className="ir-admin-card">
                <h3 className="ir-admin-card-title">Export</h3>
                <p className="ir-admin-card-desc">Downloads a JSON file with all current data</p>
                <IrButton variant="success" onClick={handleExport} disabled={isOperating}>
                  Export Database
                </IrButton>
              </div>
              <div className="ir-admin-card">
                <h3 className="ir-admin-card-title">Import</h3>
                <p className="ir-admin-card-desc">Load data from a previously exported JSON file</p>
                <div className="ir-admin-file-upload">
                  <input
                    ref={fileInputRef}
                    type="file"
                    accept=".json"
                    onChange={handleFileSelect}
                    disabled={isOperating}
                  />
                </div>
                <IrButton onClick={handleImport} disabled={isOperating || !selectedFile}>
                  Import Database
                </IrButton>
              </div>
            </div>
          </div>
        </>
      )}
    </IrPageWrapper>
  )
}

export default AdminPage
