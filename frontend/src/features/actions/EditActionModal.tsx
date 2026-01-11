import { useState, useEffect, useMemo, useRef } from 'react'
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
import type { IrRichSelectOption } from '@/components/ir/IrRichSelect'
import { useAction, useCreateAction, useUpdateAction } from './useActions'
import { useContexts } from '@/features/contexts'
import { useActiveProjects } from '@/features/projects'
import { AttachmentList, useActionAttachments } from '@/features/attachments'
import { Priority, EnergyLevel, ActionItemStatus } from '@/types'
import type { ActionItemDto, CreateActionItemDto, UpdateActionItemDto } from '@/types'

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
  initialAction?: ActionItemDto | null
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
  const { attachments } = useActionAttachments(isCreate ? undefined : actionId ?? undefined)
  const { contexts } = useContexts(true)
  const { projects } = useActiveProjects()
  const createAction = useCreateAction()
  const updateAction = useUpdateAction()

  // Convert contexts and projects to rich select options
  // Include current selection from action data so it displays immediately
  const contextOptions = useMemo<IrRichSelectOption<string>[]>(() => {
    const options = contexts.map((ctx) => ({ value: ctx.id, label: `@${ctx.name}` }))
    // Add current selection if not in list yet (while full list loads)
    if (action?.contextId && action.contextName && !options.some(o => o.value === action.contextId)) {
      options.unshift({ value: action.contextId, label: `@${action.contextName}` })
    }
    return options
  }, [contexts, action?.contextId, action?.contextName])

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

  // Reset initialization tracking when modal closes
  useEffect(() => {
    if (!show) {
      formInitializedFor.current = null
    }
  }, [show])

  // Populate form only once when action data loads (not on every reactive update)
  useEffect(() => {
    if (!show) return

    const targetId = isCreate ? 'create' : actionId

    // Skip if we've already initialized for this actionId
    if (formInitializedFor.current === targetId) return

    if (!isCreate && action) {
      setForm({
        title: action.title,
        description: action.description ?? '',
        contextId: action.contextId,
        projectId: action.projectId,
        priority: action.priority,
        energyLevel: action.energyLevel,
        estimatedMinutes: action.estimatedMinutes,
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

  const handleSubmit = async () => {
    if (!form.title.trim()) return

    if (isCreate) {
      const dto: CreateActionItemDto = {
        title: form.title,
        description: form.description || undefined,
        contextId: form.contextId,
        projectId: form.projectId,
        priority: form.priority,
        energyLevel: form.energyLevel,
        estimatedMinutes: form.estimatedMinutes,
        isNextAction: form.isNextAction,
        startDate: form.startDate?.toISOString(),
        dueDate: form.dueDate?.toISOString(),
        deadline: form.deadline?.toISOString(),
      }
      await createAction.mutateAsync(dto)
    } else {
      const dto: UpdateActionItemDto = {
        id: actionId!,
        title: form.title,
        description: form.description || undefined,
        contextId: form.contextId,
        projectId: form.projectId,
        priority: form.priority,
        energyLevel: form.energyLevel,
        estimatedMinutes: form.estimatedMinutes,
        isNextAction: form.isNextAction,
        startDate: form.startDate?.toISOString(),
        dueDate: form.dueDate?.toISOString(),
        deadline: form.deadline?.toISOString(),
        status: form.status,
      }
      await updateAction.mutateAsync(dto)
    }
    onClose()
  }

  const handleKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'Enter' && e.ctrlKey) {
      handleSubmit()
    }
  }

  const isPending = createAction.isPending || updateAction.isPending

  return (
    <IrModal
      title={isCreate ? 'Create Action' : 'Edit Action'}
      show={show}
      onClose={onClose}
      size="large"
    >
      <div onKeyDown={handleKeyDown}>
        <IrFormGroup label="Title" required>
          <IrInput
            value={form.title}
            onChange={(value) => setForm((f) => ({ ...f, title: value }))}
            placeholder="What needs to be done?"
            autoFocus
          />
        </IrFormGroup>

        <IrFormGroup label="Description">
          <IrTextarea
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
            <label className="ir-filter-label">Start</label>
            <IrDatePicker
              value={form.startDate}
              onChange={(date) => setForm((f) => ({ ...f, startDate: date }))}
            />
          </div>

          <div className="ir-filter-group">
            <label className="ir-filter-label">Due</label>
            <IrDatePicker
              value={form.dueDate}
              onChange={(date) => setForm((f) => ({ ...f, dueDate: date }))}
            />
          </div>

          <div className="ir-filter-group">
            <label className="ir-filter-label">Deadline</label>
            <IrDatePicker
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
      </div>

      <div slot="footer" style={{ display: 'flex', justifyContent: 'space-between', width: '100%', alignItems: 'center' }}>
        <span className="ir-text-muted" style={{ fontSize: '0.75rem' }}>
          <kbd className="ir-kbd">Ctrl</kbd>+<kbd className="ir-kbd">Enter</kbd> to save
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
  )
}

export default EditActionModal
