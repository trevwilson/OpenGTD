/**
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
import { z } from "zod";

type ActionItem = BaseEntity & {
  title: string;
  description?: (string | null) | undefined;
  status: ActionItemStatus;
  priority: Priority;
  isNextAction: boolean;
  energyLevel?: EnergyLevel | undefined;
  estimatedMinutes?: (number | null) | undefined;
  startDate?: (string | null) | undefined;
  dueDate?: (string | null) | undefined;
  deadline?: (string | null) | undefined;
  completedAt?: (string | null) | undefined;
  contextId?: (string | null) | undefined;
  projectId?: (string | null) | undefined;
  isBlocked: boolean;
  waitingFor?: (string | null) | undefined;
  waitingStartedAt?: (string | null) | undefined;
};
type BaseEntity = {
  id: string;
  createdAt: string;
  modifiedAt?: (string | null) | undefined;
  userId?: (number | null) | undefined;
};
type ActionItemStatus = 0 | 1 | 2 | 3;
type Priority = 0 | 1 | 2 | 3 | 4;
type EnergyLevel = 1 | 2 | 3;
type Project = BaseEntity & {
  title: string;
  description?: (string | null) | undefined;
  desiredOutcome?: (string | null) | undefined;
  status: ProjectStatus;
  priority: Priority;
  startDate?: (string | null) | undefined;
  dueDate?: (string | null) | undefined;
  deadline?: (string | null) | undefined;
  completedAt?: (string | null) | undefined;
  initialActionTitle?: (string | null) | undefined;
  actionItemCount: number;
  completedActionItemCount: number;
  nextActionCount: number;
  activeActionCount: number;
  waitingActionCount: number;
  hasNoNextActions: boolean;
  hasNoIncompleteActions: boolean;
  hasOnlyWaitingActions: boolean;
};
type ProjectStatus = 0 | 1 | 2 | 3;
type Context = BaseEntity & {
  name: string;
  displayName: string;
  description?: (string | null) | undefined;
  icon?: (string | null) | undefined;
  sortOrder?: (number | null) | undefined;
  isActive: boolean;
  activeActionCount: number;
};
type InboxItem = BaseEntity & {
  title: string;
  description?: (string | null) | undefined;
  type: InboxItemType;
  capturedAt: string;
  sourcePath?: (string | null) | undefined;
  externalId?: (string | null) | undefined;
  externalSource?: (string | null) | undefined;
  rawTitle?: (string | null) | undefined;
  suggestedContextId?: (string | null) | undefined;
  suggestedProjectId?: (string | null) | undefined;
  pendingProjectName?: (string | null) | undefined;
  suggestedPriority?: Priority | undefined;
  suggestedTimeMinutes?: (number | null) | undefined;
  suggestedDueDate?: (string | null) | undefined;
  suggestedDestination?: ProcessingDestination | undefined;
  suggestedContextName?: (string | null) | undefined;
  suggestedProjectTitle?: (string | null) | undefined;
  attachmentCount: number;
};
type InboxItemType = 0 | 1 | 2 | 3;
type ProcessingDestination = 1 | 2 | 3 | 4 | 5 | 6;
type ReferenceItem = BaseEntity &
  Partial<{
    title: string;
    description: string | null;
    filePath: string | null;
    tags: Array<string>;
    sourceDescription: string | null;
  }>;
type SomedayMaybeItem = BaseEntity &
  Partial<{
    title: string;
    description: string | null;
    reviewDate: string | null;
    category: string | null;
  }>;
type ConvertSomedayMaybeToActionDto = Partial<{
  contextId: string | null;
  projectId: string | null;
  isNextAction: boolean;
  priority: Priority;
  energyLevel: EnergyLevel;
  estimatedMinutes: number | null;
  startDate: string | null;
  dueDate: string | null;
  deadline: string | null;
}>;

const ActionItemStatus = z.union([
  z.literal(0),
  z.literal(1),
  z.literal(2),
  z.literal(3),
]);
const status = ActionItemStatus.nullish();
const BaseEntity: z.ZodType<BaseEntity> = z.object({
  id: z.string().min(1),
  createdAt: z.string().min(1).datetime({ offset: true }),
  modifiedAt: z.string().datetime({ offset: true }).nullish(),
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
const ActionItem: z.ZodType<ActionItem> = BaseEntity.and(
  z.object({
    title: z.string().min(0).max(500),
    description: z.string().min(0).max(4000).nullish(),
    status: ActionItemStatus,
    priority: Priority,
    isNextAction: z.boolean(),
    energyLevel: EnergyLevel.nullish(),
    estimatedMinutes: z.number().int().gte(1).lte(10080).nullish(),
    startDate: z.string().datetime({ offset: true }).nullish(),
    dueDate: z.string().datetime({ offset: true }).nullish(),
    deadline: z.string().datetime({ offset: true }).nullish(),
    completedAt: z.string().datetime({ offset: true }).nullish(),
    contextId: z.string().nullish(),
    projectId: z.string().nullish(),
    isBlocked: z.boolean(),
    waitingFor: z.string().min(0).max(200).nullish(),
    waitingStartedAt: z.string().datetime({ offset: true }).nullish(),
  })
);
const ProjectStatus = z.union([
  z.literal(0),
  z.literal(1),
  z.literal(2),
  z.literal(3),
]);
const status__2 = ProjectStatus.nullish();
const Project: z.ZodType<Project> = BaseEntity.and(
  z.object({
    title: z.string().min(0).max(500),
    description: z.string().min(0).max(4000).nullish(),
    desiredOutcome: z.string().min(0).max(2000).nullish(),
    status: ProjectStatus,
    priority: Priority,
    startDate: z.string().datetime({ offset: true }).nullish(),
    dueDate: z.string().datetime({ offset: true }).nullish(),
    deadline: z.string().datetime({ offset: true }).nullish(),
    completedAt: z.string().datetime({ offset: true }).nullish(),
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
const Context: z.ZodType<Context> = BaseEntity.and(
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
const InboxItem: z.ZodType<InboxItem> = BaseEntity.and(
  z.object({
    title: z.string().min(0).max(500),
    description: z.string().min(0).max(4000).nullish(),
    type: InboxItemType,
    capturedAt: z.string().min(1).datetime({ offset: true }),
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
const ReferenceItem: z.ZodType<ReferenceItem> = BaseEntity.and(
  z
    .object({
      title: z.string(),
      description: z.string().nullable(),
      filePath: z.string().nullable(),
      tags: z.array(z.string()),
      sourceDescription: z.string().nullable(),
    })
    .partial()
);
const SomedayMaybeItem: z.ZodType<SomedayMaybeItem> = BaseEntity.and(
  z
    .object({
      title: z.string(),
      description: z.string().nullable(),
      reviewDate: z.string().datetime({ offset: true }).nullable(),
      category: z.string().nullable(),
    })
    .partial()
);
const ConvertSomedayMaybeToActionDto: z.ZodType<ConvertSomedayMaybeToActionDto> =
  z
    .object({
      contextId: z.string().nullable(),
      projectId: z.string().nullable(),
      isNextAction: z.boolean(),
      priority: Priority,
      energyLevel: EnergyLevel.nullable(),
      estimatedMinutes: z.number().int().nullable(),
      startDate: z.string().datetime({ offset: true }).nullable(),
      dueDate: z.string().datetime({ offset: true }).nullable(),
      deadline: z.string().datetime({ offset: true }).nullable(),
    })
    .partial();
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
    createdAt: z.string().datetime({ offset: true }).nullable(),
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

export const schemas = {
  ActionItemStatus,
  status,
  BaseEntity,
  Priority,
  EnergyLevel,
  ActionItem,
  ProjectStatus,
  status__2,
  Project,
  Context,
  InboxItemType,
  ProcessingDestination,
  InboxItem,
  ReferenceItem,
  SomedayMaybeItem,
  ConvertSomedayMaybeToActionDto,
  CreateAttachmentFromSyncDto,
  UpdateAttachmentFromSyncDto,
};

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
