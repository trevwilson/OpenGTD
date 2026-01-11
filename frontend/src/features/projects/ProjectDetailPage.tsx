import { useState } from 'react'
import { useParams, useNavigate } from 'react-router-dom'
import {
  IrPageWrapper,
  IrCardGrid,
  IrCard,
  IrBadge,
  IrTag,
  IrButton,
  IrEmpty,
  IrLoading,
  IrInlineText,
  IrInlineTextarea,
  IrInlineSelect,
  IrDatePicker,
  IrFilters,
  IrFilterGroup,
  IrSelect,
} from '@/components/ir'
import { EditActionModal } from '@/features/actions/EditActionModal'
import { useProject, useUpdateProject } from './useProjects'
import { useCompleteAction, useToggleNextAction } from '@/features/actions'
import { AttachmentList, useProjectAttachments } from '@/features/attachments'
import { ProjectStatus, ActionItemStatus, EnergyLevel, Priority } from '@/types'
import type { ActionItemDto } from '@/types'

function formatDuration(minutes: number): string {
  if (minutes < 60) return `${minutes}m`
  const hours = Math.floor(minutes / 60)
  const remaining = minutes % 60
  if (remaining === 0) return `${hours}h`
  return `${hours}h ${remaining}m`
}

function getPriorityVariant(priority: Priority): 'urgent' | 'high' | 'normal' | 'low' | 'priority' {
  switch (priority) {
    case Priority.Urgent:
      return 'urgent'
    case Priority.High:
      return 'high'
    case Priority.Normal:
      return 'normal'
    case Priority.Low:
      return 'low'
    default:
      return 'priority'
  }
}

function getStatusVariant(status: ProjectStatus): 'active' | 'onhold' | 'completed' | 'status' {
  switch (status) {
    case ProjectStatus.Active:
      return 'active'
    case ProjectStatus.OnHold:
      return 'onhold'
    case ProjectStatus.Completed:
      return 'completed'
    default:
      return 'status'
  }
}

export function ProjectDetailPage() {
  const { id } = useParams<{ id: string }>()
  const navigate = useNavigate()
  const projectId = id ?? ''
  const { project, isLoading } = useProject(projectId)
  const { attachments } = useProjectAttachments(projectId || undefined)
  const completeAction = useCompleteAction()
  const toggleNextAction = useToggleNextAction()
  const updateProject = useUpdateProject()

  const [showEditModal, setShowEditModal] = useState(false)
  const [editingActionId, setEditingActionId] = useState<string | null>(null)
  const [statusFilter, setStatusFilter] = useState<ActionItemStatus | ''>('')

  const handleComplete = async (actionId: string, e: React.MouseEvent) => {
    e.stopPropagation()
    await completeAction.mutateAsync(actionId)
  }

  const handleToggleNextAction = async (action: ActionItemDto, e: React.MouseEvent) => {
    e.stopPropagation()
    await toggleNextAction.mutateAsync(action.id, !action.isNextAction)
  }

  const handleUpdateProject = async (updates: Partial<{
    title: string
    description: string
    desiredOutcome: string
    status: ProjectStatus
    priority: Priority
    startDate: string | null
    dueDate: string | null
    deadline: string | null
  }>) => {
    if (!project) return
    await updateProject.mutateAsync({
      id: project.id,
      title: updates.title ?? project.title,
      description: updates.description ?? project.description,
      desiredOutcome: updates.desiredOutcome ?? project.desiredOutcome,
      status: updates.status ?? project.status,
      priority: updates.priority ?? project.priority,
      startDate: updates.startDate !== undefined ? updates.startDate ?? undefined : project.startDate,
      dueDate: updates.dueDate !== undefined ? updates.dueDate ?? undefined : project.dueDate,
      deadline: updates.deadline !== undefined ? updates.deadline ?? undefined : project.deadline,
    })
  }

  const handleEdit = (actionId: string) => {
    setEditingActionId(actionId)
    setShowEditModal(true)
  }

  const handleCreateAction = () => {
    setEditingActionId(null)
    setShowEditModal(true)
  }

  if (isLoading) {
    return (
      <IrPageWrapper>
        <IrLoading text="Loading project..." />
      </IrPageWrapper>
    )
  }

  if (!project) {
    return (
      <IrPageWrapper>
        <IrEmpty
          title="Project Not Found"
          description="The project you're looking for doesn't exist or has been deleted."
        >
          <IrButton onClick={() => navigate('/projects')}>Back to Projects</IrButton>
        </IrEmpty>
      </IrPageWrapper>
    )
  }

  // Filter and sort actions like Blazor
  let filteredActions = [...(project.actionItems ?? [])]
  if (statusFilter !== '') {
    filteredActions = filteredActions.filter((a) => a.status === statusFilter)
  }

  // Sort: active/waiting by urgency, completed by completion time
  const activeAndWaiting = filteredActions
    .filter((a) => a.status !== ActionItemStatus.Completed)
    .sort((a, b) => {
      // Active (0) before Waiting (1)
      if (a.status !== b.status) return a.status - b.status
      // Next actions first
      if (a.isNextAction !== b.isNextAction) return a.isNextAction ? -1 : 1
      // Has deadline first
      if (!!a.deadline !== !!b.deadline) return a.deadline ? -1 : 1
      // Earlier deadline first
      if (a.deadline && b.deadline) {
        return new Date(a.deadline).getTime() - new Date(b.deadline).getTime()
      }
      // Higher priority first
      if (a.priority !== b.priority) return b.priority - a.priority
      // Older created first
      return new Date(a.createdAt).getTime() - new Date(b.createdAt).getTime()
    })

  const completed = filteredActions
    .filter((a) => a.status === ActionItemStatus.Completed)
    .sort((a, b) => {
      // Oldest completed first, newest at bottom
      const aTime = a.completedAt ? new Date(a.completedAt).getTime() : 0
      const bTime = b.completedAt ? new Date(b.completedAt).getTime() : 0
      return aTime - bTime
    })

  const sortedActions = [...activeAndWaiting, ...completed]

  // Stats
  const totalCount = project.actionItemCount
  const nextCount = project.nextActionCount
  const doneCount = project.completedActionItemCount
  const progress = totalCount > 0 ? Math.round((doneCount / totalCount) * 100) : 0

  return (
    <IrPageWrapper>
      {/* Project Header with Inline Title */}
      <div className="ir-project-header-row">
        <IrButton
          variant="ghost"
          size="small"
          onClick={() => navigate('/projects')}
          aria-label="Back to projects"
        >
          <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
            <line x1="19" y1="12" x2="5" y2="12"></line>
            <polyline points="12 19 5 12 12 5"></polyline>
          </svg>
        </IrButton>
        <IrInlineText
          value={project.title}
          size="title"
          placeholder="Project title..."
          onChange={(value) => handleUpdateProject({ title: value })}
        />
        <IrButton onClick={handleCreateAction}>Add Action</IrButton>
      </div>

      {/* Inline Status/Priority */}
      <div className="ir-project-meta">
        <IrInlineSelect
          value={project.status.toString()}
          variant={getStatusVariant(project.status)}
          onChange={(value) => handleUpdateProject({ status: parseInt(value) as ProjectStatus })}
        >
          <option value={ProjectStatus.Active.toString()}>Active</option>
          <option value={ProjectStatus.OnHold.toString()}>On Hold</option>
          <option value={ProjectStatus.Completed.toString()}>Completed</option>
        </IrInlineSelect>
        <IrInlineSelect
          value={project.priority.toString()}
          variant={getPriorityVariant(project.priority)}
          onChange={(value) => handleUpdateProject({ priority: parseInt(value) as Priority })}
        >
          <option value={Priority.None.toString()}>None</option>
          <option value={Priority.Low.toString()}>Low</option>
          <option value={Priority.Normal.toString()}>Normal</option>
          <option value={Priority.High.toString()}>High</option>
          <option value={Priority.Urgent.toString()}>Urgent</option>
        </IrInlineSelect>
        {project.status === ProjectStatus.Active && (
          <>
            {project.hasNoIncompleteActions && (
              <IrBadge variant="info">All done — mark complete?</IrBadge>
            )}
            {!project.hasNoIncompleteActions && project.hasOnlyWaitingActions && (
              <IrBadge variant="neutral">All tasks waiting</IrBadge>
            )}
            {!project.hasNoIncompleteActions && !project.hasOnlyWaitingActions && project.hasNoNextActions && (
              <IrBadge variant="warning">No next action</IrBadge>
            )}
          </>
        )}
      </div>

      {/* Inline Description */}
      <div className="ir-project-section">
        <label className="ir-project-section-label">Description</label>
        <IrInlineTextarea
          value={project.description ?? ''}
          placeholder="Add a description..."
          onChange={(value) => handleUpdateProject({ description: value })}
        />
      </div>

      {/* Inline Desired Outcome */}
      <div className="ir-project-section">
        <label className="ir-project-section-label">Desired Outcome</label>
        <IrInlineTextarea
          value={project.desiredOutcome ?? ''}
          placeholder="What does 'done' look like?"
          rows={2}
          onChange={(value) => handleUpdateProject({ desiredOutcome: value })}
        />
      </div>

      {/* Stats Row */}
      <div className="ir-stats-row">
        <div className="ir-stat">
          <span className="ir-stat-value">{totalCount}</span>
          <span className="ir-stat-label">Total</span>
        </div>
        <div className="ir-stat ir-stat-success">
          <span className="ir-stat-value">{nextCount}</span>
          <span className="ir-stat-label">Next</span>
        </div>
        <div className="ir-stat">
          <span className="ir-stat-value">{doneCount}</span>
          <span className="ir-stat-label">Done</span>
        </div>
        <div className="ir-stat">
          <span className="ir-stat-value">{progress}%</span>
          <span className="ir-stat-label">Progress</span>
          <div className="ir-progress" style={{ width: '60px', marginTop: '0.25rem' }}>
            <div
              className={`ir-progress-bar ${progress === 100 ? 'success' : ''}`}
              style={{ width: `${progress}%` }}
            />
          </div>
        </div>
      </div>

      {/* Inline Dates */}
      <div className="ir-timeline-section">
        <IrDatePicker
          value={project.startDate ? new Date(project.startDate) : null}
          label="Start"
          mode="tag"
          onChange={(date) => handleUpdateProject({ startDate: date?.toISOString() ?? null })}
        />
        <IrDatePicker
          value={project.dueDate ? new Date(project.dueDate) : null}
          label="Due"
          mode="tag"
          onChange={(date) => handleUpdateProject({ dueDate: date?.toISOString() ?? null })}
        />
        <IrDatePicker
          value={project.deadline ? new Date(project.deadline) : null}
          label="Deadline"
          mode="tag"
          onChange={(date) => handleUpdateProject({ deadline: date?.toISOString() ?? null })}
        />
      </div>

      <div className="ir-project-section">
        <AttachmentList
          attachments={attachments}
          label="Attachments"
          projectId={projectId}
          showEmpty={false}
        />
      </div>

      {/* Action Items Filter */}
      <IrFilters>
        <IrFilterGroup label="Status">
          <IrSelect
            value={statusFilter}
            onChange={(value) => setStatusFilter(value === '' ? '' : parseInt(value) as ActionItemStatus)}
          >
            <option value="">All Status</option>
            <option value={ActionItemStatus.Active.toString()}>Active</option>
            <option value={ActionItemStatus.Waiting.toString()}>Waiting</option>
            <option value={ActionItemStatus.Completed.toString()}>Completed</option>
          </IrSelect>
        </IrFilterGroup>
      </IrFilters>

      {/* Action Items List */}
      {sortedActions.length === 0 ? (
        <IrEmpty
          title="No Actions"
          description="This project doesn't have any actions yet. Add one to get started."
        >
          <IrButton onClick={handleCreateAction}>Add First Action</IrButton>
        </IrEmpty>
      ) : (
        <IrCardGrid>
          {sortedActions.map((action) => (
            <ActionCard
              key={action.id}
              action={action}
              onEdit={handleEdit}
              onComplete={handleComplete}
              onToggleNextAction={handleToggleNextAction}
            />
          ))}
        </IrCardGrid>
      )}

      {showEditModal && (
        <EditActionModal
          show={showEditModal}
          onClose={() => setShowEditModal(false)}
          actionId={editingActionId}
          initialAction={editingActionId ? project.actionItems?.find(a => a.id === editingActionId) : null}
          defaultProjectId={projectId}
          defaultIsNextAction={true}
        />
      )}
    </IrPageWrapper>
  )
}

interface ActionCardProps {
  action: ActionItemDto
  onEdit: (id: string) => void
  onComplete: (id: string, e: React.MouseEvent) => void
  onToggleNextAction?: (action: ActionItemDto, e: React.MouseEvent) => void
}

function ActionCard({ action, onEdit, onComplete, onToggleNextAction }: ActionCardProps) {
  const headerBadges = (
    <>
      {action.isNextAction && <IrBadge variant="success">Next</IrBadge>}
      {action.status === ActionItemStatus.Waiting && (
        <IrBadge variant="warning">Waiting</IrBadge>
      )}
      {action.status === ActionItemStatus.Completed && (
        <IrBadge variant="neutral">Done</IrBadge>
      )}
      {action.isBlocked && <IrBadge variant="danger">Blocked</IrBadge>}
    </>
  )

  const tags = (
    <>
      {action.contextName && <IrTag type="context">@{action.contextName}</IrTag>}
      {action.deadline && (
        <IrTag type={getDaysUntilDeadline(action.deadline) < 7 ? 'deadline' : 'default'}>
          Due {formatDeadline(action.deadline)}
        </IrTag>
      )}
      {action.energyLevel !== undefined && (
        <IrTag type="energy">~{EnergyLevel[action.energyLevel]?.toLowerCase()}</IrTag>
      )}
      {action.estimatedMinutes && <IrTag>{formatDuration(action.estimatedMinutes)}</IrTag>}
    </>
  )

  const actions =
    action.status === ActionItemStatus.Active ? (
      <>
        {onToggleNextAction && (
          <button
            type="button"
            className={`ir-btn ir-btn-ghost ir-btn-sm ir-btn-icon ${action.isNextAction ? 'ir-btn-active' : ''}`}
            onClick={(e) => onToggleNextAction(action, e)}
            title={action.isNextAction ? 'Unmark as Next Action' : 'Mark as Next Action'}
          >
            <svg
              width="14"
              height="14"
              viewBox="0 0 24 24"
              fill={action.isNextAction ? 'currentColor' : 'none'}
              stroke="currentColor"
              strokeWidth="2"
            >
              <polygon points="12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2"></polygon>
            </svg>
          </button>
        )}
        <button
          type="button"
          className="ir-complete"
          onClick={(e) => onComplete(action.id, e)}
          title="Mark as complete"
        >
          <svg
            width="14"
            height="14"
            viewBox="0 0 24 24"
            fill="none"
            stroke="currentColor"
            strokeWidth="2.5"
            strokeLinecap="round"
            strokeLinejoin="round"
          >
            <polyline points="20 6 9 17 4 12" />
          </svg>
        </button>
      </>
    ) : null

  return (
    <IrCard
      title={action.title}
      description={action.description}
      priority={action.priority}
      onClick={() => onEdit(action.id)}
      headerBadges={headerBadges}
      tags={tags}
      actions={actions}
    />
  )
}

function getDaysUntilDeadline(deadline: string): number {
  return Math.floor((new Date(deadline).getTime() - Date.now()) / (1000 * 60 * 60 * 24))
}

function formatDeadline(deadline: string): string {
  return new Date(deadline).toLocaleDateString('en-US', { month: 'short', day: 'numeric' })
}

export default ProjectDetailPage
