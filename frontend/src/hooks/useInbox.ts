import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { InboxItemDto, CreateInboxItemDto } from '@/types'

const API_URL = '/api/inbox'

/**
 * Hook to fetch all inbox items.
 */
export function useInboxItems() {
  const { data, isLoading, error } = useQuery({
    queryKey: ['inbox'],
    queryFn: async () => {
      const response = await fetch(API_URL)
      if (!response.ok) throw new Error('Failed to fetch inbox items')
      return response.json() as Promise<InboxItemDto[]>
    },
  })

  return {
    items: data ?? [],
    isLoading,
    error,
  }
}

/**
 * Hook to get inbox item count.
 */
export function useInboxCount() {
  const { items, isLoading, error } = useInboxItems()

  return {
    count: items.length,
    isLoading,
    error,
  }
}

/**
 * Hook to fetch a single inbox item by ID.
 */
export function useInboxItem(id: number) {
  const { data, isLoading, error } = useQuery({
    queryKey: ['inbox', id],
    queryFn: async () => {
      const response = await fetch(`${API_URL}/${id}`)
      if (!response.ok) throw new Error('Failed to fetch inbox item')
      return response.json() as Promise<InboxItemDto>
    },
    enabled: id > 0,
  })

  return {
    item: data ?? null,
    isLoading,
    error,
  }
}

/**
 * Hook to create a new inbox item.
 */
export function useCreateInboxItem() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (dto: CreateInboxItemDto) => {
      const response = await fetch(API_URL, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(dto),
      })
      if (!response.ok) throw new Error('Failed to create inbox item')
      return response.json()
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['inbox'] })
    },
  })
}

/**
 * Hook to delete an inbox item.
 */
export function useDeleteInboxItem() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (id: number) => {
      const response = await fetch(`${API_URL}/${id}`, {
        method: 'DELETE',
      })
      if (!response.ok) throw new Error('Failed to delete inbox item')
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['inbox'] })
    },
  })
}
