// Generated from C# DTOs

import type {
  Priority,
  ActionItemStatus,
  EnergyLevel,
  ProjectStatus,
  ProcessingDestination,
} from './enums'

// Task Dependencies
export interface TaskDependencyDto {
  dependentTaskId: string
  dependentTaskTitle: string
  prerequisiteTaskId: string
  prerequisiteTaskTitle: string
  createdAt: string // ISO date string
}

// Action Items
export interface ActionItemDto {
  id: string
  title: string
  description?: string
  contextId?: string
  contextName?: string
  projectId?: string
  projectTitle?: string
  status: ActionItemStatus
  priority: Priority
  energyLevel?: EnergyLevel
  estimatedMinutes?: number
  startDate?: string
  dueDate?: string
  deadline?: string
  isNextAction: boolean
  createdAt: string
  completedAt?: string
  prerequisites: TaskDependencyDto[]
  dependents: TaskDependencyDto[]
  isBlocked: boolean
}

export interface CreateActionItemDto {
  title: string
  description?: string
  contextId?: string
  projectId?: string
  priority?: Priority
  energyLevel?: EnergyLevel
  estimatedMinutes?: number
  startDate?: string
  dueDate?: string
  deadline?: string
  isNextAction?: boolean
}

export interface UpdateActionItemDto extends Partial<CreateActionItemDto> {
  id: string
  status?: ActionItemStatus
}

// Contexts
export interface ContextDto {
  id: string
  name: string
  displayName: string
  description?: string
  icon?: string
  isActive: boolean
  sortOrder: number
  activeActionCount: number
}

export interface CreateContextDto {
  name: string
  displayName?: string
  description?: string
  icon?: string
}

export interface UpdateContextDto extends Partial<CreateContextDto> {
  id: string
  isActive?: boolean
  sortOrder?: number
}

// Projects
export interface ProjectDto {
  id: string
  title: string
  description?: string
  desiredOutcome?: string
  status: ProjectStatus
  priority: Priority
  startDate?: string
  dueDate?: string
  deadline?: string
  completedAt?: string
  createdAt: string
  actionItems: ActionItemDto[]
  nextActions: ActionItemDto[]
  // Computed counts
  actionItemCount: number
  completedActionItemCount: number
  nextActionCount: number
  activeActionCount: number
  waitingActionCount: number
  // Computed state indicators
  hasNoNextActions: boolean
  hasNoIncompleteActions: boolean
  hasOnlyWaitingActions: boolean
}

export interface CreateProjectDto {
  title: string
  description?: string
  desiredOutcome?: string
  priority?: Priority
  startDate?: string
  dueDate?: string
  deadline?: string
  initialActionTitle?: string
}

export interface UpdateProjectDto extends Partial<CreateProjectDto> {
  id: string
  status?: ProjectStatus
}

// Inbox Items
export interface InboxItemDto {
  id: string
  title: string
  description?: string
  type: string
  capturedAt: string
  sourcePath?: string
  // Parsed suggestions
  rawTitle?: string
  suggestedContextId?: string
  suggestedContextName?: string
  suggestedProjectId?: string
  suggestedProjectTitle?: string
  pendingProjectName?: string
  suggestedPriority?: Priority
  suggestedTimeMinutes?: number
  suggestedDueDate?: string
  suggestedDestination?: ProcessingDestination
  attachmentCount: number
}

export interface CreateInboxItemDto {
  title: string
  description?: string
  // Note: type omitted - backend defaults to InboxItemType.Note
}

// Reference Items
export interface ReferenceItemDto {
  id: string
  title: string
  description?: string
  filePath?: string
  tags: string[]
  sourceDescription?: string
  createdAt: string
  modifiedAt?: string
}

export interface CreateReferenceItemDto {
  title: string
  description?: string
  filePath?: string
  tags?: string[]
}

export interface UpdateReferenceItemDto extends Partial<CreateReferenceItemDto> {
  id: string
}

// Tags
export interface TagDto {
  id: string
  name: string
  description?: string
  referenceCount: number
}

// Someday/Maybe Items
export interface SomedayMaybeItemDto {
  id: string
  title: string
  description?: string
  category?: string
  reviewDate?: string
  createdAt: string
  modifiedAt?: string
}

export interface CreateSomedayMaybeItemDto {
  title: string
  description?: string
  category?: string
  reviewDate?: string
}

export interface UpdateSomedayMaybeItemDto extends Partial<CreateSomedayMaybeItemDto> {
  id: string
}

// Action Filters
export interface ActionFilterDto {
  status?: ActionItemStatus
  contextId?: string
  projectId?: string
  priority?: Priority
  energyLevel?: EnergyLevel
  maxMinutes?: number
  showBlocked?: boolean
  searchTerm?: string
}

// Attachments
export interface AttachmentDto {
  id: string
  fileName: string
  filePath: string
  type: string
  mimeType?: string
  fileSize?: number
  notes?: string
  createdAt: string
}
