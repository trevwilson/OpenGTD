import { useState, useMemo } from 'react'
import {
  IrPageWrapper,
  IrHeader,
  IrTabs,
  IrTab,
  IrFilters,
  IrFilterGroup,
  IrSelect,
  IrSearchInput,
  IrVirtualGrid,
  IrCard,
  IrBadge,
  IrTag,
  IrButton,
  IrEmpty,
  IrLoading,
} from '@/components/ir'
import { EditActionModal } from './EditActionModal'
import { useActions, useCompleteAction } from './useActions'
import { useContexts } from '@/features/contexts'
import { ActionItemStatus, Priority, EnergyLevel } from '@/types'
import type { ActionItemDto, ActionFilterDto } from '@/types'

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

export function TasksPage() {
  const { contexts } = useContexts()
  const completeAction = useCompleteAction()
  
  const [selectedStatus, setSelectedStatus] = useState<ActionItemStatus | null>(ActionItemStatus.Active)
  const [filters, setFilters] = useState<ActionFilterDto>({ status: ActionItemStatus.Active })
  const [searchText, setSearchText] = useState('')
  const [selectedPriority, setSelectedPriority] = useState<string>('')
  const [selectedEnergy, setSelectedEnergy] = useState<string>('')
  const [sortBy, setSortBy] = useState('priority')
  
  const [showEditModal, setShowEditModal] = useState(false)
  const [editingActionId, setEditingActionId] = useState<string | null>(null)

  const { actions: allActions, isLoading } = useActions(filters)
  const { actions: activeActions } = useActions({ status: ActionItemStatus.Active })
  const { actions: waitingActions } = useActions({ status: ActionItemStatus.Waiting })
  const { actions: completedActions } = useActions({ status: ActionItemStatus.Completed })

  const activeCount = activeActions.length
  const waitingCount = waitingActions.length
  const completedCount = completedActions.length
  const allCount = activeCount + waitingCount + completedCount

  const filteredActions = useMemo(() => {
    let result = allActions

    if (searchText) {
      const lower = searchText.toLowerCase()
      result = result.filter(
        (a) =>
          a.title.toLowerCase().includes(lower) ||
          a.description?.toLowerCase().includes(lower)
      )
    }

    switch (sortBy) {
      case 'priority':
        result = [...result].sort((a, b) => {
          if (b.priority !== a.priority) return b.priority - a.priority
          if (b.isNextAction !== a.isNextAction) return b.isNextAction ? 1 : -1
          const aDeadline = a.deadline ? new Date(a.deadline).getTime() : Infinity
          const bDeadline = b.deadline ? new Date(b.deadline).getTime() : Infinity
          return aDeadline - bDeadline
        })
        break
      case 'deadline':
        result = [...result].sort((a, b) => {
          const aDeadline = a.deadline ? new Date(a.deadline).getTime() : Infinity
          const bDeadline = b.deadline ? new Date(b.deadline).getTime() : Infinity
          return aDeadline - bDeadline
        })
        break
      case 'created':
        result = [...result].sort(
          (a, b) => new Date(b.createdAt).getTime() - new Date(a.createdAt).getTime()
        )
        break
      case 'title':
        result = [...result].sort((a, b) => a.title.localeCompare(b.title))
        break
    }

    return result
  }, [allActions, searchText, sortBy])

  const hasActiveFilters =
    filters.contextId !== undefined ||
    filters.priority !== undefined ||
    filters.energyLevel !== undefined ||
    !!searchText

  const handleStatusChange = (status: ActionItemStatus | null) => {
    setSelectedStatus(status)
    setFilters((f) => ({ ...f, status: status ?? undefined }))
  }

  const handleContextChange = (value: string) => {
    setFilters((f) => ({ ...f, contextId: value || undefined }))
  }

  const handlePriorityChange = (value: string) => {
    setSelectedPriority(value)
    setFilters((f) => ({
      ...f,
      priority: value ? (Priority[value as keyof typeof Priority] as Priority) : undefined,
    }))
  }

  const handleEnergyChange = (value: string) => {
    setSelectedEnergy(value)
    setFilters((f) => ({
      ...f,
      energyLevel: value ? (EnergyLevel[value as keyof typeof EnergyLevel] as EnergyLevel) : undefined,
    }))
  }

  const clearFilters = () => {
    setFilters({ status: selectedStatus ?? undefined })
    setSelectedPriority('')
    setSelectedEnergy('')
    setSearchText('')
  }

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
      <IrHeader title="All Tasks" subtitle={`${filteredActions.length} tasks`}>
        <IrButton onClick={handleCreate}>New Action</IrButton>
      </IrHeader>

      <IrTabs>
        <IrTab
          label="Active"
          active={selectedStatus === ActionItemStatus.Active}
          count={activeCount}
          onClick={() => handleStatusChange(ActionItemStatus.Active)}
        />
        <IrTab
          label="Waiting"
          active={selectedStatus === ActionItemStatus.Waiting}
          count={waitingCount}
          onClick={() => handleStatusChange(ActionItemStatus.Waiting)}
        />
        <IrTab
          label="Completed"
          active={selectedStatus === ActionItemStatus.Completed}
          count={completedCount}
          onClick={() => handleStatusChange(ActionItemStatus.Completed)}
        />
        <IrTab
          label="All"
          active={selectedStatus === null}
          count={allCount}
          onClick={() => handleStatusChange(null)}
        />
      </IrTabs>

      <IrFilters>
        <IrFilterGroup label="Context">
          <IrSelect
            value={filters.contextId?.toString() ?? ''}
            onChange={handleContextChange}
          >
            <option value="">All</option>
            {contexts.map((ctx) => (
              <option key={ctx.id} value={ctx.id}>
                {ctx.name}
              </option>
            ))}
          </IrSelect>
        </IrFilterGroup>

        <IrFilterGroup label="Priority">
          <IrSelect value={selectedPriority} onChange={handlePriorityChange}>
            <option value="">Any</option>
            <option value="Low">Low</option>
            <option value="Normal">Normal</option>
            <option value="High">High</option>
          </IrSelect>
        </IrFilterGroup>

        <IrFilterGroup label="Energy">
          <IrSelect value={selectedEnergy} onChange={handleEnergyChange}>
            <option value="">Any</option>
            <option value="Low">Low</option>
            <option value="Medium">Medium</option>
            <option value="High">High</option>
          </IrSelect>
        </IrFilterGroup>

        <IrFilterGroup label="Sort">
          <IrSelect value={sortBy} onChange={setSortBy}>
            <option value="priority">Priority</option>
            <option value="deadline">Deadline</option>
            <option value="created">Created</option>
            <option value="title">Title</option>
          </IrSelect>
        </IrFilterGroup>

        {hasActiveFilters && (
          <IrButton variant="ghost" size="small" onClick={clearFilters}>
            Clear filters
          </IrButton>
        )}

        <IrSearchInput value={searchText} onChange={setSearchText} placeholder="Search tasks..." />
      </IrFilters>

      {isLoading ? (
        <IrLoading text="Loading tasks..." />
      ) : filteredActions.length === 0 ? (
        <IrEmpty
          title="No tasks found"
          description={hasActiveFilters ? 'Try adjusting your filters' : 'Process your inbox to create tasks'}
          icon={
            <svg width="32" height="32" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.5">
              <path d="M9 5H7a2 2 0 00-2 2v12a2 2 0 002 2h10a2 2 0 002-2V7a2 2 0 00-2-2h-2M9 5a2 2 0 002 2h2a2 2 0 002-2M9 5a2 2 0 012-2h2a2 2 0 012 2" />
            </svg>
          }
        />
      ) : (
        <IrVirtualGrid
          data={filteredActions}
          itemContent={(_, action) => (
            <ActionCard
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
          initialAction={editingActionId ? filteredActions.find(a => a.id === editingActionId) : null}
          defaultIsNextAction={false}
        />
      )}
    </IrPageWrapper>
  )
}

interface ActionCardProps {
  action: ActionItemDto
  onEdit: (id: string) => void
  onComplete: (id: string, e: React.MouseEvent) => void
}

function ActionCard({ action, onEdit, onComplete }: ActionCardProps) {
  const headerBadges = (
    <>
      {action.isNextAction && <IrBadge variant="success">Next</IrBadge>}
      {action.isBlocked && <IrBadge variant="warning">Blocked</IrBadge>}
      {action.status === ActionItemStatus.Waiting && <IrBadge variant="info">Waiting</IrBadge>}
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
      {action.projectTitle && <IrTag type="project">{action.projectTitle}</IrTag>}
      {action.energyLevel !== undefined && (
        <IrTag type="energy">~{EnergyLevel[action.energyLevel]?.toLowerCase()}</IrTag>
      )}
      {action.estimatedMinutes && <IrTag>{formatDuration(action.estimatedMinutes)}</IrTag>}
    </>
  )

  const actions =
    action.status === ActionItemStatus.Active ? (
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

export default TasksPage
