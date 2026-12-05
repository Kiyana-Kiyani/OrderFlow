import { apiGet, apiPost } from '@/lib/api'

export type Role = 'Admin' | 'Owner' | 'Courier' | 'Customer'

export type CurrentUser = {
  userId: string
  email: string | null
  roles: Role[]
}

type AuthResponse = {
  userId: string
  token: string
  refreshToken: string
}

export function login(email: string, password: string) {
  return apiPost<AuthResponse>('/api/v1/auth/login', { email, password })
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
