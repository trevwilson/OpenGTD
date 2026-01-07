import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useQuery as usePowerSyncQuery } from '@powersync/react'
import type { ProjectDto, CreateProjectDto, UpdateProjectDto } from '@/types'
import { ProjectStatus, Priority, ActionItemStatus } from '@/types'

const API_URL = '/api/projects'

// Transform database row to ProjectDto
function rowToProjectDto(row: Record<string, unknown>): ProjectDto {
  return {
    id: row.id as number,
    title: row.title as string,
    description: row.description as string | undefined,
    desiredOutcome: row.desiredOutcome as string | undefined,
    status: row.status as ProjectStatus,
    priority: (row.priority as Priority) ?? Priority.None,
    startDate: row.startDate as string | undefined,
    dueDate: row.dueDate as string | undefined,
    deadline: row.deadline as string | undefined,
    completedAt: row.completedAt as string | undefined,
    createdAt: row.createdAt as string,
    actionItems: [],
    nextActions: [],
    // These will be computed when we fetch with actions
    actionItemCount: 0,
    completedActionItemCount: 0,
    nextActionCount: 0,
    activeActionCount: 0,
    waitingActionCount: 0,
    hasNoNextActions: true,
    hasNoIncompleteActions: true,
    hasOnlyWaitingActions: false,
  }
}

/**
 * Hook to fetch all projects with optional status filter.
 */
export function useProjects(status?: ProjectStatus) {
  let sql = 'SELECT * FROM projects'
  const params: unknown[] = []

  if (status !== undefined) {
    sql += ' WHERE status = ?'
    params.push(status)
  }

  sql += ' ORDER BY priority DESC, createdAt DESC'

  const { data, isLoading, error } = usePowerSyncQuery<Record<string, unknown>>(sql, params)

  return {
    projects: data?.map(rowToProjectDto) ?? [],
    isLoading,
    error,
  }
}

/**
 * Hook to fetch active projects.
 */
export function useActiveProjects() {
  return useProjects(ProjectStatus.Active)
}

/**
 * Hook to fetch a single project with its actions.
 */
export function useProject(id: number) {
  // Fetch project
  const { data: projectData, isLoading: projectLoading, error: projectError } = usePowerSyncQuery<Record<string, unknown>>(
    'SELECT * FROM projects WHERE id = ?',
    [id]
  )

  // Fetch actions for this project
  const { data: actionsData, isLoading: actionsLoading, error: actionsError } = usePowerSyncQuery<Record<string, unknown>>(
    'SELECT * FROM actions WHERE projectId = ? ORDER BY priority DESC, createdAt DESC',
    [id]
  )

  const project = projectData?.[0] ? rowToProjectDto(projectData[0]) : null

  // Compute action counts
  if (project && actionsData) {
    project.actionItems = actionsData.map((row) => ({
      id: row.id as number,
      title: row.title as string,
      description: row.description as string | undefined,
      status: row.status as ActionItemStatus,
      priority: (row.priority as Priority) ?? Priority.None,
      isNextAction: Boolean(row.isNextAction),
      createdAt: row.createdAt as string,
      prerequisites: [],
      dependents: [],
      isBlocked: false,
    }))
    project.actionItemCount = project.actionItems.length
    project.completedActionItemCount = project.actionItems.filter(
      (a) => a.status === ActionItemStatus.Completed
    ).length
    project.activeActionCount = project.actionItems.filter(
      (a) => a.status === ActionItemStatus.Active
    ).length
    project.waitingActionCount = project.actionItems.filter(
      (a) => a.status === ActionItemStatus.Waiting
    ).length
    project.nextActions = project.actionItems.filter((a) => a.isNextAction)
    project.nextActionCount = project.nextActions.length
    project.hasNoNextActions = project.nextActionCount === 0
    project.hasNoIncompleteActions =
      project.actionItemCount > 0 &&
      project.actionItems.every(
        (a) => a.status === ActionItemStatus.Completed || a.status === ActionItemStatus.Cancelled
      )
    const incompleteActions = project.actionItems.filter(
      (a) => a.status !== ActionItemStatus.Completed && a.status !== ActionItemStatus.Cancelled
    )
    project.hasOnlyWaitingActions =
      incompleteActions.length > 0 &&
      incompleteActions.every((a) => a.status === ActionItemStatus.Waiting)
  }

  return {
    project,
    isLoading: projectLoading || actionsLoading,
    error: projectError || actionsError,
  }
}

/**
 * Hook to create a new project.
 */
export function useCreateProject() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (dto: CreateProjectDto) => {
      const response = await fetch(API_URL, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(dto),
      })
      if (!response.ok) throw new Error('Failed to create project')
      return response.json()
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['projects'] })
    },
  })
}

/**
 * Hook to update an existing project.
 */
export function useUpdateProject() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (dto: UpdateProjectDto) => {
      const response = await fetch(`${API_URL}/${dto.id}`, {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(dto),
      })
      if (!response.ok) throw new Error('Failed to update project')
      return response.json()
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['projects'] })
    },
  })
}

/**
 * Hook to delete a project.
 */
export function useDeleteProject() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (id: number) => {
      const response = await fetch(`${API_URL}/${id}`, {
        method: 'DELETE',
      })
      if (!response.ok) throw new Error('Failed to delete project')
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['projects'] })
    },
  })
}
