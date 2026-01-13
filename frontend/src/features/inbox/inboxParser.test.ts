import { describe, it, expect } from 'vitest'
import { parseInboxText, formatTime, getPriorityName, getDestinationName, getEnergyLevelName } from './inboxParser'
import { Priority, ProcessingDestination, EnergyLevel } from '@/types'

describe('parseInboxText', () => {
  describe('basic parsing', () => {
    it('returns empty cleanedTitle for empty input', () => {
      const result = parseInboxText('')
      expect(result.cleanedTitle).toBe('')
    })

    it('returns cleaned title without metadata', () => {
      const result = parseInboxText('Buy groceries')
      expect(result.cleanedTitle).toBe('Buy groceries')
    })

    it('trims whitespace', () => {
      const result = parseInboxText('  Buy groceries  ')
      expect(result.cleanedTitle).toBe('Buy groceries')
    })
  })

  describe('priority parsing', () => {
    it('parses !high priority', () => {
      const result = parseInboxText('Important task !high')
      expect(result.priority).toBe(Priority.High)
      expect(result.cleanedTitle).toBe('Important task')
    })

    it('parses !urgent priority', () => {
      const result = parseInboxText('Critical bug !urgent')
      expect(result.priority).toBe(Priority.Urgent)
    })

    it('parses !low priority', () => {
      const result = parseInboxText('Someday task !low')
      expect(result.priority).toBe(Priority.Low)
    })

    it('parses numeric priority !3', () => {
      const result = parseInboxText('Task !3')
      expect(result.priority).toBe(Priority.High)
    })

    it('parses numeric priority !4', () => {
      const result = parseInboxText('Task !4')
      expect(result.priority).toBe(Priority.Urgent)
    })
  })

  describe('time estimate parsing', () => {
    it('parses minutes', () => {
      const result = parseInboxText('Quick task 5min')
      expect(result.timeMinutes).toBe(5)
    })

    it('parses hours', () => {
      const result = parseInboxText('Long task 2h')
      expect(result.timeMinutes).toBe(120)
    })

    it('parses hours with "hour" suffix', () => {
      const result = parseInboxText('Long task 1 hour')
      expect(result.timeMinutes).toBe(60)
    })

    it('removes time estimate from title', () => {
      const result = parseInboxText('Quick task 30min today')
      expect(result.cleanedTitle).toBe('Quick task today')
    })
  })

  describe('context parsing without lookup', () => {
    it('extracts context hint from @context', () => {
      const result = parseInboxText('Call John @phone')
      expect(result.contextHint).toBe('phone')
    })

    it('removes context from title', () => {
      const result = parseInboxText('Call John @phone')
      expect(result.cleanedTitle).toBe('Call John')
    })
  })

  describe('context parsing with lookup', () => {
    // Partial context objects for testing - only fields needed by parseInboxText
    const contexts = [
      { id: 'ctx-1', name: 'phone', displayName: '@Phone' },
      { id: 'ctx-2', name: 'computer', displayName: '@Computer' },
    ]

    it('resolves context ID when match found', () => {
      // eslint-disable-next-line @typescript-eslint/no-explicit-any -- partial test fixture
      const result = parseInboxText('Call John @phone', contexts as any)
      expect(result.contextId).toBe('ctx-1')
      expect(result.contextHint).toBe('phone')
    })

    it('case insensitive context matching', () => {
      // eslint-disable-next-line @typescript-eslint/no-explicit-any -- partial test fixture
      const result = parseInboxText('Call John @PHONE', contexts as any)
      expect(result.contextId).toBe('ctx-1')
    })

    it('leaves context hint when no match found', () => {
      // eslint-disable-next-line @typescript-eslint/no-explicit-any -- partial test fixture
      const result = parseInboxText('Task @unknown', contexts as any)
      expect(result.contextHint).toBe('unknown')
      expect(result.contextId).toBeUndefined()
    })
  })

  describe('project parsing', () => {
    it('extracts project hint from +project', () => {
      const result = parseInboxText('Review code +website')
      expect(result.projectHint).toBe('website')
    })

    it('extracts project hint from #project', () => {
      const result = parseInboxText('Review code #website')
      expect(result.projectHint).toBe('website')
    })

    it('parses new project syntax', () => {
      const result = parseInboxText('New feature +new:mobile-app')
      expect(result.pendingProjectName).toBe('mobile-app')
    })
  })

  describe('destination parsing', () => {
    it('parses ~someday destination', () => {
      const result = parseInboxText('Learn piano ~someday')
      expect(result.destination).toBeDefined()
      expect(result.cleanedTitle).toBe('Learn piano')
    })

    it('parses ~ref destination', () => {
      const result = parseInboxText('API docs ~ref')
      expect(result.destination).toBeDefined()
    })

    it('parses ~trash destination', () => {
      const result = parseInboxText('Old note ~trash')
      expect(result.destination).toBeDefined()
    })
  })

  describe('due date parsing', () => {
    it('parses due:today', () => {
      const result = parseInboxText('Urgent task due:today')
      expect(result.dueDate).toBeDefined()
      expect(result.cleanedTitle).toBe('Urgent task')
    })

    it('parses due:tomorrow', () => {
      const result = parseInboxText('Call back due:tomorrow')
      expect(result.dueDate).toBeDefined()
    })

    it('parses ISO date format', () => {
      const result = parseInboxText('Meeting due:2025-01-15')
      expect(result.dueDate).toBe('2025-01-15')
    })
  })

  describe('complex input', () => {
    it('parses multiple metadata tokens', () => {
      const result = parseInboxText('Call John @phone !high 30min due:tomorrow')
      expect(result.contextHint).toBe('phone')
      expect(result.priority).toBe(Priority.High)
      expect(result.timeMinutes).toBe(30)
      expect(result.dueDate).toBeDefined()
      expect(result.cleanedTitle).toBe('Call John')
    })
  })
})

describe('formatTime', () => {
  it('formats minutes under an hour', () => {
    expect(formatTime(30)).toBe('30min')
  })

  it('formats exactly one hour', () => {
    expect(formatTime(60)).toBe('1h')
  })

  it('formats hours with remaining minutes', () => {
    expect(formatTime(90)).toBe('1h 30min')
  })

  it('formats multiple hours', () => {
    expect(formatTime(180)).toBe('3h')
  })
})

describe('getPriorityName', () => {
  it('returns Urgent for Urgent priority', () => {
    expect(getPriorityName(Priority.Urgent)).toBe('Urgent')
  })

  it('returns High for High priority', () => {
    expect(getPriorityName(Priority.High)).toBe('High')
  })

  it('returns Normal for Normal priority', () => {
    expect(getPriorityName(Priority.Normal)).toBe('Normal')
  })

  it('returns Low for Low priority', () => {
    expect(getPriorityName(Priority.Low)).toBe('Low')
  })

  it('returns None for None priority', () => {
    expect(getPriorityName(Priority.None)).toBe('None')
  })
})

describe('getDestinationName', () => {
  it('returns Action for Action destination', () => {
    expect(getDestinationName(ProcessingDestination.Action)).toBe('Action')
  })

  it('returns Project for Project destination', () => {
    expect(getDestinationName(ProcessingDestination.Project)).toBe('Project')
  })

  it('returns Someday/Maybe for SomedayMaybe destination', () => {
    expect(getDestinationName(ProcessingDestination.SomedayMaybe)).toBe('Someday/Maybe')
  })

  it('returns Reference for Reference destination', () => {
    expect(getDestinationName(ProcessingDestination.Reference)).toBe('Reference')
  })

  it('returns Trash for Trash destination', () => {
    expect(getDestinationName(ProcessingDestination.Trash)).toBe('Trash')
  })

  it('returns string representation for Delegate (no custom mapping)', () => {
    expect(getDestinationName(ProcessingDestination.Delegate)).toBe('3')
  })
})

describe('getEnergyLevelName', () => {
  it('returns High for High energy', () => {
    expect(getEnergyLevelName(EnergyLevel.High)).toBe('High')
  })

  it('returns Medium for Medium energy', () => {
    expect(getEnergyLevelName(EnergyLevel.Medium)).toBe('Medium')
  })

  it('returns Low for Low energy', () => {
    expect(getEnergyLevelName(EnergyLevel.Low)).toBe('Low')
  })

  it('returns Unknown for invalid energy value', () => {
    expect(getEnergyLevelName(999 as EnergyLevel)).toBe('Unknown')
  })
})
