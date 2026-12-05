import { useQuery } from '@tanstack/react-query'
import { apiGet, apiPatch } from '@/lib/api'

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

export function setRestaurantOpen(id: string, open: boolean) {
  return apiPatch<void>(`/api/v1/restaurants/${id}/${open ? 'activate' : 'deactivate'}`)
}

export function changeRestaurantName(id: string, name: string) {
  return apiPatch<void>(`/api/v1/restaurants/${id}/name`, name)
}

export function changeRestaurantDescription(id: string, description: string) {
  return apiPatch<void>(`/api/v1/restaurants/${id}/description`, description)
}
