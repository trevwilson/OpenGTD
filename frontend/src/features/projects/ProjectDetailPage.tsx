import { useState } from 'react'
import { useParams, useNavigate } from 'react-router-dom'
import {
  IrPageWrapper,
  IrHeader,
  IrCardGrid,
  IrCard,
  IrBadge,
  IrTag,
  IrButton,
  IrSelect,
  IrEmpty,
  IrLoading,
} from '@/components/ir'
import { EditActionModal } from '@/features/actions/EditActionModal'
import { useProject, useUpdateProject } from './useProjects'
import { useCompleteAction, useToggleNextAction } from '@/features/actions'
import { AttachmentList, useProjectAttachments } from '@/features/attachments'
import { ProjectStatus, ActionItemStatus, EnergyLevel } from '@/types'
import type { ActionItemDto } from '@/types'

function formatDuration(minutes: number): string {
  if (minutes < 60) return `${minutes}m`
  const hours = Math.floor(minutes / 60)
  const remaining = minutes % 60
  if (remaining === 0) return `${hours}h`
  return `${hours}h ${remaining}m`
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

  const handleComplete = async (actionId: string, e: React.MouseEvent) => {
    e.stopPropagation()
    await completeAction.mutateAsync(actionId)
  }

  const handleToggleNextAction = async (action: ActionItemDto, e: React.MouseEvent) => {
    e.stopPropagation()
    await toggleNextAction.mutateAsync(action.id, !action.isNextAction)
  }

  const handleStatusChange = async (newStatus: string) => {
    if (!project) return
    await updateProject.mutateAsync({
      id: project.id,
      title: project.title,
      status: parseInt(newStatus) as ProjectStatus,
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
          description="The project you're looking for doesn't exist."
        >
          <IrButton onClick={() => navigate('/projects')}>Back to Projects</IrButton>
        </IrEmpty>
      </IrPageWrapper>
    )
  }

  const progressPercentage =
    project.actionItemCount > 0
      ? Math.round((project.completedActionItemCount / project.actionItemCount) * 100)
      : 0

  const activeActions = project.actionItems?.filter(
    (a) => a.status === ActionItemStatus.Active
  ) ?? []
  const waitingActions = project.actionItems?.filter(
    (a) => a.status === ActionItemStatus.Waiting
  ) ?? []
  const completedActions = project.actionItems?.filter(
    (a) => a.status === ActionItemStatus.Completed
  ) ?? []

  return (
    <IrPageWrapper>
      <IrHeader
        title={project.title}
        subtitle={project.description}
        backLink="/projects"
        backLabel="Projects"
      >
        <IrButton onClick={handleCreateAction}>Add Action</IrButton>
      </IrHeader>

      <div className="ir-project-info" style={{ marginBottom: '2rem' }}>
        <div style={{ display: 'flex', gap: '0.5rem', alignItems: 'center', marginBottom: '1rem' }}>
          <IrSelect
            value={project.status.toString()}
            onChange={handleStatusChange}
            style={{ minWidth: '120px' }}
          >
            <option value={ProjectStatus.Active.toString()}>Active</option>
            <option value={ProjectStatus.OnHold.toString()}>On Hold</option>
            <option value={ProjectStatus.Completed.toString()}>Completed</option>
          </IrSelect>
          {project.nextActionCount > 0 && (
            <IrBadge variant="success">{project.nextActionCount} Next Actions</IrBadge>
          )}
        </div>

        {project.desiredOutcome && (
          <div style={{ marginBottom: '1rem' }}>
            <h4 className="ir-text-muted" style={{ marginBottom: '0.25rem', fontSize: '0.75rem' }}>
              Desired Outcome
            </h4>
            <p>{project.desiredOutcome}</p>
          </div>
        )}

        <div style={{ display: 'flex', gap: '1rem', alignItems: 'center' }}>
          <span>
            {project.completedActionItemCount}/{project.actionItemCount} tasks
          </span>
          <div className="ir-progress" style={{ width: '100px' }}>
            <div
              className={`ir-progress-bar ${progressPercentage === 100 ? 'success' : ''}`}
              style={{ width: `${progressPercentage}%` }}
            />
          </div>
          <span className="ir-text-muted">{progressPercentage}%</span>
        </div>

        <AttachmentList
          attachments={attachments}
          label="Attachments"
          projectId={projectId}
          showEmpty={false}
        />
      </div>

      {activeActions.length > 0 && (
        <section style={{ marginBottom: '2rem' }}>
          <h3 style={{ marginBottom: '1rem' }}>Active ({activeActions.length})</h3>
          <IrCardGrid>
            {activeActions.map((action) => (
              <ActionCard
                key={action.id}
                action={action}
                onEdit={handleEdit}
                onComplete={handleComplete}
                onToggleNextAction={handleToggleNextAction}
              />
            ))}
          </IrCardGrid>
        </section>
      )}

      {waitingActions.length > 0 && (
        <section style={{ marginBottom: '2rem' }}>
          <h3 style={{ marginBottom: '1rem' }}>Waiting ({waitingActions.length})</h3>
          <IrCardGrid>
            {waitingActions.map((action) => (
              <ActionCard
                key={action.id}
                action={action}
                onEdit={handleEdit}
                onComplete={handleComplete}
              />
            ))}
          </IrCardGrid>
        </section>
      )}

      {completedActions.length > 0 && (
        <section style={{ marginBottom: '2rem' }}>
          <h3 style={{ marginBottom: '1rem', color: 'var(--ir-text-muted)' }}>
            Completed ({completedActions.length})
          </h3>
          <IrCardGrid>
            {completedActions.map((action) => (
              <ActionCard
                key={action.id}
                action={action}
                onEdit={handleEdit}
                onComplete={handleComplete}
              />
            ))}
          </IrCardGrid>
        </section>
      )}

      {(project.actionItems?.length ?? 0) === 0 && (
        <IrEmpty
          title="No Actions Yet"
          description="Add the first action to get this project moving."
        >
          <IrButton onClick={handleCreateAction}>Add First Action</IrButton>
        </IrEmpty>
      )}

      {showEditModal && (
        <EditActionModal
          show={showEditModal}
          onClose={() => setShowEditModal(false)}
          actionId={editingActionId}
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
      {action.isBlocked && <IrBadge variant="warning">Blocked</IrBadge>}
      {action.status === ActionItemStatus.Waiting && (
        <IrBadge variant="info">Waiting</IrBadge>
      )}
    </>
  )

  const tags = (
    <>
      {action.contextName && <IrTag type="context">@{action.contextName}</IrTag>}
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
            className={`ir-next-toggle ${action.isNextAction ? 'active' : ''}`}
            onClick={(e) => onToggleNextAction(action, e)}
            title={action.isNextAction ? 'Remove from Next Actions' : 'Mark as Next Action'}
            style={{
              background: 'none',
              border: '1px solid var(--ir-border)',
              borderRadius: '4px',
              padding: '4px 8px',
              cursor: 'pointer',
              fontSize: '11px',
              color: action.isNextAction ? 'var(--ir-success)' : 'var(--ir-text-muted)',
            }}
          >
            {action.isNextAction ? '★ Next' : '☆ Next'}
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

export default ProjectDetailPage
