import { keepPreviousData, useQuery } from '@tanstack/react-query'
import type { OrderStatus, PagedResult, PaymentStatus } from '@/api/orders'
import { apiGet, apiPost } from '@/lib/api'

export type RestaurantOrder = {
  orderId: string
  status: OrderStatus
  payment: PaymentStatus
  totalAmount: number
  itemCount: number
  customerAddress: string
  courierUserId: string | null
  createdAtUtc: string
}

export function useRestaurantOrders(
  restaurantId: string,
  status: OrderStatus | null,
  page: number,
  pageSize: number,
) {
  const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) })
  if (status) {
    params.set('status', status)
  }

  return useQuery({
    queryKey: ['owner', 'restaurants', restaurantId, 'orders', { status, page, pageSize }],
    queryFn: () =>
      apiGet<PagedResult<RestaurantOrder>>(`/api/v1/restaurants/${restaurantId}/orders?${params}`),
    placeholderData: keepPreviousData,
  })
}

export type OwnerAction = 'accept' | 'reject' | 'ready'

export function availableActions(order: Pick<RestaurantOrder, 'status'>): OwnerAction[] {
  switch (order.status) {
    case 'Created':
      return ['accept', 'reject']
    case 'Preparing':
      return ['ready']
    default:
      return []
  }
}

export function runOwnerAction(orderId: string, action: OwnerAction, reason?: string) {
  const base = `/api/v1/restaurants/orders/${orderId}`
  switch (action) {
    case 'accept':
      return apiPost<void>(`${base}/preparing`)
    case 'reject':
      return apiPost<void>(`${base}/reject`, { reason: reason || null })
    case 'ready':
      return apiPost<void>(`${base}/ready-for-pickup`)
  }
}
