import { useState, useEffect, useCallback, useMemo, useRef } from 'react'
import { useNavigate, useParams } from 'react-router'
import {
  IrPageWrapper,
  IrHeader,
  IrBadge,
  IrButton,
  IrInput,
  IrRichSelect,
  IrCheckbox,
  IrEmpty,
  IrLoading,
  IrModal,
  IrAlert,
  IrDatePicker,
  DatePresets,
  IrInlineText,
} from '@/components/ir'
import type { IrRichSelectOption, IrRichSelectHandle, IrDatePickerHandle, IrInlineTextHandle } from '@/components/ir'
import { useCreateAction } from '@/features/actions'
import { AttachmentList, useInboxAttachments } from '@/features/attachments'
import { useContexts } from '@/features/contexts'
import { useInboxItems, useDeleteInboxItem, useInboxParser  } from '@/features/inbox'
import { useCreateProject, useActiveProjects } from '@/features/projects'
import { useCreateRecurrencePattern, parseRecurrence, formatRecurrence, type ParsedRecurrence } from '@/features/recurrence'
import { useCreateReferenceItem } from '@/features/reference'
import { useCreateSomedayMaybeItem } from '@/features/someday-maybe'
import { ProcessingDestination, Priority, EnergyLevel, InboxItemType } from '@/types'
import type { CreateActionItem, CreateProject, CreateReferenceItem, CreateSomedayMaybeItem, CreateRecurrencePattern } from '@/types'

const TIME_OPTIONS: IrRichSelectOption<number>[] = [
  { value: 5, label: '5 min' },
  { value: 15, label: '15 min' },
  { value: 30, label: '30 min' },
  { value: 60, label: '1 hour' },
  { value: 120, label: '2 hours' },
]

const ENERGY_OPTIONS: IrRichSelectOption<EnergyLevel>[] = [
  { value: EnergyLevel.Low, label: '🔋 Low', description: 'Simple, routine tasks' },
  { value: EnergyLevel.Medium, label: '⚡ Medium', description: 'Normal focus required' },
  { value: EnergyLevel.High, label: '🔥 High', description: 'Complex, demanding work' },
]

const PRIORITY_OPTIONS: IrRichSelectOption<Priority>[] = [
  { value: Priority.None, label: 'None' },
  { value: Priority.Low, label: 'Low' },
  { value: Priority.Normal, label: 'Normal' },
  { value: Priority.High, label: 'High' },
  { value: Priority.Urgent, label: 'Urgent' },
]

const INBOX_TYPE_LABELS: Record<number, string> = {
  [InboxItemType.Note]: 'Note',
  [InboxItemType.FileReference]: 'File',
  [InboxItemType.Link]: 'Link',
  [InboxItemType.Email]: 'Email',
}

export function ProcessPage() {
  const navigate = useNavigate()
  const { id } = useParams<{ id: string }>()
  const { items, isLoading } = useInboxItems()
  const { contexts } = useContexts(true)
  const { projects } = useActiveProjects()

  // Convert contexts and projects to rich select options
  const contextOptions = useMemo<IrRichSelectOption<string>[]>(
    () => contexts.map((ctx) => ({ value: ctx.id, label: `@${ctx.name}` })),
    [contexts]
  )
  const projectOptions = useMemo<IrRichSelectOption<string>[]>(
    () => projects.map((proj) => ({ value: proj.id, label: proj.title })),
    [projects]
  )
  const deleteInbox = useDeleteInboxItem()
  const createAction = useCreateAction()
  const createProject = useCreateProject()
  const createReference = useCreateReferenceItem()
  const createSomedayMaybe = useCreateSomedayMaybeItem()
  const createRecurrence = useCreateRecurrencePattern()

  const [currentIndex, setCurrentIndex] = useState(0)
  const [destination, setDestination] = useState<ProcessingDestination | null>(ProcessingDestination.Action)
  const [processing, setProcessing] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [showHelp, setShowHelp] = useState(false)

  // Action form state
  const [actionForm, setActionForm] = useState({
    title: '',
    description: '',
    contextId: undefined as string | undefined,
    projectId: undefined as string | undefined,
    priority: Priority.Normal,
    energyLevel: undefined as EnergyLevel | undefined,
    estimatedMinutes: undefined as number | undefined,
    isNextAction: true,
    startDate: null as Date | null,
    dueDate: null as Date | null,
    deadline: null as Date | null,
  })

  // Recurrence state
  const [repeatEnabled, setRepeatEnabled] = useState(false)
  const [repeatInput, setRepeatInput] = useState('')
  const [repeatPattern, setRepeatPattern] = useState<ParsedRecurrence | null>(null)

  // Project form state
  const [projectForm, setProjectForm] = useState({
    title: '',
    description: '',
    desiredOutcome: '',
    priority: Priority.Normal,
    initialActionTitle: '',
    deadline: null as Date | null,
  })

  // Reference form state
  const [referenceForm, setReferenceForm] = useState({
    title: '',
    description: '',
    filePath: '',
    tags: [] as string[],
  })

  // Someday/Maybe form state
  const [somedayForm, setSomedayForm] = useState({
    title: '',
    description: '',
    category: '',
    reviewDate: null as Date | null,
  })

  // Component refs for keyboard shortcuts
  const contextRef = useRef<IrRichSelectHandle>(null)
  const projectRef = useRef<IrRichSelectHandle>(null)
  const timeRef = useRef<IrRichSelectHandle>(null)
  const priorityRef = useRef<IrRichSelectHandle>(null)
  const energyRef = useRef<IrRichSelectHandle>(null)
  const dueDateRef = useRef<IrDatePickerHandle>(null)
  const startDateRef = useRef<IrDatePickerHandle>(null)
  const deadlineRef = useRef<IrDatePickerHandle>(null)
  const projectDeadlineRef = useRef<IrDatePickerHandle>(null)
  const titleRef = useRef<IrInlineTextHandle>(null)
  const descriptionRef = useRef<HTMLTextAreaElement>(null)
  const filePathRef = useRef<HTMLInputElement>(null)
  const tagsRef = useRef<HTMLInputElement>(null)
  const desiredOutcomeRef = useRef<HTMLInputElement>(null)
  const initialActionRef = useRef<HTMLInputElement>(null)
  const repeatInputRef = useRef<HTMLInputElement>(null)

  // Editing state
  const [isEditingDescription, setIsEditingDescription] = useState(false)

  // Close all dropdowns before opening a specific one
  const closeAllDropdowns = useCallback(() => {
    contextRef.current?.close()
    projectRef.current?.close()
    timeRef.current?.close()
    priorityRef.current?.close()
    energyRef.current?.close()
    dueDateRef.current?.close()
    startDateRef.current?.close()
    deadlineRef.current?.close()
    projectDeadlineRef.current?.close()
  }, [])

  // Get current item (may be undefined if index is out of bounds)
  const currentItem = items[currentIndex] as (typeof items)[number] | undefined

  // Get attachments for current item
  const { attachments } = useInboxAttachments(currentItem?.id)

  // Parse inline syntax from title
  const parsed = useInboxParser(currentItem?.title ?? '')

  // Initialize form when item changes (by ID only to prevent infinite loops)
  const currentItemId = currentItem?.id
  useEffect(() => {
    if (!currentItem) return

    // Find context/project by hint name inside effect to avoid dependency issues
    const matchedContextId = parsed.contextHint
      ? contexts.find((c) => c.name.toLowerCase().includes(parsed.contextHint!.toLowerCase()))?.id
      : undefined
    const matchedProjectId = parsed.projectHint
      ? projects.find((p) => p.title.toLowerCase().includes(parsed.projectHint!.toLowerCase()))?.id
      : undefined
    const toDateOrNull = (value?: string | null) => {
      if (!value) return null
      const date = new Date(value)
      return Number.isNaN(date.getTime()) ? null : date
    }
    const dueDate = toDateOrNull(parsed.dueDate) ?? toDateOrNull(currentItem.suggestedDueDate)

    setActionForm({
      title: parsed.cleanedTitle || currentItem.title,
      description: currentItem.description ?? '',
      contextId: matchedContextId ?? currentItem.suggestedContextId ?? undefined,
      projectId: matchedProjectId ?? currentItem.suggestedProjectId ?? undefined,
      priority: parsed.priority ?? currentItem.suggestedPriority ?? Priority.Normal,
      energyLevel: parsed.energyLevel,
      estimatedMinutes: parsed.timeMinutes ?? currentItem.suggestedTimeMinutes ?? undefined,
      isNextAction: true,
      startDate: null,
      dueDate,
      deadline: null,
    })
    setProjectForm({
      title: parsed.cleanedTitle || currentItem.title,
      description: currentItem.description ?? '',
      deadline: null,
      desiredOutcome: '',
      priority: Priority.Normal,
      initialActionTitle: '',
    })
    setReferenceForm({
      title: parsed.cleanedTitle || currentItem.title,
      description: currentItem.description ?? '',
      filePath: currentItem.sourcePath ?? '',
      tags: [],
    })
    setSomedayForm({
      title: parsed.cleanedTitle || currentItem.title,
      description: currentItem.description ?? '',
      category: '',
      reviewDate: null,
    })
    // Reset recurrence state
    setRepeatEnabled(false)
    setRepeatInput('')
    setRepeatPattern(null)
    // Auto-select destination from inline hint or backend suggestion
    if (parsed.destination !== undefined) {
      setDestination(parsed.destination)
    } else if (currentItem.suggestedDestination !== undefined) {
      setDestination(currentItem.suggestedDestination)
    } else {
      setDestination(ProcessingDestination.Action)
    }
    setError(null)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [currentItemId])

  // Navigate to specific item ID if provided
  useEffect(() => {
    if (id && items.length > 0) {
      const index = items.findIndex((item) => item.id === id)
      if (index >= 0) {
        setCurrentIndex(index)
      }
    }
  }, [id, items])

  // Keyboard shortcuts
  useEffect(() => {
    const handleKeyDown = (e: KeyboardEvent) => {
      // Help toggle
      if (e.key === '?' && !e.altKey && !e.ctrlKey) {
        setShowHelp((s) => !s)
        return
      }

      // Escape closes help or exits
      if (e.key === 'Escape') {
        if (showHelp) {
          setShowHelp(false)
        }
        return
      }

      // Alt+key shortcuts
      if (e.altKey && !e.ctrlKey && !e.metaKey) {
        const key = e.key.toLowerCase()
        switch (key) {
          // Destinations: Alt+1-6
          case '1':
            e.preventDefault()
            setDestination(ProcessingDestination.Action)
            break
          case '2':
            e.preventDefault()
            setDestination(ProcessingDestination.Project)
            break
          case '3':
            e.preventDefault()
            setDestination(ProcessingDestination.Delegate)
            break
          case '4':
            e.preventDefault()
            setDestination(ProcessingDestination.Reference)
            break
          case '5':
            e.preventDefault()
            setDestination(ProcessingDestination.SomedayMaybe)
            break
          case '6':
            e.preventDefault()
            setDestination(ProcessingDestination.Trash)
            break

          // Alt+Enter: Confirm
          case 'enter':
            e.preventDefault()
            void handleConfirm()
            break

          // Alt+N: Toggle next action
          case 'n':
            e.preventDefault()
            if (destination === ProcessingDestination.Action || destination === ProcessingDestination.Delegate) {
              setActionForm((f) => ({ ...f, isNextAction: !f.isNextAction }))
            }
            break

          // Alt+H: Focus title
          case 'h':
            e.preventDefault()
            closeAllDropdowns()
            titleRef.current?.focus()
            break

          // Alt+D: Description
          case 'd':
            e.preventDefault()
            closeAllDropdowns()
            if (destination === ProcessingDestination.Action || destination === ProcessingDestination.Delegate) {
              setIsEditingDescription(true)
              setTimeout(() => descriptionRef.current?.focus(), 0)
            }
            break

          // Alt+C: Context
          case 'c':
            e.preventDefault()
            if (destination === ProcessingDestination.Action || destination === ProcessingDestination.Delegate) {
              closeAllDropdowns()
              contextRef.current?.open()
            }
            break

          // Alt+P: Project
          case 'p':
            e.preventDefault()
            if (destination === ProcessingDestination.Action || destination === ProcessingDestination.Delegate) {
              closeAllDropdowns()
              projectRef.current?.open()
            }
            break

          // Alt+T: Time estimate
          case 't':
            e.preventDefault()
            if (destination === ProcessingDestination.Action || destination === ProcessingDestination.Delegate) {
              closeAllDropdowns()
              timeRef.current?.open()
            }
            break

          // Alt+I: Priority
          case 'i':
            e.preventDefault()
            if (destination === ProcessingDestination.Action || destination === ProcessingDestination.Delegate) {
              closeAllDropdowns()
              priorityRef.current?.open()
            }
            break

          // Alt+E: Energy
          case 'e':
            e.preventDefault()
            if (destination === ProcessingDestination.Action || destination === ProcessingDestination.Delegate) {
              closeAllDropdowns()
              energyRef.current?.open()
            }
            break

          // Alt+U: Due date
          case 'u':
            e.preventDefault()
            if (destination === ProcessingDestination.Action || destination === ProcessingDestination.Delegate) {
              closeAllDropdowns()
              dueDateRef.current?.open()
            }
            break

          // Alt+S: Start date
          case 's':
            e.preventDefault()
            if (destination === ProcessingDestination.Action || destination === ProcessingDestination.Delegate) {
              closeAllDropdowns()
              startDateRef.current?.open()
            }
            break

          // Alt+L: Deadline
          case 'l':
            e.preventDefault()
            closeAllDropdowns()
            if (destination === ProcessingDestination.Action || destination === ProcessingDestination.Delegate) {
              deadlineRef.current?.open()
            } else if (destination === ProcessingDestination.Project) {
              projectDeadlineRef.current?.open()
            }
            break

          // Alt+R: Repeat (Action) or File Path (Reference)
          case 'r':
            e.preventDefault()
            closeAllDropdowns()
            if (destination === ProcessingDestination.Action || destination === ProcessingDestination.Delegate) {
              if (!repeatEnabled) {
                setRepeatEnabled(true)
                setTimeout(() => repeatInputRef.current?.focus(), 0)
              } else {
                repeatInputRef.current?.focus()
              }
            } else if (destination === ProcessingDestination.Reference) {
              filePathRef.current?.focus()
            }
            break

          // Alt+G: Tags (Reference)
          case 'g':
            e.preventDefault()
            if (destination === ProcessingDestination.Reference) {
              closeAllDropdowns()
              tagsRef.current?.focus()
            }
            break

          // Alt+W: What (Desired Outcome for Project)
          case 'w':
            e.preventDefault()
            if (destination === ProcessingDestination.Project) {
              closeAllDropdowns()
              desiredOutcomeRef.current?.focus()
            }
            break

          // Alt+F: First Action (Project)
          case 'f':
            e.preventDefault()
            if (destination === ProcessingDestination.Project) {
              closeAllDropdowns()
              initialActionRef.current?.focus()
            }
            break
        }
      }
    }

    window.addEventListener('keydown', handleKeyDown)
    return () => window.removeEventListener('keydown', handleKeyDown)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [showHelp, destination, closeAllDropdowns])

  const handleConfirm = useCallback(async () => {
    if (!currentItem || !destination || processing) return

    setProcessing(true)
    setError(null)

    try {
      switch (destination) {
        case ProcessingDestination.Action:
        case ProcessingDestination.Delegate: {
          if (repeatEnabled && repeatPattern) {
            // Create a recurring task via recurrence pattern
            const recurrenceDto: CreateRecurrencePattern = {
              type: repeatPattern.type,
              frequency: repeatPattern.frequency,
              fixedInterval: repeatPattern.fixedInterval ?? 1,
              daysOfWeek: repeatPattern.daysOfWeek,
              dayOfMonth: repeatPattern.dayOfMonth,
              weekOfMonth: repeatPattern.weekOfMonth,
              intervalValue: repeatPattern.intervalValue,
              intervalUnit: repeatPattern.intervalUnit,
              templateTitle: actionForm.title,
              templateDescription: actionForm.description || undefined,
              templateContextId: actionForm.contextId,
              templateProjectId: actionForm.projectId,
              templatePriority: actionForm.priority,
              templateEnergyLevel: actionForm.energyLevel,
              templateEstimatedMinutes: actionForm.estimatedMinutes,
              templateIsNextAction: actionForm.isNextAction,
              firstOccurrenceDate: actionForm.startDate?.toISOString(),
            }
            await createRecurrence.mutateAsync(recurrenceDto)
          } else {
            // Create a regular (non-recurring) action
            const dto: CreateActionItem = {
              title: actionForm.title,
              description: actionForm.description || undefined,
              contextId: actionForm.contextId,
              projectId: actionForm.projectId,
              priority: actionForm.priority,
              energyLevel: actionForm.energyLevel,
              estimatedMinutes: actionForm.estimatedMinutes,
              isNextAction: actionForm.isNextAction,
              startDate: actionForm.startDate?.toISOString(),
              dueDate: actionForm.dueDate?.toISOString(),
              deadline: actionForm.deadline?.toISOString(),
            }
            await createAction.mutateAsync(dto)
          }
          break
        }
        case ProcessingDestination.Project: {
          const dto: CreateProject = {
            title: projectForm.title,
            description: projectForm.description || undefined,
            desiredOutcome: projectForm.desiredOutcome || undefined,
            priority: projectForm.priority,
            initialActionTitle: projectForm.initialActionTitle || undefined,
            deadline: projectForm.deadline?.toISOString(),
          }
          await createProject.mutateAsync(dto)
          break
        }
        case ProcessingDestination.Reference: {
          const dto: CreateReferenceItem = {
            title: referenceForm.title,
            description: referenceForm.description || undefined,
            filePath: referenceForm.filePath || undefined,
            tags: referenceForm.tags.length > 0 ? referenceForm.tags : undefined,
          }
          await createReference.mutateAsync(dto)
          break
        }
        case ProcessingDestination.SomedayMaybe: {
          const dto: CreateSomedayMaybeItem = {
            title: somedayForm.title,
            description: somedayForm.description || undefined,
            category: somedayForm.category || undefined,
            reviewDate: somedayForm.reviewDate?.toISOString(),
          }
          await createSomedayMaybe.mutateAsync(dto)
          break
        }
        case ProcessingDestination.Trash:
          // Just delete
          break
      }

      // Delete the inbox item
      await deleteInbox.mutateAsync(currentItem.id)

      // Move to next item
      if (currentIndex < items.length - 1) {
        setCurrentIndex((i) => i + 1)
      } else {
        // All done
        setCurrentIndex(0)
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to process item')
    } finally {
      setProcessing(false)
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps -- mutation functions have stable refs
  }, [currentItem, destination, actionForm, projectForm, processing, currentIndex, items.length, repeatEnabled, repeatPattern])

  if (isLoading) {
    return (
      <IrPageWrapper>
        <IrHeader title="Process Inbox">
          <IrButton variant="secondary" onClick={() => navigate('/inbox')}>
            Exit
          </IrButton>
        </IrHeader>
        <IrLoading text="Loading inbox items..." />
      </IrPageWrapper>
    )
  }

  if (!currentItem || items.length === 0) {
    return (
      <IrPageWrapper>
        <IrHeader title="Process Inbox">
          <IrButton variant="secondary" onClick={() => navigate('/inbox')}>
            Exit
          </IrButton>
        </IrHeader>
        <IrEmpty
          title="Inbox Zero!"
          description="All items have been processed. Great work!"
          icon={
            <svg width="32" height="32" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.5">
              <path d="M22 11.08V12a10 10 0 1 1-5.93-9.14" />
              <polyline points="22 4 12 14.01 9 11.01" />
            </svg>
          }
        >
          <IrButton onClick={() => navigate('/inbox')}>Back to Inbox</IrButton>
        </IrEmpty>
      </IrPageWrapper>
    )
  }

  const progress = Math.round(((currentIndex) / items.length) * 100)

  return (
    <IrPageWrapper>
      <IrHeader title="Process Inbox" subtitle={`${currentIndex + 1} of ${items.length}`}>
        <IrButton variant="ghost" size="small" onClick={() => setShowHelp(true)}>
          <span className="ir-kbd">?</span> Help
        </IrButton>
        <IrButton variant="secondary" onClick={() => navigate('/inbox')}>
          Exit
        </IrButton>
      </IrHeader>

      {/* Progress Bar */}
      <div className="ir-process-progress">
        <div className="ir-progress" style={{ height: '4px', flex: 1 }}>
          <div className="ir-progress-bar" style={{ width: `${progress}%` }} />
        </div>
        <span className="ir-process-count">{currentIndex + 1} / {items.length}</span>
      </div>

      {/* Current Item */}
      <div className="ir-process-item" onClick={closeAllDropdowns} role="presentation">
        <div className="ir-process-item-header">
          <IrBadge variant="neutral">{INBOX_TYPE_LABELS[Number(currentItem.type)] ?? currentItem.type}</IrBadge>
          {currentItem.sourcePath && (
            <span className="ir-text-muted">via {currentItem.sourcePath}</span>
          )}
        </div>
        <IrInlineText
          ref={titleRef}
          value={actionForm.title}
          size="title"
          placeholder="Enter title..."
          keyboardHint="Alt+H"
          onChange={(value) => {
            // Sync title to all destination forms
            setActionForm((f) => ({ ...f, title: value }))
            setProjectForm((f) => ({ ...f, title: value }))
            setReferenceForm((f) => ({ ...f, title: value }))
            setSomedayForm((f) => ({ ...f, title: value }))
          }}
        />

        <AttachmentList
          attachments={attachments}
          label="Attachments"
          inboxItemId={currentItem.id}
          showEmpty={false}
        />
      </div>

      {/* Destination Selection */}
      <div className="ir-process-panel">
        <div className="ir-process-section">
          <div className="ir-process-section-label">ACTIONABLE</div>
          <div className="ir-process-destinations">
            <DestinationButton
              selected={destination === ProcessingDestination.Action}
              onClick={() => setDestination(ProcessingDestination.Action)}
              shortcut="Alt+1"
              label="Action"
            />
            <DestinationButton
              selected={destination === ProcessingDestination.Project}
              onClick={() => setDestination(ProcessingDestination.Project)}
              shortcut="Alt+2"
              label="Project"
            />
            <DestinationButton
              selected={destination === ProcessingDestination.Delegate}
              onClick={() => setDestination(ProcessingDestination.Delegate)}
              shortcut="Alt+3"
              label="Delegate"
            />
          </div>
        </div>

        <div className="ir-process-section">
          <div className="ir-process-section-label">NOT ACTIONABLE</div>
          <div className="ir-process-destinations">
            <DestinationButton
              selected={destination === ProcessingDestination.Reference}
              onClick={() => setDestination(ProcessingDestination.Reference)}
              shortcut="Alt+4"
              label="Reference"
            />
            <DestinationButton
              selected={destination === ProcessingDestination.SomedayMaybe}
              onClick={() => setDestination(ProcessingDestination.SomedayMaybe)}
              shortcut="Alt+5"
              label="Someday"
            />
            <DestinationButton
              selected={destination === ProcessingDestination.Trash}
              onClick={() => setDestination(ProcessingDestination.Trash)}
              shortcut="Alt+6"
              label="Trash"
              danger
            />
          </div>
        </div>

        {/* Action Details */}
        {(destination === ProcessingDestination.Action || destination === ProcessingDestination.Delegate) && (
          <div className="ir-process-section">
            <div className="ir-process-section-label">ACTION DETAILS</div>
            {/* Description (full width, editable) */}
            <div className="ir-process-field ir-process-field-full" style={{ marginBottom: '1rem' }}>
              <label className="ir-filter-label">
                Description <span className="ir-kbd-sm">Alt+D</span>
              </label>
              {isEditingDescription ? (
                <textarea
                  ref={descriptionRef}
                  className="ir-input ir-input-sm"
                  rows={3}
                  placeholder="Add notes or details... (Esc to close)"
                  value={actionForm.description}
                  onChange={(e) => setActionForm((f) => ({ ...f, description: e.target.value }))}
                  onKeyDown={(e) => {
                    if (e.key === 'Escape') {
                      setIsEditingDescription(false)
                    }
                  }}
                  onBlur={() => setIsEditingDescription(false)}
                />
              ) : (
                <button
                  type="button"
                  className="ir-process-field-value"
                  onClick={() => {
                    setIsEditingDescription(true)
                    setTimeout(() => descriptionRef.current?.focus(), 0)
                  }}
                >
                  {actionForm.description ? (
                    <span className="ir-text-truncate">{actionForm.description}</span>
                  ) : (
                    <span className="ir-text-muted">Add description...</span>
                  )}
                </button>
              )}
            </div>

            <div className="ir-process-fields">
              <div className="ir-process-field">
                <label className="ir-filter-label">
                  Context <span className="ir-kbd-sm">Alt+C</span>
                </label>
                <IrRichSelect
                  ref={contextRef}
                  options={contextOptions}
                  value={actionForm.contextId ?? null}
                  onChange={(value) => setActionForm((f) => ({ ...f, contextId: value ?? undefined }))}
                  placeholder="Select..."
                  nullOptionText="(No context)"
                />
              </div>

              <div className="ir-process-field">
                <label className="ir-filter-label">
                  Project <span className="ir-kbd-sm">Alt+P</span>
                </label>
                <IrRichSelect
                  ref={projectRef}
                  options={projectOptions}
                  value={actionForm.projectId ?? null}
                  onChange={(value) => setActionForm((f) => ({ ...f, projectId: value ?? undefined }))}
                  placeholder="Select..."
                  nullOptionText="(No project)"
                />
              </div>

              <div className="ir-process-field">
                <label className="ir-filter-label">
                  Time <span className="ir-kbd-sm">Alt+T</span>
                </label>
                <IrRichSelect
                  ref={timeRef}
                  options={TIME_OPTIONS}
                  value={actionForm.estimatedMinutes ?? null}
                  onChange={(value) => setActionForm((f) => ({ ...f, estimatedMinutes: value ?? undefined }))}
                  placeholder="Select..."
                  nullOptionText="(No estimate)"
                />
              </div>

              <div className="ir-process-field">
                <label className="ir-filter-label">
                  Priority <span className="ir-kbd-sm">Alt+I</span>
                </label>
                <IrRichSelect
                  ref={priorityRef}
                  options={PRIORITY_OPTIONS}
                  value={actionForm.priority}
                  onChange={(value) => setActionForm((f) => ({ ...f, priority: value ?? Priority.Normal }))}
                  placeholder="Select..."
                  allowNull={false}
                />
              </div>

              <div className="ir-process-field">
                <label className="ir-filter-label">
                  Energy <span className="ir-kbd-sm">Alt+E</span>
                </label>
                <IrRichSelect
                  ref={energyRef}
                  options={ENERGY_OPTIONS}
                  value={actionForm.energyLevel ?? null}
                  onChange={(value) => setActionForm((f) => ({ ...f, energyLevel: value ?? undefined }))}
                  placeholder="Select..."
                  nullOptionText="(No preference)"
                />
              </div>

              <div className="ir-process-field">
                <label className="ir-filter-label">
                  Due <span className="ir-kbd-sm">Alt+U</span>
                </label>
                <IrDatePicker
                  ref={dueDateRef}
                  value={actionForm.dueDate}
                  onChange={(date) => setActionForm((f) => ({ ...f, dueDate: date }))}
                />
              </div>

              <div className="ir-process-field">
                <label className="ir-filter-label">
                  Start <span className="ir-kbd-sm">Alt+S</span>
                </label>
                <IrDatePicker
                  ref={startDateRef}
                  value={actionForm.startDate}
                  onChange={(date) => setActionForm((f) => ({ ...f, startDate: date }))}
                />
              </div>

              <div className="ir-process-field">
                <label className="ir-filter-label">
                  Deadline <span className="ir-kbd-sm">Alt+L</span>
                </label>
                <IrDatePicker
                  ref={deadlineRef}
                  value={actionForm.deadline}
                  onChange={(date) => setActionForm((f) => ({ ...f, deadline: date }))}
                  presets={[
                    DatePresets.weeksFromNow(1),
                    DatePresets.monthsFromNow(1),
                    DatePresets.monthsFromNow(3),
                    DatePresets.monthsFromNow(6),
                  ]}
                />
              </div>

              <div className="ir-process-field">
                <label className="ir-filter-label">
                  Repeat <span className="ir-kbd-sm">Alt+R</span>
                </label>
                {repeatEnabled ? (
                  <div className="ir-recurrence-expanded">
                    <div className="ir-recurrence-input-row">
                      <IrInput
                        ref={repeatInputRef}
                        value={repeatInput}
                        onChange={(value) => {
                          setRepeatInput(value)
                          const parsed = parseRecurrence(value)
                          setRepeatPattern(parsed)
                        }}
                        placeholder='e.g., "every week", "daily"'
                      />
                      <button
                        type="button"
                        className="ir-recurrence-cancel"
                        onClick={() => {
                          setRepeatEnabled(false)
                          setRepeatInput('')
                          setRepeatPattern(null)
                        }}
                        aria-label="Cancel"
                      >
                        ×
                      </button>
                    </div>
                    {repeatPattern && (
                      <span className="ir-recurrence-badge">
                        {formatRecurrence(repeatPattern)}
                      </span>
                    )}
                    {repeatInput && !repeatPattern && (
                      <span className="ir-recurrence-badge ir-recurrence-badge-warning">
                        Pattern not recognized
                      </span>
                    )}
                  </div>
                ) : (
                  <button
                    type="button"
                    className="ir-recurrence-trigger"
                    onClick={() => setRepeatEnabled(true)}
                  >
                    <span className="ir-text-muted">None</span>
                  </button>
                )}
              </div>
            </div>
          </div>
        )}

        {/* Project Details */}
        {destination === ProcessingDestination.Project && (
          <div className="ir-process-section">
            <div className="ir-process-section-label">PROJECT DETAILS</div>
            <div className="ir-process-fields">
              <div className="ir-process-field ir-process-field-full">
                <label className="ir-filter-label">Title</label>
                <IrInput
                  value={projectForm.title}
                  onChange={(value) => setProjectForm((f) => ({ ...f, title: value }))}
                  placeholder="Project title..."
                />
              </div>

              <div className="ir-process-field ir-process-field-full">
                <label className="ir-filter-label">
                  Desired Outcome <span className="ir-kbd-sm">Alt+W</span>
                </label>
                <IrInput
                  ref={desiredOutcomeRef}
                  value={projectForm.desiredOutcome}
                  onChange={(value) => setProjectForm((f) => ({ ...f, desiredOutcome: value }))}
                  placeholder="What does done look like?"
                />
              </div>

              <div className="ir-process-field ir-process-field-full">
                <label className="ir-filter-label">
                  First Next Action <span className="ir-kbd-sm">Alt+F</span>
                </label>
                <IrInput
                  ref={initialActionRef}
                  value={projectForm.initialActionTitle}
                  onChange={(value) => setProjectForm((f) => ({ ...f, initialActionTitle: value }))}
                  placeholder="What's the very first physical action?"
                />
              </div>

              <div className="ir-process-field">
                <label className="ir-filter-label">
                  Deadline <span className="ir-kbd-sm">Alt+L</span>
                </label>
                <IrDatePicker
                  ref={projectDeadlineRef}
                  value={projectForm.deadline}
                  onChange={(date) => setProjectForm((f) => ({ ...f, deadline: date }))}
                  presets={[
                    DatePresets.weeksFromNow(1),
                    DatePresets.monthsFromNow(1),
                    DatePresets.monthsFromNow(3),
                    DatePresets.monthsFromNow(6),
                  ]}
                />
              </div>
            </div>
          </div>
        )}

        {/* Reference Details */}
        {destination === ProcessingDestination.Reference && (
          <div className="ir-process-section">
            <div className="ir-process-section-label">REFERENCE DETAILS</div>
            {/* Description (full width, editable) */}
            <div className="ir-process-field ir-process-field-full" style={{ marginBottom: '1rem' }}>
              <label className="ir-filter-label">
                Description <span className="ir-kbd-sm">Alt+D</span>
              </label>
              <textarea
                className="ir-input ir-input-sm"
                rows={3}
                placeholder="Add notes or details..."
                value={referenceForm.description}
                onChange={(e) => setReferenceForm((f) => ({ ...f, description: e.target.value }))}
              />
            </div>

            <div className="ir-process-fields ir-process-fields-wide">
              <div className="ir-process-field ir-process-field-full">
                <label className="ir-filter-label">
                  File Path / URL <span className="ir-kbd-sm">Alt+R</span>
                </label>
                <IrInput
                  ref={filePathRef}
                  value={referenceForm.filePath}
                  onChange={(value) => setReferenceForm((f) => ({ ...f, filePath: value }))}
                  placeholder="Path to file or URL..."
                />
              </div>

              <div className="ir-process-field ir-process-field-full">
                <label className="ir-filter-label">
                  Tags <span className="ir-kbd-sm">Alt+G</span>
                </label>
                <IrInput
                  ref={tagsRef}
                  value={referenceForm.tags.join(', ')}
                  onChange={(value) => setReferenceForm((f) => ({
                    ...f,
                    tags: value ? value.split(',').map(t => t.trim()).filter(Boolean) : []
                  }))}
                  placeholder="Add tags (comma-separated)..."
                />
              </div>
            </div>
          </div>
        )}

        {/* Footer */}
        <div className="ir-process-footer">
          <div className="ir-process-footer-left">
            {destination === ProcessingDestination.Action && (
              <IrCheckbox
                checked={actionForm.isNextAction}
                onChange={(checked) => setActionForm((f) => ({ ...f, isNextAction: checked }))}
                label={<>Next Action <span className="ir-kbd-sm">Alt+N</span></>}
              />
            )}
          </div>
          <div className="ir-process-footer-right">
            <IrButton
              variant="success"
              onClick={handleConfirm}
              disabled={!destination || processing}
            >
              {processing ? 'Processing...' : (
                <>
                  <span className="ir-kbd">Alt+Enter</span> Confirm
                </>
              )}
            </IrButton>
          </div>
        </div>
      </div>

      {error && (
        <IrAlert variant="danger" style={{ marginTop: '1rem' }}>{error}</IrAlert>
      )}

      {/* Help Modal */}
      <IrModal title="Keyboard Shortcuts" show={showHelp} onClose={() => setShowHelp(false)} size="large">
        <div className="ir-help-intro">
          <p>All commands use <span className="ir-kbd">Alt</span> + key. Plain typing goes to focused inputs.</p>
        </div>
        <div className="ir-help-grid">
          <div className="ir-help-section">
            <h4>Destinations</h4>
            <div className="ir-help-row"><span className="ir-kbd">Alt+1</span> Action</div>
            <div className="ir-help-row"><span className="ir-kbd">Alt+2</span> Project</div>
            <div className="ir-help-row"><span className="ir-kbd">Alt+3</span> Delegate</div>
            <div className="ir-help-row"><span className="ir-kbd">Alt+4</span> Reference</div>
            <div className="ir-help-row"><span className="ir-kbd">Alt+5</span> Someday/Maybe</div>
            <div className="ir-help-row"><span className="ir-kbd">Alt+6</span> Trash</div>
          </div>
          <div className="ir-help-section">
            <h4>Fields</h4>
            <div className="ir-help-row"><span className="ir-kbd">Alt+H</span> Headline (title)</div>
            <div className="ir-help-row"><span className="ir-kbd">Alt+D</span> Description</div>
            <div className="ir-help-row"><span className="ir-kbd">Alt+C</span> Context</div>
            <div className="ir-help-row"><span className="ir-kbd">Alt+P</span> Project</div>
            <div className="ir-help-row"><span className="ir-kbd">Alt+T</span> Time</div>
            <div className="ir-help-row"><span className="ir-kbd">Alt+E</span> Energy</div>
            <div className="ir-help-row"><span className="ir-kbd">Alt+N</span> Next Action</div>
            <div className="ir-help-row"><span className="ir-kbd">Alt+I</span> Priority</div>
            <div className="ir-help-row"><span className="ir-kbd">Alt+U</span> Due date</div>
            <div className="ir-help-row"><span className="ir-kbd">Alt+S</span> Start date</div>
            <div className="ir-help-row"><span className="ir-kbd">Alt+L</span> Deadline</div>
            <div className="ir-help-row"><span className="ir-kbd">Alt+R</span> Repeat / File Path</div>
            <div className="ir-help-row"><span className="ir-kbd">Alt+G</span> Tags</div>
            <div className="ir-help-row"><span className="ir-kbd">Alt+W</span> Desired Outcome</div>
            <div className="ir-help-row"><span className="ir-kbd">Alt+F</span> First Action</div>
          </div>
          <div className="ir-help-section">
            <h4>Actions</h4>
            <div className="ir-help-row"><span className="ir-kbd">Alt+Enter</span> Confirm</div>
            <div className="ir-help-row"><span className="ir-kbd">Esc</span> Close / Cancel</div>
            <div className="ir-help-row"><span className="ir-kbd">?</span> Toggle help</div>
          </div>
          <div className="ir-help-section">
            <h4>In Dropdowns</h4>
            <div className="ir-help-row"><span className="ir-kbd">↑↓</span> Navigate</div>
            <div className="ir-help-row"><span className="ir-kbd">Enter</span> Select</div>
            <div className="ir-help-row"><span className="ir-kbd">Type</span> Filter options</div>
          </div>
        </div>
      </IrModal>
    </IrPageWrapper>
  )
}

interface DestinationButtonProps {
  selected: boolean
  onClick: () => void
  shortcut: string
  label: string
  danger?: boolean
}

function DestinationButton({ selected, onClick, shortcut, label, danger }: DestinationButtonProps) {
  return (
    <button
      className={`ir-process-dest ${selected ? 'selected' : ''} ${danger ? 'ir-process-dest-danger' : ''}`}
      onClick={onClick}
    >
      <span className="ir-kbd-sm">{shortcut}</span>
      <span className="ir-process-dest-label">{label}</span>
      {selected && <span className="ir-process-check">✓</span>}
    </button>
  )
}

export default ProcessPage
