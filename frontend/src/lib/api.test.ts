import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError, apiGet, apiPost, setSessionExpiredHandler } from '@/lib/api'
import { getTokens, saveTokens } from '@/lib/tokens'

function json(status: number, body: unknown) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })
}

const fetchMock = vi.fn<typeof fetch>()

beforeEach(() => {
  vi.stubGlobal('fetch', fetchMock)
  saveTokens({ accessToken: 'old-access', refreshToken: 'old-refresh' })
})

afterEach(() => {
  vi.unstubAllGlobals()
  fetchMock.mockReset()
})

function isRefresh(input: Parameters<typeof fetch>[0]) {
  return String(input).endsWith('/api/v1/auth/refresh')
}

describe('apiGet token refresh', () => {
  it('refreshes the token on 401 and retries the request', async () => {
    fetchMock.mockImplementation(async (input, init) => {
      if (isRefresh(input)) {
        return json(200, { userId: 'u1', token: 'new-access', refreshToken: 'new-refresh' })
      }
      const auth = new Headers(init?.headers).get('Authorization')
      return auth === 'Bearer new-access' ? json(200, ['ok']) : json(401, {})
    })

    const result = await apiGet<string[]>('/api/v1/restaurants')

    expect(result).toEqual(['ok'])
    expect(getTokens()).toEqual({ accessToken: 'new-access', refreshToken: 'new-refresh' })
  })

  it('refreshes only once when parallel requests get 401', async () => {
    fetchMock.mockImplementation(async (input, init) => {
      if (isRefresh(input)) {
        return json(200, { userId: 'u1', token: 'new-access', refreshToken: 'new-refresh' })
      }
      const auth = new Headers(init?.headers).get('Authorization')
      return auth === 'Bearer new-access' ? json(200, []) : json(401, {})
    })

    await Promise.all([apiGet('/api/v1/a'), apiGet('/api/v1/b'), apiGet('/api/v1/c')])

    const refreshCalls = fetchMock.mock.calls.filter(([input]) => isRefresh(input))
    expect(refreshCalls).toHaveLength(1)
  })

  it('signs out when the refresh fails', async () => {
    const onExpired = vi.fn()
    setSessionExpiredHandler(onExpired)
    fetchMock.mockImplementation(async () => json(401, { title: 'Unauthorized' }))

    await expect(apiGet('/api/v1/auth/me')).rejects.toBeInstanceOf(ApiError)

    expect(getTokens()).toBeNull()
    expect(onExpired).toHaveBeenCalledOnce()
  })
})

describe('request time limit', () => {
  it('gives GET requests a time limit', async () => {
    fetchMock.mockResolvedValue(json(200, []))

    await apiGet('/api/v1/restaurants')

    expect(fetchMock.mock.calls[0][1]?.signal).toBeInstanceOf(AbortSignal)
  })

  it('never puts a time limit on writes, so an order is not sent twice', async () => {
    fetchMock.mockResolvedValue(json(201, { id: 'o1' }))

    await apiPost('/api/v1/orders', {})

    expect(fetchMock.mock.calls[0][1]?.signal).toBeUndefined()
  })
})
