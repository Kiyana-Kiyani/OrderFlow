import { clearTokens, getTokens, saveTokens } from '@/lib/tokens'

const baseUrl = import.meta.env.VITE_API_URL ?? ''

export const readTimeoutMs = 20_000

type ProblemDetails = {
  title?: string
  detail?: string
  errors?: Record<string, string[]>
}

export class ApiError extends Error {
  readonly status: number
  readonly fieldErrors: Record<string, string[]>

  constructor(status: number, message: string, fieldErrors: Record<string, string[]> = {}) {
    super(message)
    this.status = status
    this.fieldErrors = fieldErrors
  }
}

type RefreshResponse = {
  token: string
  refreshToken: string
}

let refreshInFlight: Promise<boolean> | null = null
let onSessionExpired: () => void = () => {}

export function setSessionExpiredHandler(handler: () => void) {
  onSessionExpired = handler
}

function send(method: string, path: string, body?: unknown) {
  const headers: Record<string, string> = {}
  const tokens = getTokens()

  if (tokens) {
    headers.Authorization = `Bearer ${tokens.accessToken}`
  }
  if (body !== undefined) {
    headers['Content-Type'] = 'application/json'
  }

  return fetch(`${baseUrl}${path}`, {
    method,
    headers,
    body: body === undefined ? undefined : JSON.stringify(body),
    signal: method === 'GET' ? AbortSignal.timeout(readTimeoutMs) : undefined,
  })
}

async function refreshTokens(): Promise<boolean> {
  const tokens = getTokens()
  if (!tokens) {
    return false
  }

  const response = await fetch(`${baseUrl}/api/v1/auth/refresh`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ expiredToken: tokens.accessToken, refreshToken: tokens.refreshToken }),
  })

  if (!response.ok) {
    return false
  }

  const result = (await response.json()) as RefreshResponse
  saveTokens({ accessToken: result.token, refreshToken: result.refreshToken })
  return true
}

function refreshOnce(): Promise<boolean> {
  refreshInFlight ??= refreshTokens()
    .catch(() => false)
    .finally(() => {
      refreshInFlight = null
    })
  return refreshInFlight
}

async function request<T>(method: string, path: string, body?: unknown): Promise<T> {
  let response = await send(method, path, body)

  if (response.status === 401 && getTokens() && !path.startsWith('/api/v1/auth/login')) {
    if (await refreshOnce()) {
      response = await send(method, path, body)
    } else {
      clearTokens()
      onSessionExpired()
    }
  }

  if (!response.ok) {
    throw await toApiError(response)
  }

  if (response.status === 204) {
    return undefined as T
  }

  return (await response.json()) as T
}

async function toApiError(response: Response): Promise<ApiError> {
  const problem = (await response.json().catch(() => ({}))) as ProblemDetails
  const message = problem.detail ?? problem.title ?? `Request failed with status ${response.status}`
  return new ApiError(response.status, message, problem.errors)
}

export function apiGet<T>(path: string) {
  return request<T>('GET', path)
}

export function apiPost<T>(path: string, body?: unknown) {
  return request<T>('POST', path, body)
}

export function apiPatch<T>(path: string, body?: unknown) {
  return request<T>('PATCH', path, body)
}

export function apiPut<T>(path: string, body?: unknown) {
  return request<T>('PUT', path, body)
}
