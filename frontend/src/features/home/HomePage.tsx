import { useState, useMemo } from 'react'
import { Link, useNavigate } from 'react-router'
import { IrPageWrapper, IrHeader } from '@/components/ir'
import { QuickCaptureInput } from '@/components/shared/QuickCaptureInput'
import {
  useNextActions,
  useCompleteAction,
  ActionCard,
  EditActionModal,
  sortByImportance,
} from '@/features/actions'
import { useInboxItems } from '@/features/inbox'
import { useActiveProjects } from '@/features/projects'

export function HomePage() {
  const navigate = useNavigate()
  const { items: inboxItems } = useInboxItems()
  const { actions: nextActions } = useNextActions()
  const { projects: activeProjects } = useActiveProjects()
  const completeAction = useCompleteAction()

  const [showEditModal, setShowEditModal] = useState(false)
  const [editingActionId, setEditingActionId] = useState<string | null>(null)

  const topTasks = useMemo(() => {
    return sortByImportance(nextActions).slice(0, 5)
  }, [nextActions])

  const handleComplete = async (id: string, e: React.MouseEvent) => {
    e.stopPropagation()
    await completeAction.mutateAsync(id)
  }

  const handleEdit = (id: string) => {
    setEditingActionId(id)
    setShowEditModal(true)
  }

  const inboxCount = inboxItems.length
  const nextActionsCount = nextActions.length
  const activeProjectsCount = activeProjects.length

  return (
    <IrPageWrapper>
      <IrHeader title="Getting Things Done" subtitle="Your productivity dashboard" />

      {/* Metric Cards Grid */}
      <div className="ir-dashboard-grid">
        {/* Inbox Card */}
        <div className={`ir-metric-card ${inboxCount > 0 ? 'has-items' : ''}`}>
          <div className="ir-metric-label">Inbox</div>
          <div className={`ir-metric-value ${inboxCount > 0 ? 'ir-metric-accent' : ''}`}>
            {inboxCount}
          </div>
          <div className="ir-metric-desc">items to process</div>
          <button
            onClick={() => navigate('/inbox')}
            className="ir-btn ir-btn-primary"
          >
            Go to Inbox
          </button>
        </div>

        {/* Next Actions Card */}
        <div className="ir-metric-card">
          <div className="ir-metric-label">Next Actions</div>
          <div className="ir-metric-value ir-metric-success">
            {nextActionsCount}
          </div>
          <div className="ir-metric-desc">available tasks</div>
          <button
            onClick={() => navigate('/next-actions')}
            className="ir-btn ir-btn-success"
          >
            View Next Actions
          </button>
        </div>

        {/* Active Projects Card */}
        <div className="ir-metric-card">
          <div className="ir-metric-label">Active Projects</div>
          <div className="ir-metric-value ir-metric-info">
            {activeProjectsCount}
          </div>
          <div className="ir-metric-desc">in progress</div>
          <button
            onClick={() => navigate('/projects')}
            className="ir-btn ir-btn-info"
          >
            View Projects
          </button>
        </div>
      </div>

      {/* Quick Capture Section */}
      <div className="ir-card" style={{ marginTop: '2rem', padding: '1rem', overflow: 'visible', position: 'relative', zIndex: 10 }}>
        <QuickCaptureInput showHints />
      </div>

      {/* Top Tasks Section */}
      {topTasks.length > 0 && (
        <div style={{ marginTop: '2rem' }}>
          <div className="ir-section-header">
            <h3 className="ir-section-title" style={{ margin: 0, paddingBottom: 0, borderBottom: 'none' }}>
              Most Important Tasks
            </h3>
            <Link to="/next-actions" className="ir-section-link">
              View all
            </Link>
          </div>
          <div className="ir-dashboard-grid">
            {topTasks.map((action) => (
              <ActionCard
                key={action.id}
                action={action}
                onEdit={handleEdit}
                onComplete={handleComplete}
              />
            ))}
          </div>
        </div>
      )}

      {showEditModal && (
        <EditActionModal
          show={showEditModal}
          onClose={() => setShowEditModal(false)}
          actionId={editingActionId}
          initialAction={editingActionId ? nextActions.find((a) => a.id === editingActionId) : null}
          defaultIsNextAction={true}
        />
      )}
    </IrPageWrapper>
  )
}
