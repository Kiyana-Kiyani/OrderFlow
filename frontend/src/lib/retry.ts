import { ApiError } from '@/lib/api'

const maxRetries = 3

export function shouldRetryQuery(failureCount: number, error: unknown) {
  if (failureCount >= maxRetries) {
    return false
  }
  if (error instanceof ApiError) {
    return error.status === 408 || error.status >= 500
  }
  return true
}
