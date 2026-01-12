import { IrCard, IrBadge, IrTag } from '@/components/ir'
import { ActionItemStatus, EnergyLevel } from '@/types'
import type { ActionItemDto } from '@/types'

export interface ActionCardProps {
  action: ActionItemDto
  onEdit: (id: string) => void
  onComplete: (id: string, e: React.MouseEvent) => void
  onToggleNextAction?: (action: ActionItemDto, e: React.MouseEvent) => void
  /** Whether to show the project tag. Default true. Set false when already on a project page. */
  showProjectTag?: boolean
  /** Whether to show completed/done badge. Default false. */
  showCompletedBadge?: boolean
}

function formatDuration(minutes: number): string {
  if (minutes < 60) return `${minutes}m`
  const hours = Math.floor(minutes / 60)
  const remaining = minutes % 60
  if (remaining === 0) return `${hours}h`
  return `${hours}h ${remaining}m`
}

function formatDeadline(dateStr: string): { text: string; isUrgent: boolean } {
  const date = new Date(dateStr)
  const now = new Date()
  const daysUntil = Math.floor((date.getTime() - now.getTime()) / (1000 * 60 * 60 * 24))
  const text = date.toLocaleDateString('en-US', { month: 'short', day: 'numeric' })
  return { text: daysUntil < 1 ? `${text} !` : text, isUrgent: daysUntil < 1 }
}

export function ActionCard({
  action,
  onEdit,
  onComplete,
  onToggleNextAction,
  showProjectTag = true,
  showCompletedBadge = false,
}: ActionCardProps) {
  const headerBadges = (
    <>
      {action.isNextAction && <IrBadge variant="success">Next</IrBadge>}
      {action.status === ActionItemStatus.Waiting && (
        <IrBadge variant="warning">Waiting</IrBadge>
      )}
      {showCompletedBadge && action.status === ActionItemStatus.Completed && (
        <IrBadge variant="neutral">Done</IrBadge>
      )}
      {action.isBlocked && <IrBadge variant="danger">Blocked</IrBadge>}
    </>
  )

  const tags = (
    <>
      {action.deadline && (
        <IrTag type={formatDeadline(action.deadline).isUrgent ? 'deadline' : undefined}>
          {formatDeadline(action.deadline).text}
        </IrTag>
      )}
      {action.contextName && <IrTag type="context">@{action.contextName}</IrTag>}
      {showProjectTag && action.projectTitle && (
        <IrTag type="project">{action.projectTitle}</IrTag>
      )}
      {action.energyLevel != null && (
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
      description={action.description ?? undefined}
      priority={action.priority}
      onClick={() => onEdit(action.id)}
      headerBadges={headerBadges}
      tags={tags}
      actions={actions}
    />
  )
}
