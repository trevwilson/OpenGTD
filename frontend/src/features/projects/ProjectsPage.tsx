import { useState, useMemo } from 'react'
import { useNavigate } from 'react-router'
import {
  IrPageWrapper,
  IrHeader,
  IrTabs,
  IrTab,
  IrFilters,
  IrSearchInput,
  IrVirtualGrid,
  IrCard,
  IrBadge,
  IrTag,
  IrButton,
  IrModal,
  IrFormGroup,
  IrInput,
  IrTextarea,
  IrSelect,
  IrEmpty,
  IrLoading,
} from '@/components/ir'
import { ProjectStatus, Priority } from '@/types'
import type { Project, CreateProject } from '@/types'
import { useProjects, useCreateProject, useCompleteProject } from './useProjects'

function getStatusVariant(status: ProjectStatus): 'success' | 'warning' | 'neutral' | 'info' {
  switch (status) {
    case ProjectStatus.Active:
      return 'success'
    case ProjectStatus.OnHold:
      return 'warning'
    case ProjectStatus.Completed:
      return 'neutral'
    default:
      return 'neutral'
  }
}

export function ProjectsPage() {
  const navigate = useNavigate()
  const { projects: allProjects, isLoading } = useProjects()
  const createProject = useCreateProject()
  const completeProject = useCompleteProject()

  const [selectedStatus, setSelectedStatus] = useState<ProjectStatus | null>(ProjectStatus.Active)
  const [searchText, setSearchText] = useState('')
  const [showCreateModal, setShowCreateModal] = useState(false)
  const [newProject, setNewProject] = useState<CreateProject>({
    title: '',
    priority: Priority.None,
  })

  const filteredProjects = useMemo(() => {
    let result = allProjects

    if (selectedStatus !== null) {
      result = result.filter((p) => p.status === selectedStatus)
    }

    if (searchText) {
      const lower = searchText.toLowerCase()
      result = result.filter(
        (p) =>
          p.title.toLowerCase().includes(lower) ||
          p.description?.toLowerCase().includes(lower) ||
          p.desiredOutcome?.toLowerCase().includes(lower)
      )
    }

    return result
  }, [allProjects, selectedStatus, searchText])

  const activeCount = allProjects.filter((p) => p.status === ProjectStatus.Active).length
  const onHoldCount = allProjects.filter((p) => p.status === ProjectStatus.OnHold).length
  const completedCount = allProjects.filter((p) => p.status === ProjectStatus.Completed).length

  const handleCreate = async () => {
    if (!newProject.title.trim()) return
    await createProject.mutateAsync(newProject)
    setShowCreateModal(false)
    setNewProject({ title: '', priority: Priority.None })
  }

  const handleKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'Enter' && e.ctrlKey && newProject.title.trim()) {
      void handleCreate()
    }
  }

  return (
    <IrPageWrapper>
      <IrHeader title="Projects" subtitle={`${filteredProjects.length} projects`}>
        <IrButton onClick={() => setShowCreateModal(true)}>New Project</IrButton>
      </IrHeader>

      <IrTabs>
        <IrTab
          label="Active"
          active={selectedStatus === ProjectStatus.Active}
          count={activeCount}
          onClick={() => setSelectedStatus(ProjectStatus.Active)}
        />
        <IrTab
          label="On Hold"
          active={selectedStatus === ProjectStatus.OnHold}
          count={onHoldCount}
          onClick={() => setSelectedStatus(ProjectStatus.OnHold)}
        />
        <IrTab
          label="Completed"
          active={selectedStatus === ProjectStatus.Completed}
          count={completedCount}
          onClick={() => setSelectedStatus(ProjectStatus.Completed)}
        />
        <IrTab
          label="All"
          active={selectedStatus === null}
          count={allProjects.length}
          onClick={() => setSelectedStatus(null)}
        />
      </IrTabs>

      <IrFilters>
        <IrSearchInput value={searchText} onChange={setSearchText} placeholder="Search projects..." />
      </IrFilters>

      {isLoading ? (
        <IrLoading text="Loading projects..." />
      ) : filteredProjects.length === 0 ? (
        <IrEmpty
          title="No Projects Found"
          description={
            selectedStatus
              ? `No projects with status "${ProjectStatus[selectedStatus]}". Try a different filter.`
              : "You haven't created any projects yet."
          }
          icon={
            <svg width="32" height="32" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.5">
              <path d="M22 19a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h5l2 3h9a2 2 0 0 1 2 2z" />
            </svg>
          }
        >
          <IrButton onClick={() => setShowCreateModal(true)}>Create First Project</IrButton>
        </IrEmpty>
      ) : (
        <IrVirtualGrid
          data={filteredProjects}
          itemContent={(_, project) => (
            <ProjectCard
              key={project.id}
              project={project}
              onClick={() => navigate(`/projects/${project.id}`)}
              onComplete={project.status === ProjectStatus.Active && project.hasNoIncompleteActions
                ? () => completeProject.mutateAsync(project.id)
                : undefined
              }
            />
          )}
        />
      )}

      <IrModal
        title="Create New Project"
        show={showCreateModal}
        onClose={() => setShowCreateModal(false)}
        size="large"
      >
        <div onKeyDown={handleKeyDown} role="group">
          <IrFormGroup label="Project Title" required>
            <IrInput
              value={newProject.title}
              onChange={(value) => setNewProject((p) => ({ ...p, title: value }))}
              placeholder="What's the project?"
              autoFocus
            />
          </IrFormGroup>

          <IrFormGroup label="Description">
            <IrTextarea
              value={newProject.description ?? ''}
              onChange={(value) => setNewProject((p) => ({ ...p, description: value }))}
              rows={3}
            />
          </IrFormGroup>

          <IrFormGroup label="Desired Outcome" hint="What does 'done' look like?">
            <IrTextarea
              value={newProject.desiredOutcome ?? ''}
              onChange={(value) => setNewProject((p) => ({ ...p, desiredOutcome: value }))}
              rows={2}
            />
          </IrFormGroup>

          <div className="ir-filters" style={{ marginBottom: '1.25rem' }}>
            <div className="ir-filter-group">
              <label className="ir-filter-label">Priority</label>
              <IrSelect
                value={newProject.priority?.toString() ?? Priority.None.toString()}
                onChange={(value) => setNewProject((p) => ({ ...p, priority: parseInt(value) as Priority }))}
              >
                <option value={Priority.None}>None</option>
                <option value={Priority.Low}>Low</option>
                <option value={Priority.Normal}>Normal</option>
                <option value={Priority.High}>High</option>
                <option value={Priority.Urgent}>Urgent</option>
              </IrSelect>
            </div>
          </div>

          <IrFormGroup label="First Next Action" hint="What's the very first physical action?">
            <IrInput
              value={newProject.initialActionTitle ?? ''}
              onChange={(value) => setNewProject((p) => ({ ...p, initialActionTitle: value }))}
              placeholder="Optional"
            />
          </IrFormGroup>
        </div>

        <div slot="footer" style={{ display: 'flex', justifyContent: 'space-between', width: '100%', alignItems: 'center' }}>
          <span className="ir-text-muted" style={{ fontSize: '0.75rem' }}>
            <kbd className="ir-kbd">Ctrl</kbd>+<kbd className="ir-kbd">Enter</kbd> to create
          </span>
          <div style={{ display: 'flex', gap: '0.5rem' }}>
            <IrButton variant="secondary" onClick={() => setShowCreateModal(false)}>
              Cancel
            </IrButton>
            <IrButton onClick={handleCreate} disabled={!newProject.title.trim() || createProject.isPending}>
              {createProject.isPending ? 'Creating...' : 'Create Project'}
            </IrButton>
          </div>
        </div>
      </IrModal>
    </IrPageWrapper>
  )
}

interface ProjectCardProps {
  project: Project
  onClick: () => void
  onComplete?: () => void
}

function ProjectCard({ project, onClick, onComplete }: ProjectCardProps) {
  const progressPercentage =
    project.actionItemCount > 0
      ? Math.round((project.completedActionItemCount / project.actionItemCount) * 100)
      : 0

  const headerBadges = (
    <>
      <IrBadge variant={getStatusVariant(project.status)}>{ProjectStatus[project.status]}</IrBadge>
      {project.nextActionCount > 0 && <IrBadge variant="success">{project.nextActionCount} Next</IrBadge>}
      {project.status === ProjectStatus.Active && (
        <>
          {project.hasNoIncompleteActions && <IrBadge variant="info">All done</IrBadge>}
          {project.hasOnlyWaitingActions && <IrBadge variant="neutral">All waiting</IrBadge>}
          {project.hasNoNextActions && !project.hasNoIncompleteActions && !project.hasOnlyWaitingActions && (
            <IrBadge variant="warning">No next action</IrBadge>
          )}
        </>
      )}
    </>
  )

  const tags = (
    <>
      {project.deadline && (
        <IrTag type="deadline">Due {new Date(project.deadline).toLocaleDateString('en-US', { month: 'short', day: 'numeric' })}</IrTag>
      )}
      <IrTag>
        {project.completedActionItemCount}/{project.actionItemCount} tasks
      </IrTag>
      <div className="ir-progress" style={{ width: '60px' }}>
        <div
          className={`ir-progress-bar ${progressPercentage === 100 ? 'success' : ''}`}
          style={{ width: `${progressPercentage}%` }}
        />
      </div>
    </>
  )

  const actions = onComplete ? (
    <button
      type="button"
      className="ir-complete"
      onClick={(e) => {
        e.stopPropagation()
        onComplete()
      }}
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
  ) : undefined

  return (
    <IrCard
      title={project.title}
      description={project.description ?? undefined}
      priority={project.priority}
      onClick={onClick}
      headerBadges={headerBadges}
      tags={tags}
      actions={actions}
    />
  )
}

export default ProjectsPage
