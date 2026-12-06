import { useQuery } from '@tanstack/react-query'
import { apiGet, apiPatch, apiPost } from '@/lib/api'

export type MenuItem = {
  id: string
  name: string
  description: string | null
  price: number
  isAvailable: boolean
}

export function useMenuItems(restaurantId: string) {
  return useQuery({
    queryKey: ['restaurants', restaurantId, 'menu-items'],
    queryFn: () => apiGet<MenuItem[]>(`/api/v1/restaurants/${restaurantId}/menu-items`),
  })
}

export type NewMenuItem = {
  name: string
  price: number
  description: string | null
}

export function addMenuItem(restaurantId: string, item: NewMenuItem) {
  return apiPost<{ menuItemId: string }>(`/api/v1/restaurants/${restaurantId}/menu-items`, item)
}

export function changeMenuItemPrice(restaurantId: string, menuItemId: string, price: number) {
  return apiPatch<void>(`/api/v1/restaurants/${restaurantId}/menu-items/${menuItemId}/price`, price)
}

export function setMenuItemAvailable(restaurantId: string, menuItemId: string, available: boolean) {
  const action = available ? 'available' : 'unavailable'
  return apiPatch<void>(`/api/v1/restaurants/${restaurantId}/menu-items/${menuItemId}/${action}`)
}
