import {
  AbstractPowerSyncDatabase,
  UpdateType,
} from '@powersync/web'
import type { CrudEntry, PowerSyncBackendConnector } from '@powersync/web'
import * as jose from 'jose'

// Environment configuration
const API_URL = import.meta.env.VITE_API_URL || '/api'
const POWERSYNC_URL = import.meta.env.VITE_POWERSYNC_URL || 'http://localhost:8080'

// Development JWT secret (must match powersync/config.yaml)
// Base64url decode: "powersync-dev-secret-key-min-32-chars"
const DEV_JWT_SECRET = 'powersync-dev-secret-key-min-32-chars'

export interface ConnectorConfig {
  apiUrl?: string
  powerSyncUrl?: string
}

/**
 * Backend connector for PowerSync that communicates with our .NET API.
 * Handles authentication and data synchronization.
 */
export class BackendConnector implements PowerSyncBackendConnector {
  private apiUrl: string
  private powerSyncUrl: string

  constructor(config: ConnectorConfig = {}) {
    this.apiUrl = config.apiUrl || API_URL
    this.powerSyncUrl = config.powerSyncUrl || POWERSYNC_URL
  }

  /**
   * Get credentials for PowerSync sync service.
   * Returns endpoint and signed JWT token for authentication.
   */
  async fetchCredentials() {
    // Generate a dev JWT signed with HS256
    const secret = new TextEncoder().encode(DEV_JWT_SECRET)

    const token = await new jose.SignJWT({ sub: 'dev-user' })
      .setProtectedHeader({ alg: 'HS256', kid: 'powersync-dev' })
      .setAudience(this.powerSyncUrl)
      .setIssuedAt()
      .setExpirationTime('24h')
      .sign(secret)

    return {
      endpoint: this.powerSyncUrl,
      token,
    }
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
    // Map PowerSync table names to API endpoints
    const mapping: Record<string, string> = {
      ActionItems: 'actions',
      Projects: 'projects',
      Contexts: 'contexts',
      InboxItems: 'inbox',
      ReferenceItems: 'reference',
      SomedayMaybeItems: 'someday-maybe',
      Tags: 'tags',
      ReferenceTags: 'reference-tags',
      TaskDependencies: 'task-dependencies',
    }
    return mapping[table] || table.toLowerCase()
  }
}
