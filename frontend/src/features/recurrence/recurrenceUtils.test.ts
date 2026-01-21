import { describe, it, expect } from 'vitest'
import {
  DaysOfWeek,
  IntervalUnit,
  RecurrenceFrequency,
  RecurrenceType,
  type RecurrencePattern,
} from '@/types'
import { calculateNextOccurrence } from './recurrenceUtils'

function buildPattern(overrides: Partial<RecurrencePattern>): RecurrencePattern {
  return {
    id: 'pattern-id',
    createdAt: '2024-01-01T00:00:00Z',
    modifiedAt: null,
    type: RecurrenceType.Fixed,
    frequency: RecurrenceFrequency.Daily,
    fixedInterval: 1,
    daysOfWeek: null,
    dayOfMonth: null,
    weekOfMonth: null,
    monthOfYear: null,
    intervalValue: null,
    intervalUnit: null,
    startTime: null,
    endDate: null,
    maxOccurrences: null,
    occurrenceCount: 0,
    isActive: true,
    templateTitle: 'Test',
    templateDescription: null,
    templateContextId: null,
    templateProjectId: null,
    templatePriority: 0,
    templateEnergyLevel: null,
    templateEstimatedMinutes: null,
    templateIsNextAction: false,
    currentActionItemId: null,
    ...overrides,
  }
}

describe('calculateNextOccurrence', () => {
  it('handles relative daily intervals', () => {
    const pattern = buildPattern({
      type: RecurrenceType.Relative,
      intervalValue: 3,
      intervalUnit: IntervalUnit.Days,
    })
    const fromDate = new Date(Date.UTC(2026, 0, 15))
    const next = calculateNextOccurrence(pattern, fromDate)
    expect(next?.toISOString().startsWith('2026-01-18')).toBe(true)
  })

  it('keeps weekly patterns within the same cycle week', () => {
    const pattern = buildPattern({
      frequency: RecurrenceFrequency.Weekly,
      fixedInterval: 2,
      daysOfWeek: DaysOfWeek.Monday | DaysOfWeek.Wednesday,
    })
    const fromDate = new Date(Date.UTC(2024, 0, 1)) // Monday
    const next = calculateNextOccurrence(pattern, fromDate)
    expect(next?.toISOString().startsWith('2024-01-03')).toBe(true)
  })

  it('skips weeks for weekly intervals after the last selected day', () => {
    const pattern = buildPattern({
      frequency: RecurrenceFrequency.Weekly,
      fixedInterval: 2,
      daysOfWeek: DaysOfWeek.Monday | DaysOfWeek.Wednesday,
    })
    const fromDate = new Date(Date.UTC(2024, 0, 3)) // Wednesday
    const next = calculateNextOccurrence(pattern, fromDate)
    expect(next?.toISOString().startsWith('2024-01-15')).toBe(true)
  })

  it('clamps monthly day-of-month to month length', () => {
    const pattern = buildPattern({
      frequency: RecurrenceFrequency.Monthly,
      dayOfMonth: 31,
    })
    const fromDate = new Date(Date.UTC(2026, 0, 31))
    const next = calculateNextOccurrence(pattern, fromDate)
    expect(next?.toISOString().startsWith('2026-02-28')).toBe(true)
  })

  it('returns null when next occurrence is past end date', () => {
    const pattern = buildPattern({
      frequency: RecurrenceFrequency.Daily,
      fixedInterval: 15,
      endDate: '2026-01-10',
    })
    const fromDate = new Date(Date.UTC(2026, 0, 1))
    const next = calculateNextOccurrence(pattern, fromDate)
    expect(next).toBeNull()
  })
})
