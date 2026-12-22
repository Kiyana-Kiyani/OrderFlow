import { ApiError } from '@/lib/api'

const maxRetries = 3

export function shouldRetryQuery(failureCount: number, error: unknown) {
  return failureCount < maxRetries && isTemporaryError(error)
}

const coldStartRetries = 8

export function shouldRetryDuringColdStart(failureCount: number, error: unknown) {
  return failureCount < coldStartRetries && isTemporaryError(error)
}

export function coldStartRetryDelay(attempt: number) {
  return Math.min(1000 * 2 ** attempt, 10000)
}

function isTemporaryError(error: unknown) {
  if (error instanceof ApiError) {
    return error.status === 408 || error.status >= 500
  }
  return true
}
