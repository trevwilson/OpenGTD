/**
 * Configuration for PowerSync schema generation from Zod schemas.
 *
 * This config defines which Zod schemas become PowerSync tables,
 * which fields to exclude (computed/NotMapped), and how to handle
 * complex types like SourceMetadata.
 *
 * @typedef {Object} EntityConfig
 * @property {string} tableName - PostgreSQL table name (must match sync rules)
 * @property {string[]} exclude - Fields to exclude from PowerSync (computed, NotMapped, etc.)
 *
 * @typedef {Object} PowerSyncConfig
 * @property {Record<string, EntityConfig>} entities - Zod schema name → table configuration
 * @property {Record<string, string>} flatten - Complex types to flatten: field name → Zod schema name
 * @property {Record<string, string[]>} flattenExclude - Fields to exclude when flattening complex types
 * @property {string[]} globalExclude - Fields to always exclude from all entities
 */

/** @type {PowerSyncConfig} */
export const powerSyncConfig = {
  entities: {
    ActionItem: {
      tableName: 'ActionItems',
      exclude: ['isBlocked'], // Computed from Prerequisites
    },
    Project: {
      tableName: 'Projects',
      exclude: [
        'initialActionTitle', // Input-only, not persisted
        'actionItemCount', // Computed from ActionItems
        'completedActionItemCount',
        'nextActionCount',
        'activeActionCount',
        'waitingActionCount',
        'hasNoNextActions',
        'hasNoIncompleteActions',
        'hasOnlyWaitingActions',
      ],
    },
    Context: {
      tableName: 'Contexts',
      exclude: ['activeActionCount'], // Computed from ActionItems
    },
    InboxItem: {
      tableName: 'InboxItems',
      exclude: [
        'attachmentCount', // Computed from Attachments
        'suggestedContextName', // Computed from Context
        'suggestedProjectTitle', // Computed from Project
      ],
    },
    ReferenceItem: {
      tableName: 'ReferenceItems',
      exclude: [
        'tags', // Computed from ReferenceTags junction
        'sourceDescription', // Computed from Source
      ],
    },
    SomedayMaybeItem: {
      tableName: 'SomedayMaybeItems',
      exclude: [],
    },
    Tag: {
      tableName: 'Tags',
      exclude: ['referenceCount'], // Computed from ReferenceTags
    },
    ReferenceTag: {
      tableName: 'ReferenceTags',
      exclude: [],
    },
    TaskDependency: {
      tableName: 'TaskDependencies',
      exclude: [],
    },
    Attachment: {
      tableName: 'Attachments',
      exclude: [],
    },
  },

  // Complex types to flatten into parent tables
  // The nested object's fields become: parentField_nestedField
  flatten: {
    source: 'SourceMetadata',
  },

  // Fields to exclude when flattening complex types
  flattenExclude: {
    SourceMetadata: ['hasSourceInfo'], // Computed property
  },

  // Fields excluded from ALL entities (BaseEntity fields handled specially)
  globalExclude: [
    'id', // PowerSync adds id implicitly
    'userId', // Not synced to client
  ],
};
