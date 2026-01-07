import { PowerSyncDatabase } from '@powersync/web'
import { AppSchema } from './schema'
import { BackendConnector } from './connector'

let powerSyncInstance: PowerSyncDatabase | null = null

/**
 * Get or create the PowerSync database instance.
 * Uses singleton pattern to ensure only one database connection.
 */
export async function getPowerSync(): Promise<PowerSyncDatabase> {
  if (powerSyncInstance) {
    return powerSyncInstance
  }

  // Create the database with our schema
  powerSyncInstance = new PowerSyncDatabase({
    schema: AppSchema,
    database: {
      dbFilename: 'gtd-app.db',
    },
  })

  // Create the backend connector
  const connector = new BackendConnector()

  // Connect to the backend
  await powerSyncInstance.connect(connector)

  return powerSyncInstance
}

/**
 * Close the PowerSync database connection.
 */
export async function closePowerSync(): Promise<void> {
  if (powerSyncInstance) {
    await powerSyncInstance.disconnectAndClear()
    powerSyncInstance = null
  }
}
