import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { apiGet, apiPost } from '@/lib/api'

export type OrderStatus =
  'Created' | 'Preparing' | 'ReadyForPickup' | 'OutForDelivery' | 'Delivered' | 'Cancelled'

export type PlaceOrderRequest = {
  restaurantId: string
  items: { menuItemId: string; quantity: number }[]
  customerAddress: string
  customerLatitude: number
  customerLongitude: number
}

export type PlaceOrderResponse = {
  orderId: string
  status: OrderStatus
  totalAmount: number
  createdAtUtc: string
}

export function placeOrder(request: PlaceOrderRequest) {
  return apiPost<PlaceOrderResponse>('/api/v1/orders', request)
}

export type PaymentStatus = 'Pending' | 'Succeeded' | 'Failed' | 'RefundRequired'

export type OrderTimeline = {
  paidAtUtc: string | null
  acceptedAtUtc: string | null
  readyAtUtc: string | null
  courierAssignedAtUtc: string | null
  pickedUpAtUtc: string | null
  deliveredAtUtc: string | null
  cancelledAtUtc: string | null
}

export type OrderItem = {
  menuItemId: string
  menuItemName: string
  quantity: number
  unitPrice: number
  lineTotal: number
}

export type OrderDetails = {
  orderId: string
  restaurantId: string
  restaurantName: string
  status: OrderStatus
  payment: PaymentStatus
  totalAmount: number
  createdAtUtc: string
  customerAddress: string
  courierUserId: string | null
  timeline: OrderTimeline
  items: OrderItem[]
}

export function useOrder(orderId: string) {
  return useQuery({
    queryKey: ['orders', orderId],
    queryFn: () => apiGet<OrderDetails>(`/api/v1/orders/${orderId}`),
  })
}

export type PagedResult<T> = {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

export type OrderSummary = {
  orderId: string
  restaurantId: string
  restaurantName: string
  status: OrderStatus
  totalAmount: number
  createdAtUtc: string
}

export function useMyOrders(page: number, pageSize: number) {
  return useQuery({
    queryKey: ['orders', 'mine', { page, pageSize }],
    queryFn: () =>
      apiGet<PagedResult<OrderSummary>>(
        `/api/v1/orders/my-orders?page=${page}&pageSize=${pageSize}`,
      ),
    placeholderData: keepPreviousData,
  })
}

export function cancelOrder(orderId: string) {
  return apiPost<void>(`/api/v1/orders/${orderId}/cancel`)
}

export function canCancel(order: Pick<OrderDetails, 'status' | 'payment'>) {
  return order.status === 'Created' && order.payment !== 'Succeeded'
}
