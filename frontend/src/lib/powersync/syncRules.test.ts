/**
 * PowerSync Sync Rules Validation Tests
 *
 * These tests ensure the manually-maintained sync rules in powersync/config.yaml
 * stay in sync with the auto-generated PowerSync schema.
 *
 * Type flow: C# Entities → OpenAPI → Zod Schemas → schema.ts → config.yaml (manual)
 *                                                        ↑           ↑
 *                                                   (generated)  (must match)
 */

import * as fs from 'fs'
import * as path from 'path'
import * as yaml from 'js-yaml'
import { describe, it, expect } from 'vitest'

interface SyncRulesConfig {
  sync_rules?: {
    content?: string
    path?: string
  }
}

interface ParsedSyncRule {
  tableName: string
  columns: string[] // camelCase column aliases
}

interface ParsedSchemaTable {
  tableName: string
  columns: string[]
}

/**
 * Parse the PowerSync schema.ts to extract table definitions.
 * Looks for patterns like: `const TableName = new Table({ ... })`
 */
function parseSchemaFile(content: string): ParsedSchemaTable[] {
  const tables: ParsedSchemaTable[] = []

  // Match: const TableName = new Table({...})
  const tableRegex = /const\s+(\w+)\s*=\s*new\s+Table\(\{([^}]+)\}\)/g

  let match
  while ((match = tableRegex.exec(content)) !== null) {
    const tableName = match[1]
    const columnsBlock = match[2]

    // Extract column names from "columnName: column.type,"
    const columnRegex = /(\w+):\s*column\.\w+/g
    const columns: string[] = []

    let colMatch
    while ((colMatch = columnRegex.exec(columnsBlock)) !== null) {
      columns.push(colMatch[1])
    }

    tables.push({ tableName, columns })
  }

  return tables
}

/**
 * Parse the sync rules YAML to extract table definitions.
 * Looks for SELECT statements with column aliases and FROM clauses.
 */
function parseSyncRulesContent(content: string): ParsedSyncRule[] {
  const rules: ParsedSyncRule[] = []

  // Split into individual SELECT statements
  const selectStatements = content.split(/(?=- SELECT)/g).filter((s) => s.includes('SELECT'))

  for (const stmt of selectStatements) {
    // Extract table name from FROM "TableName"
    const fromMatch = stmt.match(/FROM\s+"(\w+)"/i)
    if (!fromMatch) continue

    const tableName = fromMatch[1]

    // Extract column aliases - looking for patterns like:
    // "Column" as alias  or  "Column" as "alias"
    const columns: string[] = []

    // Match: "Something" as alias or "Something" as "alias"
    const aliasRegex = /"\w+"\s+as\s+"?(\w+)"?/gi
    let aliasMatch
    while ((aliasMatch = aliasRegex.exec(stmt)) !== null) {
      columns.push(aliasMatch[1])
    }

    rules.push({ tableName, columns })
  }

  return rules
}

describe('PowerSync Sync Rules Validation', () => {
  const projectRoot = path.resolve(__dirname, '../../../..')
  const schemaPath = path.join(__dirname, 'schema.ts')
  const syncRulesPath = path.join(projectRoot, 'powersync/config.yaml')

  let schemaContent: string
  let syncRulesContent: string

  // Load files once
  try {
    schemaContent = fs.readFileSync(schemaPath, 'utf-8')
    syncRulesContent = fs.readFileSync(syncRulesPath, 'utf-8')
  } catch (error) {
    throw new Error(`Failed to load required files: ${error}`)
  }

  const schemaTables = parseSchemaFile(schemaContent)
  const parsedYaml = yaml.load(syncRulesContent) as SyncRulesConfig
  const syncRulesContentValue = (() => {
    const inlineContent = parsedYaml?.sync_rules?.content
    if (inlineContent) {
      return inlineContent
    }

    const rulesPath = parsedYaml?.sync_rules?.path
    if (!rulesPath) {
      throw new Error('sync_rules.content or sync_rules.path is required in powersync/config.yaml')
    }

    const resolvedPath = path.isAbsolute(rulesPath)
      ? rulesPath
      : path.resolve(path.dirname(syncRulesPath), rulesPath)

    return fs.readFileSync(resolvedPath, 'utf-8')
  })()

  const syncRules = parseSyncRulesContent(syncRulesContentValue)

  // Tables that are local-only (not synced to backend)
  const localOnlyTables = new Set(['attachment_queue'])

  // Columns that PowerSync adds implicitly (not defined in Table but required in sync rules)
  const implicitColumns = new Set(['id'])

  // Filter out local-only tables from schema comparison
  const syncedSchemaTables = schemaTables.filter((t) => !localOnlyTables.has(t.tableName))

  it('should have sync rules for all schema tables', () => {
    const schemaTableNames = new Set(syncedSchemaTables.map((t) => t.tableName))
    const syncRuleTableNames = new Set(syncRules.map((r) => r.tableName))

    const missingInSyncRules = [...schemaTableNames].filter((name) => !syncRuleTableNames.has(name))

    expect(missingInSyncRules, `Tables in schema.ts missing from sync rules`).toEqual([])
  })

  it('should not have extra tables in sync rules', () => {
    const schemaTableNames = new Set(syncedSchemaTables.map((t) => t.tableName))
    const syncRuleTableNames = new Set(syncRules.map((r) => r.tableName))

    const extraInSyncRules = [...syncRuleTableNames].filter((name) => !schemaTableNames.has(name))

    expect(extraInSyncRules, `Tables in sync rules not found in schema.ts`).toEqual([])
  })

  // Test each table's columns individually for better error messages
  for (const schemaTable of syncedSchemaTables) {
    describe(`${schemaTable.tableName}`, () => {
      const syncRule = syncRules.find((r) => r.tableName === schemaTable.tableName)

      it('should exist in sync rules', () => {
        expect(syncRule, `Table ${schemaTable.tableName} not found in sync rules`).toBeDefined()
      })

      if (syncRule) {
        it('should have all schema columns in sync rules', () => {
          const schemaColumns = new Set(schemaTable.columns)
          const syncRuleColumns = new Set(syncRule.columns)

          const missingColumns = [...schemaColumns].filter((col) => !syncRuleColumns.has(col))

          expect(
            missingColumns,
            `Columns in schema.ts missing from sync rules for ${schemaTable.tableName}`
          ).toEqual([])
        })

        it('should not have extra columns in sync rules', () => {
          const schemaColumns = new Set(schemaTable.columns)
          const syncRuleColumns = new Set(syncRule.columns)

          // Exclude implicit columns (like 'id') that PowerSync adds automatically
          const extraColumns = [...syncRuleColumns].filter(
            (col) => !schemaColumns.has(col) && !implicitColumns.has(col)
          )

          expect(
            extraColumns,
            `Extra columns in sync rules not found in schema.ts for ${schemaTable.tableName}`
          ).toEqual([])
        })
      }
    })
  }
})
