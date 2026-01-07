import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useQuery as usePowerSyncQuery } from '@powersync/react'
import type { ReferenceItemDto, CreateReferenceItemDto, UpdateReferenceItemDto, TagDto } from '@/types'

const API_URL = '/api/reference'
const TAGS_API_URL = '/api/tags'

// Transform database row to ReferenceItemDto
function rowToReferenceItemDto(row: Record<string, unknown>): ReferenceItemDto {
  return {
    id: row.id as number,
    title: row.title as string,
    description: row.description as string | undefined,
    url: row.url as string | undefined,
    tags: row.tags ? JSON.parse(row.tags as string) : [],
    sourceDescription: row.sourceDescription as string | undefined,
    createdAt: row.createdAt as string,
    modifiedAt: row.modifiedAt as string | undefined,
  }
}

function rowToTagDto(row: Record<string, unknown>): TagDto {
  return {
    id: row.id as number,
    name: row.name as string,
    description: row.description as string | undefined,
    referenceCount: (row.referenceCount as number) ?? 0,
  }
}

/**
 * Hook to fetch all reference items.
 */
export function useReferenceItems(searchTerm?: string, tagId?: number) {
  let sql = 'SELECT * FROM reference_items'
  const params: unknown[] = []

  const conditions: string[] = []
  if (searchTerm) {
    conditions.push('(title LIKE ? OR description LIKE ?)')
    params.push(`%${searchTerm}%`, `%${searchTerm}%`)
  }
  if (tagId) {
    conditions.push('tags LIKE ?')
    params.push(`%"${tagId}"%`)
  }

  if (conditions.length > 0) {
    sql += ' WHERE ' + conditions.join(' AND ')
  }

  sql += ' ORDER BY modifiedAt DESC, createdAt DESC'

  const { data, isLoading, error } = usePowerSyncQuery<Record<string, unknown>>(sql, params)

  return {
    items: data?.map(rowToReferenceItemDto) ?? [],
    isLoading,
    error,
  }
}

/**
 * Hook to fetch a single reference item by ID.
 */
export function useReferenceItem(id: number) {
  const { data, isLoading, error } = usePowerSyncQuery<Record<string, unknown>>(
    'SELECT * FROM reference_items WHERE id = ?',
    [id]
  )

  return {
    item: data?.[0] ? rowToReferenceItemDto(data[0]) : null,
    isLoading,
    error,
  }
}

/**
 * Hook to fetch all tags.
 */
export function useTags() {
  const { data, isLoading, error } = usePowerSyncQuery<Record<string, unknown>>(
    'SELECT * FROM tags ORDER BY name'
  )

  return {
    tags: data?.map(rowToTagDto) ?? [],
    isLoading,
    error,
  }
}

/**
 * Hook to create a new reference item.
 */
export function useCreateReferenceItem() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (dto: CreateReferenceItemDto) => {
      const response = await fetch(API_URL, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(dto),
      })
      if (!response.ok) throw new Error('Failed to create reference item')
      return response.json()
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['reference'] })
    },
  })
}

/**
 * Hook to update a reference item.
 */
export function useUpdateReferenceItem() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (dto: UpdateReferenceItemDto) => {
      const response = await fetch(`${API_URL}/${dto.id}`, {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(dto),
      })
      if (!response.ok) throw new Error('Failed to update reference item')
      return response.json()
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['reference'] })
    },
  })
}

/**
 * Hook to delete a reference item.
 */
export function useDeleteReferenceItem() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (id: number) => {
      const response = await fetch(`${API_URL}/${id}`, {
        method: 'DELETE',
      })
      if (!response.ok) throw new Error('Failed to delete reference item')
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['reference'] })
    },
  })
}

/**
 * Hook to create a new tag.
 */
export function useCreateTag() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (name: string) => {
      const response = await fetch(TAGS_API_URL, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ name }),
      })
      if (!response.ok) throw new Error('Failed to create tag')
      return response.json()
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['tags'] })
    },
  })
}
