import {
  RecurrenceType,
  RecurrenceFrequency,
  DaysOfWeek,
  IntervalUnit,
} from '@/types'

/**
 * Parsed recurrence pattern from natural language input.
 */
export interface ParsedRecurrence {
  type: RecurrenceType
  frequency?: RecurrenceFrequency
  fixedInterval?: number
  daysOfWeek?: DaysOfWeek
  dayOfMonth?: number
  weekOfMonth?: number
  monthOfYear?: number
  intervalValue?: number
  intervalUnit?: IntervalUnit
}

/**
 * Day name to DaysOfWeek mapping.
 */
const DAY_MAP: Record<string, DaysOfWeek> = {
  sunday: DaysOfWeek.Sunday,
  sun: DaysOfWeek.Sunday,
  monday: DaysOfWeek.Monday,
  mon: DaysOfWeek.Monday,
  tuesday: DaysOfWeek.Tuesday,
  tue: DaysOfWeek.Tuesday,
  tues: DaysOfWeek.Tuesday,
  wednesday: DaysOfWeek.Wednesday,
  wed: DaysOfWeek.Wednesday,
  thursday: DaysOfWeek.Thursday,
  thu: DaysOfWeek.Thursday,
  thur: DaysOfWeek.Thursday,
  thurs: DaysOfWeek.Thursday,
  friday: DaysOfWeek.Friday,
  fri: DaysOfWeek.Friday,
  saturday: DaysOfWeek.Saturday,
  sat: DaysOfWeek.Saturday,
}

/**
 * Ordinal to number mapping for "1st Tuesday" patterns.
 */
const ORDINAL_MAP: Record<string, number> = {
  '1st': 1, first: 1,
  '2nd': 2, second: 2,
  '3rd': 3, third: 3,
  '4th': 4, fourth: 4,
  '5th': 5, fifth: 5,
  last: 5,
}

/**
 * Month name to number mapping.
 */
const MONTH_MAP: Record<string, number> = {
  january: 1, jan: 1,
  february: 2, feb: 2,
  march: 3, mar: 3,
  april: 4, apr: 4,
  may: 5,
  june: 6, jun: 6,
  july: 7, jul: 7,
  august: 8, aug: 8,
  september: 9, sep: 9, sept: 9,
  october: 10, oct: 10,
  november: 11, nov: 11,
  december: 12, dec: 12,
}

/**
 * Parse natural language recurrence pattern.
 *
 * Supported patterns:
 * - "daily" / "every day"
 * - "weekly" / "every week"
 * - "every Monday" / "every Mon"
 * - "every weekday" / "weekdays"
 * - "every weekend"
 * - "monthly" / "every month"
 * - "yearly" / "every year" / "annually"
 * - "every 2 days" / "every 3 weeks"
 * - "2 days after completion" / "1 week after done"
 * - "every 2nd Tuesday"
 * - "1st of every month"
 *
 * @param input Natural language string
 * @returns Parsed recurrence pattern or null if not recognized
 */
export function parseRecurrence(input: string): ParsedRecurrence | null {
  const text = input.toLowerCase().trim()

  if (!text) return null

  // Daily patterns
  if (text === 'daily' || text === 'every day' || text === 'everyday') {
    return {
      type: RecurrenceType.Fixed,
      frequency: RecurrenceFrequency.Daily,
      fixedInterval: 1,
    }
  }

  // Weekly patterns
  if (text === 'weekly' || text === 'every week') {
    return {
      type: RecurrenceType.Fixed,
      frequency: RecurrenceFrequency.Weekly,
      fixedInterval: 1,
    }
  }

  // Weekday pattern
  if (text === 'every weekday' || text === 'weekdays') {
    return {
      type: RecurrenceType.Fixed,
      frequency: RecurrenceFrequency.Weekly,
      fixedInterval: 1,
      daysOfWeek: DaysOfWeek.Weekdays,
    }
  }

  // Weekend pattern
  if (text === 'every weekend' || text === 'weekends') {
    return {
      type: RecurrenceType.Fixed,
      frequency: RecurrenceFrequency.Weekly,
      fixedInterval: 1,
      daysOfWeek: DaysOfWeek.Weekends,
    }
  }

  // Monthly patterns
  if (text === 'monthly' || text === 'every month') {
    return {
      type: RecurrenceType.Fixed,
      frequency: RecurrenceFrequency.Monthly,
      fixedInterval: 1,
    }
  }

  // Yearly patterns
  if (text === 'yearly' || text === 'every year' || text === 'annually') {
    return {
      type: RecurrenceType.Fixed,
      frequency: RecurrenceFrequency.Yearly,
      fixedInterval: 1,
    }
  }

  // "every [day name]" pattern (e.g., "every Monday")
  const dayMatch = text.match(/^every\s+(sunday|sun|monday|mon|tuesday|tue|tues|wednesday|wed|thursday|thu|thur|thurs|friday|fri|saturday|sat)$/i)
  if (dayMatch) {
    const day = DAY_MAP[dayMatch[1].toLowerCase()]
    return {
      type: RecurrenceType.Fixed,
      frequency: RecurrenceFrequency.Weekly,
      fixedInterval: 1,
      daysOfWeek: day,
    }
  }

  // "every N days/weeks/months" pattern
  const intervalMatch = text.match(/^every\s+(\d+)\s+(days?|weeks?|months?)$/i)
  if (intervalMatch) {
    const interval = parseInt(intervalMatch[1], 10)
    const unit = intervalMatch[2].toLowerCase()

    if (unit.startsWith('day')) {
      return {
        type: RecurrenceType.Fixed,
        frequency: RecurrenceFrequency.Daily,
        fixedInterval: interval,
      }
    } else if (unit.startsWith('week')) {
      return {
        type: RecurrenceType.Fixed,
        frequency: RecurrenceFrequency.Weekly,
        fixedInterval: interval,
      }
    } else if (unit.startsWith('month')) {
      return {
        type: RecurrenceType.Fixed,
        frequency: RecurrenceFrequency.Monthly,
        fixedInterval: interval,
      }
    }
  }

  // Relative patterns: "N days/weeks/months after completion/done"
  const relativeMatch = text.match(/^(\d+)\s+(days?|weeks?|months?)\s+(after\s+)?(completion|done|completing)$/i)
  if (relativeMatch) {
    const interval = parseInt(relativeMatch[1], 10)
    const unit = relativeMatch[2].toLowerCase()

    let intervalUnit: IntervalUnit
    if (unit.startsWith('day')) {
      intervalUnit = IntervalUnit.Days
    } else if (unit.startsWith('week')) {
      intervalUnit = IntervalUnit.Weeks
    } else {
      intervalUnit = IntervalUnit.Months
    }

    return {
      type: RecurrenceType.Relative,
      intervalValue: interval,
      intervalUnit,
    }
  }

  // "every [ordinal] [day]" pattern (e.g., "every 2nd Tuesday")
  const ordinalDayMatch = text.match(/^every\s+(1st|2nd|3rd|4th|5th|first|second|third|fourth|fifth|last)\s+(sunday|sun|monday|mon|tuesday|tue|tues|wednesday|wed|thursday|thu|thur|thurs|friday|fri|saturday|sat)$/i)
  if (ordinalDayMatch) {
    const weekOfMonth = ORDINAL_MAP[ordinalDayMatch[1].toLowerCase()]
    const day = DAY_MAP[ordinalDayMatch[2].toLowerCase()]
    return {
      type: RecurrenceType.Fixed,
      frequency: RecurrenceFrequency.Monthly,
      fixedInterval: 1,
      weekOfMonth,
      daysOfWeek: day,
    }
  }

  // "Nth of every month" pattern (e.g., "15th of every month")
  const dayOfMonthMatch = text.match(/^(\d+)(?:st|nd|rd|th)?\s+(?:of\s+)?(?:every\s+)?month$/i)
  if (dayOfMonthMatch) {
    const dayOfMonth = parseInt(dayOfMonthMatch[1], 10)
    if (dayOfMonth >= 1 && dayOfMonth <= 31) {
      return {
        type: RecurrenceType.Fixed,
        frequency: RecurrenceFrequency.Monthly,
        fixedInterval: 1,
        dayOfMonth,
      }
    }
  }

  // "every [month]" for yearly (e.g., "every January")
  const monthMatch = text.match(/^every\s+(january|jan|february|feb|march|mar|april|apr|may|june|jun|july|jul|august|aug|september|sep|sept|october|oct|november|nov|december|dec)$/i)
  if (monthMatch) {
    const monthOfYear = MONTH_MAP[monthMatch[1].toLowerCase()]
    return {
      type: RecurrenceType.Fixed,
      frequency: RecurrenceFrequency.Yearly,
      fixedInterval: 1,
      monthOfYear,
    }
  }

  // Not recognized
  return null
}

/**
 * Format a recurrence pattern as a human-readable string.
 */
export function formatRecurrence(pattern: ParsedRecurrence): string {
  if (pattern.type === RecurrenceType.Relative) {
    const unitName = pattern.intervalUnit === IntervalUnit.Days ? 'day'
      : pattern.intervalUnit === IntervalUnit.Weeks ? 'week'
      : 'month'
    const value = pattern.intervalValue ?? 1
    const plural = value > 1 ? 's' : ''
    return `${value} ${unitName}${plural} after completion`
  }

  // Fixed patterns
  const interval = pattern.fixedInterval ?? 1
  const intervalStr = interval > 1 ? `every ${interval} ` : 'every '

  switch (pattern.frequency) {
    case RecurrenceFrequency.Daily:
      return interval === 1 ? 'daily' : `${intervalStr}days`

    case RecurrenceFrequency.Weekly: {
      if (pattern.daysOfWeek === DaysOfWeek.Weekdays) {
        return 'every weekday'
      }
      if (pattern.daysOfWeek === DaysOfWeek.Weekends) {
        return 'every weekend'
      }
      if (pattern.daysOfWeek && (pattern.daysOfWeek as number) !== DaysOfWeek.None && pattern.daysOfWeek !== DaysOfWeek.All) {
        const dayName = getDayName(pattern.daysOfWeek)
        return interval === 1 ? `every ${dayName}` : `every ${interval} weeks on ${dayName}`
      }
      return interval === 1 ? 'weekly' : `${intervalStr}weeks`
    }

    case RecurrenceFrequency.Monthly: {
      if (pattern.weekOfMonth && pattern.daysOfWeek) {
        const ordinal = getOrdinalName(pattern.weekOfMonth)
        const dayName = getDayName(pattern.daysOfWeek)
        return `every ${ordinal} ${dayName}`
      }
      if (pattern.dayOfMonth) {
        return `${getOrdinalSuffix(pattern.dayOfMonth)} of every month`
      }
      return interval === 1 ? 'monthly' : `${intervalStr}months`
    }

    case RecurrenceFrequency.Yearly: {
      if (pattern.monthOfYear) {
        const monthName = getMonthName(pattern.monthOfYear)
        return `every ${monthName}`
      }
      return interval === 1 ? 'yearly' : `${intervalStr}years`
    }

    default:
      return 'recurring'
  }
}

function getDayName(day: DaysOfWeek): string {
  const days: string[] = []
  if (day & DaysOfWeek.Sunday) days.push('Sunday')
  if (day & DaysOfWeek.Monday) days.push('Monday')
  if (day & DaysOfWeek.Tuesday) days.push('Tuesday')
  if (day & DaysOfWeek.Wednesday) days.push('Wednesday')
  if (day & DaysOfWeek.Thursday) days.push('Thursday')
  if (day & DaysOfWeek.Friday) days.push('Friday')
  if (day & DaysOfWeek.Saturday) days.push('Saturday')
  return days.join(', ')
}

function getOrdinalName(n: number): string {
  switch (n) {
    case 1: return '1st'
    case 2: return '2nd'
    case 3: return '3rd'
    case 4: return '4th'
    case 5: return 'last'
    default: return `${n}th`
  }
}

function getOrdinalSuffix(n: number): string {
  const lastDigit = n % 10
  const lastTwoDigits = n % 100
  if (lastTwoDigits >= 11 && lastTwoDigits <= 13) return `${n}th`
  switch (lastDigit) {
    case 1: return `${n}st`
    case 2: return `${n}nd`
    case 3: return `${n}rd`
    default: return `${n}th`
  }
}

function getMonthName(month: number): string {
  const months = ['', 'January', 'February', 'March', 'April', 'May', 'June',
    'July', 'August', 'September', 'October', 'November', 'December']
  return months[month] || ''
}
