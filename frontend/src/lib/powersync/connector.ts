import {
  AbstractPowerSyncDatabase,
  UpdateType,
} from '@powersync/web'
import type { CrudEntry, PowerSyncBackendConnector } from '@powersync/web'
import * as jose from 'jose'

// Environment configuration
const API_URL = import.meta.env.VITE_API_URL || '/api'
const POWERSYNC_URL = import.meta.env.VITE_POWERSYNC_URL || 'http://localhost:8080'
const API_KEY = import.meta.env.VITE_API_KEY || ''

// Development JWT secret (must match powersync/config.yaml for self-hosted)
const DEV_JWT_SECRET = 'powersync-dev-secret-key-min-32-chars'

export interface ConnectorConfig {
  apiUrl?: string
  powerSyncUrl?: string
  apiKey?: string
}

/**
 * Backend connector for PowerSync that communicates with our .NET API.
 * Handles authentication and data synchronization.
 */
export class BackendConnector implements PowerSyncBackendConnector {
  private apiUrl: string
  private powerSyncUrl: string
  private apiKey: string

  constructor(config: ConnectorConfig = {}) {
    this.apiUrl = config.apiUrl || API_URL
    this.powerSyncUrl = config.powerSyncUrl || POWERSYNC_URL
    this.apiKey = config.apiKey || API_KEY
  }

  /**
   * Get credentials for PowerSync sync service.
   * For PowerSync Cloud: uses dev token from environment or generates with HS256 secret.
   * For self-hosted: generates JWT locally with shared secret.
   */
  async fetchCredentials() {
    // If a static dev token is provided via env var, use it directly
    const devToken = import.meta.env.VITE_POWERSYNC_DEV_TOKEN
    if (devToken) {
      return {
        endpoint: this.powerSyncUrl,
        token: devToken,
      }
    }

    // Generate JWT with HS256 (works for both self-hosted and PowerSync Cloud with HS256 configured)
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
        await this.uploadOperation(database, op)
      }
      await transaction.complete()
    } catch (error) {
      console.error('Failed to upload data:', error)
      throw error
    }
  }

  private async uploadOperation(database: AbstractPowerSyncDatabase, entry: CrudEntry): Promise<void> {
    const { table, op } = entry
    const endpoint = `${this.apiUrl}/${this.tableToEndpoint(table)}`

    // Build headers with API key if configured
    const headers: Record<string, string> = { 'Content-Type': 'application/json' }
    if (this.apiKey) {
      headers['X-API-Key'] = this.apiKey
    }

    let response: Response

    switch (op) {
      case UpdateType.PUT: {
        // Client generates UUIDs, so we always have an id via entry.id
        // Use POST for new records (PowerSync tracks this internally)
        // Fetch full record from local DB to ensure we send complete data
        const fullRecord = await this.getFullRecord(database, table, entry.id)
        response = await fetch(endpoint, {
          method: 'POST',
          headers,
          body: JSON.stringify(fullRecord),
        })
        break
      }

      case UpdateType.PATCH: {
        // PowerSync PATCH only contains changed fields, but backend expects full object
        // Fetch full record from local DB to send complete data
        const fullRecord = await this.getFullRecord(database, table, entry.id)
        response = await fetch(`${endpoint}/${entry.id}`, {
          method: 'PUT',
          headers,
          body: JSON.stringify(fullRecord),
        })
        break
      }

      case UpdateType.DELETE:
        response = await fetch(`${endpoint}/${entry.id}`, {
          method: 'DELETE',
          headers: this.apiKey ? { 'X-API-Key': this.apiKey } : {},
        })
        break

      default:
        return
    }

    if (!response.ok) {
      const errorText = await response.text()
      console.error(`API error for ${op} on ${table}/${entry.id}:`, response.status, errorText)
      throw new Error(`API request failed: ${response.status} ${errorText}`)
    }
  }

  /**
   * Fetch the full record from local PowerSync database and transform for API.
   * Converts SQLite format (camelCase, 0/1 booleans) to .NET DTO format (PascalCase, true/false).
   */
  private async getFullRecord(database: AbstractPowerSyncDatabase, table: string, id: string): Promise<Record<string, unknown>> {
    const result = await database.get<Record<string, unknown>>(`SELECT * FROM ${table} WHERE id = ?`, [id])
    return this.transformForApi(table, { ...result, id })
  }

  /**
   * Transform a SQLite record to match the .NET API DTO format.
   * - Converts camelCase to PascalCase
   * - Converts 0/1 integers to true/false booleans
   * - Converts date strings to ISO 8601 format
   * - Removes fields not expected by the DTO
   */
  private transformForApi(table: string, record: Record<string, unknown>): Record<string, unknown> {
    // Fields that are stored as 0/1 in SQLite but need to be boolean for API
    const booleanFields: Record<string, string[]> = {
      ActionItems: ['isNextAction'],
      Contexts: ['isActive'],
    }

    // Date fields that need ISO 8601 formatting
    const dateFields = ['createdAt', 'modifiedAt', 'completedAt', 'startDate', 'dueDate', 'deadline', 'capturedAt', 'reviewDate']

    // Fields to exclude (computed fields, not part of the input DTO)
    const excludeFields = ['modifiedAt']

    const transformed: Record<string, unknown> = {}
    const tableBooleanFields = booleanFields[table] ?? []

    for (const [key, value] of Object.entries(record)) {
      if (excludeFields.includes(key)) continue

      // Convert to PascalCase
      const pascalKey = key.charAt(0).toUpperCase() + key.slice(1)

      // Convert 0/1 to boolean for known boolean fields
      if (tableBooleanFields.includes(key)) {
        transformed[pascalKey] = value === 1 || value === '1' || value === true
      } else if (dateFields.includes(key) && typeof value === 'string' && value) {
        // Convert date format: "2026-01-07 00:00:00Z" -> "2026-01-07T00:00:00Z"
        transformed[pascalKey] = value.replace(' ', 'T')
      } else {
        transformed[pascalKey] = value
      }
    }

    return transformed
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
