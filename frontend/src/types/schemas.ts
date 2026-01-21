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

// Task dependency schema (for prerequisites/dependents - frontend-only via JOINs)
export const TaskDependencySchema = z.object({
  dependentTaskId: z.string(),
  dependentTaskTitle: z.string(),
  prerequisiteTaskId: z.string(),
  prerequisiteTaskTitle: z.string(),
  createdAt: z.string(),
})

// ActionItem extended with frontend JOIN fields
export const ActionItemSchema = GeneratedActionItemSchema.and(z.object({
  // Fields from SQL JOINs
  contextName: z.string().optional(),
  projectTitle: z.string().optional(),
  prerequisites: z.array(TaskDependencySchema).default([]),
  dependents: z.array(TaskDependencySchema).default([]),
}))

// Project extended with actionItems arrays (from JOINs)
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

// Attachment schema (not in generated - define manually)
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

// Tag schema
export const TagSchema = z.object({
  id: z.string(),
  name: z.string(),
  description: z.string().optional(),
  referenceCount: z.number().int().default(0),
})

// Filter schema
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

// Create/Update input schemas (for mutations)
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

export const UpdateActionItemSchema = CreateActionItemSchema.partial().extend({
  id: z.string(),
  status: ActionItemStatusSchema.optional(),
})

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

export const UpdateProjectSchema = CreateProjectSchema.partial().extend({
  id: z.string(),
  status: ProjectStatusSchema.optional(),
})

export const CreateContextSchema = z.object({
  name: z.string().min(1).max(100),
  displayName: z.string().max(100).optional(),
  description: z.string().max(500).optional(),
  icon: z.string().max(50).optional(),
})

export const UpdateContextSchema = CreateContextSchema.partial().extend({
  id: z.string(),
  isActive: z.boolean().optional(),
  sortOrder: z.number().int().optional(),
})

export const CreateInboxItemSchema = z.object({
  title: z.string().min(1).max(500),
  description: z.string().max(4000).optional(),
})

export const CreateReferenceItemSchema = z.object({
  title: z.string().min(1).max(500),
  description: z.string().max(4000).optional(),
  filePath: z.string().optional(),
  tags: z.array(z.string()).optional(),
})

export const UpdateReferenceItemSchema = CreateReferenceItemSchema.partial().extend({
  id: z.string(),
})

export const CreateSomedayMaybeItemSchema = z.object({
  title: z.string().min(1).max(500),
  description: z.string().max(4000).optional(),
  category: z.string().optional(),
  reviewDate: z.string().optional(),
})

export const UpdateSomedayMaybeItemSchema = CreateSomedayMaybeItemSchema.partial().extend({
  id: z.string(),
})

// Recurrence pattern schema (matching backend)
export const RecurrenceTypeSchema = z.union([z.literal(0), z.literal(1)]) // Fixed = 0, Relative = 1
export const RecurrenceFrequencySchema = z.union([z.literal(0), z.literal(1), z.literal(2), z.literal(3)])
export const IntervalUnitSchema = z.union([z.literal(0), z.literal(1), z.literal(2)])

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

