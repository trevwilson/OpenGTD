import { useState, useMemo } from 'react'
import { usePowerSync, useQuery } from '@powersync/react'
import { defaultRowComparator } from '@/lib/powersync'
import type { Context, CreateContext, UpdateContext } from '@/types'

interface ContextRow {
  id: string
  name: string
  displayName: string | null
  description: string | null
  icon: string | null
  isActive: number
  sortOrder: number
  activeActionCount: number
  createdAt: string | null
}

function mapRowToDto(row: ContextRow): Context {
  return {
    id: row.id,
    name: row.name,
    displayName: row.displayName ?? row.name,
    description: row.description ?? undefined,
    icon: row.icon ?? undefined,
    isActive: row.isActive === 1,
    sortOrder: row.sortOrder,
    activeActionCount: row.activeActionCount,
    createdAt: row.createdAt ?? new Date().toISOString(),
  }
}

/**
 * Hook to fetch all contexts from local PowerSync database.
 */
export function useContexts(activeOnly = false) {
  let query = `
    SELECT c.*,
      (SELECT COUNT(*) FROM ActionItems a WHERE a.contextId = c.id AND a.status = 0) as activeActionCount
    FROM Contexts c
  `
  if (activeOnly) {
    query += ' WHERE c.isActive = 1'
  }
  query += ' ORDER BY c.sortOrder ASC, c.name ASC'

  const { data, isLoading, error } = useQuery<ContextRow>(query, [], {
    rowComparator: defaultRowComparator,
  })

  // Memoize to maintain stable reference when data hasn't changed
  const contexts = useMemo(() => data.map(mapRowToDto), [data])

  return {
    contexts,
    isLoading,
    error,
  }
}

/**
 * Hook to fetch active contexts only.
 */
export function useActiveContexts() {
  return useContexts(true)
}

/**
 * Hook to fetch a single context by ID.
 */
export function useContext(id: string) {
  const { data, isLoading, error } = useQuery<ContextRow>(
    `SELECT c.*,
      (SELECT COUNT(*) FROM ActionItems a WHERE a.contextId = c.id AND a.status = 0) as activeActionCount
    FROM Contexts c WHERE c.id = ?`,
    [id],
    { rowComparator: defaultRowComparator }
  )

  const context: Context | null = data[0] ? mapRowToDto(data[0]) : null

  return {
    context,
    isLoading,
    error,
  }
}

/**
 * Hook to create a new context.
 */
export function useCreateContext() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (dto: CreateContext) => {
    setIsPending(true)
    try {
      const id = crypto.randomUUID()
      await db.execute(
        `INSERT INTO Contexts (id, name, displayName, description, icon, isActive, sortOrder)
         VALUES (?, ?, ?, ?, ?, ?, ?)`,
        [
          id,
          dto.name,
          dto.displayName ?? null,
          dto.description ?? null,
          dto.icon ?? null,
          1, // isActive defaults to true for new contexts
          0, // sortOrder defaults to 0
        ]
      )
      return { id, ...dto }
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
 * Hook to update an existing context.
 */
export function useUpdateContext() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (dto: UpdateContext) => {
    setIsPending(true)
    try {
      await db.execute(
        `UPDATE Contexts
         SET name = ?, displayName = ?, description = ?, icon = ?, isActive = ?, sortOrder = ?
         WHERE id = ?`,
        [
          dto.name,
          dto.displayName ?? null,
          dto.description ?? null,
          dto.icon ?? null,
          dto.isActive ? 1 : 0,
          dto.sortOrder ?? 0,
          dto.id,
        ]
      )
      return dto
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
 * Hook to delete a context.
 */
export function useDeleteContext() {
  const db = usePowerSync()
  const [isPending, setIsPending] = useState(false)

  const mutate = async (id: string) => {
    setIsPending(true)
    try {
      await db.execute('DELETE FROM Contexts WHERE id = ?', [id])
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
