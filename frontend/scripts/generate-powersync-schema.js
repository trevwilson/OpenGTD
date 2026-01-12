/**
 * PowerSync Schema Generator
 *
 * Generates PowerSync table definitions from Zod schemas.
 * Run via: npm run powersync:generate
 *
 * Flow: C# Entities → OpenAPI → Zod Schemas → PowerSync Schema
 */

import { z } from 'zod';
import * as fs from 'fs';
import * as path from 'path';
import { fileURLToPath } from 'url';
import { schemas } from '../src/generated/zod-schemas.ts';
import { powerSyncConfig } from '../src/lib/powersync/schema.config.js';

const __dirname = path.dirname(fileURLToPath(import.meta.url));

console.log('Generating PowerSync schema from Zod schemas...');

/**
 * Determines the PowerSync column type for a Zod schema.
 * Zod 4 uses _def.type instead of _def.typeName
 * @param {z.ZodTypeAny} schema
 * @returns {'text' | 'integer' | 'real' | null}
 */
function getColumnType(schema) {
  const def = schema._def;
  const type = def.type;

  // Unwrap nullable/optional/default wrappers
  if (type === 'nullable' || type === 'optional' || type === 'default') {
    return getColumnType(def.innerType);
  }

  // Handle effects (refinements, transforms)
  if (type === 'effects') {
    return getColumnType(def.schema);
  }

  switch (type) {
    case 'string':
      return 'text';

    case 'number':
      // Check if it's an integer - Zod 4 uses different check structure
      const isInt = def.checks?.some(
        (c) => c.kind === 'int' || c.isInt === true || c.def?.format === 'safeint'
      );
      if (isInt) {
        return 'integer';
      }
      return 'real';

    case 'boolean':
      return 'integer'; // SQLite stores booleans as 0/1

    case 'union':
      // Check if it's an enum (union of literals)
      const options = def.options;
      if (options?.every((opt) => opt._def.type === 'literal')) {
        // Zod 4 uses 'values' array instead of 'value'
        const firstValue = options[0]._def.values?.[0] ?? options[0]._def.value;
        return typeof firstValue === 'number' ? 'integer' : 'text';
      }
      return null;

    case 'literal':
      // Zod 4 uses 'values' array instead of 'value'
      const litValue = def.values?.[0] ?? def.value;
      return typeof litValue === 'number' ? 'integer' : 'text';

    case 'array':
      return null; // Arrays not supported in SQLite

    case 'object':
      return null; // Nested objects need flattening

    default:
      console.warn(`  Unknown Zod type: ${type}`);
      return null;
  }
}

/**
 * Extracts fields from a Zod object schema, handling intersections.
 * Zod 4 uses _def.type instead of _def.typeName
 * @param {z.ZodTypeAny} schema
 * @param {import('../src/lib/powersync/schema.config.js').EntityConfig} config
 * @param {string} entityName
 * @returns {Array<{name: string, type: string}>}
 */
function extractFields(schema, config, entityName) {
  const fields = [];
  const def = schema._def;
  const type = def.type;
  const excludeSet = new Set([...config.exclude, ...powerSyncConfig.globalExclude]);

  // Handle intersection (BaseEntity.and(...))
  if (type === 'intersection') {
    fields.push(...extractFields(def.left, config, entityName));
    fields.push(...extractFields(def.right, config, entityName));
    return fields;
  }

  // Handle object
  if (type === 'object') {
    const shape = typeof def.shape === 'function' ? def.shape() : def.shape;

    for (const [fieldName, fieldSchema] of Object.entries(shape)) {
      // Skip excluded fields
      if (excludeSet.has(fieldName)) {
        continue;
      }

      // Check if this field should be flattened
      const flattenSchema = powerSyncConfig.flatten[fieldName];
      if (flattenSchema) {
        const nestedFields = flattenComplexType(fieldName, flattenSchema);
        fields.push(...nestedFields);
        continue;
      }

      const columnType = getColumnType(fieldSchema);
      if (columnType) {
        fields.push({ name: fieldName, type: columnType });
      }
    }
  }

  return fields;
}

/**
 * Flattens a complex type (like SourceMetadata) into prefixed column names.
 * Zod 4 uses _def.type instead of _def.typeName
 * @param {string} fieldName
 * @param {string} schemaName
 * @returns {Array<{name: string, type: string}>}
 */
function flattenComplexType(fieldName, schemaName) {
  const fields = [];
  const schema = schemas[schemaName];

  if (!schema) {
    console.warn(`  Warning: Schema ${schemaName} not found for flattening`);
    return fields;
  }

  const excludeSet = new Set(powerSyncConfig.flattenExclude[schemaName] || []);

  // Get the shape - handle partial() wrapper and other wrappers
  let shape;
  let currentDef = schema._def;

  // Unwrap until we find an object
  while (currentDef) {
    if (currentDef.type === 'object') {
      shape = typeof currentDef.shape === 'function' ? currentDef.shape() : currentDef.shape;
      break;
    } else if (currentDef.innerType) {
      currentDef = currentDef.innerType._def;
    } else if (currentDef.schema) {
      currentDef = currentDef.schema._def;
    } else {
      break;
    }
  }

  if (!shape) {
    console.warn(`  Warning: Cannot flatten ${schemaName} - not an object schema`);
    return fields;
  }

  for (const [nestedName, nestedSchema] of Object.entries(shape)) {
    if (excludeSet.has(nestedName)) {
      continue;
    }

    const columnType = getColumnType(nestedSchema);
    if (columnType) {
      // Use underscore prefix: source_sourcePath
      fields.push({ name: `${fieldName}_${nestedName}`, type: columnType });
    }
  }

  return fields;
}

/**
 * Generates the PowerSync schema TypeScript code.
 * @returns {string}
 */
function generateSchemaCode() {
  const tableDefinitions = [];
  const schemaEntries = [];

  for (const [entityName, config] of Object.entries(powerSyncConfig.entities)) {
    const schema = schemas[entityName];

    if (!schema) {
      console.warn(`Warning: Zod schema '${entityName}' not found, skipping`);
      continue;
    }

    console.log(`Processing ${entityName}...`);
    const fields = extractFields(schema, config, entityName);

    // Generate table definition
    const fieldLines = fields.map((f) => `  ${f.name}: column.${f.type},`).join('\n');

    tableDefinitions.push(`const ${config.tableName} = new Table({
${fieldLines}
});`);

    schemaEntries.push(`  ${config.tableName},`);
  }

  // Generate the full file
  return `/**
 * AUTO-GENERATED PowerSync Schema - DO NOT EDIT
 *
 * Generated from Zod schemas via: npm run powersync:generate
 * Source: src/generated/zod-schemas.ts
 *
 * Type flow: C# Entities → OpenAPI → Zod Schemas → This file
 *
 * To regenerate: npm run openapi:sync
 */

import { column, Schema, Table } from '@powersync/web';
import { AttachmentTable } from '@powersync/attachments';

${tableDefinitions.join('\n\n')}

// Local-only table for tracking attachment upload/download state
// This is NOT synced to backend - managed by @powersync/attachments
const attachmentQueue = new AttachmentTable({ name: 'attachment_queue' });

// Table names must match PostgreSQL table names for PowerSync sync rules
export const AppSchema = new Schema({
${schemaEntries.join('\n')}
  // Local-only tables (not synced)
  attachment_queue: attachmentQueue,
});

export type Database = (typeof AppSchema)['types'];
`;
}

// Generate and write the schema
const schemaCode = generateSchemaCode();
const outputPath = path.join(__dirname, '../src/lib/powersync/schema.ts');

fs.writeFileSync(outputPath, schemaCode);
console.log(`\nWritten PowerSync schema to ${outputPath}`);
