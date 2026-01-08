import { column, Schema, Table } from '@powersync/web'

// Define tables matching our C# entities

const actions = new Table({
  id: column.integer,
  title: column.text,
  description: column.text,
  status: column.integer, // ActionItemStatus enum
  priority: column.integer, // Priority enum
  contextId: column.integer,
  projectId: column.integer,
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
  id: column.integer,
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
  id: column.integer,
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
  id: column.integer,
  title: column.text,
  description: column.text,
  type: column.text,
  sourcePath: column.text,
  capturedAt: column.text,
  createdAt: column.text,
  updatedAt: column.text,
})

const referenceItems = new Table({
  id: column.integer,
  title: column.text,
  description: column.text,
  url: column.text,
  sourceDescription: column.text,
  createdAt: column.text,
  updatedAt: column.text,
})

const somedayMaybeItems = new Table({
  id: column.integer,
  title: column.text,
  description: column.text,
  category: column.text,
  reviewDate: column.text,
  createdAt: column.text,
  updatedAt: column.text,
})

const tags = new Table({
  id: column.integer,
  name: column.text,
  description: column.text,
  createdAt: column.text,
  updatedAt: column.text,
})

const referenceTags = new Table({
  id: column.integer,
  referenceItemId: column.integer,
  tagId: column.integer,
})

const taskDependencies = new Table({
  id: column.integer,
  dependentTaskId: column.integer,
  prerequisiteTaskId: column.integer,
  createdAt: column.text,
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
})

export type Database = (typeof AppSchema)['types']
