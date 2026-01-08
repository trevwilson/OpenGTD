import { useNavigate } from 'react-router-dom'
import { useInboxItems } from '@/features/inbox'
import { useNextActions } from '@/features/actions'
import { useActiveProjects } from '@/features/projects'
import { IrPageWrapper, IrHeader } from '@/components/ir'
import { QuickCaptureInput } from '@/components/shared/QuickCaptureInput'

export function HomePage() {
  const navigate = useNavigate()
  const { items: inboxItems } = useInboxItems()
  const { actions: nextActions } = useNextActions()
  const { projects: activeProjects } = useActiveProjects()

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
      <div className="ir-section" style={{ marginTop: '2rem' }}>
        <div className="ir-card" style={{ padding: '1.5rem', overflow: 'visible' }}>
          <h3 className="ir-card-title" style={{ marginBottom: '0.5rem' }}>Quick Capture</h3>
          <p style={{ color: 'var(--ir-text-secondary)', marginBottom: '1rem' }}>
            Capture anything on your mind. Don't worry about organizing it now - just get it out of your head.
          </p>
          <QuickCaptureInput />
        </div>
      </div>
    </IrPageWrapper>
  )
}
