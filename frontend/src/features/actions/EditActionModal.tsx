import { useState, useEffect, useMemo, useRef, useCallback } from 'react'
import {
  IrModal,
  IrFormGroup,
  IrInput,
  IrTextarea,
  IrRichSelect,
  IrSelect,
  IrCheckbox,
  IrButton,
  IrDatePicker,
} from '@/components/ir'
import type { IrDatePickerHandle } from '@/components/ir/IrDatePicker'
import type { IrRichSelectOption, IrRichSelectHandle } from '@/components/ir/IrRichSelect'
import { AttachmentList, useActionAttachments } from '@/features/attachments'
import { useContexts } from '@/features/contexts'
import { useActiveProjects } from '@/features/projects'
import {
  useCreateRecurrencePattern,
  useActionRecurrencePattern,
  useUpdateRecurrencePattern,
  useMakeActionRecurring,
  useRemoveActionRecurrence,
  RecurrenceField,
  formatRecurrence,
  type RecurrenceFieldHandle,
  type ParsedRecurrence,
} from '@/features/recurrence'
import { Priority, EnergyLevel, ActionItemStatus } from '@/types'
import type { ActionItem, CreateActionItem, UpdateActionItem, CreateRecurrencePattern } from '@/types'
import { useAction, useCreateAction, useUpdateAction } from './useActions'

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

interface EditActionModalProps {
  show: boolean
  onClose: () => void
  actionId: string | null
  /** Pre-loaded action data from parent - avoids redundant fetch */
  initialAction?: ActionItem | null
  defaultIsNextAction?: boolean
  defaultProjectId?: string
  defaultContextId?: string
}

export function EditActionModal({
  show,
  onClose,
  actionId,
  initialAction,
  defaultIsNextAction = false,
  defaultProjectId,
  defaultContextId,
}: EditActionModalProps) {
  const isCreate = actionId === null
  // Only fetch if no pre-loaded data provided
  const { action: fetchedAction } = useAction(initialAction ? '' : (actionId ?? ''))
  const action = initialAction ?? fetchedAction
  const { attachments } = useActionAttachments(isCreate ? undefined : actionId!)
  const { contexts } = useContexts(true)
  const { projects } = useActiveProjects()
  const createAction = useCreateAction()
  const updateAction = useUpdateAction()
  const createRecurrence = useCreateRecurrencePattern()
  const updateRecurrence = useUpdateRecurrencePattern()
  const makeRecurring = useMakeActionRecurring()
  const removeRecurrence = useRemoveActionRecurrence()
  const { pattern: existingPattern } = useActionRecurrencePattern(actionId ?? '')

  // Convert contexts and projects to rich select options
  // Include current selection from action data so it displays immediately
  // eslint-disable-next-line react-hooks/preserve-manual-memoization -- intentional partial deps
  const contextOptions = useMemo<IrRichSelectOption<string>[]>(() => {
    const options = contexts.map((ctx) => ({ value: ctx.id, label: `@${ctx.name}` }))
    // Add current selection if not in list yet (while full list loads)
    if (action?.contextId && action.contextName && !options.some(o => o.value === action.contextId)) {
      options.unshift({ value: action.contextId, label: `@${action.contextName}` })
    }
    return options
  }, [contexts, action?.contextId, action?.contextName])

  // eslint-disable-next-line react-hooks/preserve-manual-memoization -- intentional partial deps
  const projectOptions = useMemo<IrRichSelectOption<string>[]>(() => {
    const options = projects.map((proj) => ({ value: proj.id, label: proj.title }))
    // Add current selection if not in list yet (while full list loads)
    if (action?.projectId && action.projectTitle && !options.some(o => o.value === action.projectId)) {
      options.unshift({ value: action.projectId, label: action.projectTitle })
    }
    return options
  }, [projects, action?.projectId, action?.projectTitle])

  const [form, setForm] = useState({
    title: '',
    description: '',
    contextId: defaultContextId,
    projectId: defaultProjectId,
    priority: Priority.Normal,
    energyLevel: undefined as EnergyLevel | undefined,
    estimatedMinutes: undefined as number | undefined,
    isNextAction: defaultIsNextAction,
    startDate: null as Date | null,
    dueDate: null as Date | null,
    deadline: null as Date | null,
    status: ActionItemStatus.Active,
  })

  // Track which actionId we've initialized the form for to avoid resetting on reactive query updates
  const formInitializedFor = useRef<string | null>(null)

  // Refs for keyboard shortcut control
  const titleRef = useRef<HTMLInputElement>(null)
  const descriptionRef = useRef<HTMLTextAreaElement>(null)
  const contextRef = useRef<IrRichSelectHandle>(null)
  const priorityRef = useRef<IrRichSelectHandle>(null)
  const energyRef = useRef<IrRichSelectHandle>(null)
  const timeRef = useRef<IrRichSelectHandle>(null)
  const startDateRef = useRef<IrDatePickerHandle>(null)
  const dueDateRef = useRef<IrDatePickerHandle>(null)
  const deadlineRef = useRef<IrDatePickerHandle>(null)

  // Help modal state
  const [showHelp, setShowHelp] = useState(false)

  // Recurrence state
  const [repeatEnabled, setRepeatEnabled] = useState(false)
  const [repeatInput, setRepeatInput] = useState('')
  const [repeatPattern, setRepeatPattern] = useState<ParsedRecurrence | null>(null)
  const repeatFieldRef = useRef<RecurrenceFieldHandle>(null)
  const recurrenceInitialized = useRef(false)

  // Reset initialization tracking and recurrence when modal closes
  useEffect(() => {
    if (!show) {
      formInitializedFor.current = null
      recurrenceInitialized.current = false
      // Reset state when modal closes - legitimate cleanup pattern
      // eslint-disable-next-line react-hooks/set-state-in-effect
      setRepeatEnabled(false)
      // eslint-disable-next-line react-hooks/set-state-in-effect
      setRepeatInput('')
      // eslint-disable-next-line react-hooks/set-state-in-effect
      setRepeatPattern(null)
    }
  }, [show])

  // Initialize recurrence state from existing pattern (edit mode)
  useEffect(() => {
    if (!show || recurrenceInitialized.current) return
    if (existingPattern) {
      recurrenceInitialized.current = true
      // Initialize form state from existing data - legitimate sync pattern
      // eslint-disable-next-line react-hooks/set-state-in-effect
      setRepeatEnabled(true)
      const parsed: ParsedRecurrence = {
        type: existingPattern.type,
        frequency: existingPattern.frequency ?? undefined,
        fixedInterval: existingPattern.fixedInterval,
        daysOfWeek: existingPattern.daysOfWeek ?? undefined,
        dayOfMonth: existingPattern.dayOfMonth ?? undefined,
        weekOfMonth: existingPattern.weekOfMonth ?? undefined,
        monthOfYear: existingPattern.monthOfYear ?? undefined,
        intervalValue: existingPattern.intervalValue ?? undefined,
        intervalUnit: existingPattern.intervalUnit ?? undefined,
      }
      // eslint-disable-next-line react-hooks/set-state-in-effect
      setRepeatInput(formatRecurrence(parsed))
      // eslint-disable-next-line react-hooks/set-state-in-effect
      setRepeatPattern(parsed)
    }
  }, [show, existingPattern])

  // Populate form only once when action data loads (not on every reactive update)
  /* eslint-disable react-hooks/set-state-in-effect */
  useEffect(() => {
    if (!show) return

    const targetId = isCreate ? 'create' : actionId

    // Skip if we've already initialized for this actionId
    if (formInitializedFor.current === targetId) return

    if (!isCreate && action) {
      setForm({
        title: action.title,
        description: action.description ?? '',
        contextId: action.contextId ?? undefined,
        projectId: action.projectId ?? undefined,
        priority: action.priority,
        energyLevel: action.energyLevel ?? undefined,
        estimatedMinutes: action.estimatedMinutes ?? undefined,
        isNextAction: action.isNextAction,
        startDate: action.startDate ? new Date(action.startDate) : null,
        dueDate: action.dueDate ? new Date(action.dueDate) : null,
        deadline: action.deadline ? new Date(action.deadline) : null,
        status: action.status,
      })
      formInitializedFor.current = targetId
    } else if (isCreate) {
      setForm({
        title: '',
        description: '',
        contextId: defaultContextId,
        projectId: defaultProjectId,
        priority: Priority.Normal,
        energyLevel: undefined,
        estimatedMinutes: undefined,
        isNextAction: defaultIsNextAction,
        startDate: null,
        dueDate: null,
        deadline: null,
        status: ActionItemStatus.Active,
      })
      formInitializedFor.current = targetId
    }
  }, [show, action, isCreate, actionId, defaultIsNextAction, defaultProjectId, defaultContextId])
  /* eslint-enable react-hooks/set-state-in-effect */

  // Close all open dropdowns before opening a new one
  const closeAllDropdowns = useCallback(() => {
    contextRef.current?.close()
    priorityRef.current?.close()
    energyRef.current?.close()
    timeRef.current?.close()
    startDateRef.current?.close()
    dueDateRef.current?.close()
    deadlineRef.current?.close()
  }, [])

  const handleSubmit = useCallback(async () => {
    if (!form.title.trim()) return

    // Format date as local YYYY-MM-DD to avoid UTC timezone shifts
    // The backend expects date-only strings for startDate, dueDate, deadline
    const formatLocalDate = (date: Date | null): string | undefined => {
      if (!date) return undefined
      const year = date.getFullYear()
      const month = String(date.getMonth() + 1).padStart(2, '0')
      const day = String(date.getDate()).padStart(2, '0')
      return `${year}-${month}-${day}`
    }

    if (isCreate) {
      // If recurrence is enabled, create recurrence pattern (which creates the first action instance)
      // Otherwise, just create a standalone action
      if (repeatEnabled && repeatPattern) {
        const recurrenceDto: CreateRecurrencePattern = {
          type: repeatPattern.type,
          frequency: repeatPattern.frequency,
          fixedInterval: repeatPattern.fixedInterval ?? 1,
          daysOfWeek: repeatPattern.daysOfWeek,
          dayOfMonth: repeatPattern.dayOfMonth,
          weekOfMonth: repeatPattern.weekOfMonth,
          monthOfYear: repeatPattern.monthOfYear,
          intervalValue: repeatPattern.intervalValue,
          intervalUnit: repeatPattern.intervalUnit,
          templateTitle: form.title,
          templateDescription: form.description || undefined,
          templateContextId: form.contextId,
          templateProjectId: form.projectId,
          templatePriority: form.priority,
          templateEnergyLevel: form.energyLevel,
          templateEstimatedMinutes: form.estimatedMinutes,
          templateIsNextAction: form.isNextAction,
          firstOccurrenceDate: formatLocalDate(form.startDate),
        }
        await createRecurrence.mutateAsync(recurrenceDto)
      } else {
        const dto: CreateActionItem = {
          title: form.title,
          description: form.description || undefined,
          contextId: form.contextId,
          projectId: form.projectId,
          priority: form.priority,
          energyLevel: form.energyLevel,
          estimatedMinutes: form.estimatedMinutes,
          isNextAction: form.isNextAction,
          startDate: formatLocalDate(form.startDate),
          dueDate: formatLocalDate(form.dueDate),
          deadline: formatLocalDate(form.deadline),
        }
        await createAction.mutateAsync(dto)
      }
    } else {
      // Update the action
      const dto: UpdateActionItem = {
        id: actionId!,
        title: form.title,
        description: form.description || undefined,
        contextId: form.contextId,
        projectId: form.projectId,
        priority: form.priority,
        energyLevel: form.energyLevel,
        estimatedMinutes: form.estimatedMinutes,
        isNextAction: form.isNextAction,
        startDate: formatLocalDate(form.startDate),
        dueDate: formatLocalDate(form.dueDate),
        deadline: formatLocalDate(form.deadline),
        status: form.status,
      }
      await updateAction.mutateAsync(dto)

      // Handle recurrence changes
      const hadRecurrence = !!existingPattern
      const wantsRecurrence = repeatEnabled && repeatPattern

      if (hadRecurrence && wantsRecurrence) {
        // Update existing pattern
        await updateRecurrence.mutateAsync(existingPattern.id, {
          type: repeatPattern.type,
          frequency: repeatPattern.frequency,
          fixedInterval: repeatPattern.fixedInterval ?? 1,
          daysOfWeek: repeatPattern.daysOfWeek,
          dayOfMonth: repeatPattern.dayOfMonth,
          weekOfMonth: repeatPattern.weekOfMonth,
          monthOfYear: repeatPattern.monthOfYear,
          intervalValue: repeatPattern.intervalValue,
          intervalUnit: repeatPattern.intervalUnit,
          templateTitle: form.title,
          templateDescription: form.description || undefined,
          templateContextId: form.contextId,
          templateProjectId: form.projectId,
          templatePriority: form.priority,
          templateEnergyLevel: form.energyLevel,
          templateEstimatedMinutes: form.estimatedMinutes,
          templateIsNextAction: form.isNextAction,
        })
      } else if (hadRecurrence && !wantsRecurrence) {
        // Remove recurrence from action
        await removeRecurrence.mutateAsync(actionId!, existingPattern.id)
      } else if (!hadRecurrence && wantsRecurrence) {
        // Make action recurring
        await makeRecurring.mutateAsync(actionId!, {
          type: repeatPattern.type,
          frequency: repeatPattern.frequency,
          fixedInterval: repeatPattern.fixedInterval ?? 1,
          daysOfWeek: repeatPattern.daysOfWeek,
          dayOfMonth: repeatPattern.dayOfMonth,
          weekOfMonth: repeatPattern.weekOfMonth,
          monthOfYear: repeatPattern.monthOfYear,
          intervalValue: repeatPattern.intervalValue,
          intervalUnit: repeatPattern.intervalUnit,
          templateTitle: form.title,
          templateDescription: form.description || undefined,
          templateContextId: form.contextId,
          templateProjectId: form.projectId,
          templatePriority: form.priority,
          templateEnergyLevel: form.energyLevel,
          templateEstimatedMinutes: form.estimatedMinutes,
          templateIsNextAction: form.isNextAction,
        })
      }
      // else: no recurrence before, no recurrence after - nothing to do
    }
    onClose()
  }, [form, isCreate, actionId, createAction, updateAction, createRecurrence, updateRecurrence, makeRecurring, removeRecurrence, existingPattern, repeatEnabled, repeatPattern, onClose])

  // Keyboard shortcut handler
  useEffect(() => {
    if (!show) return

    const handleKeyDown = (e: KeyboardEvent) => {
      // Don't handle shortcuts when help modal is open (except Escape and ?)
      if (showHelp && e.key !== 'Escape' && e.key !== '?') return

      // ? toggles help (without modifier)
      if (e.key === '?' && !e.altKey && !e.ctrlKey && !e.metaKey) {
        e.preventDefault()
        setShowHelp((prev) => !prev)
        return
      }

      // Escape closes help or modal
      if (e.key === 'Escape') {
        if (showHelp) {
          e.preventDefault()
          setShowHelp(false)
        } else {
          onClose()
        }
        return
      }

      // Alt+Enter saves
      if (e.key === 'Enter' && e.altKey) {
        e.preventDefault()
        if (form.title.trim()) {
          void handleSubmit()
        }
        return
      }

      // All field shortcuts use Alt modifier
      if (!e.altKey) return

      const key = e.key.toLowerCase()

      switch (key) {
        case 'h': // Headline (title)
          e.preventDefault()
          closeAllDropdowns()
          titleRef.current?.focus()
          break
        case 'd': // Description
          e.preventDefault()
          closeAllDropdowns()
          descriptionRef.current?.focus()
          break
        case 'c': // Context
          e.preventDefault()
          closeAllDropdowns()
          contextRef.current?.toggle()
          break
        case 'i': // prIority
          e.preventDefault()
          closeAllDropdowns()
          priorityRef.current?.toggle()
          break
        case 'e': // Energy
          e.preventDefault()
          closeAllDropdowns()
          energyRef.current?.toggle()
          break
        case 't': // Time
          e.preventDefault()
          closeAllDropdowns()
          timeRef.current?.toggle()
          break
        case 's': // Start date
          e.preventDefault()
          closeAllDropdowns()
          startDateRef.current?.toggle()
          break
        case 'u': // dUe date
          e.preventDefault()
          closeAllDropdowns()
          dueDateRef.current?.toggle()
          break
        case 'l': // deadLine
          e.preventDefault()
          closeAllDropdowns()
          deadlineRef.current?.toggle()
          break
        case 'n': // Next Action toggle
          e.preventDefault()
          setForm((f) => ({ ...f, isNextAction: !f.isNextAction }))
          break
        case 'r': // Repeat
          e.preventDefault()
          closeAllDropdowns()
          if (!repeatEnabled) {
            setRepeatEnabled(true)
          }
          setTimeout(() => repeatFieldRef.current?.focus(), 0)
          break
      }
    }

    document.addEventListener('keydown', handleKeyDown)
    return () => document.removeEventListener('keydown', handleKeyDown)
  }, [show, showHelp, form.title, onClose, closeAllDropdowns, handleSubmit, repeatEnabled])

  const isPending = createAction.isPending || updateAction.isPending || createRecurrence.isPending || updateRecurrence.isPending || makeRecurring.isPending || removeRecurrence.isPending

  return (
    <>
    <IrModal
      title={isCreate ? 'Create Action' : 'Edit Action'}
      show={show}
      onClose={onClose}
      size="large"
    >
      <IrFormGroup label="Title" required>
          <IrInput
            ref={titleRef}
            value={form.title}
            onChange={(value) => setForm((f) => ({ ...f, title: value }))}
            placeholder="What needs to be done?"
            autoFocus
          />
        </IrFormGroup>

        <IrFormGroup label="Description">
          <IrTextarea
            ref={descriptionRef}
            value={form.description}
            onChange={(value) => setForm((f) => ({ ...f, description: value }))}
            rows={3}
            placeholder="Additional details..."
          />
        </IrFormGroup>

        <div className="ir-filters" style={{ marginBottom: '1.25rem' }}>
          <div className="ir-filter-group">
            <label className="ir-filter-label">
              Context <span className="ir-kbd-sm">Alt+C</span>
            </label>
            <IrRichSelect
              ref={contextRef}
              options={contextOptions}
              value={form.contextId ?? null}
              onChange={(value) => setForm((f) => ({ ...f, contextId: value ?? undefined }))}
              placeholder="Select..."
              nullOptionText="(No context)"
            />
          </div>

          <div className="ir-filter-group">
            <label className="ir-filter-label">
              Priority <span className="ir-kbd-sm">Alt+I</span>
            </label>
            <IrRichSelect
              ref={priorityRef}
              options={PRIORITY_OPTIONS}
              value={form.priority}
              onChange={(value) => setForm((f) => ({ ...f, priority: value ?? Priority.Normal }))}
              placeholder="Select..."
              allowNull={false}
            />
          </div>
        </div>

        <div className="ir-filters" style={{ marginBottom: '1.25rem' }}>
          <div className="ir-filter-group">
            <label className="ir-filter-label">Project</label>
            <IrRichSelect
              options={projectOptions}
              value={form.projectId ?? null}
              onChange={(value) => setForm((f) => ({ ...f, projectId: value ?? undefined }))}
              placeholder="Select..."
              nullOptionText="(No project)"
            />
          </div>

          <div className="ir-filter-group">
            <label className="ir-filter-label">
              Energy <span className="ir-kbd-sm">Alt+E</span>
            </label>
            <IrRichSelect
              ref={energyRef}
              options={ENERGY_OPTIONS}
              value={form.energyLevel ?? null}
              onChange={(value) => setForm((f) => ({ ...f, energyLevel: value ?? undefined }))}
              placeholder="Select..."
              nullOptionText="(No preference)"
            />
          </div>
        </div>

        <div className="ir-filters" style={{ marginBottom: '1.25rem' }}>
          <div className="ir-filter-group">
            <label className="ir-filter-label">
              Time <span className="ir-kbd-sm">Alt+T</span>
            </label>
            <IrRichSelect
              ref={timeRef}
              options={TIME_OPTIONS}
              value={form.estimatedMinutes ?? null}
              onChange={(value) => setForm((f) => ({ ...f, estimatedMinutes: value ?? undefined }))}
              placeholder="Select..."
              nullOptionText="(No estimate)"
            />
          </div>

          {!isCreate && (
            <div className="ir-filter-group">
              <label className="ir-filter-label">Status</label>
              <IrSelect
                value={form.status.toString()}
                onChange={(value) => setForm((f) => ({ ...f, status: parseInt(value) as ActionItemStatus }))}
              >
                <option value={ActionItemStatus.Active}>Active</option>
                <option value={ActionItemStatus.Waiting}>Waiting</option>
                <option value={ActionItemStatus.Completed}>Completed</option>
                <option value={ActionItemStatus.Cancelled}>Cancelled</option>
              </IrSelect>
            </div>
          )}
        </div>

        <div className="ir-filters" style={{ marginBottom: '1.25rem' }}>
          <div className="ir-filter-group">
            <label className="ir-filter-label">
              Start <span className="ir-kbd-sm">Alt+S</span>
            </label>
            <IrDatePicker
              ref={startDateRef}
              value={form.startDate}
              onChange={(date) => setForm((f) => ({ ...f, startDate: date }))}
            />
          </div>

          <div className="ir-filter-group">
            <label className="ir-filter-label">
              Due <span className="ir-kbd-sm">Alt+U</span>
            </label>
            <IrDatePicker
              ref={dueDateRef}
              value={form.dueDate}
              onChange={(date) => setForm((f) => ({ ...f, dueDate: date }))}
            />
          </div>

          <div className="ir-filter-group">
            <label className="ir-filter-label">
              Deadline <span className="ir-kbd-sm">Alt+L</span>
            </label>
            <IrDatePicker
              ref={deadlineRef}
              value={form.deadline}
              onChange={(date) => setForm((f) => ({ ...f, deadline: date }))}
            />
          </div>
        </div>

        <IrCheckbox
          checked={form.isNextAction}
          onChange={(checked) => setForm((f) => ({ ...f, isNextAction: checked }))}
          label="Mark as Next Action"
        />

        {/* Recurrence */}
        <div style={{ marginTop: '1.25rem' }}>
          <RecurrenceField
            ref={repeatFieldRef}
            enabled={repeatEnabled}
            onEnabledChange={setRepeatEnabled}
            input={repeatInput}
            onInputChange={setRepeatInput}
            pattern={repeatPattern}
            onPatternChange={setRepeatPattern}
            shortcut="Alt+R"
          />
        </div>

        {!isCreate && (
          <div className="ir-section" style={{ marginTop: '1.5rem', paddingTop: '1.5rem', borderTop: '1px solid var(--ir-border)' }}>
            <AttachmentList
              attachments={attachments}
              label="Attachments"
              actionItemId={actionId!}
              showEmpty={false}
            />
          </div>
        )}

      <div slot="footer" style={{ display: 'flex', justifyContent: 'space-between', width: '100%', alignItems: 'center' }}>
        <span className="ir-text-muted" style={{ fontSize: '0.75rem' }}>
          <kbd className="ir-kbd">Alt</kbd>+<kbd className="ir-kbd">Enter</kbd> {isCreate ? 'create' : 'save'} &nbsp; <kbd className="ir-kbd">?</kbd> help
        </span>
        <div style={{ display: 'flex', gap: '0.5rem' }}>
          <IrButton variant="secondary" onClick={onClose}>
            Cancel
          </IrButton>
          <IrButton onClick={handleSubmit} disabled={!form.title.trim() || isPending}>
            {isPending ? 'Saving...' : isCreate ? 'Create' : 'Save'}
          </IrButton>
        </div>
      </div>
    </IrModal>

    {/* Help Modal */}
    <IrModal title="Keyboard Shortcuts" show={showHelp} onClose={() => setShowHelp(false)}>
      <div className="ir-help-intro">
        <p>All commands use <kbd className="ir-kbd">Alt</kbd> + key. Plain typing goes to focused inputs.</p>
      </div>
      <div className="ir-help-grid">
        <div className="ir-help-section">
          <h4>Fields</h4>
          <div className="ir-help-row"><kbd className="ir-kbd">Alt+H</kbd> Headline (title)</div>
          <div className="ir-help-row"><kbd className="ir-kbd">Alt+D</kbd> Description</div>
          <div className="ir-help-row"><kbd className="ir-kbd">Alt+C</kbd> Context</div>
          <div className="ir-help-row"><kbd className="ir-kbd">Alt+I</kbd> Priority</div>
          <div className="ir-help-row"><kbd className="ir-kbd">Alt+E</kbd> Energy</div>
          <div className="ir-help-row"><kbd className="ir-kbd">Alt+T</kbd> Time estimate</div>
          <div className="ir-help-row"><kbd className="ir-kbd">Alt+R</kbd> Repeat</div>
        </div>
        <div className="ir-help-section">
          <h4>Dates</h4>
          <div className="ir-help-row"><kbd className="ir-kbd">Alt+S</kbd> Start date</div>
          <div className="ir-help-row"><kbd className="ir-kbd">Alt+U</kbd> Due date</div>
          <div className="ir-help-row"><kbd className="ir-kbd">Alt+L</kbd> Deadline</div>
        </div>
        <div className="ir-help-section">
          <h4>Actions</h4>
          <div className="ir-help-row"><kbd className="ir-kbd">Alt+N</kbd> Toggle Next Action</div>
          <div className="ir-help-row"><kbd className="ir-kbd">Alt+Enter</kbd> Save</div>
          <div className="ir-help-row"><kbd className="ir-kbd">Esc</kbd> Close</div>
        </div>
      </div>
      <div slot="footer">
        <IrButton onClick={() => setShowHelp(false)}>Close</IrButton>
      </div>
    </IrModal>
  </>
  )
}

export default EditActionModal
