import { useState, useMemo } from 'react'
import {
  IrPageWrapper,
  IrHeader,
  IrFilters,
  IrFilterGroup,
  IrSelect,
  IrSearchInput,
  IrCheckbox,
  IrVirtualGrid,
  IrCard,
  IrBadge,
  IrTag,
  IrButton,
  IrEmpty,
  IrLoading,
} from '@/components/ir'
import { EditActionModal } from './EditActionModal'
import { useNextActions, useCompleteAction } from './useActions'
import { useContexts } from '@/features/contexts'
import { EnergyLevel, Priority } from '@/types'
import type { ActionItemDto } from '@/types'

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

export function NextActionsPage() {
  const { actions, isLoading } = useNextActions()
  const { contexts } = useContexts(true)
  const completeAction = useCompleteAction()

  const [contextFilter, setContextFilter] = useState<string>('')
  const [priorityFilter, setPriorityFilter] = useState<string>('')
  const [energyFilter, setEnergyFilter] = useState<string>('')
  const [maxTimeFilter, setMaxTimeFilter] = useState<string>('')
  const [hasDeadlineFilter, setHasDeadlineFilter] = useState(false)
  const [searchText, setSearchText] = useState('')
  const [showEditModal, setShowEditModal] = useState(false)
  const [editingActionId, setEditingActionId] = useState<string | null>(null)

  const filteredActions = useMemo(() => {
    let result = actions.filter((a) => a.isNextAction && !a.isBlocked)

    if (contextFilter) {
      result = result.filter((a) => a.contextId?.toString() === contextFilter)
    }

    if (priorityFilter) {
      const priority = parseInt(priorityFilter)
      result = result.filter((a) => a.priority >= priority)
    }

    if (energyFilter) {
      const energy = parseInt(energyFilter) as EnergyLevel
      result = result.filter((a) => a.energyLevel !== undefined && a.energyLevel <= energy)
    }

    if (maxTimeFilter) {
      const maxMinutes = parseInt(maxTimeFilter)
      result = result.filter((a) => a.estimatedMinutes !== undefined && a.estimatedMinutes <= maxMinutes)
    }

    if (hasDeadlineFilter) {
      result = result.filter((a) => a.deadline)
    }

    if (searchText) {
      const lower = searchText.toLowerCase()
      result = result.filter(
        (a) =>
          a.title.toLowerCase().includes(lower) ||
          a.description?.toLowerCase().includes(lower)
      )
    }

    return result.sort((a, b) => {
      if (b.priority !== a.priority) return b.priority - a.priority
      const aDeadline = a.deadline ? new Date(a.deadline).getTime() : Infinity
      const bDeadline = b.deadline ? new Date(b.deadline).getTime() : Infinity
      return aDeadline - bDeadline
    })
  }, [actions, contextFilter, priorityFilter, energyFilter, maxTimeFilter, hasDeadlineFilter, searchText])

  const handleComplete = async (id: string, e: React.MouseEvent) => {
    e.stopPropagation()
    await completeAction.mutateAsync(id)
  }

  const handleEdit = (id: string) => {
    setEditingActionId(id)
    setShowEditModal(true)
  }

  const handleCreate = () => {
    setEditingActionId(null)
    setShowEditModal(true)
  }

  return (
    <IrPageWrapper>
      <IrHeader title="Next Actions" subtitle={`${filteredActions.length} actions`}>
        <IrButton onClick={handleCreate}>New Action</IrButton>
      </IrHeader>

      <IrFilters>
        <IrFilterGroup label="Context">
          <IrSelect value={contextFilter} onChange={setContextFilter}>
            <option value="">All Contexts</option>
            {contexts.map((ctx) => (
              <option key={ctx.id} value={ctx.id}>
                @{ctx.name}
              </option>
            ))}
          </IrSelect>
        </IrFilterGroup>
        <IrFilterGroup label="Priority">
          <IrSelect value={priorityFilter} onChange={setPriorityFilter}>
            <option value="">Any</option>
            <option value={Priority.Low.toString()}>Low+</option>
            <option value={Priority.Normal.toString()}>Normal+</option>
            <option value={Priority.High.toString()}>High+</option>
            <option value={Priority.Urgent.toString()}>Urgent</option>
          </IrSelect>
        </IrFilterGroup>
        <IrFilterGroup label="Energy">
          <IrSelect value={energyFilter} onChange={setEnergyFilter}>
            <option value="">Any</option>
            <option value={EnergyLevel.Low.toString()}>Low</option>
            <option value={EnergyLevel.Medium.toString()}>Medium or less</option>
            <option value={EnergyLevel.High.toString()}>High or less</option>
          </IrSelect>
        </IrFilterGroup>
        <IrFilterGroup label="Max Time">
          <IrSelect value={maxTimeFilter} onChange={setMaxTimeFilter}>
            <option value="">Any</option>
            <option value="5">5 min</option>
            <option value="15">15 min</option>
            <option value="30">30 min</option>
            <option value="60">1 hour</option>
          </IrSelect>
        </IrFilterGroup>
        <IrCheckbox
          checked={hasDeadlineFilter}
          onChange={setHasDeadlineFilter}
          label="Has deadline"
        />
        <IrSearchInput value={searchText} onChange={setSearchText} placeholder="Search actions..." />
      </IrFilters>

      {isLoading ? (
        <IrLoading text="Loading next actions..." />
      ) : filteredActions.length === 0 ? (
        <IrEmpty
          title="No Next Actions"
          description="Process your inbox or mark some actions as 'Next'"
          icon={
            <svg width="32" height="32" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.5">
              <circle cx="12" cy="12" r="10" />
              <polyline points="12 6 12 12 16 14" />
            </svg>
          }
        >
          <IrButton onClick={handleCreate}>Create Action</IrButton>
        </IrEmpty>
      ) : (
        <IrVirtualGrid
          data={filteredActions}
          itemContent={(_, action) => (
            <NextActionCard
              key={action.id}
              action={action}
              onEdit={handleEdit}
              onComplete={handleComplete}
            />
          )}
        />
      )}

      {showEditModal && (
        <EditActionModal
          show={showEditModal}
          onClose={() => setShowEditModal(false)}
          actionId={editingActionId}
          initialAction={editingActionId ? actions.find(a => a.id === editingActionId) : null}
          defaultIsNextAction={true}
        />
      )}
    </IrPageWrapper>
  )
}

interface NextActionCardProps {
  action: ActionItemDto
  onEdit: (id: string) => void
  onComplete: (id: string, e: React.MouseEvent) => void
}

function NextActionCard({ action, onEdit, onComplete }: NextActionCardProps) {
  return (
    <IrCard
      title={action.title}
      description={action.description}
      priority={action.priority}
      onClick={() => onEdit(action.id)}
      headerBadges={<IrBadge variant="success">Next</IrBadge>}
      tags={
        <>
          {action.deadline && (
            <IrTag type={formatDeadline(action.deadline).isUrgent ? 'deadline' : undefined}>
              {formatDeadline(action.deadline).text}
            </IrTag>
          )}
          {action.contextName && <IrTag type="context">@{action.contextName}</IrTag>}
          {action.projectTitle && <IrTag type="project">{action.projectTitle}</IrTag>}
          {action.energyLevel !== undefined && (
            <IrTag type="energy">~{EnergyLevel[action.energyLevel]?.toLowerCase()}</IrTag>
          )}
          {action.estimatedMinutes && <IrTag>{formatDuration(action.estimatedMinutes)}</IrTag>}
        </>
      }
      actions={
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
      }
    />
  )
}

export default NextActionsPage
