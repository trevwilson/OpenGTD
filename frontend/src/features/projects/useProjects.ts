import { useState, useMemo } from 'react'
import { useQuery, usePowerSync } from '@powersync/react'
import { defaultRowComparator } from '@/lib/powersync'
import type { Project, CreateProject, UpdateProject, ActionItem } from '@/types'
import { ProjectStatus, ActionItemStatus } from '@/types'
import { calculateProjectStatusFlags } from './projectUtils'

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

function mapProjectRowToDto(row: ProjectWithCountsRow, actionItems: ActionItem[] = []): Project {
  const nextActions = actionItems.filter(
    (a) => a.status === ActionItemStatus.Active && a.isNextAction
  )

  const statusFlags = calculateProjectStatusFlags({
    actionItemCount: row.actionItemCount,
    completedActionItemCount: row.completedActionItemCount,
    nextActionCount: row.nextActionCount,
    activeActionCount: row.activeActionCount,
    waitingActionCount: row.waitingActionCount,
  })

  return {
    id: row.id,
    title: row.title,
    description: row.description ?? undefined,
    desiredOutcome: row.desiredOutcome ?? undefined,
    status: row.status as ProjectStatus,
    priority: row.priority as Project['priority'],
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
    ...statusFlags,
  }
}

/**
 * Hook to fetch all projects with computed counts.
 */
export function useProjects(status?: ProjectStatus) {
  // Optimized: Single subquery with GROUP BY instead of 5 correlated subqueries per row
  let query = `
    SELECT
      p.*,
      COALESCE(c.actionItemCount, 0) as actionItemCount,
      COALESCE(c.completedActionItemCount, 0) as completedActionItemCount,
      COALESCE(c.nextActionCount, 0) as nextActionCount,
      COALESCE(c.activeActionCount, 0) as activeActionCount,
      COALESCE(c.waitingActionCount, 0) as waitingActionCount
    FROM Projects p
    LEFT JOIN (
      SELECT
        projectId,
        COUNT(*) as actionItemCount,
        SUM(CASE WHEN status = 2 THEN 1 ELSE 0 END) as completedActionItemCount,
        SUM(CASE WHEN status = 0 AND isNextAction = 1 THEN 1 ELSE 0 END) as nextActionCount,
        SUM(CASE WHEN status = 0 THEN 1 ELSE 0 END) as activeActionCount,
        SUM(CASE WHEN status = 1 THEN 1 ELSE 0 END) as waitingActionCount
      FROM ActionItems
      GROUP BY projectId
    ) c ON p.id = c.projectId
    WHERE 1=1
  `
  const params: (string | number)[] = []

  if (status !== undefined) {
    query += ' AND p.status = ?'
    params.push(status)
  }

  query += ' ORDER BY p.priority DESC, p.createdAt DESC'

  const { data, isLoading, error } = useQuery<ProjectWithCountsRow>(query, params, {
    rowComparator: defaultRowComparator,
  })

  // Memoize to maintain stable reference when data hasn't changed
  const projects = useMemo(() => data.map((row) => mapProjectRowToDto(row)), [data])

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
  // Same optimized pattern as useProjects for consistency
  const { data: projectData, isLoading: projectLoading, error: projectError } = useQuery<ProjectWithCountsRow>(
    `SELECT
      p.*,
      COALESCE(c.actionItemCount, 0) as actionItemCount,
      COALESCE(c.completedActionItemCount, 0) as completedActionItemCount,
      COALESCE(c.nextActionCount, 0) as nextActionCount,
      COALESCE(c.activeActionCount, 0) as activeActionCount,
      COALESCE(c.waitingActionCount, 0) as waitingActionCount
    FROM Projects p
    LEFT JOIN (
      SELECT
        projectId,
        COUNT(*) as actionItemCount,
        SUM(CASE WHEN status = 2 THEN 1 ELSE 0 END) as completedActionItemCount,
        SUM(CASE WHEN status = 0 AND isNextAction = 1 THEN 1 ELSE 0 END) as nextActionCount,
        SUM(CASE WHEN status = 0 THEN 1 ELSE 0 END) as activeActionCount,
        SUM(CASE WHEN status = 1 THEN 1 ELSE 0 END) as waitingActionCount
      FROM ActionItems
      WHERE projectId = ?
      GROUP BY projectId
    ) c ON p.id = c.projectId
    WHERE p.id = ?`,
    [id, id],
    { rowComparator: defaultRowComparator }
  )

  const { data: actionsData } = useQuery<ActionItemRow>(
    `SELECT a.*, c.name as contextName
     FROM ActionItems a
     LEFT JOIN Contexts c ON a.contextId = c.id
     WHERE a.projectId = ?
     ORDER BY a.status ASC, a.priority DESC`,
    [id],
    { rowComparator: defaultRowComparator }
  )

  const actionItems: ActionItem[] = actionsData.map((row) => ({
    id: row.id,
    title: row.title,
    description: row.description ?? undefined,
    contextId: row.contextId ?? undefined,
    contextName: row.contextName ?? undefined,
    projectId: row.projectId ?? undefined,
    status: row.status as ActionItemStatus,
    priority: row.priority as ActionItem['priority'],
    energyLevel: (row.energyLevel ?? undefined) as ActionItem['energyLevel'],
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

  const project: Project | null = projectData[0]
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

  const mutate = async (dto: CreateProject) => {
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

  const mutate = async (dto: UpdateProject) => {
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
