import { useQuery } from '@tanstack/react-query'
import { apiGet } from '@/lib/api'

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
