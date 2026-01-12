const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec']
const MONTHS_FULL = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December']

/**
 * Smart date formatting - shows relative dates for nearby dates.
 * Examples: "Today", "Tomorrow", "Yesterday", "Monday", "Jan 15", "Jan 15, 2024"
 */
export function formatDateSmart(date: Date): string {
  const today = new Date()
  today.setHours(0, 0, 0, 0)
  const targetDate = new Date(date)
  targetDate.setHours(0, 0, 0, 0)

  const diffDays = Math.round((targetDate.getTime() - today.getTime()) / (1000 * 60 * 60 * 24))

  if (diffDays === 0) return 'Today'
  if (diffDays === 1) return 'Tomorrow'
  if (diffDays === -1) return 'Yesterday'
  if (diffDays > 1 && diffDays <= 7) {
    return date.toLocaleDateString('en-US', { weekday: 'long' })
  }
  if (date.getFullYear() === today.getFullYear()) {
    return date.toLocaleDateString('en-US', { month: 'short', day: 'numeric' })
  }
  return date.toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' })
}

/**
 * Flexible date parser supporting multiple formats:
 * - ISO: YYYY-MM-DD
 * - US: M/D/YYYY or M-D-YYYY
 * - Short: M/D or M-D (uses smart year)
 * - Named: "Jan 15", "January 15", "15 Jan"
 */
export function parseDate(input: string): Date | null {
  if (!input || !input.trim()) return null
  input = input.trim()

  // ISO format: YYYY-MM-DD
  let match = input.match(/^(\d{4})-(\d{1,2})-(\d{1,2})$/)
  if (match) {
    const [, year, month, day] = match
    return createDateIfValid(parseInt(year), parseInt(month), parseInt(day))
  }

  // M/D/YYYY or M-D-YYYY
  match = input.match(/^(\d{1,2})[/-](\d{1,2})[/-](\d{2,4})$/)
  if (match) {
    const [, month, day, yearStr] = match
    let year = parseInt(yearStr)
    if (yearStr.length === 2) year = 2000 + year
    return createDateIfValid(year, parseInt(month), parseInt(day))
  }

  // M/D or M-D (no year - use smart year)
  match = input.match(/^(\d{1,2})[/-](\d{1,2})$/)
  if (match) {
    const [, month, day] = match
    return createDateWithSmartYear(parseInt(month), parseInt(day))
  }

  // Month name formats: "Jan 15", "January 15"
  match = input.match(/^([a-zA-Z]+)\s+(\d{1,2})$/)
  if (match) {
    const [, monthName, day] = match
    const month = parseMonthName(monthName)
    if (month !== null) {
      return createDateWithSmartYear(month, parseInt(day))
    }
  }

  // Day Month: "15 Jan", "15 January"
  match = input.match(/^(\d{1,2})\s+([a-zA-Z]+)$/)
  if (match) {
    const [, day, monthName] = match
    const month = parseMonthName(monthName)
    if (month !== null) {
      return createDateWithSmartYear(month, parseInt(day))
    }
  }

  return null
}

/**
 * Parse month name (short or full) to 1-indexed month number.
 * Supports partial matching: "jan" → 1, "sept" → 9
 */
export function parseMonthName(name: string): number | null {
  if (!name) return null
  const lower = name.toLowerCase()
  const index = MONTHS.findIndex(m => m.toLowerCase() === lower)
  if (index !== -1) return index + 1
  const fullIndex = MONTHS_FULL.findIndex(m => m.toLowerCase() === lower)
  if (fullIndex !== -1) return fullIndex + 1
  // Partial match
  const partialIndex = MONTHS_FULL.findIndex(m => m.toLowerCase().startsWith(lower))
  if (partialIndex !== -1) return partialIndex + 1
  return null
}

/**
 * Create a Date if the given values are valid.
 * Month is 1-indexed (1 = January).
 */
export function createDateIfValid(year: number, month: number, day: number): Date | null {
  if (month < 1 || month > 12) return null
  if (day < 1) return null
  const daysInMonth = new Date(year, month, 0).getDate()
  if (day > daysInMonth) return null
  return new Date(year, month - 1, day)
}

/**
 * Create a date with smart year selection.
 * If the date has already passed this year, use next year.
 */
export function createDateWithSmartYear(month: number, day: number): Date | null {
  const today = new Date()
  const thisYear = today.getFullYear()
  const dateThisYear = createDateIfValid(thisYear, month, day)
  if (!dateThisYear) return null

  // If date is in the past, use next year
  if (dateThisYear < today) {
    return createDateIfValid(thisYear + 1, month, day)
  }
  return dateThisYear
}

/**
 * Check if two dates are the same calendar day.
 */
export function isSameDay(a: Date, b: Date): boolean {
  return (
    a.getFullYear() === b.getFullYear() &&
    a.getMonth() === b.getMonth() &&
    a.getDate() === b.getDate()
  )
}
