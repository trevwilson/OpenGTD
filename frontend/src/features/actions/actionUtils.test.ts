import { describe, it, expect, vi, beforeEach, afterEach } from 'vitest'
import { formatDuration, formatDeadline } from './actionUtils'

describe('formatDuration', () => {
  describe('minutes only', () => {
    it('formats 0 minutes', () => {
      expect(formatDuration(0)).toBe('0m')
    })

    it('formats 1 minute', () => {
      expect(formatDuration(1)).toBe('1m')
    })

    it('formats 30 minutes', () => {
      expect(formatDuration(30)).toBe('30m')
    })

    it('formats 59 minutes', () => {
      expect(formatDuration(59)).toBe('59m')
    })
  })

  describe('hours only', () => {
    it('formats exactly 1 hour', () => {
      expect(formatDuration(60)).toBe('1h')
    })

    it('formats exactly 2 hours', () => {
      expect(formatDuration(120)).toBe('2h')
    })

    it('formats exactly 8 hours', () => {
      expect(formatDuration(480)).toBe('8h')
    })
  })

  describe('hours and minutes', () => {
    it('formats 1 hour 1 minute', () => {
      expect(formatDuration(61)).toBe('1h 1m')
    })

    it('formats 1 hour 30 minutes', () => {
      expect(formatDuration(90)).toBe('1h 30m')
    })

    it('formats 1 hour 59 minutes', () => {
      expect(formatDuration(119)).toBe('1h 59m')
    })

    it('formats 2 hours 15 minutes', () => {
      expect(formatDuration(135)).toBe('2h 15m')
    })

    it('formats 24 hours (1440 minutes)', () => {
      expect(formatDuration(1440)).toBe('24h')
    })

    it('formats 25 hours 30 minutes', () => {
      expect(formatDuration(1530)).toBe('25h 30m')
    })
  })
})

describe('formatDeadline', () => {
  beforeEach(() => {
    // Mock to a fixed date: 2025-06-15 12:00:00 local time
    vi.useFakeTimers()
    vi.setSystemTime(new Date(2025, 5, 15, 12, 0, 0)) // Month is 0-indexed
  })

  afterEach(() => {
    vi.useRealTimers()
  })

  describe('future dates', () => {
    it('formats date 7 days in future as not urgent', () => {
      // Use local time constructor to avoid timezone issues
      const futureDate = new Date(2025, 5, 22, 12, 0, 0)
      const result = formatDeadline(futureDate.toISOString())
      expect(result.text).toBe('Jun 22')
      expect(result.isUrgent).toBe(false)
    })

    it('formats date 2 days in future as not urgent', () => {
      const futureDate = new Date(2025, 5, 17, 12, 0, 0)
      const result = formatDeadline(futureDate.toISOString())
      expect(result.text).toBe('Jun 17')
      expect(result.isUrgent).toBe(false)
    })

    it('formats date 1 day in future as not urgent', () => {
      const futureDate = new Date(2025, 5, 16, 12, 0, 0)
      const result = formatDeadline(futureDate.toISOString())
      expect(result.text).toBe('Jun 16')
      expect(result.isUrgent).toBe(false)
    })
  })

  describe('urgent dates (today or past)', () => {
    it('formats date today as urgent with exclamation', () => {
      const todayDate = new Date(2025, 5, 15, 12, 0, 0)
      const result = formatDeadline(todayDate.toISOString())
      expect(result.text).toBe('Jun 15 !')
      expect(result.isUrgent).toBe(true)
    })

    it('formats date 1 day in past as urgent', () => {
      const pastDate = new Date(2025, 5, 14, 12, 0, 0)
      const result = formatDeadline(pastDate.toISOString())
      expect(result.text).toBe('Jun 14 !')
      expect(result.isUrgent).toBe(true)
    })

    it('formats date 7 days in past as urgent', () => {
      const pastDate = new Date(2025, 5, 8, 12, 0, 0)
      const result = formatDeadline(pastDate.toISOString())
      expect(result.text).toBe('Jun 8 !')
      expect(result.isUrgent).toBe(true)
    })
  })

  describe('date formatting', () => {
    it('formats January date correctly', () => {
      const janDate = new Date(2025, 0, 5, 12, 0, 0)
      const result = formatDeadline(janDate.toISOString())
      expect(result.text).toMatch(/Jan 5/)
    })

    it('formats December date correctly', () => {
      const decDate = new Date(2025, 11, 25, 12, 0, 0)
      const result = formatDeadline(decDate.toISOString())
      expect(result.text).toBe('Dec 25')
    })

    it('handles single digit days', () => {
      const date = new Date(2025, 6, 1, 12, 0, 0)
      const result = formatDeadline(date.toISOString())
      expect(result.text).toBe('Jul 1')
    })

    it('handles double digit days', () => {
      const date = new Date(2025, 6, 31, 12, 0, 0)
      const result = formatDeadline(date.toISOString())
      expect(result.text).toBe('Jul 31')
    })
  })

  describe('boundary conditions', () => {
    it('late night today counts as urgent', () => {
      vi.setSystemTime(new Date(2025, 5, 15, 23, 59, 59))
      const todayDate = new Date(2025, 5, 15, 12, 0, 0)
      const result = formatDeadline(todayDate.toISOString())
      expect(result.isUrgent).toBe(true)
    })

    it('early morning today counts as urgent', () => {
      vi.setSystemTime(new Date(2025, 5, 15, 0, 1, 0))
      const todayDate = new Date(2025, 5, 15, 12, 0, 0)
      const result = formatDeadline(todayDate.toISOString())
      expect(result.isUrgent).toBe(true)
    })
  })
})
