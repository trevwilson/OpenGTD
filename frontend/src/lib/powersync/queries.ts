/**
 * Query utilities for PowerSync incremental queries.
 *
 * Incremental queries only emit updates when actual data changes,
 * preserving object references for unchanged rows. This prevents
 * unnecessary re-renders in React components.
 */

/**
 * Row comparator interface for incremental watched queries.
 * PowerSync uses this to determine when to emit updates.
 */
export interface RowComparator<T> {
  /** Returns a unique key for each row (typically the id) */
  keyBy: (item: T) => string
  /** Returns a string for deep equality comparison */
  compareBy: (item: T) => string
}

/**
 * Default row comparator for incremental queries.
 * Uses `id` as the key and JSON serialization for deep equality.
 *
 * @example
 * const { data } = useQuery('SELECT * FROM projects', [], {
 *   rowComparator: defaultRowComparator
 * })
 */
export const defaultRowComparator: RowComparator<{ id: string }> = {
  keyBy: (item) => item.id,
  compareBy: (item) => JSON.stringify(item),
}

/**
 * Create a row comparator with a custom key function.
 * Use this for tables that don't have an `id` field or need composite keys.
 *
 * @example
 * // For a junction table with composite key
 * const depComparator = createRowComparator<TaskDependencyRow>(
 *   (item) => `${item.dependentTaskId}-${item.prerequisiteTaskId}`
 * )
 */
export function createRowComparator<T>(keyBy: (item: T) => string): RowComparator<T> {
  return {
    keyBy,
    compareBy: (item) => JSON.stringify(item),
  }
}
