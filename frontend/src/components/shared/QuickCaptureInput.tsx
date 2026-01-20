import { useState, useRef, useEffect, useMemo, useCallback } from 'react'
import { IrAutocomplete, type AutocompleteConfig, type AutocompleteOption, type IrAutocompleteRef } from '@/components/ir/IrAutocomplete'
import { useActiveContexts } from '@/features/contexts'
import {
  useCreateInboxItem,
  parseInboxText,
  formatTime,
  getPriorityName,
  getDestinationName,
  type ParseResult,
} from '@/features/inbox'
import { useActiveProjects } from '@/features/projects'

interface QuickCaptureInputProps {
  placeholder?: string
  onCaptured?: () => void
  showHints?: boolean
}

export function QuickCaptureInput({
  placeholder = 'Quick capture... (@context, +project, 5min, !high)',
  onCaptured,
  showHints = true,
}: QuickCaptureInputProps) {
  const [value, setValue] = useState('')
  const [isFocused, setIsFocused] = useState(false)
  const [captureSuccess, setCaptureSuccess] = useState(false)
  const [errorMessage, setErrorMessage] = useState<string | null>(null)
  const autocompleteRef = useRef<IrAutocompleteRef>(null)

  const createItem = useCreateInboxItem()
  const { contexts } = useActiveContexts()
  const { projects } = useActiveProjects()

  // Parse the input for live preview
  const parseResult: ParseResult = useMemo(() => {
    return parseInboxText(value, contexts, projects)
  }, [value, contexts, projects])

  // Check if we have any detected metadata to show
  const hasDetectedMetadata = useMemo(() => {
    return (
      parseResult.contextId !== undefined ||
      parseResult.projectId !== undefined ||
      parseResult.pendingProjectName !== undefined ||
      parseResult.timeMinutes !== undefined ||
      parseResult.priority !== undefined ||
      parseResult.dueDate !== undefined ||
      parseResult.destination !== undefined
    )
  }, [parseResult])

  // Get display name for context
  const getContextDisplayName = useCallback(
    (contextId: string) => {
      const context = contexts.find((c) => c.id === contextId)
      return context?.displayName.replace(/^@/, '') ?? 'Unknown'
    },
    [contexts]
  )

  // Get project name
  const getProjectName = useCallback(
    (projectId: string) => {
      const project = projects.find((p) => p.id === projectId)
      return project?.title ?? 'Unknown'
    },
    [projects]
  )

  // Autocomplete configurations
  const autocompleteConfigs: AutocompleteConfig[] = useMemo(() => {
    return [
      {
        trigger: '@',
        getOptions: (prefix: string): AutocompleteOption[] => {
          return contexts
            .filter((c) => c.name.toLowerCase().startsWith(prefix))
            .slice(0, 8)
            .map((c) => ({
              insertText: `@${c.name}`,
              label: c.displayName,
              icon: c.icon ?? undefined,
            }))
        },
      },
      {
        trigger: '+',
        getOptions: (prefix: string): AutocompleteOption[] => {
          const matching: AutocompleteOption[] = projects
            .filter((p) => p.title.toLowerCase().startsWith(prefix))
            .slice(0, 7)
            .map((p) => ({
              insertText: `+${normalizeForMatch(p.title)}`,
              label: p.title,
            }))

          // Add "Create new project" option if prefix has content
          if (prefix.length > 0) {
            matching.push({
              insertText: `+new:${prefix}`,
              label: `Create "${prefix}"`,
              icon: '+',
            })
          }

          return matching
        },
      },
      {
        trigger: '~',
        getOptions: (prefix: string): AutocompleteOption[] => {
          const destinations: Array<{ value: string; label: string; icon: string }> = [
            { value: 'someday', label: 'Someday/Maybe', icon: '...' },
            { value: 'later', label: 'Someday/Maybe', icon: '...' },
            { value: 'maybe', label: 'Someday/Maybe', icon: '...' },
            { value: 'ref', label: 'Reference', icon: '#' },
            { value: 'reference', label: 'Reference', icon: '#' },
            { value: 'trash', label: 'Trash/Delete', icon: 'x' },
            { value: 'delete', label: 'Trash/Delete', icon: 'x' },
          ]

          const seen = new Set<string>()
          return destinations
            .filter((d) => d.value.startsWith(prefix))
            .filter((d) => {
              if (seen.has(d.label)) return false
              seen.add(d.label)
              return true
            })
            .slice(0, 5)
            .map((d) => ({
              insertText: `~${d.value}`,
              label: d.label,
              icon: d.icon,
            }))
        },
      },
      {
        trigger: '!',
        getOptions: (prefix: string): AutocompleteOption[] => {
          const priorities: Array<{ value: string; label: string; hint: string }> = [
            { value: 'urgent', label: 'Urgent', hint: '!4' },
            { value: 'high', label: 'High', hint: '!3' },
            { value: 'normal', label: 'Normal', hint: '!2' },
            { value: 'low', label: 'Low', hint: '!1' },
          ]

          return priorities
            .filter((p) => p.value.startsWith(prefix) || p.hint.endsWith(prefix))
            .slice(0, 4)
            .map((p) => ({
              insertText: `!${p.value}`,
              label: p.label,
              hint: p.hint,
            }))
        },
      },
    ]
  }, [contexts, projects])

  // Global keyboard shortcut: press '/' to focus capture input
  useEffect(() => {
    const handleKeyDown = (e: KeyboardEvent) => {
      if (
        e.key === '/' &&
        !isFocused &&
        document.activeElement?.tagName !== 'INPUT' &&
        document.activeElement?.tagName !== 'TEXTAREA'
      ) {
        e.preventDefault()
        autocompleteRef.current?.focus()
      }
    }
    window.addEventListener('keydown', handleKeyDown)
    return () => window.removeEventListener('keydown', handleKeyDown)
  }, [isFocused])

  const handleSubmit = async () => {
    if (!value.trim()) return

    setErrorMessage(null)

    try {
      // Store parsed data locally for offline-first support
      // No backend round-trip needed - parsing happens on frontend
      await createItem.mutateAsync({
        title: parseResult.cleanedTitle || value.trim(),
        rawTitle: parseResult.cleanedTitle !== value.trim() ? value.trim() : undefined,
        suggestedContextId: parseResult.contextId,
        suggestedProjectId: parseResult.projectId,
        pendingProjectName: parseResult.pendingProjectName,
        suggestedPriority: parseResult.priority,
        suggestedTimeMinutes: parseResult.timeMinutes,
        suggestedDueDate: parseResult.dueDate,
        suggestedDestination: parseResult.destination,
      })
      setValue('')

      // Trigger success flash
      setCaptureSuccess(true)
      setTimeout(() => setCaptureSuccess(false), 300)

      // Notify parent
      onCaptured?.()
    } catch (err) {
      console.error('Failed to capture inbox item:', err)
      setErrorMessage('Failed to capture. Please try again.')
    }
  }

  const handleKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'Escape') {
      setValue('')
      autocompleteRef.current?.blur()
    }
  }

  const handleChange = (newValue: string) => {
    setValue(newValue)
    setErrorMessage(null)
  }

  // Format due date for display
  const formatDueDate = (dateStr: string) => {
    const date = new Date(dateStr)
    return date.toLocaleDateString('en-US', { month: 'short', day: 'numeric' })
  }

  return (
    <div className="ir-capture-section">
      <div
        className={`ir-capture-row ${captureSuccess ? 'ir-capture-flash' : ''}`}
        onKeyDown={handleKeyDown}
        onFocus={() => setIsFocused(true)}
        onBlur={() => setIsFocused(false)}
        role="group"
      >
        <IrAutocomplete
          ref={autocompleteRef}
          value={value}
          onChange={handleChange}
          onEnter={handleSubmit}
          placeholder={placeholder}
          disabled={createItem.isPending}
          configs={autocompleteConfigs}
          className="ir-capture-autocomplete"
        />
        <button
          type="button"
          onClick={handleSubmit}
          disabled={createItem.isPending || !value.trim()}
          className="ir-btn ir-btn-primary"
        >
          {createItem.isPending ? 'Adding...' : 'Add'}
        </button>
      </div>

      {errorMessage && <div className="ir-capture-error">{errorMessage}</div>}

      {hasDetectedMetadata && (
        <div className="ir-capture-preview">
          {parseResult.contextId !== undefined && (
            <span className="ir-capture-preview-tag">
              <span className="ir-capture-preview-tag-icon">@</span>
              {getContextDisplayName(parseResult.contextId)}
            </span>
          )}
          {parseResult.projectId !== undefined && (
            <span className="ir-capture-preview-tag">
              <span className="ir-capture-preview-tag-icon">+</span>
              {getProjectName(parseResult.projectId)}
            </span>
          )}
          {parseResult.pendingProjectName && (
            <span className="ir-capture-preview-tag">
              <span className="ir-capture-preview-tag-icon">+</span>
              new: {parseResult.pendingProjectName}
            </span>
          )}
          {parseResult.timeMinutes !== undefined && (
            <span className="ir-capture-preview-tag">
              <span className="ir-capture-preview-tag-icon">est:</span>
              {formatTime(parseResult.timeMinutes)}
            </span>
          )}
          {parseResult.priority !== undefined && (
            <span className="ir-capture-preview-tag">
              <span className="ir-capture-preview-tag-icon">!</span>
              {getPriorityName(parseResult.priority)}
            </span>
          )}
          {parseResult.dueDate && (
            <span className="ir-capture-preview-tag">
              <span className="ir-capture-preview-tag-icon">due:</span>
              {formatDueDate(parseResult.dueDate)}
            </span>
          )}
          {parseResult.destination !== undefined && (
            <span className="ir-capture-preview-tag">
              <span className="ir-capture-preview-tag-icon">~</span>
              {getDestinationName(parseResult.destination)}
            </span>
          )}
        </div>
      )}

      {showHints && (
        <div className="ir-capture-hints">
          <span className="ir-capture-hint"><kbd>@</kbd> context</span>
          <span className="ir-capture-hint"><kbd>+</kbd> project</span>
          <span className="ir-capture-hint"><kbd>!</kbd> priority</span>
          <span className="ir-capture-hint"><kbd>5m</kbd> estimate</span>
          <span className="ir-capture-hint"><kbd>due:</kbd> date</span>
          <span className="ir-capture-hint"><kbd>~</kbd> destination</span>
        </div>
      )}
    </div>
  )
}

function normalizeForMatch(text: string): string {
  return text.toLowerCase().replace(/\s+/g, '-')
}

export default QuickCaptureInput
