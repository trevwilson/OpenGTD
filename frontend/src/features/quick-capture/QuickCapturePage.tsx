import { useState, useEffect, useRef, useMemo } from 'react'
import { IrAutocomplete, type AutocompleteConfig, type AutocompleteOption, type IrAutocompleteRef } from '@/components/ir/IrAutocomplete'
import { useActiveContexts } from '@/features/contexts'
import {
  useCreateInboxItem,
  parseInboxText,
  formatTime,
  getPriorityName,
  getDestinationName,
} from '@/features/inbox'
import { useActiveProjects } from '@/features/projects'

/**
 * Standalone quick capture popup for Electron global shortcut.
 * Uses the same design system as the main app for consistency.
 */
export function QuickCapturePage() {
  const [title, setTitle] = useState('')
  const [captureSuccess, setCaptureSuccess] = useState(false)
  const autocompleteRef = useRef<IrAutocompleteRef>(null)
  const createInbox = useCreateInboxItem()
  const { contexts } = useActiveContexts()
  const { projects } = useActiveProjects()

  useEffect(() => {
    autocompleteRef.current?.focus()
  }, [])

  const parseResult = useMemo(() => {
    return parseInboxText(title, contexts, projects)
  }, [title, contexts, projects])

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

  const getContextDisplayName = (contextId: string) => {
    const context = contexts.find((c) => c.id === contextId)
    return context?.displayName.replace(/^@/, '') ?? 'Unknown'
  }

  const getProjectName = (projectId: string) => {
    const project = projects.find((p) => p.id === projectId)
    return project?.title ?? 'Unknown'
  }

  const formatDueDate = (dateStr: string) => {
    const date = new Date(dateStr)
    return date.toLocaleDateString('en-US', { month: 'short', day: 'numeric' })
  }

  const autocompleteConfigs: AutocompleteConfig[] = useMemo(() => {
    const normalizeForMatch = (text: string) => text.toLowerCase().replace(/\s+/g, '-')

    return [
      {
        trigger: '@',
        getOptions: (prefix: string): AutocompleteOption[] => {
          return contexts
            .filter((c) => c.name.toLowerCase().startsWith(prefix))
            .slice(0, 6)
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
            .slice(0, 5)
            .map((p) => ({
              insertText: `+${normalizeForMatch(p.title)}`,
              label: p.title,
            }))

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
          const destinations = [
            { value: 'someday', label: 'Someday/Maybe', icon: '...' },
            { value: 'ref', label: 'Reference', icon: '#' },
            { value: 'trash', label: 'Trash', icon: 'x' },
          ]

          return destinations
            .filter((d) => d.value.startsWith(prefix))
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
          const priorities = [
            { value: 'urgent', label: 'Urgent', hint: '!4' },
            { value: 'high', label: 'High', hint: '!3' },
            { value: 'normal', label: 'Normal', hint: '!2' },
            { value: 'low', label: 'Low', hint: '!1' },
          ]

          return priorities
            .filter((p) => p.value.startsWith(prefix) || p.hint.endsWith(prefix))
            .map((p) => ({
              insertText: `!${p.value}`,
              label: p.label,
              hint: p.hint,
            }))
        },
      },
    ]
  }, [contexts, projects])

  const handleSubmit = async () => {
    if (!title.trim()) return

    await createInbox.mutateAsync({ title: title.trim() })
    setTitle('')

    // Flash success then close
    setCaptureSuccess(true)
    setTimeout(() => {
      window.electronAPI?.closeQuickCapture()
    }, 200)
  }

  const handleKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'Escape') {
      window.electronAPI?.closeQuickCapture()
    }
  }

  return (
    <div className="theme-ink-refined ir-quick-capture-popup" onKeyDown={handleKeyDown} role="group">
      <div className={`ir-capture-section ${captureSuccess ? 'ir-capture-flash' : ''}`}>
        <div className="ir-capture-row">
          <IrAutocomplete
            ref={autocompleteRef}
            value={title}
            onChange={setTitle}
            onEnter={handleSubmit}
            placeholder="Quick capture... (@context, +project, 5min, !high)"
            configs={autocompleteConfigs}
          />
          <button
            type="button"
            onClick={handleSubmit}
            disabled={!title.trim() || createInbox.isPending}
            className="ir-btn ir-btn-primary"
          >
            {createInbox.isPending ? '...' : 'Add'}
          </button>
        </div>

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
      </div>

      <div className="ir-quick-capture-hint">
        Press <kbd>Enter</kbd> to save, <kbd>Esc</kbd> to close
      </div>
    </div>
  )
}

export default QuickCapturePage
