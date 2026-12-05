import { keepPreviousData, useQuery } from '@tanstack/react-query'
import type { OrderStatus, PagedResult, PaymentStatus } from '@/api/orders'
import { apiGet } from '@/lib/api'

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
