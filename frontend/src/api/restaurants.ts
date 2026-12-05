import { useQuery } from '@tanstack/react-query'
import { apiGet } from '@/lib/api'

export type Restaurant = {
  id: string
  name: string
  address: string
  description: string | null
  isActive: boolean
}

export function useRestaurants() {
  return useQuery({
    queryKey: ['restaurants'],
    queryFn: () => apiGet<Restaurant[]>('/api/v1/restaurants'),
  })
}

export function useRestaurant(id: string) {
  return useQuery({
    queryKey: ['restaurants', id],
    queryFn: () => apiGet<Restaurant>(`/api/v1/restaurants/${id}`),
  })
}

export function useMyRestaurants() {
  return useQuery({
    queryKey: ['owner', 'restaurants'],
    queryFn: () => apiGet<Restaurant[]>('/api/v1/restaurants/mine'),
  })
}
