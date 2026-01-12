#!/usr/bin/env node
/**
 * Generates Zod schemas from OpenAPI spec.
 *
 * Type flow: C# Entities → OpenAPI (NSwag) → swagger.json → Zod schemas → z.infer<> types
 *
 * The Zod schemas are the single source of truth for frontend types.
 * Runtime validation via .safeParse(), TypeScript types via z.infer<>.
 */
import { execSync } from 'child_process';
import { readFileSync, writeFileSync } from 'fs';
import { dirname, join } from 'path';
import { fileURLToPath } from 'url';

const __dirname = dirname(fileURLToPath(import.meta.url));
const rootDir = join(__dirname, '..');

// Generate raw output
console.log('Generating Zod schemas from OpenAPI spec...');
execSync(
  'npx openapi-zod-client src/api/swagger.json --output src/generated/zod-schemas.raw.ts --export-schemas --export-types',
  { cwd: rootDir, stdio: 'inherit' }
);

// Read generated file
const rawContent = readFileSync(join(rootDir, 'src/generated/zod-schemas.raw.ts'), 'utf-8');

// Find where the Zodios endpoints start
const endpointsStart = rawContent.indexOf('const endpoints = makeApi([');
if (endpointsStart === -1) {
  console.error('Could not find endpoints section');
  process.exit(1);
}

// Extract just the parts we need (before endpoints)
let cleanContent = rawContent.slice(0, endpointsStart);

// Remove the Zodios import
cleanContent = cleanContent.replace(
  /import \{ makeApi, Zodios, type ZodiosOptions \} from "@zodios\/core";\n/,
  ''
);

// Remove all local type definitions (everything from first 'type' to first 'const')
// Types will come from z.infer<> instead
const firstTypeIndex = cleanContent.indexOf('\ntype ');
const firstConstIndex = cleanContent.indexOf('\nconst ');
if (firstTypeIndex !== -1 && firstConstIndex !== -1 && firstTypeIndex < firstConstIndex) {
  cleanContent = cleanContent.slice(0, firstTypeIndex) + cleanContent.slice(firstConstIndex);
}

// Remove any z.ZodType<T> constraints (we don't need them without api-types.ts)
cleanContent = cleanContent.replace(
  /const (\w+): z\.ZodType<\1> =/g,
  'const $1 ='
);

// Fix Zod 4 deprecation: replace z.string().datetime() with z.iso.datetime()
// Pattern: z.string().min(1).datetime({ offset: true }) -> z.iso.datetime()
cleanContent = cleanContent.replace(
  /z\.string\(\)\.min\(1\)\.datetime\(\{ offset: true \}\)/g,
  'z.iso.datetime()'
);
// Pattern: z.string().datetime({ offset: true }) -> z.iso.datetime()
cleanContent = cleanContent.replace(
  /z\.string\(\)\.datetime\(\{ offset: true \}\)/g,
  'z.iso.datetime()'
);
// Pattern: z.string().datetime() (without options) -> z.iso.datetime()
cleanContent = cleanContent.replace(
  /z\.string\(\)\.datetime\(\)/g,
  'z.iso.datetime()'
);

// Add header
const header = `/**
 * AUTO-GENERATED Zod Schemas - DO NOT EDIT
 *
 * Generated from: src/api/swagger.json
 * Generator: openapi-zod-client + custom post-processing
 *
 * Type flow: C# Entities → OpenAPI → swagger.json → This file
 *
 * These schemas are the single source of truth for frontend types:
 * - Runtime validation via .safeParse()
 * - TypeScript types via z.infer<>
 *
 * Regenerate with: npm run openapi:sync
 */
import { z } from 'zod';

`;

cleanContent = header + cleanContent.replace(/import \{ z \} from "zod";\n\n?/, '');

// Add type exports at the end (without Dto suffix - these are full entities, not DTOs)
const typeExports = `
// Inferred types from schemas (single source of truth for frontend types)
export type ActionItem = z.infer<typeof schemas.ActionItem>;
export type Project = z.infer<typeof schemas.Project>;
export type Context = z.infer<typeof schemas.Context>;
export type InboxItem = z.infer<typeof schemas.InboxItem>;
export type ReferenceItem = z.infer<typeof schemas.ReferenceItem>;
export type SomedayMaybeItem = z.infer<typeof schemas.SomedayMaybeItem>;
export type BaseEntity = z.infer<typeof schemas.BaseEntity>;

// Note: Enum types (Priority, ActionItemStatus, etc.) are exported from types/enums.ts
// as named TypeScript enums for better DX (Priority.High vs 3)

// Re-export individual schemas for direct access
export const {
  ActionItemStatus: ActionItemStatusSchema,
  Priority: PrioritySchema,
  EnergyLevel: EnergyLevelSchema,
  ProjectStatus: ProjectStatusSchema,
  InboxItemType: InboxItemTypeSchema,
  ProcessingDestination: ProcessingDestinationSchema,
  BaseEntity: BaseEntitySchema,
  ActionItem: ActionItemSchema,
  Project: ProjectSchema,
  Context: ContextSchema,
  InboxItem: InboxItemSchema,
  ReferenceItem: ReferenceItemSchema,
  SomedayMaybeItem: SomedayMaybeItemSchema,
} = schemas;
`;

cleanContent = cleanContent.trim() + '\n' + typeExports;

// Write clean output
const outputPath = join(rootDir, 'src/generated/zod-schemas.ts');
writeFileSync(outputPath, cleanContent);
console.log(`Written clean schemas to ${outputPath}`);

// Remove raw file
execSync(`rm ${join(rootDir, 'src/generated/zod-schemas.raw.ts')}`);
console.log('Cleaned up temporary files');
