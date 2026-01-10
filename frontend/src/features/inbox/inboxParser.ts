import { useMemo } from 'react'
import { Priority, ProcessingDestination, EnergyLevel } from '@/types'
import type { ContextDto, ProjectDto } from '@/types'

/**
 * Result of parsing inbox item text for inline metadata.
 * Contains both hint strings (always extracted) and resolved IDs (when lookup data provided).
 */
export interface ParseResult {
  cleanedTitle: string
  // Hint strings - always extracted from text
  contextHint?: string
  projectHint?: string
  // Resolved IDs - only when contexts/projects provided for lookup
  contextId?: string
  projectId?: string
  pendingProjectName?: string
  priority?: Priority
  energyLevel?: EnergyLevel
  timeMinutes?: number
  dueDate?: string // ISO date string
  destination?: ProcessingDestination
}

// Regex patterns matching the C# InboxParserService
const NEW_PROJECT_PATTERN = /\+new:(\S+)/i
const CONTEXT_PATTERN = /[@](\S+)/gi
const PROJECT_PATTERN = /[+#](\S+)/gi
const DESTINATION_PATTERN = /~(someday|later|maybe|reference|ref|trash|delete|action|project)/i
const PRIORITY_PATTERN = /!(high|urgent|low|normal|medium|1|2|3|4)/i
const ENERGY_PATTERN = /#(high-energy|medium-energy|low-energy)/i
const MINUTES_PATTERN = /\b(\d+)\s*(min|m|minute|minutes)\b/i
const HOURS_PATTERN = /\b(\d+)\s*(h|hr|hour|hours)\b/i
const DUE_DATE_PATTERN = /\bdue:(\S+)/i

/**
 * Parse inline metadata syntax from inbox item text.
 *
 * When contexts/projects arrays are provided, resolves hints to IDs.
 * When omitted, only extracts hint strings.
 *
 * Syntax supported:
 * - @context -> context hint/ID
 * - +project or #project -> project hint/ID
 * - +new:name -> pending project creation
 * - !high/!urgent/!low/!normal -> priority
 * - #high-energy/#medium-energy/#low-energy -> energy level
 * - 5min/30min/1hour -> time estimate
 * - due:today/due:tomorrow/due:2024-01-15 -> due date
 * - ~someday/~ref/~trash/~action/~project -> destination hint
 */
export function parseInboxText(
  rawInput: string,
  contexts?: ContextDto[],
  projects?: ProjectDto[]
): ParseResult {
  if (!rawInput?.trim()) {
    return { cleanedTitle: '' }
  }

  let workingText = rawInput
  const contextLookup = contexts
    ? new Map(contexts.map(c => [c.name.toLowerCase(), c.id]))
    : undefined
  const projectLookup = projects
    ? new Map(projects.map(p => [normalizeForLookup(p.title), p.id]))
    : undefined

  // Extract each token type
  const [pendingProjectName, textAfterNewProject] = extractNewProject(workingText)
  workingText = textAfterNewProject

  const [contextHint, contextId, textAfterContext] = extractContext(workingText, contextLookup)
  workingText = textAfterContext

  const [projectHint, projectId, textAfterProject] = extractProject(workingText, projectLookup)
  workingText = textAfterProject

  const [destination, textAfterDestination] = extractDestination(workingText)
  workingText = textAfterDestination

  const [priority, textAfterPriority] = extractPriority(workingText)
  workingText = textAfterPriority

  const [energyLevel, textAfterEnergy] = extractEnergyLevel(workingText)
  workingText = textAfterEnergy

  const [timeMinutes, textAfterTime] = extractTimeEstimate(workingText)
  workingText = textAfterTime

  const [dueDate, textAfterDue] = extractDueDate(workingText)
  workingText = textAfterDue

  // Clean up extra whitespace
  const cleanedTitle = workingText.trim().replace(/\s+/g, ' ')

  return {
    cleanedTitle,
    contextHint,
    contextId,
    projectHint,
    projectId,
    pendingProjectName,
    priority,
    energyLevel,
    timeMinutes,
    dueDate,
    destination,
  }
}

/**
 * React hook for parsing inbox text reactively.
 * Re-parses when text, contexts, or projects change.
 */
export function useInboxParser(
  text: string,
  contexts?: ContextDto[],
  projects?: ProjectDto[]
): ParseResult {
  return useMemo(
    () => parseInboxText(text, contexts, projects),
    [text, contexts, projects]
  )
}

function extractNewProject(text: string): [string | undefined, string] {
  const match = NEW_PROJECT_PATTERN.exec(text)
  if (match) {
    const name = match[1]
    const remaining = text.slice(0, match.index) + text.slice(match.index + match[0].length)
    return [name, remaining]
  }
  return [undefined, text]
}

function extractContext(
  text: string,
  contextLookup?: Map<string, string>
): [string | undefined, string | undefined, string] {
  let foundHint: string | undefined
  let foundId: string | undefined
  let workingText = text

  // Find all matches, process in reverse to maintain indices
  const matches = [...text.matchAll(CONTEXT_PATTERN)].reverse()

  for (const match of matches) {
    const contextName = match[1]
    const contextNameLower = contextName.toLowerCase()

    // Always capture the hint from the first (last in reverse order) match
    if (foundHint === undefined) {
      foundHint = contextName
    }

    // Try to resolve to ID if lookup provided
    if (contextLookup) {
      const id = contextLookup.get(contextNameLower)
      if (id !== undefined) {
        foundId ??= id
        workingText = workingText.slice(0, match.index!) + workingText.slice(match.index! + match[0].length)
      }
    } else {
      // No lookup - still remove the token from text
      workingText = workingText.slice(0, match.index!) + workingText.slice(match.index! + match[0].length)
    }
  }

  return [foundHint, foundId, workingText]
}

function extractProject(
  text: string,
  projectLookup?: Map<string, string>
): [string | undefined, string | undefined, string] {
  let foundHint: string | undefined
  let foundId: string | undefined
  let workingText = text

  const matches = [...text.matchAll(PROJECT_PATTERN)].reverse()

  for (const match of matches) {
    const projectName = match[1]
    const projectNameNormalized = normalizeForLookup(projectName)

    if (foundHint === undefined) {
      foundHint = projectName
    }

    if (projectLookup) {
      const id = projectLookup.get(projectNameNormalized)
      if (id !== undefined) {
        foundId ??= id
        workingText = workingText.slice(0, match.index!) + workingText.slice(match.index! + match[0].length)
      }
    } else {
      workingText = workingText.slice(0, match.index!) + workingText.slice(match.index! + match[0].length)
    }
  }

  return [foundHint, foundId, workingText]
}

function extractDestination(text: string): [ProcessingDestination | undefined, string] {
  const match = DESTINATION_PATTERN.exec(text)
  if (match) {
    const destName = match[1].toLowerCase()
    let destination: ProcessingDestination | undefined

    switch (destName) {
      case 'someday':
      case 'later':
      case 'maybe':
        destination = ProcessingDestination.SomedayMaybe
        break
      case 'ref':
      case 'reference':
        destination = ProcessingDestination.Reference
        break
      case 'trash':
      case 'delete':
        destination = ProcessingDestination.Trash
        break
      case 'action':
        destination = ProcessingDestination.Action
        break
      case 'project':
        destination = ProcessingDestination.Project
        break
    }

    if (destination !== undefined) {
      const remaining = text.slice(0, match.index) + text.slice(match.index + match[0].length)
      return [destination, remaining]
    }
  }
  return [undefined, text]
}

function extractPriority(text: string): [Priority | undefined, string] {
  const match = PRIORITY_PATTERN.exec(text)
  if (match) {
    const prioName = match[1].toLowerCase()
    let priority: Priority | undefined

    switch (prioName) {
      case 'high':
      case '3':
        priority = Priority.High
        break
      case 'urgent':
      case '4':
        priority = Priority.Urgent
        break
      case 'low':
      case '1':
        priority = Priority.Low
        break
      case 'normal':
      case 'medium':
      case '2':
        priority = Priority.Normal
        break
    }

    if (priority !== undefined) {
      const remaining = text.slice(0, match.index) + text.slice(match.index + match[0].length)
      return [priority, remaining]
    }
  }
  return [undefined, text]
}

function extractEnergyLevel(text: string): [EnergyLevel | undefined, string] {
  const match = ENERGY_PATTERN.exec(text)
  if (match) {
    const energyName = match[1].toLowerCase()
    let energyLevel: EnergyLevel | undefined

    switch (energyName) {
      case 'high-energy':
        energyLevel = EnergyLevel.High
        break
      case 'medium-energy':
        energyLevel = EnergyLevel.Medium
        break
      case 'low-energy':
        energyLevel = EnergyLevel.Low
        break
    }

    if (energyLevel !== undefined) {
      const remaining = text.slice(0, match.index) + text.slice(match.index + match[0].length)
      return [energyLevel, remaining]
    }
  }
  return [undefined, text]
}

function extractTimeEstimate(text: string): [number | undefined, string] {
  // Check hours first
  const hoursMatch = HOURS_PATTERN.exec(text)
  if (hoursMatch) {
    const hours = parseInt(hoursMatch[1], 10)
    if (!isNaN(hours)) {
      const remaining = text.slice(0, hoursMatch.index) + text.slice(hoursMatch.index + hoursMatch[0].length)
      return [hours * 60, remaining]
    }
  }

  // Check minutes
  const minutesMatch = MINUTES_PATTERN.exec(text)
  if (minutesMatch) {
    const minutes = parseInt(minutesMatch[1], 10)
    if (!isNaN(minutes)) {
      const remaining = text.slice(0, minutesMatch.index) + text.slice(minutesMatch.index + minutesMatch[0].length)
      return [minutes, remaining]
    }
  }

  return [undefined, text]
}

function extractDueDate(text: string): [string | undefined, string] {
  const match = DUE_DATE_PATTERN.exec(text)
  if (!match) return [undefined, text]

  const dateStr = match[1].toLowerCase()
  const today = new Date()
  today.setHours(0, 0, 0, 0)

  let parsed: Date | undefined

  switch (dateStr) {
    case 'today':
      parsed = today
      break
    case 'tomorrow':
      parsed = new Date(today)
      parsed.setDate(parsed.getDate() + 1)
      break
    case 'monday':
      parsed = getNextWeekday(today, 1)
      break
    case 'tuesday':
      parsed = getNextWeekday(today, 2)
      break
    case 'wednesday':
      parsed = getNextWeekday(today, 3)
      break
    case 'thursday':
      parsed = getNextWeekday(today, 4)
      break
    case 'friday':
      parsed = getNextWeekday(today, 5)
      break
    case 'saturday':
      parsed = getNextWeekday(today, 6)
      break
    case 'sunday':
      parsed = getNextWeekday(today, 0)
      break
    case 'next-week':
      parsed = new Date(today)
      parsed.setDate(parsed.getDate() + 7)
      break
    case 'next-month':
      parsed = new Date(today)
      parsed.setMonth(parsed.getMonth() + 1)
      break
    default:
      // Try ISO date parse
      const tryParse = new Date(dateStr)
      if (!isNaN(tryParse.getTime())) {
        parsed = tryParse
      }
  }

  if (parsed) {
    const remaining = text.slice(0, match.index) + text.slice(match.index + match[0].length)
    return [parsed.toISOString().split('T')[0], remaining]
  }

  return [undefined, text]
}

function getNextWeekday(from: Date, dayOfWeek: number): Date {
  const result = new Date(from)
  const daysUntil = (dayOfWeek - from.getDay() + 7) % 7
  result.setDate(result.getDate() + (daysUntil === 0 ? 7 : daysUntil))
  return result
}

function normalizeForLookup(name: string): string {
  return name.toLowerCase().replace(/\s+/g, '-')
}

/**
 * Format time in minutes to human-readable string.
 */
export function formatTime(minutes: number): string {
  if (minutes < 60) {
    return `${minutes}min`
  }
  const hours = Math.floor(minutes / 60)
  const remainingMinutes = minutes % 60
  return remainingMinutes > 0 ? `${hours}h ${remainingMinutes}min` : `${hours}h`
}

/**
 * Get display name for a priority value.
 */
export function getPriorityName(priority: Priority): string {
  switch (priority) {
    case Priority.Urgent:
      return 'Urgent'
    case Priority.High:
      return 'High'
    case Priority.Normal:
      return 'Normal'
    case Priority.Low:
      return 'Low'
    default:
      return 'None'
  }
}

/**
 * Get display name for a destination value.
 */
export function getDestinationName(destination: ProcessingDestination): string {
  switch (destination) {
    case ProcessingDestination.Action:
      return 'Action'
    case ProcessingDestination.Project:
      return 'Project'
    case ProcessingDestination.SomedayMaybe:
      return 'Someday/Maybe'
    case ProcessingDestination.Reference:
      return 'Reference'
    case ProcessingDestination.Trash:
      return 'Trash'
    default:
      return destination.toString()
  }
}

/**
 * Get display name for an energy level value.
 */
export function getEnergyLevelName(energy: EnergyLevel): string {
  switch (energy) {
    case EnergyLevel.High:
      return 'High'
    case EnergyLevel.Medium:
      return 'Medium'
    case EnergyLevel.Low:
      return 'Low'
    default:
      return 'Unknown'
  }
}
