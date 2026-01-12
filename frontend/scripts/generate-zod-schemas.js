#!/usr/bin/env node
/**
 * Generates Zod schemas from OpenAPI spec, removing the Zodios API client.
 * Outputs clean schemas with proper exports.
 */
import { execSync } from 'child_process';
import { readFileSync, writeFileSync } from 'fs';
import { dirname, join } from 'path';
import { fileURLToPath } from 'url';

const __dirname = dirname(fileURLToPath(import.meta.url));
const rootDir = join(__dirname, '..');

// Generate raw output (without --with-description to avoid quote escaping issues)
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

// Add header comment
const header = `/**
 * AUTO-GENERATED Zod Schemas - DO NOT EDIT
 *
 * Generated from: src/api/swagger.json
 * Generator: openapi-zod-client
 *
 * These schemas provide:
 * - Runtime validation via .safeParse()
 * - TypeScript types via z.infer<>
 * - Compile-time safety via z.ZodType<ApiType> constraints
 *
 * Regenerate with: npm run openapi:generate-zod
 */
`;

cleanContent = header + cleanContent;

// Add type exports at the end
const typeExports = `
// Inferred types from schemas (for convenient imports)
export type ActionItemDto = z.infer<typeof schemas.ActionItem>;
export type ProjectDto = z.infer<typeof schemas.Project>;
export type ContextDto = z.infer<typeof schemas.Context>;
export type InboxItemDto = z.infer<typeof schemas.InboxItem>;
export type ReferenceItemDto = z.infer<typeof schemas.ReferenceItem>;
export type SomedayMaybeItemDto = z.infer<typeof schemas.SomedayMaybeItem>;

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
