import {
  DaysOfWeek,
  IntervalUnit,
  RecurrenceFrequency,
  RecurrenceType,
  type EnergyLevel,
  type Priority,
  type RecurrencePattern,
} from '@/types'

export interface RecurrencePatternRow {
  id: string
  createdAt: string | null
  modifiedAt: string | null
  type: number
  frequency: number | null
  fixedInterval: number
  daysOfWeek: number | null
  dayOfMonth: number | null
  weekOfMonth: number | null
  monthOfYear: number | null
  intervalValue: number | null
  intervalUnit: number | null
  startTime: string | null
  endDate: string | null
  maxOccurrences: number | null
  occurrenceCount: number
  isActive: number
  templateTitle: string
  templateDescription: string | null
  templateContextId: string | null
  templateProjectId: string | null
  templatePriority: number
  templateEnergyLevel: number | null
  templateEstimatedMinutes: number | null
  templateIsNextAction: number
  currentActionItemId: string | null
  // From JOINs
  templateContextName?: string | null
  templateProjectTitle?: string | null
}

/**
 * Map a database row from RecurrencePatterns table to a RecurrencePattern domain object.
 */
export function mapRecurrenceRowToPattern(row: RecurrencePatternRow): RecurrencePattern {
  return {
    id: row.id,
    createdAt: row.createdAt ?? new Date().toISOString(),
    modifiedAt: row.modifiedAt,
    type: row.type as RecurrenceType,
    frequency: row.frequency as RecurrenceFrequency | null,
    fixedInterval: row.fixedInterval,
    daysOfWeek: row.daysOfWeek,
    dayOfMonth: row.dayOfMonth,
    weekOfMonth: row.weekOfMonth,
    monthOfYear: row.monthOfYear,
    intervalValue: row.intervalValue,
    intervalUnit: row.intervalUnit as IntervalUnit | null,
    startTime: row.startTime,
    endDate: row.endDate,
    maxOccurrences: row.maxOccurrences,
    occurrenceCount: row.occurrenceCount,
    isActive: row.isActive === 1,
    templateTitle: row.templateTitle,
    templateDescription: row.templateDescription,
    templateContextId: row.templateContextId,
    templateProjectId: row.templateProjectId,
    templatePriority: row.templatePriority as Priority,
    templateEnergyLevel: row.templateEnergyLevel as EnergyLevel | null,
    templateEstimatedMinutes: row.templateEstimatedMinutes,
    templateIsNextAction: row.templateIsNextAction === 1,
    currentActionItemId: row.currentActionItemId,
  }
}

/**
 * Parse an ISO date string to a Date object.
 * Returns null for empty/invalid values.
 */
export function parseUtcDate(value?: string | null): Date | null {
  if (!value) return null
  const parsed = new Date(value)
  return Number.isNaN(parsed.getTime()) ? null : parsed
}

/**
 * Apply a start time (HH:MM:SS format) to a date.
 * If no startTime provided, returns the original date unchanged.
 */
export function applyStartTime(date: Date, startTime?: string | null): Date {
  if (!startTime) return date
  const [hours, minutes, seconds] = startTime.split(':').map((part) => parseInt(part, 10))
  const result = new Date(date.getTime())
  result.setUTCHours(hours || 0, minutes || 0, seconds || 0, 0)
  return result
}

/**
 * Format a Date for database storage.
 * Returns ISO string with time (2026-01-15T09:00:00.000Z) or date-only (2026-01-15).
 */
export function formatDateForDb(date: Date, includeTime: boolean): string {
  const iso = date.toISOString()
  return includeTime ? iso : iso.split('T')[0]
}

/**
 * Calculate the next occurrence date for a recurrence pattern.
 * Returns null if the pattern's end date has passed or max occurrences reached.
 * @param pattern The recurrence pattern to calculate from
 * @param fromDate The reference date (typically the previous occurrence or completion date)
 */
export function calculateNextOccurrence(pattern: RecurrencePattern, fromDate: Date): Date | null {
  const nextDate = pattern.type === RecurrenceType.Relative
    ? calculateRelativeOccurrence(pattern, fromDate)
    : calculateFixedOccurrence(pattern, fromDate)

  const endDate = parseUtcDate(pattern.endDate)
  if (endDate && nextDate > endDate) {
    return null
  }

  return nextDate
}

function calculateRelativeOccurrence(pattern: RecurrencePattern, fromDate: Date): Date {
  if (!pattern.intervalValue || pattern.intervalValue < 1 || pattern.intervalUnit == null) {
    return addDays(fromDate, 1)
  }

  const interval = pattern.intervalValue
  switch (pattern.intervalUnit) {
    case IntervalUnit.Days:
      return addDays(fromDate, interval)
    case IntervalUnit.Weeks:
      return addDays(fromDate, interval * 7)
    case IntervalUnit.Months:
      return addMonths(fromDate, interval)
    default:
      return addDays(fromDate, interval)
  }
}

function calculateFixedOccurrence(pattern: RecurrencePattern, fromDate: Date): Date {
  if (pattern.frequency == null) {
    return addDays(fromDate, 1)
  }

  const interval = Math.max(1, pattern.fixedInterval)
  switch (pattern.frequency) {
    case RecurrenceFrequency.Daily:
      return addDays(fromDate, interval)
    case RecurrenceFrequency.Weekly:
      return calculateWeeklyOccurrence(pattern, fromDate, interval)
    case RecurrenceFrequency.Monthly:
      return calculateMonthlyOccurrence(pattern, fromDate, interval)
    case RecurrenceFrequency.Yearly:
      return calculateYearlyOccurrence(pattern, fromDate, interval)
    default:
      return addDays(fromDate, 1)
  }
}

function calculateWeeklyOccurrence(pattern: RecurrencePattern, fromDate: Date, interval: number): Date {
  const targetDays = pattern.daysOfWeek ?? DaysOfWeek.None
  if (targetDays === DaysOfWeek.None) {
    return addDays(fromDate, 7 * interval)
  }

  const selectedDays = getSelectedDays(targetDays)
  const currentDay = fromDate.getUTCDay()

  for (const day of selectedDays) {
    if (day > currentDay) {
      return addDays(fromDate, day - currentDay)
    }
  }

  const firstDay = selectedDays[0]
  return addDays(fromDate, interval * 7 + (firstDay - currentDay))
}

function calculateMonthlyOccurrence(pattern: RecurrencePattern, fromDate: Date, interval: number): Date {
  const targetMonth = addMonths(stripTime(fromDate), interval)
  const year = targetMonth.getUTCFullYear()
  const month = targetMonth.getUTCMonth() + 1

  if (pattern.weekOfMonth && pattern.daysOfWeek && pattern.daysOfWeek !== DaysOfWeek.None) {
    const targetDayOfWeek = getFirstDayOfWeek(pattern.daysOfWeek)
    return getNthDayOfWeekInMonth(year, month, targetDayOfWeek, pattern.weekOfMonth)
  }

  if (pattern.dayOfMonth) {
    const day = Math.min(pattern.dayOfMonth, daysInMonth(year, month))
    return new Date(Date.UTC(year, month - 1, day, 0, 0, 0))
  }

  const targetDay = Math.min(fromDate.getUTCDate(), daysInMonth(year, month))
  return new Date(Date.UTC(year, month - 1, targetDay, 0, 0, 0))
}

function calculateYearlyOccurrence(pattern: RecurrencePattern, fromDate: Date, interval: number): Date {
  const base = stripTime(fromDate)
  const targetYear = base.getUTCFullYear() + interval
  const targetMonth = pattern.monthOfYear ?? base.getUTCMonth() + 1

  if (pattern.weekOfMonth && pattern.daysOfWeek && pattern.daysOfWeek !== DaysOfWeek.None) {
    const targetDayOfWeek = getFirstDayOfWeek(pattern.daysOfWeek)
    return getNthDayOfWeekInMonth(targetYear, targetMonth, targetDayOfWeek, pattern.weekOfMonth)
  }

  const day = Math.min(pattern.dayOfMonth ?? base.getUTCDate(), daysInMonth(targetYear, targetMonth))
  return new Date(Date.UTC(targetYear, targetMonth - 1, day, 0, 0, 0))
}

function getSelectedDays(days: number): number[] {
  const selected: number[] = []
  if (days & DaysOfWeek.Sunday) selected.push(0)
  if (days & DaysOfWeek.Monday) selected.push(1)
  if (days & DaysOfWeek.Tuesday) selected.push(2)
  if (days & DaysOfWeek.Wednesday) selected.push(3)
  if (days & DaysOfWeek.Thursday) selected.push(4)
  if (days & DaysOfWeek.Friday) selected.push(5)
  if (days & DaysOfWeek.Saturday) selected.push(6)
  return selected
}

function getFirstDayOfWeek(days: number): number {
  if (days & DaysOfWeek.Sunday) return 0
  if (days & DaysOfWeek.Monday) return 1
  if (days & DaysOfWeek.Tuesday) return 2
  if (days & DaysOfWeek.Wednesday) return 3
  if (days & DaysOfWeek.Thursday) return 4
  if (days & DaysOfWeek.Friday) return 5
  if (days & DaysOfWeek.Saturday) return 6
  return 0
}

function getNthDayOfWeekInMonth(year: number, month: number, dayOfWeek: number, n: number): Date {
  const firstOfMonth = new Date(Date.UTC(year, month - 1, 1, 0, 0, 0))
  const firstDay = firstOfMonth.getUTCDay()
  const daysUntilTarget = (dayOfWeek - firstDay + 7) % 7
  const firstOccurrence = addDays(firstOfMonth, daysUntilTarget)
  let result = addDays(firstOccurrence, (n - 1) * 7)
  if (result.getUTCMonth() !== month - 1) {
    result = addDays(result, -7)
  }
  return result
}

function addDays(date: Date, days: number): Date {
  const result = new Date(date.getTime())
  result.setUTCDate(result.getUTCDate() + days)
  return result
}

function addMonths(date: Date, months: number): Date {
  const year = date.getUTCFullYear()
  const monthIndex = date.getUTCMonth()
  const day = date.getUTCDate()
  const targetMonthIndex = monthIndex + months
  const targetYear = year + Math.floor(targetMonthIndex / 12)
  const normalizedMonth = ((targetMonthIndex % 12) + 12) % 12
  const maxDay = daysInMonth(targetYear, normalizedMonth + 1)
  const targetDay = Math.min(day, maxDay)
  const result = new Date(Date.UTC(targetYear, normalizedMonth, targetDay, 0, 0, 0))
  result.setUTCHours(date.getUTCHours(), date.getUTCMinutes(), date.getUTCSeconds(), date.getUTCMilliseconds())
  return result
}

function stripTime(date: Date): Date {
  return new Date(Date.UTC(date.getUTCFullYear(), date.getUTCMonth(), date.getUTCDate(), 0, 0, 0))
}

function daysInMonth(year: number, month: number): number {
  return new Date(Date.UTC(year, month, 0)).getUTCDate()
}
