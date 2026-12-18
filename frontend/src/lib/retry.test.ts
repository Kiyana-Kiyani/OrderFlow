import { describe, expect, it } from 'vitest'
import { ApiError } from '@/lib/api'
import { shouldRetryQuery } from '@/lib/retry'

describe('shouldRetryQuery', () => {
  it('retries a timeout or network error', () => {
    expect(shouldRetryQuery(0, new DOMException('Timed out', 'TimeoutError'))).toBe(true)
    expect(shouldRetryQuery(0, new TypeError('Failed to fetch'))).toBe(true)
  })

  it('retries server errors while the server wakes up', () => {
    expect(shouldRetryQuery(0, new ApiError(503, 'Service Unavailable'))).toBe(true)
    expect(shouldRetryQuery(1, new ApiError(504, 'Gateway Timeout'))).toBe(true)
  })

  it('does not retry client errors', () => {
    expect(shouldRetryQuery(0, new ApiError(404, 'Not found'))).toBe(false)
    expect(shouldRetryQuery(0, new ApiError(403, 'Forbidden'))).toBe(false)
    expect(shouldRetryQuery(0, new ApiError(400, 'Bad request'))).toBe(false)
  })

  it('stops after three retries', () => {
    expect(shouldRetryQuery(2, new ApiError(503, 'Service Unavailable'))).toBe(true)
    expect(shouldRetryQuery(3, new ApiError(503, 'Service Unavailable'))).toBe(false)
  })
})
