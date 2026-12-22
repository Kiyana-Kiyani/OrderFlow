import { useQuery } from '@tanstack/react-query'
import { apiGet, apiPost } from '@/lib/api'
import { coldStartRetryDelay, shouldRetryDuringColdStart } from '@/lib/retry'

export type Role = 'Admin' | 'Owner' | 'Courier' | 'Customer'

export type DemoRole = 'Customer' | 'Owner' | 'Courier'

export type CurrentUser = {
  userId: string
  email: string | null
  roles: Role[]
  isDemo: boolean
}

export type DemoAddress = {
  address: string
  latitude: number
  longitude: number
}

export type AuthOptions = {
  registrationEnabled: boolean
  demoEnabled: boolean
  demoAddresses: DemoAddress[]
  demoCourierLocation: { latitude: number; longitude: number }
}

type AuthResponse = {
  userId: string
  token: string
  refreshToken: string
}

export function login(email: string, password: string) {
  return apiPost<AuthResponse>('/api/v1/auth/login', { email, password })
}

export function demoLogin(role: DemoRole) {
  return apiPost<AuthResponse>('/api/v1/auth/demo', { role })
}

export function register(email: string, password: string) {
  return apiPost<AuthResponse>('/api/v1/auth/register', { email, password })
}

export function logout() {
  return apiPost<void>('/api/v1/auth/logout')
}

export function getCurrentUser() {
  return apiGet<CurrentUser>('/api/v1/auth/me')
}

export function getAuthOptions() {
  return apiGet<AuthOptions>('/api/v1/auth/options')
}

export function useAuthOptions() {
  return useQuery({
    queryKey: ['auth', 'options'],
    queryFn: getAuthOptions,
    staleTime: Infinity,
    retry: shouldRetryDuringColdStart,
    retryDelay: coldStartRetryDelay,
  })
}
