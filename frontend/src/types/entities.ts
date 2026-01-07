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
  dependentTaskId: number
  dependentTaskTitle: string
  prerequisiteTaskId: number
  prerequisiteTaskTitle: string
  createdAt: string // ISO date string
}

// Action Items
export interface ActionItemDto {
  id: number
  title: string
  description?: string
  contextId?: number
  contextName?: string
  projectId?: number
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
  contextId?: number
  projectId?: number
  priority?: Priority
  energyLevel?: EnergyLevel
  estimatedMinutes?: number
  startDate?: string
  dueDate?: string
  deadline?: string
  isNextAction?: boolean
}

export interface UpdateActionItemDto extends Partial<CreateActionItemDto> {
  id: number
  status?: ActionItemStatus
}

// Contexts
export interface ContextDto {
  id: number
  name: string
  displayName: string
  description?: string
  icon?: string
  isActive: boolean
  sortOrder: number
}

export interface CreateContextDto {
  name: string
  displayName?: string
  description?: string
  icon?: string
}

export interface UpdateContextDto extends Partial<CreateContextDto> {
  id: number
  isActive?: boolean
  sortOrder?: number
}

// Projects
export interface ProjectDto {
  id: number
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
  id: number
  status?: ProjectStatus
}

// Inbox Items
export interface InboxItemDto {
  id: number
  title: string
  description?: string
  type: string
  capturedAt: string
  sourcePath?: string
  // Parsed suggestions
  rawTitle?: string
  suggestedContextId?: number
  suggestedContextName?: string
  suggestedProjectId?: number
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
  id: number
  title: string
  description?: string
  url?: string
  tags: string[]
  sourceDescription?: string
  createdAt: string
  modifiedAt?: string
}

export interface CreateReferenceItemDto {
  title: string
  description?: string
  url?: string
  tags?: string[]
}

export interface UpdateReferenceItemDto extends Partial<CreateReferenceItemDto> {
  id: number
}

// Tags
export interface TagDto {
  id: number
  name: string
  description?: string
  referenceCount: number
}

// Someday/Maybe Items
export interface SomedayMaybeItemDto {
  id: number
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
  id: number
}

// Action Filters
export interface ActionFilterDto {
  status?: ActionItemStatus
  contextId?: number
  projectId?: number
  priority?: Priority
  energyLevel?: EnergyLevel
  maxMinutes?: number
  showBlocked?: boolean
  searchTerm?: string
}
