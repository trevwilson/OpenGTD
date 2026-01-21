/**
 * PowerSync Sync Rules Generator
 *
 * Generates PowerSync sync rules YAML from Zod schemas.
 * Run via: npm run powersync:sync-rules
 *
 * Flow: C# Entities → OpenAPI → Zod Schemas → Sync Rules YAML
 */

import { z } from 'zod';
import * as fs from 'fs';
import * as path from 'path';
import { fileURLToPath } from 'url';
import { schemas } from '../src/generated/zod-schemas.ts';
import { powerSyncConfig } from '../src/lib/powersync/schema.config.js';

const __dirname = path.dirname(fileURLToPath(import.meta.url));

console.log('Generating PowerSync sync rules from Zod schemas...');

/**
 * Converts camelCase to PascalCase for DB column names.
 * @param {string} str
 * @returns {string}
 */
function toPascalCase(str) {
  return str.charAt(0).toUpperCase() + str.slice(1);
}

/**
 * Determines the PowerSync column type for a Zod schema.
 * @param {z.ZodTypeAny} schema
 * @returns {'text' | 'integer' | 'real' | null}
 */
function getColumnType(schema) {
  const def = schema._def;
  const type = def.type;

  if (type === 'nullable' || type === 'optional' || type === 'default') {
    return getColumnType(def.innerType);
  }

  if (type === 'effects') {
    return getColumnType(def.schema);
  }

  switch (type) {
    case 'string':
      return 'text';
    case 'number':
      const isInt = def.checks?.some(
        (c) => c.kind === 'int' || c.isInt === true || c.def?.format === 'safeint'
      );
      return isInt ? 'integer' : 'real';
    case 'boolean':
      return 'integer';
    case 'union':
      const options = def.options;
      if (options?.every((opt) => opt._def.type === 'literal')) {
        const firstValue = options[0]._def.values?.[0] ?? options[0]._def.value;
        return typeof firstValue === 'number' ? 'integer' : 'text';
      }
      return null;
    case 'literal':
      const litValue = def.values?.[0] ?? def.value;
      return typeof litValue === 'number' ? 'integer' : 'text';
    case 'array':
    case 'object':
      return null;
    default:
      console.warn(`  Unknown Zod type: ${type}`);
      return null;
  }
}

/**
 * Extracts fields from a Zod object schema.
 * Note: Unlike the schema generator, sync rules MUST include 'id' - the globalExclude
 * skips it for client schema (where Table adds it implicitly) but we need it in SELECT.
 * @param {z.ZodTypeAny} schema
 * @param {object} config
 * @returns {Array<{camelCase: string, pascalCase: string}>}
 */
function extractFields(schema, config) {
  const fields = [];
  const def = schema._def;
  const type = def.type;
  // Exclude 'id' from exclusions - sync rules need it even though client schema doesn't
  const syncRulesExclude = powerSyncConfig.globalExclude.filter((f) => f !== 'id');
  const excludeSet = new Set([...config.exclude, ...syncRulesExclude]);

  if (type === 'intersection') {
    fields.push(...extractFields(def.left, config));
    fields.push(...extractFields(def.right, config));
    return fields;
  }

  if (type === 'object') {
    const shape = typeof def.shape === 'function' ? def.shape() : def.shape;

    for (const [fieldName, fieldSchema] of Object.entries(shape)) {
      if (excludeSet.has(fieldName)) {
        continue;
      }

      const flattenSchema = powerSyncConfig.flatten[fieldName];
      if (flattenSchema) {
        const nestedFields = flattenComplexType(fieldName, flattenSchema);
        fields.push(...nestedFields);
        continue;
      }

      const columnType = getColumnType(fieldSchema);
      if (columnType) {
        fields.push({
          camelCase: fieldName,
          pascalCase: toPascalCase(fieldName),
        });
      }
    }
  }

  return fields;
}

/**
 * Flattens a complex type into prefixed column names.
 * @param {string} fieldName
 * @param {string} schemaName
 * @returns {Array<{camelCase: string, pascalCase: string}>}
 */
function flattenComplexType(fieldName, schemaName) {
  const fields = [];
  const schema = schemas[schemaName];

  if (!schema) {
    console.warn(`  Warning: Schema ${schemaName} not found for flattening`);
    return fields;
  }

  const excludeSet = new Set(powerSyncConfig.flattenExclude[schemaName] || []);

  let shape;
  let currentDef = schema._def;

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
      // Flattened fields: source_sourcePath maps to Source_SourcePath in DB
      fields.push({
        camelCase: `${fieldName}_${nestedName}`,
        pascalCase: `${toPascalCase(fieldName)}_${toPascalCase(nestedName)}`,
      });
    }
  }

  return fields;
}

/**
 * Generates a SELECT statement for a table.
 * @param {string} tableName
 * @param {Array<{camelCase: string, pascalCase: string}>} fields
 * @returns {string}
 */
function generateSelect(tableName, fields) {
  const columnMappings = fields.map((f) => {
    if (f.camelCase === f.pascalCase.toLowerCase() && !f.camelCase.includes('_')) {
      // Simple case: "title" -> "Title" as title
      return `"${f.pascalCase}" as ${f.camelCase}`;
    }
    // Needs quoting: "createdAt" or "source_sourcePath"
    return `"${f.pascalCase}" as "${f.camelCase}"`;
  });

  const indent = '              ';
  const columnList = columnMappings.join(',\n' + indent);

  return `- SELECT
${indent}${columnList}
${indent.slice(2)}FROM "${tableName}"`;
}

/**
 * Generates the sync rules YAML content.
 * @returns {string}
 */
function generateSyncRulesYaml() {
  const selectStatements = [];

  for (const [entityName, config] of Object.entries(powerSyncConfig.entities)) {
    const schema = schemas[entityName];

    if (!schema) {
      console.warn(`Warning: Zod schema '${entityName}' not found, skipping`);
      continue;
    }

    console.log(`Processing ${entityName}...`);
    const selectSql = config.customSelect
      ? config.customSelect.trim()
      : generateSelect(config.tableName, extractFields(schema, config));
    // Ensure proper YAML list format with indentation
    const select = selectSql.startsWith('- ') ? selectSql : `- ${selectSql}`;
    selectStatements.push({ entityName, select });
  }

  const dataSection = selectStatements
    .map(({ entityName, select }) => `          # ${entityName}\n          ${select}`)
    .join('\n\n');

  return `# AUTO-GENERATED PowerSync Sync Rules - DO NOT EDIT
#
# Generated from Zod schemas via: npm run powersync:sync-rules
# Source: frontend/src/generated/zod-schemas.ts
#
# Type flow: C# Entities → OpenAPI → Zod Schemas → This file
#
# To regenerate: npm run openapi:sync

bucket_definitions:
  global:
    data:
${dataSection}
`;
}

// Generate and write the sync rules
const syncRulesYaml = generateSyncRulesYaml();
const outputPath = path.join(__dirname, '../../powersync/sync-rules.yaml');

fs.writeFileSync(outputPath, syncRulesYaml);
console.log(`\nWritten sync rules to ${outputPath}`);
