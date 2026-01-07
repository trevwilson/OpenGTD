import { useMemo } from 'react'
import { Priority, EnergyLevel, ProcessingDestination } from '@/types'

export interface ParsedInboxItem {
  cleanTitle: string
  contextHint?: string
  projectHint?: string
  priority?: Priority
  energyLevel?: EnergyLevel
  estimatedMinutes?: number
  dueDate?: string
  destinationHint?: ProcessingDestination
}

const PRIORITY_MAP: Record<string, Priority> = {
  'urgent': Priority.Urgent,
  'high': Priority.High,
  'normal': Priority.Normal,
  'medium': Priority.Normal,
  'low': Priority.Low,
}

const ENERGY_MAP: Record<string, EnergyLevel> = {
  'high-energy': EnergyLevel.High,
  'medium-energy': EnergyLevel.Medium,
  'low-energy': EnergyLevel.Low,
}

const DESTINATION_MAP: Record<string, ProcessingDestination> = {
  'action': ProcessingDestination.Action,
  'project': ProcessingDestination.Project,
  'ref': ProcessingDestination.Reference,
  'reference': ProcessingDestination.Reference,
  'someday': ProcessingDestination.SomedayMaybe,
  'maybe': ProcessingDestination.SomedayMaybe,
}

const TIME_PATTERNS: Array<{ regex: RegExp; minutes: number }> = [
  { regex: /\b(\d+)\s*min/i, minutes: -1 }, // Captured group
  { regex: /\b(\d+)\s*hour/i, minutes: -60 }, // Multiply by 60
  { regex: /\b5min\b/i, minutes: 5 },
  { regex: /\b15min\b/i, minutes: 15 },
  { regex: /\b30min\b/i, minutes: 30 },
  { regex: /\b1hour?\b/i, minutes: 60 },
  { regex: /\b2hours?\b/i, minutes: 120 },
]

/**
 * Parse inbox item text for inline syntax hints:
 * - @context → suggest context
 * - +project → suggest project
 * - !high / !medium / !low / !urgent → priority
 * - 5min / 30min / 1hour → time estimate
 * - due:2024-01-15 → due date
 * - ~action / ~project / ~ref / ~someday → destination hint
 * - #high-energy / #low-energy → energy level
 */
export function parseInboxText(text: string): ParsedInboxItem {
  let cleanTitle = text
  const result: ParsedInboxItem = { cleanTitle: text }

  // Parse @context
  const contextMatch = text.match(/@(\w+)/)
  if (contextMatch) {
    result.contextHint = contextMatch[1]
    cleanTitle = cleanTitle.replace(contextMatch[0], '').trim()
  }

  // Parse +project
  const projectMatch = text.match(/\+(\w+)/)
  if (projectMatch) {
    result.projectHint = projectMatch[1]
    cleanTitle = cleanTitle.replace(projectMatch[0], '').trim()
  }

  // Parse !priority
  const priorityMatch = text.match(/!(urgent|high|medium|normal|low)/i)
  if (priorityMatch) {
    result.priority = PRIORITY_MAP[priorityMatch[1].toLowerCase()]
    cleanTitle = cleanTitle.replace(priorityMatch[0], '').trim()
  }

  // Parse #energy
  const energyMatch = text.match(/#(high-energy|medium-energy|low-energy)/i)
  if (energyMatch) {
    result.energyLevel = ENERGY_MAP[energyMatch[1].toLowerCase()]
    cleanTitle = cleanTitle.replace(energyMatch[0], '').trim()
  }

  // Parse time estimates
  for (const { regex, minutes } of TIME_PATTERNS) {
    const match = text.match(regex)
    if (match) {
      if (minutes === -1 && match[1]) {
        result.estimatedMinutes = parseInt(match[1], 10)
      } else if (minutes === -60 && match[1]) {
        result.estimatedMinutes = parseInt(match[1], 10) * 60
      } else if (minutes > 0) {
        result.estimatedMinutes = minutes
      }
      cleanTitle = cleanTitle.replace(match[0], '').trim()
      break
    }
  }

  // Parse due:YYYY-MM-DD
  const dueMatch = text.match(/due:(\d{4}-\d{2}-\d{2})/)
  if (dueMatch) {
    result.dueDate = dueMatch[1]
    cleanTitle = cleanTitle.replace(dueMatch[0], '').trim()
  }

  // Parse ~destination
  const destMatch = text.match(/~(action|project|ref|reference|someday|maybe)/i)
  if (destMatch) {
    result.destinationHint = DESTINATION_MAP[destMatch[1].toLowerCase()]
    cleanTitle = cleanTitle.replace(destMatch[0], '').trim()
  }

  // Clean up multiple spaces
  result.cleanTitle = cleanTitle.replace(/\s+/g, ' ').trim()

  return result
}

/**
 * Hook to parse inbox item text reactively
 */
export function useInboxParser(text: string): ParsedInboxItem {
  return useMemo(() => parseInboxText(text), [text])
}
