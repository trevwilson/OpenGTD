import { describe, it, expect, vi, beforeEach, afterEach } from 'vitest'
import { defaultPresets, DatePresets } from './datePresets'

describe('defaultPresets', () => {
  beforeEach(() => {
    vi.useFakeTimers()
    // Set to Wednesday June 18, 2025
    vi.setSystemTime(new Date(2025, 5, 18, 12, 0, 0))
  })

  afterEach(() => {
    vi.useRealTimers()
  })

  it('includes Today preset', () => {
    const today = defaultPresets.find(p => p.label === 'Today')
    expect(today).toBeDefined()
    const date = today!.getDate()
    expect(date.getDate()).toBe(18)
    expect(date.getMonth()).toBe(5) // June
  })

  it('includes Tomorrow preset', () => {
    const tomorrow = defaultPresets.find(p => p.label === 'Tomorrow')
    expect(tomorrow).toBeDefined()
    const date = tomorrow!.getDate()
    expect(date.getDate()).toBe(19)
  })

  it('includes Next Monday preset', () => {
    const nextMonday = defaultPresets.find(p => p.label === 'Next Monday')
    expect(nextMonday).toBeDefined()
    const date = nextMonday!.getDate()
    // Wednesday June 18 -> Next Monday is June 23
    expect(date.getDate()).toBe(23)
    expect(date.getDay()).toBe(1) // Monday
  })

  it('includes In 1 week preset', () => {
    const inOneWeek = defaultPresets.find(p => p.label === 'In 1 week')
    expect(inOneWeek).toBeDefined()
    const date = inOneWeek!.getDate()
    expect(date.getDate()).toBe(25) // June 18 + 7 = June 25
  })

  it('includes In 1 month preset', () => {
    const inOneMonth = defaultPresets.find(p => p.label === 'In 1 month')
    expect(inOneMonth).toBeDefined()
    const date = inOneMonth!.getDate()
    expect(date.getMonth()).toBe(6) // July
    expect(date.getDate()).toBe(18)
  })
})

describe('DatePresets factories', () => {
  beforeEach(() => {
    vi.useFakeTimers()
    vi.setSystemTime(new Date(2025, 5, 18, 12, 0, 0)) // Wednesday June 18
  })

  afterEach(() => {
    vi.useRealTimers()
  })

  describe('today()', () => {
    it('creates Today preset', () => {
      const preset = DatePresets.today()
      expect(preset.label).toBe('Today')
      const date = preset.getDate()
      expect(date.getDate()).toBe(18)
    })
  })

  describe('tomorrow()', () => {
    it('creates Tomorrow preset', () => {
      const preset = DatePresets.tomorrow()
      expect(preset.label).toBe('Tomorrow')
      const date = preset.getDate()
      expect(date.getDate()).toBe(19)
    })
  })

  describe('nextMonday()', () => {
    it('creates Next Monday preset', () => {
      const preset = DatePresets.nextMonday()
      expect(preset.label).toBe('Next Monday')
      const date = preset.getDate()
      expect(date.getDay()).toBe(1)
    })
  })

  describe('endOfWeek()', () => {
    it('creates End of week preset (Sunday)', () => {
      const preset = DatePresets.endOfWeek()
      expect(preset.label).toBe('End of week')
      const date = preset.getDate()
      expect(date.getDay()).toBe(0) // Sunday
    })
  })

  describe('daysFromNow()', () => {
    it('creates preset for specific days', () => {
      const preset = DatePresets.daysFromNow(3)
      expect(preset.label).toBe('In 3 days')
      const date = preset.getDate()
      expect(date.getDate()).toBe(21) // June 18 + 3
    })

    it('accepts custom label', () => {
      const preset = DatePresets.daysFromNow(3, 'Soon')
      expect(preset.label).toBe('Soon')
    })
  })

  describe('weeksFromNow()', () => {
    it('creates preset for 1 week (singular)', () => {
      const preset = DatePresets.weeksFromNow(1)
      expect(preset.label).toBe('In 1 week')
      const date = preset.getDate()
      expect(date.getDate()).toBe(25) // June 18 + 7
    })

    it('creates preset for multiple weeks (plural)', () => {
      const preset = DatePresets.weeksFromNow(2)
      expect(preset.label).toBe('In 2 weeks')
      const date = preset.getDate()
      // June 18 + 14 days = July 2
      expect(date.getMonth()).toBe(6) // July
      expect(date.getDate()).toBe(2)
    })

    it('accepts custom label', () => {
      const preset = DatePresets.weeksFromNow(2, 'Fortnight')
      expect(preset.label).toBe('Fortnight')
    })
  })

  describe('monthsFromNow()', () => {
    it('creates preset for 1 month (singular)', () => {
      const preset = DatePresets.monthsFromNow(1)
      expect(preset.label).toBe('In 1 month')
      const date = preset.getDate()
      expect(date.getMonth()).toBe(6) // July
    })

    it('creates preset for multiple months (plural)', () => {
      const preset = DatePresets.monthsFromNow(3)
      expect(preset.label).toBe('In 3 months')
      const date = preset.getDate()
      expect(date.getMonth()).toBe(8) // September
    })

    it('accepts custom label', () => {
      const preset = DatePresets.monthsFromNow(3, 'Q3')
      expect(preset.label).toBe('Q3')
    })
  })
})

describe('getNextWeekday edge cases', () => {
  afterEach(() => {
    vi.useRealTimers()
  })

  it('Next Monday from Sunday goes to next day', () => {
    vi.useFakeTimers()
    vi.setSystemTime(new Date(2025, 5, 15, 12, 0, 0)) // Sunday June 15
    const preset = DatePresets.nextMonday()
    const date = preset.getDate()
    expect(date.getDate()).toBe(16) // Monday June 16
    expect(date.getDay()).toBe(1)
  })

  it('Next Monday from Monday goes to next week', () => {
    vi.useFakeTimers()
    vi.setSystemTime(new Date(2025, 5, 16, 12, 0, 0)) // Monday June 16
    const preset = DatePresets.nextMonday()
    const date = preset.getDate()
    expect(date.getDate()).toBe(23) // Monday June 23
    expect(date.getDay()).toBe(1)
  })

  it('End of week from Sunday goes to next Sunday', () => {
    vi.useFakeTimers()
    vi.setSystemTime(new Date(2025, 5, 15, 12, 0, 0)) // Sunday June 15
    const preset = DatePresets.endOfWeek()
    const date = preset.getDate()
    expect(date.getDate()).toBe(22) // Sunday June 22
    expect(date.getDay()).toBe(0)
  })
})
