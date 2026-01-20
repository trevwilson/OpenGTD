/**
 * Format a duration in minutes to a human-readable string.
 * Examples: 30 → "30m", 60 → "1h", 90 → "1h 30m"
 */
export function formatDuration(minutes: number): string {
  if (minutes < 60) return `${minutes}m`
  const hours = Math.floor(minutes / 60)
  const remaining = minutes % 60
  if (remaining === 0) return `${hours}h`
  return `${hours}h ${remaining}m`
}

/**
 * Calculate deadline display info from an ISO date string.
 * Returns the formatted date and whether it's urgent (due today or overdue).
 */
export function formatDeadline(dateStr: string): { text: string; isUrgent: boolean } {
  const date = new Date(dateStr)
  const now = new Date()
  const daysUntil = Math.floor((date.getTime() - now.getTime()) / (1000 * 60 * 60 * 24))
  const text = date.toLocaleDateString('en-US', { month: 'short', day: 'numeric' })
  return { text: daysUntil < 1 ? `${text} !` : text, isUrgent: daysUntil < 1 }
}

/**
 * Sort actions by importance: priority (descending), then deadline (ascending).
 * Actions without deadlines are sorted after those with deadlines.
 */
export function sortByImportance<T extends { priority: number; deadline?: string | null }>(actions: T[]): T[] {
  return [...actions].sort((a, b) => {
    if (b.priority !== a.priority) return b.priority - a.priority
    const aDeadline = a.deadline ? new Date(a.deadline).getTime() : Infinity
    const bDeadline = b.deadline ? new Date(b.deadline).getTime() : Infinity
    return aDeadline - bDeadline
  })
}
