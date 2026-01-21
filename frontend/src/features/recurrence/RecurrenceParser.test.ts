import { describe, it, expect } from 'vitest'
import {
  DaysOfWeek,
  IntervalUnit,
  RecurrenceFrequency,
  RecurrenceType,
} from '@/types'
import { parseRecurrence, formatRecurrence } from './RecurrenceParser'

describe('parseRecurrence', () => {
  describe('daily patterns', () => {
    it('parses "daily"', () => {
      const result = parseRecurrence('daily')
      expect(result).toEqual({
        type: RecurrenceType.Fixed,
        frequency: RecurrenceFrequency.Daily,
        fixedInterval: 1,
      })
    })

    it('parses "every day"', () => {
      const result = parseRecurrence('every day')
      expect(result).toEqual({
        type: RecurrenceType.Fixed,
        frequency: RecurrenceFrequency.Daily,
        fixedInterval: 1,
      })
    })

    it('parses "everyday"', () => {
      const result = parseRecurrence('everyday')
      expect(result).toEqual({
        type: RecurrenceType.Fixed,
        frequency: RecurrenceFrequency.Daily,
        fixedInterval: 1,
      })
    })

    it('parses "every 3 days"', () => {
      const result = parseRecurrence('every 3 days')
      expect(result).toEqual({
        type: RecurrenceType.Fixed,
        frequency: RecurrenceFrequency.Daily,
        fixedInterval: 3,
      })
    })
  })

  describe('weekly patterns', () => {
    it('parses "weekly"', () => {
      const result = parseRecurrence('weekly')
      expect(result).toEqual({
        type: RecurrenceType.Fixed,
        frequency: RecurrenceFrequency.Weekly,
        fixedInterval: 1,
      })
    })

    it('parses "every week"', () => {
      const result = parseRecurrence('every week')
      expect(result).toEqual({
        type: RecurrenceType.Fixed,
        frequency: RecurrenceFrequency.Weekly,
        fixedInterval: 1,
      })
    })

    it('parses "every 2 weeks"', () => {
      const result = parseRecurrence('every 2 weeks')
      expect(result).toEqual({
        type: RecurrenceType.Fixed,
        frequency: RecurrenceFrequency.Weekly,
        fixedInterval: 2,
      })
    })

    it('parses "every Monday"', () => {
      const result = parseRecurrence('every Monday')
      expect(result).toEqual({
        type: RecurrenceType.Fixed,
        frequency: RecurrenceFrequency.Weekly,
        fixedInterval: 1,
        daysOfWeek: DaysOfWeek.Monday,
      })
    })

    it('parses "every Mon" (abbreviated)', () => {
      const result = parseRecurrence('every Mon')
      expect(result).toEqual({
        type: RecurrenceType.Fixed,
        frequency: RecurrenceFrequency.Weekly,
        fixedInterval: 1,
        daysOfWeek: DaysOfWeek.Monday,
      })
    })

    it('parses all day names', () => {
      const days = [
        { input: 'sunday', expected: DaysOfWeek.Sunday },
        { input: 'sun', expected: DaysOfWeek.Sunday },
        { input: 'monday', expected: DaysOfWeek.Monday },
        { input: 'mon', expected: DaysOfWeek.Monday },
        { input: 'tuesday', expected: DaysOfWeek.Tuesday },
        { input: 'tue', expected: DaysOfWeek.Tuesday },
        { input: 'wednesday', expected: DaysOfWeek.Wednesday },
        { input: 'wed', expected: DaysOfWeek.Wednesday },
        { input: 'thursday', expected: DaysOfWeek.Thursday },
        { input: 'thu', expected: DaysOfWeek.Thursday },
        { input: 'friday', expected: DaysOfWeek.Friday },
        { input: 'fri', expected: DaysOfWeek.Friday },
        { input: 'saturday', expected: DaysOfWeek.Saturday },
        { input: 'sat', expected: DaysOfWeek.Saturday },
      ]
      for (const { input, expected } of days) {
        const result = parseRecurrence(`every ${input}`)
        expect(result?.daysOfWeek).toBe(expected)
      }
    })

    it('parses "every weekday" / "weekdays"', () => {
      expect(parseRecurrence('every weekday')).toEqual({
        type: RecurrenceType.Fixed,
        frequency: RecurrenceFrequency.Weekly,
        fixedInterval: 1,
        daysOfWeek: DaysOfWeek.Weekdays,
      })
      expect(parseRecurrence('weekdays')).toEqual({
        type: RecurrenceType.Fixed,
        frequency: RecurrenceFrequency.Weekly,
        fixedInterval: 1,
        daysOfWeek: DaysOfWeek.Weekdays,
      })
    })

    it('parses "every weekend" / "weekends"', () => {
      expect(parseRecurrence('every weekend')).toEqual({
        type: RecurrenceType.Fixed,
        frequency: RecurrenceFrequency.Weekly,
        fixedInterval: 1,
        daysOfWeek: DaysOfWeek.Weekends,
      })
      expect(parseRecurrence('weekends')).toEqual({
        type: RecurrenceType.Fixed,
        frequency: RecurrenceFrequency.Weekly,
        fixedInterval: 1,
        daysOfWeek: DaysOfWeek.Weekends,
      })
    })
  })

  describe('monthly patterns', () => {
    it('parses "monthly"', () => {
      const result = parseRecurrence('monthly')
      expect(result).toEqual({
        type: RecurrenceType.Fixed,
        frequency: RecurrenceFrequency.Monthly,
        fixedInterval: 1,
      })
    })

    it('parses "every month"', () => {
      const result = parseRecurrence('every month')
      expect(result).toEqual({
        type: RecurrenceType.Fixed,
        frequency: RecurrenceFrequency.Monthly,
        fixedInterval: 1,
      })
    })

    it('parses "every 3 months"', () => {
      const result = parseRecurrence('every 3 months')
      expect(result).toEqual({
        type: RecurrenceType.Fixed,
        frequency: RecurrenceFrequency.Monthly,
        fixedInterval: 3,
      })
    })

    it('parses "15th of every month"', () => {
      const result = parseRecurrence('15th of every month')
      expect(result).toEqual({
        type: RecurrenceType.Fixed,
        frequency: RecurrenceFrequency.Monthly,
        fixedInterval: 1,
        dayOfMonth: 15,
      })
    })

    it('parses "1st of month"', () => {
      const result = parseRecurrence('1st of month')
      expect(result).toEqual({
        type: RecurrenceType.Fixed,
        frequency: RecurrenceFrequency.Monthly,
        fixedInterval: 1,
        dayOfMonth: 1,
      })
    })

    it('parses "every 2nd Tuesday"', () => {
      const result = parseRecurrence('every 2nd Tuesday')
      expect(result).toEqual({
        type: RecurrenceType.Fixed,
        frequency: RecurrenceFrequency.Monthly,
        fixedInterval: 1,
        weekOfMonth: 2,
        daysOfWeek: DaysOfWeek.Tuesday,
      })
    })

    it('parses "every last Friday"', () => {
      const result = parseRecurrence('every last Friday')
      expect(result).toEqual({
        type: RecurrenceType.Fixed,
        frequency: RecurrenceFrequency.Monthly,
        fixedInterval: 1,
        weekOfMonth: 5,
        daysOfWeek: DaysOfWeek.Friday,
      })
    })
  })

  describe('yearly patterns', () => {
    it('parses "yearly"', () => {
      const result = parseRecurrence('yearly')
      expect(result).toEqual({
        type: RecurrenceType.Fixed,
        frequency: RecurrenceFrequency.Yearly,
        fixedInterval: 1,
      })
    })

    it('parses "every year"', () => {
      const result = parseRecurrence('every year')
      expect(result).toEqual({
        type: RecurrenceType.Fixed,
        frequency: RecurrenceFrequency.Yearly,
        fixedInterval: 1,
      })
    })

    it('parses "annually"', () => {
      const result = parseRecurrence('annually')
      expect(result).toEqual({
        type: RecurrenceType.Fixed,
        frequency: RecurrenceFrequency.Yearly,
        fixedInterval: 1,
      })
    })

    it('parses "every January"', () => {
      const result = parseRecurrence('every January')
      expect(result).toEqual({
        type: RecurrenceType.Fixed,
        frequency: RecurrenceFrequency.Yearly,
        fixedInterval: 1,
        monthOfYear: 1,
      })
    })

    it('parses all month names', () => {
      const months = [
        { input: 'january', expected: 1 },
        { input: 'jan', expected: 1 },
        { input: 'february', expected: 2 },
        { input: 'feb', expected: 2 },
        { input: 'march', expected: 3 },
        { input: 'april', expected: 4 },
        { input: 'may', expected: 5 },
        { input: 'june', expected: 6 },
        { input: 'july', expected: 7 },
        { input: 'august', expected: 8 },
        { input: 'september', expected: 9 },
        { input: 'october', expected: 10 },
        { input: 'november', expected: 11 },
        { input: 'december', expected: 12 },
      ]
      for (const { input, expected } of months) {
        const result = parseRecurrence(`every ${input}`)
        expect(result?.monthOfYear).toBe(expected)
      }
    })
  })

  describe('relative patterns', () => {
    it('parses "3 days after completion"', () => {
      const result = parseRecurrence('3 days after completion')
      expect(result).toEqual({
        type: RecurrenceType.Relative,
        intervalValue: 3,
        intervalUnit: IntervalUnit.Days,
      })
    })

    it('parses "1 week after done"', () => {
      const result = parseRecurrence('1 week after done')
      expect(result).toEqual({
        type: RecurrenceType.Relative,
        intervalValue: 1,
        intervalUnit: IntervalUnit.Weeks,
      })
    })

    it('parses "2 months after completing"', () => {
      const result = parseRecurrence('2 months after completing')
      expect(result).toEqual({
        type: RecurrenceType.Relative,
        intervalValue: 2,
        intervalUnit: IntervalUnit.Months,
      })
    })

    it('parses "5 days completion" (without "after")', () => {
      const result = parseRecurrence('5 days completion')
      expect(result).toEqual({
        type: RecurrenceType.Relative,
        intervalValue: 5,
        intervalUnit: IntervalUnit.Days,
      })
    })
  })

  describe('edge cases', () => {
    it('returns null for empty string', () => {
      expect(parseRecurrence('')).toBeNull()
    })

    it('returns null for whitespace only', () => {
      expect(parseRecurrence('   ')).toBeNull()
    })

    it('returns null for unrecognized pattern', () => {
      expect(parseRecurrence('sometimes')).toBeNull()
      expect(parseRecurrence('next week')).toBeNull()
      expect(parseRecurrence('random text')).toBeNull()
    })

    it('handles case insensitivity', () => {
      expect(parseRecurrence('DAILY')).not.toBeNull()
      expect(parseRecurrence('Every Monday')).not.toBeNull()
      expect(parseRecurrence('WEEKLY')).not.toBeNull()
    })

    it('trims whitespace', () => {
      expect(parseRecurrence('  daily  ')).not.toBeNull()
    })

    it('rejects invalid day of month (32)', () => {
      const result = parseRecurrence('32nd of every month')
      expect(result).toBeNull()
    })
  })
})

describe('formatRecurrence', () => {
  it('formats daily', () => {
    expect(formatRecurrence({
      type: RecurrenceType.Fixed,
      frequency: RecurrenceFrequency.Daily,
      fixedInterval: 1,
    })).toBe('daily')
  })

  it('formats every N days', () => {
    expect(formatRecurrence({
      type: RecurrenceType.Fixed,
      frequency: RecurrenceFrequency.Daily,
      fixedInterval: 3,
    })).toBe('every 3 days')
  })

  it('formats weekly', () => {
    expect(formatRecurrence({
      type: RecurrenceType.Fixed,
      frequency: RecurrenceFrequency.Weekly,
      fixedInterval: 1,
    })).toBe('weekly')
  })

  it('formats every Monday', () => {
    expect(formatRecurrence({
      type: RecurrenceType.Fixed,
      frequency: RecurrenceFrequency.Weekly,
      fixedInterval: 1,
      daysOfWeek: DaysOfWeek.Monday,
    })).toBe('every Monday')
  })

  it('formats every weekday', () => {
    expect(formatRecurrence({
      type: RecurrenceType.Fixed,
      frequency: RecurrenceFrequency.Weekly,
      fixedInterval: 1,
      daysOfWeek: DaysOfWeek.Weekdays,
    })).toBe('every weekday')
  })

  it('formats every weekend', () => {
    expect(formatRecurrence({
      type: RecurrenceType.Fixed,
      frequency: RecurrenceFrequency.Weekly,
      fixedInterval: 1,
      daysOfWeek: DaysOfWeek.Weekends,
    })).toBe('every weekend')
  })

  it('formats monthly', () => {
    expect(formatRecurrence({
      type: RecurrenceType.Fixed,
      frequency: RecurrenceFrequency.Monthly,
      fixedInterval: 1,
    })).toBe('monthly')
  })

  it('formats Nth of every month', () => {
    expect(formatRecurrence({
      type: RecurrenceType.Fixed,
      frequency: RecurrenceFrequency.Monthly,
      fixedInterval: 1,
      dayOfMonth: 15,
    })).toBe('15th of every month')
  })

  it('formats ordinal day of month correctly (1st, 2nd, 3rd)', () => {
    expect(formatRecurrence({
      type: RecurrenceType.Fixed,
      frequency: RecurrenceFrequency.Monthly,
      fixedInterval: 1,
      dayOfMonth: 1,
    })).toBe('1st of every month')

    expect(formatRecurrence({
      type: RecurrenceType.Fixed,
      frequency: RecurrenceFrequency.Monthly,
      fixedInterval: 1,
      dayOfMonth: 2,
    })).toBe('2nd of every month')

    expect(formatRecurrence({
      type: RecurrenceType.Fixed,
      frequency: RecurrenceFrequency.Monthly,
      fixedInterval: 1,
      dayOfMonth: 3,
    })).toBe('3rd of every month')

    expect(formatRecurrence({
      type: RecurrenceType.Fixed,
      frequency: RecurrenceFrequency.Monthly,
      fixedInterval: 1,
      dayOfMonth: 11,
    })).toBe('11th of every month')
  })

  it('formats 2nd Tuesday', () => {
    expect(formatRecurrence({
      type: RecurrenceType.Fixed,
      frequency: RecurrenceFrequency.Monthly,
      fixedInterval: 1,
      weekOfMonth: 2,
      daysOfWeek: DaysOfWeek.Tuesday,
    })).toBe('every 2nd Tuesday')
  })

  it('formats yearly', () => {
    expect(formatRecurrence({
      type: RecurrenceType.Fixed,
      frequency: RecurrenceFrequency.Yearly,
      fixedInterval: 1,
    })).toBe('yearly')
  })

  it('formats every January', () => {
    expect(formatRecurrence({
      type: RecurrenceType.Fixed,
      frequency: RecurrenceFrequency.Yearly,
      fixedInterval: 1,
      monthOfYear: 1,
    })).toBe('every January')
  })

  it('formats relative patterns', () => {
    expect(formatRecurrence({
      type: RecurrenceType.Relative,
      intervalValue: 3,
      intervalUnit: IntervalUnit.Days,
    })).toBe('3 days after completion')

    expect(formatRecurrence({
      type: RecurrenceType.Relative,
      intervalValue: 1,
      intervalUnit: IntervalUnit.Weeks,
    })).toBe('1 week after completion')

    expect(formatRecurrence({
      type: RecurrenceType.Relative,
      intervalValue: 2,
      intervalUnit: IntervalUnit.Months,
    })).toBe('2 months after completion')
  })
})
