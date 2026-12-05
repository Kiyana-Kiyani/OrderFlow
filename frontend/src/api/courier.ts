import { useQuery } from '@tanstack/react-query'
import { apiGet, apiPost } from '@/lib/api'

export type VehicleType = 'Bicycle' | 'Scooter' | 'Motorcycle' | 'Car'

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
