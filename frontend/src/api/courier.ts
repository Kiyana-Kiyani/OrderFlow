import { useQuery } from '@tanstack/react-query'
import type { OrderStatus } from '@/api/orders'
import { apiGet, apiPost, apiPut } from '@/lib/api'

export const vehicleTypes = ['Bicycle', 'Scooter', 'Motorcycle', 'Car'] as const

export type VehicleType = (typeof vehicleTypes)[number]

export type CourierProfile = {
  courierId: string
  name: string
  vehicleType: VehicleType
  isAvailable: boolean
}

export function useCourierProfile() {
  return useQuery({
    queryKey: ['courier', 'profile'],
    queryFn: () => apiGet<CourierProfile>('/api/v1/couriers/me'),
  })
}

export function toggleAvailability() {
  return apiPost<void>('/api/v1/couriers/toggle-availability')
}

export type AvailableJob = {
  orderId: string
  restaurantId: string
  restaurantName: string
  restaurantAddress: string
  customerAddress: string
  totalAmount: number
  createdAtUtc: string
}

export function useAvailableJobs(enabled: boolean) {
  return useQuery({
    queryKey: ['courier', 'jobs'],
    queryFn: () => apiGet<AvailableJob[]>('/api/v1/couriers/available-jobs'),
    enabled,
    refetchInterval: 30_000,
  })
}

export function acceptJob(orderId: string) {
  return apiPost<void>(`/api/v1/couriers/orders/${orderId}/accept`)
}

export type Delivery = {
  orderId: string
  status: OrderStatus
  restaurantName: string
  restaurantAddress: string
  customerAddress: string
  totalAmount: number
  createdAtUtc: string
}

export function useMyDeliveries() {
  return useQuery({
    queryKey: ['courier', 'deliveries'],
    queryFn: () => apiGet<Delivery[]>('/api/v1/couriers/me/deliveries'),
  })
}

export type DeliveryAction = 'pickup' | 'complete'

export function nextDeliveryAction(status: OrderStatus): DeliveryAction | null {
  if (status === 'ReadyForPickup') {
    return 'pickup'
  }
  if (status === 'OutForDelivery') {
    return 'complete'
  }
  return null
}

export function runDeliveryAction(orderId: string, action: DeliveryAction) {
  return apiPost<void>(`/api/v1/couriers/orders/${orderId}/${action}`)
}

export function updateLocation(latitude: number, longitude: number) {
  return apiPost<void>('/api/v1/couriers/update-location', { latitude, longitude })
}

export function updateCourierProfile(name: string, vehicleType: VehicleType) {
  return apiPut<void>('/api/v1/couriers/profile', { name, vehicleType })
}
