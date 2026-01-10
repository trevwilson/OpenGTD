import { column, Schema, Table } from '@powersync/web'

// Define tables matching our C# entities

const actions = new Table({
  id: column.text,
  title: column.text,
  description: column.text,
  status: column.integer, // ActionItemStatus enum
  priority: column.integer, // Priority enum
  contextId: column.text,
  projectId: column.text,
  energyLevel: column.integer,
  estimatedMinutes: column.integer,
  startDate: column.text, // ISO date string
  dueDate: column.text,
  deadline: column.text,
  isNextAction: column.integer, // boolean as 0/1
  completedAt: column.text,
  createdAt: column.text,
  updatedAt: column.text,
})

const projects = new Table({
  id: column.text,
  title: column.text,
  description: column.text,
  desiredOutcome: column.text,
  status: column.integer, // ProjectStatus enum
  priority: column.integer,
  startDate: column.text,
  dueDate: column.text,
  deadline: column.text,
  completedAt: column.text,
  createdAt: column.text,
  updatedAt: column.text,
})

const contexts = new Table({
  id: column.text,
  name: column.text,
  displayName: column.text,
  description: column.text,
  icon: column.text,
  isActive: column.integer, // boolean as 0/1
  sortOrder: column.integer,
  createdAt: column.text,
  updatedAt: column.text,
})

const inboxItems = new Table({
  id: column.text,
  title: column.text,
  description: column.text,
  type: column.text,
  sourcePath: column.text,
  capturedAt: column.text,
  createdAt: column.text,
  updatedAt: column.text,
})

const referenceItems = new Table({
  id: column.text,
  title: column.text,
  description: column.text,
  filePath: column.text,
  createdAt: column.text,
  updatedAt: column.text,
})

const somedayMaybeItems = new Table({
  id: column.text,
  title: column.text,
  description: column.text,
  category: column.text,
  reviewDate: column.text,
  createdAt: column.text,
  updatedAt: column.text,
})

const tags = new Table({
  id: column.text,
  name: column.text,
  description: column.text,
  createdAt: column.text,
  updatedAt: column.text,
})

const referenceTags = new Table({
  id: column.text,
  referenceItemId: column.text,
  tagId: column.text,
})

const taskDependencies = new Table({
  id: column.text,
  dependentTaskId: column.text,
  prerequisiteTaskId: column.text,
  createdAt: column.text,
})

const attachments = new Table({
  id: column.text,
  fileName: column.text,
  filePath: column.text,
  type: column.integer, // AttachmentType enum
  mimeType: column.text,
  fileSize: column.integer, // long stored as integer (SQLite limitation)
  notes: column.text,
  externalId: column.text,
  actionItemId: column.text,
  projectId: column.text,
  inboxItemId: column.text,
  referenceItemId: column.text,
  somedayMaybeItemId: column.text,
  createdAt: column.text,
  updatedAt: column.text,
})

// Table names must match PostgreSQL table names for PowerSync sync rules
export const AppSchema = new Schema({
  ActionItems: actions,
  Projects: projects,
  Contexts: contexts,
  InboxItems: inboxItems,
  ReferenceItems: referenceItems,
  SomedayMaybeItems: somedayMaybeItems,
  Tags: tags,
  ReferenceTags: referenceTags,
  TaskDependencies: taskDependencies,
  Attachments: attachments,
})

export type Database = (typeof AppSchema)['types']
