import { apiPost } from '@/lib/api'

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
