import { column, Schema, Table } from '@powersync/web'
import { AttachmentTable } from '@powersync/attachments'

// Define tables matching our C# entities
// Note: 'id' is implicit - PowerSync adds it automatically as primary key


const actions = new Table({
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
  title: column.text,
  description: column.text,
  type: column.text,
  sourcePath: column.text,
  capturedAt: column.text,
  createdAt: column.text,
  updatedAt: column.text,
})

const referenceItems = new Table({
  title: column.text,
  description: column.text,
  filePath: column.text,
  createdAt: column.text,
  updatedAt: column.text,
})

const somedayMaybeItems = new Table({
  title: column.text,
  description: column.text,
  category: column.text,
  reviewDate: column.text,
  createdAt: column.text,
  updatedAt: column.text,
})

const tags = new Table({
  name: column.text,
  description: column.text,
  createdAt: column.text,
  updatedAt: column.text,
})

const referenceTags = new Table({
  referenceItemId: column.text,
  tagId: column.text,
})

const taskDependencies = new Table({
  dependentTaskId: column.text,
  prerequisiteTaskId: column.text,
  createdAt: column.text,
})

const attachments = new Table({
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

// Local-only table for tracking attachment upload/download state
// This is NOT synced to backend - it's managed by @powersync/attachments
const attachmentQueue = new AttachmentTable({ name: 'attachment_queue' })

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
  // Local-only tables (not synced)
  attachment_queue: attachmentQueue,
})

export type Database = (typeof AppSchema)['types']
