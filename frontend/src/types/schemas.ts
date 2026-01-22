/**
 * Frontend Zod schemas - extends auto-generated schemas with frontend-specific fields.
 *
 * The generated schemas (from C# via OpenAPI) define the API contract.
 * This file extends them with fields that the frontend adds via SQL JOINs
 * (e.g., contextName, projectTitle, prerequisites, dependents).
 */
import { z } from 'zod'
import {
  schemas,
  ActionItemSchema as GeneratedActionItemSchema,
  ProjectSchema as GeneratedProjectSchema,
  ContextSchema as GeneratedContextSchema,
  InboxItemSchema as GeneratedInboxItemSchema,
  ReferenceItemSchema as GeneratedReferenceItemSchema,
  SomedayMaybeItemSchema as GeneratedSomedayMaybeItemSchema,
  ActionItemStatusSchema,
  PrioritySchema,
  EnergyLevelSchema,
  ProjectStatusSchema,
  InboxItemTypeSchema,
  ProcessingDestinationSchema,
  BaseEntitySchema,
} from '@/generated/zod-schemas'

// Re-export generated schemas and enums
export {
  schemas,
  ActionItemStatusSchema,
  PrioritySchema,
  EnergyLevelSchema,
  ProjectStatusSchema,
  InboxItemTypeSchema,
  ProcessingDestinationSchema,
  BaseEntitySchema,
}

// Re-export enums from enums.ts (named enums like Priority.High)
export {
  Priority,
  ActionItemStatus,
  EnergyLevel,
  ProjectStatus,
  InboxItemType,
  ProcessingDestination,
  RecurrenceType,
  RecurrenceFrequency,
  DaysOfWeek,
  IntervalUnit,
} from './enums'

/**
 * Schema for task dependencies (prerequisites/dependents).
 * These relationships are resolved via SQL JOINs in the frontend.
 */
export const TaskDependencySchema = z.object({
  dependentTaskId: z.string(),
  dependentTaskTitle: z.string(),
  prerequisiteTaskId: z.string(),
  prerequisiteTaskTitle: z.string(),
  createdAt: z.string(),
})

/**
 * ActionItem schema extended with frontend JOIN fields (contextName, projectTitle, dependencies).
 */
export const ActionItemSchema = GeneratedActionItemSchema.and(z.object({
  // Fields from SQL JOINs
  contextName: z.string().optional(),
  projectTitle: z.string().optional(),
  prerequisites: z.array(TaskDependencySchema).default([]),
  dependents: z.array(TaskDependencySchema).default([]),
}))

/**
 * Project schema extended with actionItems arrays (from SQL JOINs).
 */
export const ProjectSchema = GeneratedProjectSchema.and(z.object({
  actionItems: z.array(z.lazy(() => ActionItemSchema)).default([]),
  nextActions: z.array(z.lazy(() => ActionItemSchema)).default([]),
}))

// Context - use generated directly (no extra frontend fields)
export const ContextSchema = GeneratedContextSchema

// InboxItem - use generated directly (already has suggestedContextName etc.)
export const InboxItemSchema = GeneratedInboxItemSchema

// ReferenceItem - use generated directly
export const ReferenceItemSchema = GeneratedReferenceItemSchema

// SomedayMaybeItem - use generated directly
export const SomedayMaybeItemSchema = GeneratedSomedayMaybeItemSchema

/** Schema for file attachments. */
export const AttachmentSchema = z.object({
  id: z.string(),
  fileName: z.string(),
  filePath: z.string(),
  type: z.string(),
  mimeType: z.string().optional(),
  fileSize: z.number().int().optional(),
  notes: z.string().optional(),
  createdAt: z.string(),
})

/** Schema for tags (used for organizing reference items). */
export const TagSchema = z.object({
  id: z.string(),
  name: z.string(),
  description: z.string().optional(),
  referenceCount: z.number().int().default(0),
})

/** Schema for filtering action items in list views. */
export const ActionFilterSchema = z.object({
  status: ActionItemStatusSchema.optional(),
  contextId: z.string().optional(),
  projectId: z.string().optional(),
  priority: PrioritySchema.optional(),
  energyLevel: EnergyLevelSchema.optional(),
  maxMinutes: z.number().int().optional(),
  showBlocked: z.boolean().optional(),
  searchTerm: z.string().optional(),
})

// =============================================================================
// Mutation input schemas
// =============================================================================

/** Schema for creating a new action item. */
export const CreateActionItemSchema = z.object({
  title: z.string().min(1).max(500),
  description: z.string().max(4000).optional(),
  contextId: z.string().optional(),
  projectId: z.string().optional(),
  priority: PrioritySchema.optional(),
  energyLevel: EnergyLevelSchema.optional(),
  estimatedMinutes: z.number().int().min(1).max(10080).optional(),
  startDate: z.string().optional(),
  dueDate: z.string().optional(),
  deadline: z.string().optional(),
  isNextAction: z.boolean().optional(),
})

/** Schema for updating an existing action item. */
export const UpdateActionItemSchema = CreateActionItemSchema.partial().extend({
  id: z.string(),
  status: ActionItemStatusSchema.optional(),
})

/** Schema for creating a new project. */
export const CreateProjectSchema = z.object({
  title: z.string().min(1).max(500),
  description: z.string().max(4000).optional(),
  desiredOutcome: z.string().max(2000).optional(),
  priority: PrioritySchema.optional(),
  startDate: z.string().optional(),
  dueDate: z.string().optional(),
  deadline: z.string().optional(),
  initialActionTitle: z.string().max(500).optional(),
})

/** Schema for updating an existing project. */
export const UpdateProjectSchema = CreateProjectSchema.partial().extend({
  id: z.string(),
  status: ProjectStatusSchema.optional(),
})

/** Schema for creating a new context. */
export const CreateContextSchema = z.object({
  name: z.string().min(1).max(100),
  displayName: z.string().max(100).optional(),
  description: z.string().max(500).optional(),
  icon: z.string().max(50).optional(),
})

/** Schema for updating an existing context. */
export const UpdateContextSchema = CreateContextSchema.partial().extend({
  id: z.string(),
  isActive: z.boolean().optional(),
  sortOrder: z.number().int().optional(),
})

/** Schema for creating a new inbox item. */
export const CreateInboxItemSchema = z.object({
  title: z.string().min(1).max(500),
  description: z.string().max(4000).optional(),
})

/** Schema for creating a new reference item. */
export const CreateReferenceItemSchema = z.object({
  title: z.string().min(1).max(500),
  description: z.string().max(4000).optional(),
  filePath: z.string().optional(),
  tags: z.array(z.string()).optional(),
})

/** Schema for updating an existing reference item. */
export const UpdateReferenceItemSchema = CreateReferenceItemSchema.partial().extend({
  id: z.string(),
})

/** Schema for creating a new someday/maybe item. */
export const CreateSomedayMaybeItemSchema = z.object({
  title: z.string().min(1).max(500),
  description: z.string().max(4000).optional(),
  category: z.string().optional(),
  reviewDate: z.string().optional(),
})

/** Schema for updating an existing someday/maybe item. */
export const UpdateSomedayMaybeItemSchema = CreateSomedayMaybeItemSchema.partial().extend({
  id: z.string(),
})

// =============================================================================
// Recurrence pattern schemas
// =============================================================================

/** Recurrence type: Fixed (0) or Relative (1). */
export const RecurrenceTypeSchema = z.union([z.literal(0), z.literal(1)])
/** Recurrence frequency: Daily (0), Weekly (1), Monthly (2), Yearly (3). */
export const RecurrenceFrequencySchema = z.union([z.literal(0), z.literal(1), z.literal(2), z.literal(3)])
/** Interval unit for relative recurrence: Days (0), Weeks (1), Months (2). */
export const IntervalUnitSchema = z.union([z.literal(0), z.literal(1), z.literal(2)])

/** Schema for recurrence patterns (repeating tasks). */
export const RecurrencePatternSchema = z.object({
  id: z.string(),
  createdAt: z.string(),
  modifiedAt: z.string().optional().nullable(),
  type: RecurrenceTypeSchema,
  frequency: RecurrenceFrequencySchema.optional().nullable(),
  fixedInterval: z.number().int().default(1),
  daysOfWeek: z.number().int().optional().nullable(),
  dayOfMonth: z.number().int().optional().nullable(),
  weekOfMonth: z.number().int().optional().nullable(),
  monthOfYear: z.number().int().optional().nullable(),
  intervalValue: z.number().int().optional().nullable(),
  intervalUnit: IntervalUnitSchema.optional().nullable(),
  startTime: z.string().optional().nullable(),
  endDate: z.string().optional().nullable(),
  maxOccurrences: z.number().int().optional().nullable(),
  occurrenceCount: z.number().int().default(0),
  isActive: z.boolean().default(true),
  templateTitle: z.string(),
  templateDescription: z.string().optional().nullable(),
  templateContextId: z.string().optional().nullable(),
  templateProjectId: z.string().optional().nullable(),
  templatePriority: PrioritySchema.default(0),
  templateEnergyLevel: EnergyLevelSchema.optional().nullable(),
  templateEstimatedMinutes: z.number().int().optional().nullable(),
  templateIsNextAction: z.boolean().default(false),
  currentActionItemId: z.string().optional().nullable(),
})

/** Schema for creating a new recurrence pattern with its first action instance. */
export const CreateRecurrencePatternSchema = z.object({
  type: RecurrenceTypeSchema,
  frequency: RecurrenceFrequencySchema.optional(),
  fixedInterval: z.number().int().min(1).default(1),
  daysOfWeek: z.number().int().optional(),
  dayOfMonth: z.number().int().min(1).max(31).optional(),
  weekOfMonth: z.number().int().min(1).max(5).optional(),
  monthOfYear: z.number().int().min(1).max(12).optional(),
  intervalValue: z.number().int().min(1).max(365).optional(),
  intervalUnit: IntervalUnitSchema.optional(),
  startTime: z.string().optional(),
  endDate: z.string().optional(),
  maxOccurrences: z.number().int().min(1).optional(),
  templateTitle: z.string().min(1).max(500),
  templateDescription: z.string().max(4000).optional(),
  templateContextId: z.string().optional(),
  templateProjectId: z.string().optional(),
  templatePriority: PrioritySchema.optional(),
  templateEnergyLevel: EnergyLevelSchema.optional(),
  templateEstimatedMinutes: z.number().int().min(1).max(10080).optional(),
  templateIsNextAction: z.boolean().optional(),
  firstOccurrenceDate: z.string().optional(),
})

/** Schema for updating an existing recurrence pattern. */
export const UpdateRecurrencePatternSchema = CreateRecurrencePatternSchema.omit({ firstOccurrenceDate: true })

// =============================================================================
// Inferred types from schemas
// =============================================================================

// Entity types (extended with frontend JOIN fields where applicable)
export type ActionItem = z.infer<typeof ActionItemSchema>
export type Project = z.infer<typeof ProjectSchema>
export type Context = z.infer<typeof ContextSchema>
export type InboxItem = z.infer<typeof InboxItemSchema>
export type ReferenceItem = z.infer<typeof ReferenceItemSchema>
export type SomedayMaybeItem = z.infer<typeof SomedayMaybeItemSchema>
export type Attachment = z.infer<typeof AttachmentSchema>
export type Tag = z.infer<typeof TagSchema>
export type TaskDependency = z.infer<typeof TaskDependencySchema>
export type ActionFilter = z.infer<typeof ActionFilterSchema>
export type RecurrencePattern = z.infer<typeof RecurrencePatternSchema>

// Input types for mutations
export type CreateActionItem = z.infer<typeof CreateActionItemSchema>
export type UpdateActionItem = z.infer<typeof UpdateActionItemSchema>
export type CreateProject = z.infer<typeof CreateProjectSchema>
export type UpdateProject = z.infer<typeof UpdateProjectSchema>
export type CreateContext = z.infer<typeof CreateContextSchema>
export type UpdateContext = z.infer<typeof UpdateContextSchema>
export type CreateInboxItem = z.infer<typeof CreateInboxItemSchema>
export type CreateReferenceItem = z.infer<typeof CreateReferenceItemSchema>
export type UpdateReferenceItem = z.infer<typeof UpdateReferenceItemSchema>
export type CreateSomedayMaybeItem = z.infer<typeof CreateSomedayMaybeItemSchema>
export type UpdateSomedayMaybeItem = z.infer<typeof UpdateSomedayMaybeItemSchema>
export type CreateRecurrencePattern = z.infer<typeof CreateRecurrencePatternSchema>
export type UpdateRecurrencePattern = z.infer<typeof UpdateRecurrencePatternSchema>

