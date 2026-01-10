import { useMemo, useState, useEffect } from 'react'
import { Link } from 'react-router-dom'
import { clsx } from 'clsx'
import {
  IrPageWrapper,
  IrHeader,
  IrCard,
  IrBadge,
  IrButton,
  IrLoading,
  IrAlert,
} from '@/components/ir'
import { useInboxItems } from '@/features/inbox'
import { useActions } from '@/features/actions'
import { useProjects } from '@/features/projects'
import { useSomedayMaybeItems } from '@/features/someday-maybe'
import { ActionItemStatus, ProjectStatus } from '@/types'

interface ReviewSection {
  title: string
  status: 'good' | 'warning' | 'action' | 'info'
  count: number
  description: string
  link?: string
  linkLabel?: string
}

const LAST_REVIEW_KEY = 'gtd-last-weekly-review'

export function WeeklyReviewPage() {
  const { items: inboxItems, isLoading: inboxLoading } = useInboxItems()
  const { actions, isLoading: actionsLoading } = useActions()
  const { projects, isLoading: projectsLoading } = useProjects()
  const { items: somedayItems, isLoading: somedayLoading } = useSomedayMaybeItems()

  const [lastReviewDate, setLastReviewDate] = useState<string | null>(null)
  const [showCompleted, setShowCompleted] = useState(false)

  useEffect(() => {
    const stored = localStorage.getItem(LAST_REVIEW_KEY)
    if (stored) setLastReviewDate(stored)
  }, [])

  const handleMarkComplete = () => {
    const now = new Date().toISOString()
    localStorage.setItem(LAST_REVIEW_KEY, now)
    setLastReviewDate(now)
    setShowCompleted(true)
    setTimeout(() => setShowCompleted(false), 3000)
  }

  const isLoading = inboxLoading || actionsLoading || projectsLoading || somedayLoading

  const reviewData = useMemo(() => {
    // Inbox stats
    const inboxCount = inboxItems.length

    // Actions stats
    const activeActions = actions.filter((a) => a.status === ActionItemStatus.Active)
    const waitingActions = actions.filter((a) => a.status === ActionItemStatus.Waiting)
    const nextActions = activeActions.filter((a) => a.isNextAction)
    const blockedActions = activeActions.filter((a) => a.isBlocked)
    const noContextActions = activeActions.filter((a) => !a.contextId)
    const overdueActions = activeActions.filter((a) => {
      if (!a.deadline) return false
      return new Date(a.deadline) < new Date()
    })

    // Project stats
    const activeProjects = projects.filter((p) => p.status === ProjectStatus.Active)
    const stuckProjects = activeProjects.filter((p) => p.hasNoNextActions && !p.hasNoIncompleteActions)
    const completableProjects = activeProjects.filter((p) => p.hasNoIncompleteActions)
    const allWaitingProjects = activeProjects.filter((p) => p.hasOnlyWaitingActions)

    // Someday stats
    const reviewDueSomeday = somedayItems.filter((s) => {
      if (!s.reviewDate) return false
      return new Date(s.reviewDate) <= new Date()
    })

    return {
      inboxCount,
      nextActionsCount: nextActions.length,
      waitingCount: waitingActions.length,
      blockedCount: blockedActions.length,
      noContextCount: noContextActions.length,
      overdueCount: overdueActions.length,
      activeProjectsCount: activeProjects.length,
      stuckProjectsCount: stuckProjects.length,
      completableProjectsCount: completableProjects.length,
      allWaitingProjectsCount: allWaitingProjects.length,
      somedayCount: somedayItems.length,
      reviewDueSomedayCount: reviewDueSomeday.length,
    }
  }, [inboxItems, actions, projects, somedayItems])

  const sections: ReviewSection[] = [
    {
      title: 'Inbox',
      status: reviewData.inboxCount === 0 ? 'good' : reviewData.inboxCount > 10 ? 'action' : 'warning',
      count: reviewData.inboxCount,
      description: reviewData.inboxCount === 0
        ? 'Inbox Zero achieved!'
        : `${reviewData.inboxCount} items need processing`,
      link: '/inbox',
      linkLabel: reviewData.inboxCount > 0 ? 'Process Inbox' : undefined,
    },
    {
      title: 'Next Actions',
      status: reviewData.nextActionsCount > 0 ? 'good' : 'warning',
      count: reviewData.nextActionsCount,
      description: reviewData.nextActionsCount === 0
        ? 'No next actions - review projects!'
        : `${reviewData.nextActionsCount} actions ready to do`,
      link: '/next-actions',
      linkLabel: 'View Next Actions',
    },
    {
      title: 'Overdue',
      status: reviewData.overdueCount === 0 ? 'good' : 'action',
      count: reviewData.overdueCount,
      description: reviewData.overdueCount === 0
        ? 'Nothing overdue'
        : `${reviewData.overdueCount} actions past deadline`,
      link: '/tasks',
      linkLabel: reviewData.overdueCount > 0 ? 'Review Overdue' : undefined,
    },
    {
      title: 'Waiting For',
      status: 'info',
      count: reviewData.waitingCount,
      description: `${reviewData.waitingCount} items waiting on others`,
      link: '/tasks',
      linkLabel: reviewData.waitingCount > 0 ? 'Review Waiting' : undefined,
    },
    {
      title: 'Stuck Projects',
      status: reviewData.stuckProjectsCount === 0 ? 'good' : 'action',
      count: reviewData.stuckProjectsCount,
      description: reviewData.stuckProjectsCount === 0
        ? 'All projects have next actions'
        : `${reviewData.stuckProjectsCount} projects need next actions`,
      link: '/projects',
      linkLabel: reviewData.stuckProjectsCount > 0 ? 'Fix Projects' : undefined,
    },
    {
      title: 'Ready to Complete',
      status: reviewData.completableProjectsCount > 0 ? 'good' : 'info',
      count: reviewData.completableProjectsCount,
      description: reviewData.completableProjectsCount > 0
        ? `${reviewData.completableProjectsCount} projects can be marked complete`
        : 'No projects ready to close',
      link: '/projects',
      linkLabel: reviewData.completableProjectsCount > 0 ? 'Review Projects' : undefined,
    },
    {
      title: 'Someday/Maybe',
      status: reviewData.reviewDueSomedayCount > 0 ? 'warning' : 'info',
      count: reviewData.somedayCount,
      description: reviewData.reviewDueSomedayCount > 0
        ? `${reviewData.reviewDueSomedayCount} items due for review`
        : `${reviewData.somedayCount} items on your someday list`,
      link: '/someday-maybe',
      linkLabel: 'Review Someday',
    },
  ]

  const getStatusColor = (status: ReviewSection['status']) => {
    switch (status) {
      case 'good': return 'success'
      case 'warning': return 'warning'
      case 'action': return 'info'  // 'info' gives us a different color
      default: return 'neutral'
    }
  }

  const lastReviewText = lastReviewDate
    ? `Last review: ${new Date(lastReviewDate).toLocaleDateString('en-US', { weekday: 'short', month: 'short', day: 'numeric' })}`
    : 'No review recorded'

  return (
    <IrPageWrapper>
      <IrHeader
        title="Weekly Review"
        subtitle={lastReviewText}
      >
        <IrButton onClick={handleMarkComplete}>Mark Review Complete</IrButton>
      </IrHeader>

      {showCompleted && (
        <IrAlert variant="success" style={{ marginBottom: '1rem' }}>
          Weekly review marked complete!
        </IrAlert>
      )}

      {isLoading ? (
        <IrLoading text="Loading review data..." />
      ) : (
        <>
          {/* Summary Stats */}
          <div className="ir-review-stats">
            <StatCard
              label="Active Projects"
              value={reviewData.activeProjectsCount}
            />
            <StatCard
              label="Next Actions"
              value={reviewData.nextActionsCount}
            />
            <StatCard
              label="In Inbox"
              value={reviewData.inboxCount}
              highlight={reviewData.inboxCount > 0}
            />
            <StatCard
              label="Waiting For"
              value={reviewData.waitingCount}
            />
          </div>

          {/* Review Sections */}
          <div className="ir-review-sections">
            {sections.map((section) => (
              <IrCard
                key={section.title}
                title={section.title}
                description={section.description}
                headerBadges={
                  <IrBadge variant={getStatusColor(section.status)}>
                    {section.count}
                  </IrBadge>
                }
                actions={
                  section.link && section.linkLabel ? (
                    <Link to={section.link}>
                      <IrButton variant="secondary" size="small">
                        {section.linkLabel}
                      </IrButton>
                    </Link>
                  ) : undefined
                }
              />
            ))}
          </div>

          {/* Review Checklist */}
          <div>
            <h2 className="ir-review-checklist-title">Weekly Review Checklist</h2>
            <div className="ir-review-checklist">
              <ChecklistItem
                checked={reviewData.inboxCount === 0}
                label="Process inbox to zero"
              />
              <ChecklistItem
                checked={reviewData.stuckProjectsCount === 0}
                label="All projects have next actions"
              />
              <ChecklistItem
                checked={reviewData.overdueCount === 0}
                label="No overdue deadlines"
              />
              <ChecklistItem
                checked={reviewData.completableProjectsCount === 0}
                label="Complete ready projects"
              />
              <ChecklistItem
                checked={reviewData.noContextCount === 0}
                label="All actions have contexts"
              />
            </div>
          </div>
        </>
      )}
    </IrPageWrapper>
  )
}

interface StatCardProps {
  label: string
  value: number
  highlight?: boolean
}

function StatCard({ label, value, highlight }: StatCardProps) {
  return (
    <div className={clsx('ir-review-stat', highlight && 'highlight')}>
      <span className="ir-review-stat-value">{value}</span>
      <span className="ir-review-stat-label">{label}</span>
    </div>
  )
}

interface ChecklistItemProps {
  checked: boolean
  label: string
}

function ChecklistItem({ checked, label }: ChecklistItemProps) {
  return (
    <div className="ir-checklist-item">
      <div className={clsx('ir-checklist-check', checked && 'checked')}>
        {checked && (
          <svg width="12" height="12" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={3}>
            <path strokeLinecap="round" strokeLinejoin="round" d="M5 13l4 4L19 7" />
          </svg>
        )}
      </div>
      <span className={clsx('ir-checklist-label', checked && 'checked')}>
        {label}
      </span>
    </div>
  )
}

export default WeeklyReviewPage
