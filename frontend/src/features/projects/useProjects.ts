import { useQuery as usePowerSyncQuery, usePowerSync } from '@powersync/react'
import { useState } from 'react'
import type { ProjectDto, CreateProjectDto, UpdateProjectDto, ActionItemDto } from '@/types'
import { ProjectStatus, ActionItemStatus } from '@/types'

interface ProjectRow {
  id: string
  title: string
  description: string | null
  desiredOutcome: string | null
  status: number
  priority: number
  startDate: string | null
  dueDate: string | null
  deadline: string | null
  completedAt: string | null
  createdAt: string | null
}

interface ProjectWithCountsRow extends ProjectRow {
  actionItemCount: number
  completedActionItemCount: number
  nextActionCount: number
  activeActionCount: number
  waitingActionCount: number
}

interface ActionItemRow {
  id: string
  title: string
  description: string | null
  status: number
  priority: number
  contextId: string | null
  projectId: string | null
  energyLevel: number | null
  estimatedMinutes: number | null
  startDate: string | null
  dueDate: string | null
  deadline: string | null
  isNextAction: number
  completedAt: string | null
  createdAt: string | null
  contextName: string | null
}

function mapProjectRowToDto(row: ProjectWithCountsRow, actionItems: ActionItemDto[] = []): ProjectDto {
  const nextActions = actionItems.filter(
    (a) => a.status === ActionItemStatus.Active && a.isNextAction
  )

  return {
    id: row.id,
    title: row.title,
    description: row.description ?? undefined,
    desiredOutcome: row.desiredOutcome ?? undefined,
    status: row.status as ProjectStatus,
    priority: row.priority as ProjectDto['priority'],
    startDate: row.startDate ?? undefined,
    dueDate: row.dueDate ?? undefined,
    deadline: row.deadline ?? undefined,
    completedAt: row.completedAt ?? undefined,
    createdAt: row.createdAt ?? new Date().toISOString(),
    actionItems,
    nextActions,
    actionItemCount: row.actionItemCount,
    completedActionItemCount: row.completedActionItemCount,
    nextActionCount: row.nextActionCount,
    activeActionCount: row.activeActionCount,
    waitingActionCount: row.waitingActionCount,
    hasNoNextActions: row.nextActionCount === 0 && row.activeActionCount > 0,
    hasNoIncompleteActions: row.actionItemCount === row.completedActionItemCount,
    hasOnlyWaitingActions: row.waitingActionCount > 0 && row.activeActionCount === 0,
  }
}

/**
 * Hook to fetch all projects with computed counts.
 */
export function useProjects(status?: ProjectStatus) {
  let query = `
    SELECT
      p.*,
      (SELECT COUNT(*) FROM ActionItems a WHERE a.projectId = p.id) as actionItemCount,
      (SELECT COUNT(*) FROM ActionItems a WHERE a.projectId = p.id AND a.status = 2) as completedActionItemCount,
      (SELECT COUNT(*) FROM ActionItems a WHERE a.projectId = p.id AND a.status = 0 AND a.isNextAction = 1) as nextActionCount,
      (SELECT COUNT(*) FROM ActionItems a WHERE a.projectId = p.id AND a.status = 0) as activeActionCount,
      (SELECT COUNT(*) FROM ActionItems a WHERE a.projectId = p.id AND a.status = 1) as waitingActionCount
    FROM Projects p
    WHERE 1=1
  `
  const params: (string | number)[] = []

  if (status !== undefined) {
    query += ' AND p.status = ?'
    params.push(status)
  }

  query += ' ORDER BY p.priority DESC, p.createdAt DESC'

  const { data, isLoading, error } = usePowerSyncQuery<ProjectWithCountsRow>(query, params)

  const projects: ProjectDto[] = (data ?? []).map((row) => mapProjectRowToDto(row))

  return {
    projects,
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
export function useProject(id: string) {
  const { data: projectData, isLoading: projectLoading, error: projectError } = usePowerSyncQuery<ProjectWithCountsRow>(
    `SELECT
      p.*,
      (SELECT COUNT(*) FROM ActionItems a WHERE a.projectId = p.id) as actionItemCount,
      (SELECT COUNT(*) FROM ActionItems a WHERE a.projectId = p.id AND a.status = 2) as completedActionItemCount,
      (SELECT COUNT(*) FROM ActionItems a WHERE a.projectId = p.id AND a.status = 0 AND a.isNextAction = 1) as nextActionCount,
      (SELECT COUNT(*) FROM ActionItems a WHERE a.projectId = p.id AND a.status = 0) as activeActionCount,
      (SELECT COUNT(*) FROM ActionItems a WHERE a.projectId = p.id AND a.status = 1) as waitingActionCount
    FROM Projects p
    WHERE p.id = ?`,
    [id]
  )

  const { data: actionsData } = usePowerSyncQuery<ActionItemRow>(
    `SELECT a.*, c.name as contextName
     FROM ActionItems a
     LEFT JOIN Contexts c ON a.contextId = c.id
     WHERE a.projectId = ?
     ORDER BY a.status ASC, a.priority DESC`,
    [id]
  )

  const actionItems: ActionItemDto[] = (actionsData ?? []).map((row) => ({
    id: row.id,
    title: row.title,
    description: row.description ?? undefined,
    contextId: row.contextId ?? undefined,
    contextName: row.contextName ?? undefined,
    projectId: row.projectId ?? undefined,
    status: row.status as ActionItemStatus,
    priority: row.priority as ActionItemDto['priority'],
    energyLevel: (row.energyLevel ?? undefined) as ActionItemDto['energyLevel'],
    estimatedMinutes: row.estimatedMinutes ?? undefined,
    startDate: row.startDate ?? undefined,
    dueDate: row.dueDate ?? undefined,
    deadline: row.deadline ?? undefined,
    isNextAction: row.isNextAction === 1,
    createdAt: row.createdAt ?? new Date().toISOString(),
    completedAt: row.completedAt ?? undefined,
    prerequisites: [],
    dependents: [],
    isBlocked: false,
  }))

  const project: ProjectDto | null = projectData?.[0]
    ? mapProjectRowToDto(projectData[0], actionItems)
    : null

  return {
    project,
    isLoading: projectLoading,
    error: projectError,
  }
}

/**
 * Hook to create a new project.
 */
export function useCreateProject() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (dto: CreateProjectDto) => {
    setIsPending(true)
    try {
      const id = crypto.randomUUID()
      const now = new Date().toISOString()
      await db.execute(
        `INSERT INTO Projects (id, title, description, desiredOutcome, status, priority, startDate, dueDate, deadline, createdAt)
         VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?)`,
        [
          id,
          dto.title,
          dto.description ?? null,
          dto.desiredOutcome ?? null,
          ProjectStatus.Active,
          dto.priority ?? 0,
          dto.startDate ?? null,
          dto.dueDate ?? null,
          dto.deadline ?? null,
          now,
        ]
      )
      return { id }
    } finally {
      setIsPending(false)
    }
  }

  return {
    mutate,
    mutateAsync: mutate,
    isPending,
  }
}

/**
 * Hook to update an existing project.
 */
export function useUpdateProject() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (dto: UpdateProjectDto) => {
    setIsPending(true)
    try {
      await db.execute(
        `UPDATE Projects SET
          title = ?,
          description = ?,
          desiredOutcome = ?,
          status = ?,
          priority = ?,
          startDate = ?,
          dueDate = ?,
          deadline = ?
         WHERE id = ?`,
        [
          dto.title,
          dto.description ?? null,
          dto.desiredOutcome ?? null,
          dto.status ?? ProjectStatus.Active,
          dto.priority ?? 0,
          dto.startDate ?? null,
          dto.dueDate ?? null,
          dto.deadline ?? null,
          dto.id,
        ]
      )
    } finally {
      setIsPending(false)
    }
  }

  return {
    mutate,
    mutateAsync: mutate,
    isPending,
  }
}

/**
 * Hook to complete a project.
 */
export function useCompleteProject() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (id: string) => {
    setIsPending(true)
    try {
      const now = new Date().toISOString()
      await db.execute(
        `UPDATE Projects SET status = ?, completedAt = ? WHERE id = ?`,
        [ProjectStatus.Completed, now, id]
      )
    } finally {
      setIsPending(false)
    }
  }

  return {
    mutate,
    mutateAsync: mutate,
    isPending,
  }
}

/**
 * Hook to delete a project.
 */
export function useDeleteProject() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (id: string) => {
    setIsPending(true)
    try {
      await db.execute(`DELETE FROM Projects WHERE id = ?`, [id])
    } finally {
      setIsPending(false)
    }
  }

  return {
    mutate,
    mutateAsync: mutate,
    isPending,
  }
}
