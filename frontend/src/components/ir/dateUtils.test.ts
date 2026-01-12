import { describe, it, expect, vi, beforeEach, afterEach } from 'vitest'
import {
  formatDateSmart,
  parseDate,
  parseMonthName,
  createDateIfValid,
  createDateWithSmartYear,
  isSameDay,
} from './dateUtils'

describe('formatDateSmart', () => {
  beforeEach(() => {
    vi.useFakeTimers()
    // Set current date to June 15, 2025
    vi.setSystemTime(new Date(2025, 5, 15, 12, 0, 0))
  })

  afterEach(() => {
    vi.useRealTimers()
  })

  it('returns "Today" for current date', () => {
    expect(formatDateSmart(new Date(2025, 5, 15))).toBe('Today')
  })

  it('returns "Tomorrow" for next day', () => {
    expect(formatDateSmart(new Date(2025, 5, 16))).toBe('Tomorrow')
  })

  it('returns "Yesterday" for previous day', () => {
    expect(formatDateSmart(new Date(2025, 5, 14))).toBe('Yesterday')
  })

  it('returns weekday name for 2-7 days in future', () => {
    // June 17, 2025 is Tuesday (2 days from Sunday June 15)
    expect(formatDateSmart(new Date(2025, 5, 17))).toBe('Tuesday')
    // June 22, 2025 is Sunday (7 days ahead)
    expect(formatDateSmart(new Date(2025, 5, 22))).toBe('Sunday')
  })

  it('returns "Mon Day" format for dates in same year beyond a week', () => {
    expect(formatDateSmart(new Date(2025, 5, 25))).toBe('Jun 25')
    expect(formatDateSmart(new Date(2025, 11, 25))).toBe('Dec 25')
  })

  it('returns "Mon Day, Year" format for dates in different year', () => {
    expect(formatDateSmart(new Date(2024, 11, 25))).toBe('Dec 25, 2024')
    expect(formatDateSmart(new Date(2026, 0, 1))).toBe('Jan 1, 2026')
  })
})

describe('parseDate', () => {
  beforeEach(() => {
    vi.useFakeTimers()
    vi.setSystemTime(new Date(2025, 5, 15, 12, 0, 0))
  })

  afterEach(() => {
    vi.useRealTimers()
  })

  describe('empty/invalid input', () => {
    it('returns null for empty string', () => {
      expect(parseDate('')).toBeNull()
    })

    it('returns null for whitespace only', () => {
      expect(parseDate('   ')).toBeNull()
    })

    it('returns null for invalid input', () => {
      expect(parseDate('not a date')).toBeNull()
    })
  })

  describe('ISO format (YYYY-MM-DD)', () => {
    it('parses valid ISO date', () => {
      const result = parseDate('2025-06-20')
      expect(result).not.toBeNull()
      expect(result!.getFullYear()).toBe(2025)
      expect(result!.getMonth()).toBe(5) // June
      expect(result!.getDate()).toBe(20)
    })

    it('parses single digit month and day', () => {
      const result = parseDate('2025-1-5')
      expect(result).not.toBeNull()
      expect(result!.getMonth()).toBe(0) // January
      expect(result!.getDate()).toBe(5)
    })
  })

  describe('US format (M/D/YYYY)', () => {
    it('parses M/D/YYYY with slashes', () => {
      const result = parseDate('6/20/2025')
      expect(result).not.toBeNull()
      expect(result!.getFullYear()).toBe(2025)
      expect(result!.getMonth()).toBe(5)
      expect(result!.getDate()).toBe(20)
    })

    it('parses M-D-YYYY with dashes', () => {
      const result = parseDate('6-20-2025')
      expect(result).not.toBeNull()
      expect(result!.getFullYear()).toBe(2025)
    })

    it('parses two-digit year as 2000s', () => {
      const result = parseDate('6/20/25')
      expect(result).not.toBeNull()
      expect(result!.getFullYear()).toBe(2025)
    })
  })

  describe('short format (M/D)', () => {
    it('uses current year for future date', () => {
      const result = parseDate('12/25')
      expect(result).not.toBeNull()
      expect(result!.getFullYear()).toBe(2025)
      expect(result!.getMonth()).toBe(11)
      expect(result!.getDate()).toBe(25)
    })

    it('uses next year for past date', () => {
      const result = parseDate('1/15')
      expect(result).not.toBeNull()
      expect(result!.getFullYear()).toBe(2026) // Past in current year, so next year
    })
  })

  describe('month name formats', () => {
    it('parses "Jan 15" format', () => {
      const result = parseDate('Jan 15')
      expect(result).not.toBeNull()
      expect(result!.getMonth()).toBe(0)
      expect(result!.getDate()).toBe(15)
    })

    it('parses "January 15" format', () => {
      const result = parseDate('January 15')
      expect(result).not.toBeNull()
      expect(result!.getMonth()).toBe(0)
    })

    it('parses "15 Jan" format', () => {
      const result = parseDate('15 Jan')
      expect(result).not.toBeNull()
      expect(result!.getMonth()).toBe(0)
      expect(result!.getDate()).toBe(15)
    })

    it('parses "15 January" format', () => {
      const result = parseDate('15 January')
      expect(result).not.toBeNull()
      expect(result!.getMonth()).toBe(0)
    })
  })
})

describe('parseMonthName', () => {
  it('parses short month names', () => {
    expect(parseMonthName('Jan')).toBe(1)
    expect(parseMonthName('Feb')).toBe(2)
    expect(parseMonthName('Dec')).toBe(12)
  })

  it('parses full month names', () => {
    expect(parseMonthName('January')).toBe(1)
    expect(parseMonthName('February')).toBe(2)
    expect(parseMonthName('December')).toBe(12)
  })

  it('is case insensitive', () => {
    expect(parseMonthName('jan')).toBe(1)
    expect(parseMonthName('JAN')).toBe(1)
    expect(parseMonthName('january')).toBe(1)
    expect(parseMonthName('JANUARY')).toBe(1)
  })

  it('supports partial matching', () => {
    expect(parseMonthName('sept')).toBe(9)
    expect(parseMonthName('nov')).toBe(11)
  })

  it('returns null for invalid month names', () => {
    expect(parseMonthName('xyz')).toBeNull()
    expect(parseMonthName('')).toBeNull()
  })
})

describe('createDateIfValid', () => {
  it('creates valid date', () => {
    const result = createDateIfValid(2025, 6, 15)
    expect(result).not.toBeNull()
    expect(result!.getFullYear()).toBe(2025)
    expect(result!.getMonth()).toBe(5) // June (0-indexed)
    expect(result!.getDate()).toBe(15)
  })

  it('returns null for invalid month < 1', () => {
    expect(createDateIfValid(2025, 0, 15)).toBeNull()
  })

  it('returns null for invalid month > 12', () => {
    expect(createDateIfValid(2025, 13, 15)).toBeNull()
  })

  it('returns null for invalid day < 1', () => {
    expect(createDateIfValid(2025, 6, 0)).toBeNull()
  })

  it('returns null for day exceeding month length', () => {
    expect(createDateIfValid(2025, 2, 30)).toBeNull() // Feb doesn't have 30 days
    expect(createDateIfValid(2025, 4, 31)).toBeNull() // April has 30 days
  })

  it('handles leap year February correctly', () => {
    expect(createDateIfValid(2024, 2, 29)).not.toBeNull() // 2024 is leap year
    expect(createDateIfValid(2025, 2, 29)).toBeNull() // 2025 is not leap year
  })

  it('handles months with 31 days', () => {
    expect(createDateIfValid(2025, 1, 31)).not.toBeNull() // January
    expect(createDateIfValid(2025, 3, 31)).not.toBeNull() // March
    expect(createDateIfValid(2025, 7, 31)).not.toBeNull() // July
  })
})

describe('createDateWithSmartYear', () => {
  beforeEach(() => {
    vi.useFakeTimers()
    vi.setSystemTime(new Date(2025, 5, 15, 12, 0, 0)) // June 15, 2025
  })

  afterEach(() => {
    vi.useRealTimers()
  })

  it('uses current year for future date', () => {
    const result = createDateWithSmartYear(12, 25) // Dec 25
    expect(result).not.toBeNull()
    expect(result!.getFullYear()).toBe(2025)
  })

  it('uses next year for past date', () => {
    const result = createDateWithSmartYear(1, 15) // Jan 15
    expect(result).not.toBeNull()
    expect(result!.getFullYear()).toBe(2026)
  })

  it('returns null for invalid date', () => {
    expect(createDateWithSmartYear(2, 30)).toBeNull() // Feb 30 doesn't exist
  })
})

describe('isSameDay', () => {
  it('returns true for same date', () => {
    const a = new Date(2025, 5, 15, 10, 30, 0)
    const b = new Date(2025, 5, 15, 14, 45, 30)
    expect(isSameDay(a, b)).toBe(true)
  })

  it('returns false for different days', () => {
    const a = new Date(2025, 5, 15)
    const b = new Date(2025, 5, 16)
    expect(isSameDay(a, b)).toBe(false)
  })

  it('returns false for different months', () => {
    const a = new Date(2025, 5, 15)
    const b = new Date(2025, 6, 15)
    expect(isSameDay(a, b)).toBe(false)
  })

  it('returns false for different years', () => {
    const a = new Date(2025, 5, 15)
    const b = new Date(2026, 5, 15)
    expect(isSameDay(a, b)).toBe(false)
  })

  it('ignores time differences', () => {
    const a = new Date(2025, 5, 15, 0, 0, 0)
    const b = new Date(2025, 5, 15, 23, 59, 59)
    expect(isSameDay(a, b)).toBe(true)
  })
})
