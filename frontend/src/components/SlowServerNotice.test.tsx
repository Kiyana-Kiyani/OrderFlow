import { act, render, screen } from '@testing-library/react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { SlowServerNotice } from '@/components/SlowServerNotice'

function renderWithRequest(requestMs: number) {
  const client = new QueryClient()
  client.fetchQuery({
    queryKey: ['slow'],
    queryFn: () => new Promise((resolve) => setTimeout(() => resolve('done'), requestMs)),
  })
  render(
    <QueryClientProvider client={client}>
      <SlowServerNotice delayMs={5000} />
    </QueryClientProvider>,
  )
}

beforeEach(() => {
  vi.useFakeTimers()
})

afterEach(() => {
  vi.useRealTimers()
})

describe('SlowServerNotice', () => {
  it('shows the notice when a request takes longer than the delay', async () => {
    renderWithRequest(30_000)

    await act(() => vi.advanceTimersByTimeAsync(5_000))

    expect(screen.getByRole('status')).toHaveTextContent('Waking up the server')
  })

  it('stays hidden when the request is fast', async () => {
    renderWithRequest(1_000)

    await act(() => vi.advanceTimersByTimeAsync(6_000))

    expect(screen.queryByRole('status')).not.toBeInTheDocument()
  })
})
