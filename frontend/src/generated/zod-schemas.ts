/**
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

const ActionItemStatus = z.union([
  z.literal(0),
  z.literal(1),
  z.literal(2),
  z.literal(3),
]);
const status = ActionItemStatus.nullish();
const BaseEntity = z.object({
  id: z.string().min(1),
  createdAt: z.iso.datetime(),
  modifiedAt: z.iso.datetime().nullish(),
  userId: z.number().int().nullish(),
});
const Priority = z.union([
  z.literal(0),
  z.literal(1),
  z.literal(2),
  z.literal(3),
  z.literal(4),
]);
const EnergyLevel = z.union([z.literal(1), z.literal(2), z.literal(3)]);
const SourceMetadata = z
  .object({
    sourcePath: z.string().nullable(),
    externalId: z.string().nullable(),
    externalSource: z.string().nullable(),
    hasSourceInfo: z.boolean(),
  })
  .partial();
const ActionItem = BaseEntity.and(
  z.object({
    title: z.string().min(0).max(500),
    description: z.string().min(0).max(4000).nullish(),
    status: ActionItemStatus,
    priority: Priority,
    isNextAction: z.boolean(),
    energyLevel: EnergyLevel.nullish(),
    estimatedMinutes: z.number().int().gte(1).lte(10080).nullish(),
    startDate: z.iso.datetime().nullish(),
    dueDate: z.iso.datetime().nullish(),
    deadline: z.iso.datetime().nullish(),
    completedAt: z.iso.datetime().nullish(),
    contextId: z.string().nullish(),
    projectId: z.string().nullish(),
    source: SourceMetadata.optional(),
    recurrencePatternId: z.string().nullish(),
    isBlocked: z.boolean(),
    waitingFor: z.string().min(0).max(200).nullish(),
    waitingStartedAt: z.iso.datetime().nullish(),
  })
);
const TaskDependency = z
  .object({
    id: z.string(),
    dependentTaskId: z.string(),
    prerequisiteTaskId: z.string(),
    createdAt: z.iso.datetime(),
  })
  .partial();
const ProjectStatus = z.union([
  z.literal(0),
  z.literal(1),
  z.literal(2),
  z.literal(3),
]);
const status__2 = ProjectStatus.nullish();
const Project = BaseEntity.and(
  z.object({
    title: z.string().min(0).max(500),
    description: z.string().min(0).max(4000).nullish(),
    desiredOutcome: z.string().min(0).max(2000).nullish(),
    status: ProjectStatus,
    priority: Priority,
    startDate: z.iso.datetime().nullish(),
    dueDate: z.iso.datetime().nullish(),
    deadline: z.iso.datetime().nullish(),
    completedAt: z.iso.datetime().nullish(),
    source: SourceMetadata.optional(),
    initialActionTitle: z.string().nullish(),
    actionItemCount: z.number().int(),
    completedActionItemCount: z.number().int(),
    nextActionCount: z.number().int(),
    activeActionCount: z.number().int(),
    waitingActionCount: z.number().int(),
    hasNoNextActions: z.boolean(),
    hasNoIncompleteActions: z.boolean(),
    hasOnlyWaitingActions: z.boolean(),
  })
);
const Context = BaseEntity.and(
  z.object({
    name: z.string().min(0).max(100),
    displayName: z.string().min(0).max(100),
    description: z.string().min(0).max(500).nullish(),
    icon: z.string().min(0).max(50).nullish(),
    sortOrder: z.number().int().nullish(),
    isActive: z.boolean(),
    activeActionCount: z.number().int(),
  })
);
const InboxItemType = z.union([
  z.literal(0),
  z.literal(1),
  z.literal(2),
  z.literal(3),
]);
const ProcessingDestination = z.union([
  z.literal(1),
  z.literal(2),
  z.literal(3),
  z.literal(4),
  z.literal(5),
  z.literal(6),
]);
const InboxItem = BaseEntity.and(
  z.object({
    title: z.string().min(0).max(500),
    description: z.string().min(0).max(4000).nullish(),
    type: InboxItemType,
    capturedAt: z.iso.datetime(),
    sourcePath: z.string().nullish(),
    externalId: z.string().nullish(),
    externalSource: z.string().nullish(),
    rawTitle: z.string().nullish(),
    suggestedContextId: z.string().nullish(),
    suggestedProjectId: z.string().nullish(),
    pendingProjectName: z.string().nullish(),
    suggestedPriority: Priority.nullish(),
    suggestedTimeMinutes: z.number().int().nullish(),
    suggestedDueDate: z.string().nullish(),
    suggestedDestination: ProcessingDestination.nullish(),
    suggestedContextName: z.string().nullish(),
    suggestedProjectTitle: z.string().nullish(),
    attachmentCount: z.number().int(),
  })
);
const ReferenceItem = BaseEntity.and(
  z
    .object({
      title: z.string(),
      description: z.string().nullable(),
      filePath: z.string().nullable(),
      source: SourceMetadata,
      tags: z.array(z.string()),
      sourceDescription: z.string().nullable(),
    })
    .partial()
);
const Tag = BaseEntity.and(
  z.object({
    name: z.string().max(100).optional(),
    description: z.string().max(500).nullish(),
    referenceCount: z.number().int(),
  })
);
const ReferenceTag = z
  .object({ id: z.string(), referenceItemId: z.string(), tagId: z.string() })
  .partial();
const SomedayMaybeItem = BaseEntity.and(
  z
    .object({
      title: z.string(),
      description: z.string().nullable(),
      source: SourceMetadata,
      reviewDate: z.iso.datetime().nullable(),
      category: z.string().nullable(),
    })
    .partial()
);
const ConvertSomedayMaybeToActionDto =
  z
    .object({
      contextId: z.string().nullable(),
      projectId: z.string().nullable(),
      isNextAction: z.boolean(),
      priority: Priority,
      energyLevel: EnergyLevel.nullable(),
      estimatedMinutes: z.number().int().nullable(),
      startDate: z.iso.datetime().nullable(),
      dueDate: z.iso.datetime().nullable(),
      deadline: z.iso.datetime().nullable(),
    })
    .partial();
const RecurrenceType = z.union([z.literal(0), z.literal(1)]);
const RecurrenceFrequency = z.union([
  z.literal(0),
  z.literal(1),
  z.literal(2),
  z.literal(3),
]);
const DaysOfWeek = z.union([
  z.literal(0),
  z.literal(1),
  z.literal(2),
  z.literal(4),
  z.literal(8),
  z.literal(16),
  z.literal(32),
  z.literal(62),
  z.literal(64),
  z.literal(65),
  z.literal(127),
]);
const IntervalUnit = z.union([z.literal(0), z.literal(1), z.literal(2)]);
const RecurrencePattern = BaseEntity.and(
  z.object({
    type: RecurrenceType,
    frequency: RecurrenceFrequency.nullish(),
    fixedInterval: z.number().int().optional(),
    daysOfWeek: DaysOfWeek.nullish(),
    dayOfMonth: z.number().int().gte(1).lte(31).nullish(),
    weekOfMonth: z.number().int().gte(1).lte(5).nullish(),
    monthOfYear: z.number().int().gte(1).lte(12).nullish(),
    intervalValue: z.number().int().gte(1).lte(365).nullish(),
    intervalUnit: IntervalUnit.nullish(),
    startTime: z.string().nullish(),
    endDate: z.iso.datetime().nullish(),
    maxOccurrences: z.number().int().gte(1).lte(1000).nullish(),
    occurrenceCount: z.number().int().optional(),
    isActive: z.boolean(),
    templateTitle: z.string().min(0).max(500),
    templateDescription: z.string().min(0).max(4000).nullish(),
    templateContextId: z.string().nullish(),
    templateProjectId: z.string().nullish(),
    templatePriority: Priority,
    templateEnergyLevel: EnergyLevel.nullish(),
    templateEstimatedMinutes: z.number().int().gte(1).lte(10080).nullish(),
    templateIsNextAction: z.boolean().optional(),
    currentActionItemId: z.string().nullish(),
  })
);
const CreateRecurrencePatternDto = z
  .object({
    type: RecurrenceType,
    frequency: RecurrenceFrequency.nullable(),
    fixedInterval: z.number().int(),
    daysOfWeek: DaysOfWeek.nullable(),
    dayOfMonth: z.number().int().nullable(),
    weekOfMonth: z.number().int().nullable(),
    monthOfYear: z.number().int().nullable(),
    intervalValue: z.number().int().nullable(),
    intervalUnit: IntervalUnit.nullable(),
    startTime: z.string().nullable(),
    endDate: z.iso.datetime().nullable(),
    maxOccurrences: z.number().int().nullable(),
    templateTitle: z.string(),
    templateDescription: z.string().nullable(),
    templateContextId: z.string().nullable(),
    templateProjectId: z.string().nullable(),
    templatePriority: Priority,
    templateEnergyLevel: EnergyLevel.nullable(),
    templateEstimatedMinutes: z.number().int().nullable(),
    templateIsNextAction: z.boolean(),
    firstOccurrenceDate: z.iso.datetime().nullable(),
  })
  .partial();
const UpdateRecurrencePatternDto = z
  .object({
    type: RecurrenceType,
    frequency: RecurrenceFrequency.nullable(),
    fixedInterval: z.number().int(),
    daysOfWeek: DaysOfWeek.nullable(),
    dayOfMonth: z.number().int().nullable(),
    weekOfMonth: z.number().int().nullable(),
    monthOfYear: z.number().int().nullable(),
    intervalValue: z.number().int().nullable(),
    intervalUnit: IntervalUnit.nullable(),
    startTime: z.string().nullable(),
    endDate: z.iso.datetime().nullable(),
    maxOccurrences: z.number().int().nullable(),
    templateTitle: z.string(),
    templateDescription: z.string().nullable(),
    templateContextId: z.string().nullable(),
    templateProjectId: z.string().nullable(),
    templatePriority: Priority,
    templateEnergyLevel: EnergyLevel.nullable(),
    templateEstimatedMinutes: z.number().int().nullable(),
    templateIsNextAction: z.boolean(),
  })
  .partial();
const CreateRecurrencePatternFromSyncDto =
  z
    .object({
      id: z.string(),
      createdAt: z.iso.datetime().nullable(),
      modifiedAt: z.iso.datetime().nullable(),
      type: RecurrenceType,
      frequency: RecurrenceFrequency.nullable(),
      fixedInterval: z.number().int(),
      daysOfWeek: DaysOfWeek.nullable(),
      dayOfMonth: z.number().int().nullable(),
      weekOfMonth: z.number().int().nullable(),
      monthOfYear: z.number().int().nullable(),
      intervalValue: z.number().int().nullable(),
      intervalUnit: IntervalUnit.nullable(),
      startTime: z.string().nullable(),
      endDate: z.iso.datetime().nullable(),
      maxOccurrences: z.number().int().nullable(),
      occurrenceCount: z.number().int(),
      isActive: z.boolean(),
      currentActionItemId: z.string().nullable(),
      templateTitle: z.string(),
      templateDescription: z.string().nullable(),
      templateContextId: z.string().nullable(),
      templateProjectId: z.string().nullable(),
      templatePriority: Priority,
      templateEnergyLevel: EnergyLevel.nullable(),
      templateEstimatedMinutes: z.number().int().nullable(),
      templateIsNextAction: z.boolean(),
    })
    .partial();
const UpdateRecurrencePatternFromSyncDto =
  CreateRecurrencePatternFromSyncDto.and(z.object({}).partial());
const AttachmentType = z.union([z.literal(0), z.literal(1), z.literal(2)]);
const Attachment = BaseEntity.and(
  z
    .object({
      fileName: z.string().max(500),
      filePath: z.string().max(2000),
      type: AttachmentType,
      mimeType: z.string().max(200).nullable(),
      fileSize: z.number().int().nullable(),
      notes: z.string().max(2000).nullable(),
      externalId: z.string().max(500).nullable(),
      actionItemId: z.string().nullable(),
      projectId: z.string().nullable(),
      inboxItemId: z.string().nullable(),
      referenceItemId: z.string().nullable(),
      somedayMaybeItemId: z.string().nullable(),
    })
    .partial()
);
const CreateAttachmentFromSyncDto = z
  .object({
    id: z.string(),
    fileName: z.string(),
    filePath: z.string(),
    type: z.number().int(),
    mimeType: z.string().nullable(),
    fileSize: z.number().int().nullable(),
    notes: z.string().nullable(),
    inboxItemId: z.string().nullable(),
    actionItemId: z.string().nullable(),
    projectId: z.string().nullable(),
    referenceItemId: z.string().nullable(),
    somedayMaybeItemId: z.string().nullable(),
    createdAt: z.iso.datetime().nullable(),
  })
  .partial();
const UpdateAttachmentFromSyncDto = z
  .object({
    id: z.string(),
    fileName: z.string(),
    filePath: z.string(),
    type: z.number().int(),
    mimeType: z.string().nullable(),
    fileSize: z.number().int().nullable(),
    notes: z.string().nullable(),
    inboxItemId: z.string().nullable(),
    actionItemId: z.string().nullable(),
    projectId: z.string().nullable(),
    referenceItemId: z.string().nullable(),
    somedayMaybeItemId: z.string().nullable(),
  })
  .partial();
const PowerSyncTokenResponse = z.object({ token: z.string() }).partial();

export const schemas = {
  ActionItemStatus,
  status,
  BaseEntity,
  Priority,
  EnergyLevel,
  SourceMetadata,
  ActionItem,
  TaskDependency,
  ProjectStatus,
  status__2,
  Project,
  Context,
  InboxItemType,
  ProcessingDestination,
  InboxItem,
  ReferenceItem,
  Tag,
  ReferenceTag,
  SomedayMaybeItem,
  ConvertSomedayMaybeToActionDto,
  RecurrenceType,
  RecurrenceFrequency,
  DaysOfWeek,
  IntervalUnit,
  RecurrencePattern,
  CreateRecurrencePatternDto,
  UpdateRecurrencePatternDto,
  CreateRecurrencePatternFromSyncDto,
  UpdateRecurrencePatternFromSyncDto,
  AttachmentType,
  Attachment,
  CreateAttachmentFromSyncDto,
  UpdateAttachmentFromSyncDto,
  PowerSyncTokenResponse,
};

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
