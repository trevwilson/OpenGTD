/**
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

const ActionItems = new Table({
  createdAt: column.text,
  modifiedAt: column.text,
  title: column.text,
  description: column.text,
  status: column.integer,
  priority: column.integer,
  isNextAction: column.integer,
  energyLevel: column.integer,
  estimatedMinutes: column.integer,
  startDate: column.text,
  dueDate: column.text,
  deadline: column.text,
  completedAt: column.text,
  contextId: column.text,
  projectId: column.text,
  source_sourcePath: column.text,
  source_externalId: column.text,
  source_externalSource: column.text,
  recurrencePatternId: column.text,
  waitingFor: column.text,
  waitingStartedAt: column.text,
});

const Projects = new Table({
  createdAt: column.text,
  modifiedAt: column.text,
  title: column.text,
  description: column.text,
  desiredOutcome: column.text,
  status: column.integer,
  priority: column.integer,
  startDate: column.text,
  dueDate: column.text,
  deadline: column.text,
  completedAt: column.text,
  source_sourcePath: column.text,
  source_externalId: column.text,
  source_externalSource: column.text,
});

const Contexts = new Table({
  createdAt: column.text,
  modifiedAt: column.text,
  name: column.text,
  displayName: column.text,
  description: column.text,
  icon: column.text,
  sortOrder: column.integer,
  isActive: column.integer,
});

const InboxItems = new Table({
  createdAt: column.text,
  modifiedAt: column.text,
  title: column.text,
  description: column.text,
  type: column.integer,
  capturedAt: column.text,
  sourcePath: column.text,
  externalId: column.text,
  externalSource: column.text,
  rawTitle: column.text,
  suggestedContextId: column.text,
  suggestedProjectId: column.text,
  pendingProjectName: column.text,
  suggestedPriority: column.integer,
  suggestedTimeMinutes: column.integer,
  suggestedDueDate: column.text,
  suggestedDestination: column.integer,
});

const ReferenceItems = new Table({
  createdAt: column.text,
  modifiedAt: column.text,
  title: column.text,
  description: column.text,
  filePath: column.text,
  source_sourcePath: column.text,
  source_externalId: column.text,
  source_externalSource: column.text,
});

const SomedayMaybeItems = new Table({
  createdAt: column.text,
  modifiedAt: column.text,
  title: column.text,
  description: column.text,
  source_sourcePath: column.text,
  source_externalId: column.text,
  source_externalSource: column.text,
  reviewDate: column.text,
  category: column.text,
});

const Tags = new Table({
  createdAt: column.text,
  modifiedAt: column.text,
  name: column.text,
  description: column.text,
});

const ReferenceTags = new Table({
  referenceItemId: column.text,
  tagId: column.text,
});

const TaskDependencies = new Table({
  dependentTaskId: column.text,
  prerequisiteTaskId: column.text,
  createdAt: column.text,
});

const Attachments = new Table({
  createdAt: column.text,
  modifiedAt: column.text,
  fileName: column.text,
  filePath: column.text,
  type: column.integer,
  mimeType: column.text,
  fileSize: column.integer,
  notes: column.text,
  externalId: column.text,
  actionItemId: column.text,
  projectId: column.text,
  inboxItemId: column.text,
  referenceItemId: column.text,
  somedayMaybeItemId: column.text,
});

const RecurrencePatterns = new Table({
  createdAt: column.text,
  modifiedAt: column.text,
  type: column.integer,
  frequency: column.integer,
  fixedInterval: column.integer,
  daysOfWeek: column.integer,
  dayOfMonth: column.integer,
  weekOfMonth: column.integer,
  monthOfYear: column.integer,
  intervalValue: column.integer,
  intervalUnit: column.integer,
  startTime: column.text,
  endDate: column.text,
  maxOccurrences: column.integer,
  occurrenceCount: column.integer,
  isActive: column.integer,
  templateTitle: column.text,
  templateDescription: column.text,
  templateContextId: column.text,
  templateProjectId: column.text,
  templatePriority: column.integer,
  templateEnergyLevel: column.integer,
  templateEstimatedMinutes: column.integer,
  templateIsNextAction: column.integer,
  currentActionItemId: column.text,
});

// Local-only table for tracking attachment upload/download state
// This is NOT synced to backend - managed by @powersync/attachments
const attachmentQueue = new AttachmentTable({ name: 'attachment_queue' });

// Table names must match PostgreSQL table names for PowerSync sync rules
export const AppSchema = new Schema({
  ActionItems,
  Projects,
  Contexts,
  InboxItems,
  ReferenceItems,
  SomedayMaybeItems,
  Tags,
  ReferenceTags,
  TaskDependencies,
  Attachments,
  RecurrencePatterns,
  // Local-only tables (not synced)
  attachment_queue: attachmentQueue,
});

export type Database = (typeof AppSchema)['types'];
