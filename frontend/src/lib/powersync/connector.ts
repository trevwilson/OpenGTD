import {
  AbstractPowerSyncDatabase,
  UpdateType,
} from '@powersync/web'
import type { CrudEntry, PowerSyncBackendConnector } from '@powersync/web'

// Environment configuration
const API_URL = import.meta.env.VITE_API_URL || '/api'

export interface ConnectorConfig {
  apiUrl?: string
}

/**
 * Backend connector for PowerSync that communicates with our .NET API.
 * Handles authentication and data synchronization.
 */
export class BackendConnector implements PowerSyncBackendConnector {
  private apiUrl: string

  constructor(config: ConnectorConfig = {}) {
    this.apiUrl = config.apiUrl || API_URL
  }

  /**
   * Get credentials for PowerSync (for cloud sync).
   * For local-only mode, this can return null.
   */
  async fetchCredentials() {
    // For now, we're using local-only mode with REST API sync
    // When we add PowerSync Cloud, implement proper authentication here
    return null
  }

  /**
   * Upload local changes to the backend.
   * Called when PowerSync has pending local changes that need to be synced.
   */
  async uploadData(database: AbstractPowerSyncDatabase): Promise<void> {
    const transaction = await database.getNextCrudTransaction()
    if (!transaction) return

    try {
      for (const op of transaction.crud) {
        await this.uploadOperation(op)
      }
      await transaction.complete()
    } catch (error) {
      console.error('Failed to upload data:', error)
      throw error
    }
  }

  private async uploadOperation(entry: CrudEntry): Promise<void> {
    const { table, op, opData } = entry
    const endpoint = `${this.apiUrl}/${this.tableToEndpoint(table)}`

    switch (op) {
      case UpdateType.PUT:
        // Create or update
        if (opData?.id) {
          await fetch(`${endpoint}/${opData.id}`, {
            method: 'PUT',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(opData),
          })
        } else {
          await fetch(endpoint, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(opData),
          })
        }
        break

      case UpdateType.PATCH:
        await fetch(`${endpoint}/${opData?.id}`, {
          method: 'PATCH',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify(opData),
        })
        break

      case UpdateType.DELETE:
        await fetch(`${endpoint}/${opData?.id}`, {
          method: 'DELETE',
        })
        break
    }
  }

  private tableToEndpoint(table: string): string {
    // Convert snake_case table names to kebab-case endpoints
    const mapping: Record<string, string> = {
      actions: 'actions',
      projects: 'projects',
      contexts: 'contexts',
      inbox_items: 'inbox',
      reference_items: 'reference',
      someday_maybe_items: 'someday-maybe',
      tags: 'tags',
      reference_tags: 'reference-tags',
      task_dependencies: 'task-dependencies',
    }
    return mapping[table] || table
  }
}
