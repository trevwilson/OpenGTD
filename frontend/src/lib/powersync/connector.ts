import {
  type AbstractPowerSyncDatabase,
  UpdateType, type CrudEntry, type PowerSyncBackendConnector
} from '@powersync/web'
import * as jose from 'jose'
import { isElectron, getElectronToken } from '@/lib/electron'

// Clerk types for window.Clerk
declare global {
  interface Window {
    Clerk?: {
      session?: {
        getToken: () => Promise<string | null>
      }
    }
  }
}

// Environment configuration (from .env.development, .env.dev, or .env.prod)
const API_URL = import.meta.env.VITE_API_URL || '/api'
const POWERSYNC_URL = import.meta.env.VITE_POWERSYNC_URL || 'http://localhost:8080'
const API_KEY = import.meta.env.VITE_API_KEY || ''
const JWT_SECRET = import.meta.env.VITE_POWERSYNC_JWT_SECRET || ''
const JWT_KID = import.meta.env.VITE_POWERSYNC_JWT_KID || ''
const SKIP_AUTH = import.meta.env.VITE_SKIP_AUTH === 'true'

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
   * - Local dev (VITE_SKIP_AUTH=true): Generate token locally using env secret
   * - Cloud: Fetch token from backend using Clerk authentication
   */
  async fetchCredentials() {
    if (SKIP_AUTH) {
      return this.getLocalCredentials()
    }
    return this.getCloudCredentials()
  }

  /**
   * Generate PowerSync token locally for development.
   */
  private async getLocalCredentials() {
    if (!JWT_SECRET || !JWT_KID) {
      throw new Error(
        'PowerSync JWT not configured. Set VITE_POWERSYNC_JWT_SECRET and VITE_POWERSYNC_JWT_KID.',
      )
    }

    const secret = jose.base64url.decode(JWT_SECRET)
    if (secret.length < 32) {
      throw new Error('JWT secret must be at least 32 bytes for HS256')
    }

    const token = await new jose.SignJWT({ sub: 'dev-user' })
      .setProtectedHeader({ alg: 'HS256', kid: JWT_KID })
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
   * Get authentication token from Clerk (web) or stored token (Electron).
   */
  private async getAuthToken(): Promise<string | null> {
    if (isElectron()) {
      // In Electron, use the stored OAuth token
      const token = await getElectronToken()
      return token ?? null
    }

    // In browser, use Clerk
    return await window.Clerk?.session?.getToken() ?? null
  }

  /**
   * Fetch PowerSync token from backend using authentication.
   */
  private async getCloudCredentials() {
    const authToken = await this.getAuthToken()
    if (!authToken) {
      throw new Error('Not authenticated - please sign in')
    }

    // Exchange auth token for PowerSync token
    const response = await fetch(`${this.apiUrl}/auth/powersync-token`, {
      method: 'POST',
      headers: {
        'Authorization': `Bearer ${authToken}`,
        'Content-Type': 'application/json',
      },
    })

    if (!response.ok) {
      if (response.status === 401) {
        throw new Error('Authentication expired - please sign in again')
      }
      throw new Error(`Failed to get sync token: ${response.status}`)
    }

    const { token } = await response.json()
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
      console.error('Failed to upload data:', error instanceof Error ? error.message : error, error)
      throw error
    }
  }

  private async getAuthHeaders(): Promise<Record<string, string>> {
    const headers: Record<string, string> = {}

    if (SKIP_AUTH) {
      if (this.apiKey) {
        headers['X-API-Key'] = this.apiKey
      }
      return headers
    }

    const authToken = await this.getAuthToken()
    if (authToken) {
      headers['Authorization'] = `Bearer ${authToken}`
    }

    return headers
  }

  private async uploadOperation(database: AbstractPowerSyncDatabase, entry: CrudEntry): Promise<void> {
    const { table, op } = entry
    const endpoint = `${this.apiUrl}/${this.tableToEndpoint(table)}`

    const authHeaders = await this.getAuthHeaders()
    const headers: Record<string, string> = {
      'Content-Type': 'application/json',
      ...authHeaders,
    }

    let response: Response

    switch (op) {
      case UpdateType.PUT: {
        // Client generates UUIDs, so we always have an id via entry.id
        // Use POST for new records (PowerSync tracks this internally)
        // Fetch full record from local DB to ensure we send complete data
        const fullRecord = await this.getFullRecord(database, table, entry.id, entry.opData)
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
        const fullRecord = await this.getFullRecord(database, table, entry.id, entry.opData)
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
          headers: authHeaders,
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
   * Falls back to opData if record not found in local DB (e.g., orphaned crud entry).
   */
  private async getFullRecord(
    database: AbstractPowerSyncDatabase,
    table: string,
    id: string,
    opData?: Record<string, unknown>
  ): Promise<Record<string, unknown>> {
    const results = await database.getAll<Record<string, unknown>>(`SELECT * FROM ${table} WHERE id = ?`, [id])
    const result = results.at(0) ?? opData
    if (!result) {
      throw new Error(
        `Sync failed: Record not found in local database.\n` +
        `  Table: ${table}\n` +
        `  ID: ${id}\n` +
        `  Hint: This can happen if the record was deleted before sync completed. ` +
        `The crud queue entry may be orphaned.`
      )
    }
    return this.transformForApi(table, { ...result, id })
  }

  /**
   * Transform a SQLite record to match the .NET API DTO format.
   * - Converts camelCase to PascalCase
   * - Converts 0/1 integers to true/false booleans
   * - Converts date strings to ISO 8601 format
   * - Converts string enum values to integers
   * - Removes fields not expected by the DTO
   */
  private transformForApi(table: string, record: Record<string, unknown>): Record<string, unknown> {
    // Fields that are stored as 0/1 in SQLite but need to be boolean for API
    const booleanFields: Record<string, string[]> = {
      ActionItems: ['isNextAction'],
      Contexts: ['isActive'],
      RecurrencePatterns: ['isActive', 'templateIsNextAction'],
    }

    // Enum fields that need string-to-integer conversion
    const enumMappings: Record<string, Record<string, number>> = {
      type: { Note: 0, FileReference: 1, Link: 2, Email: 3 },
    }

    // Date fields that need ISO 8601 formatting
    const dateFields = ['createdAt', 'modifiedAt', 'completedAt', 'startDate', 'dueDate', 'deadline', 'capturedAt', 'reviewDate', 'endDate']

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
      } else if (key in enumMappings && typeof value === 'string') {
        // Convert string enum values to integers
        transformed[pascalKey] = enumMappings[key][value] ?? value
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
      RecurrencePatterns: 'recurrence/sync',
    }
    return mapping[table] || table.toLowerCase()
  }
}
