import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Route } from 'react-router'
import { describe, expect, it, vi } from 'vitest'
import { DemoPicker } from '@/components/DemoPicker'
import { renderWithAuth } from '@/test/renderWithAuth'

describe('DemoPicker', () => {
  it('shows nothing when the server has no demo', () => {
    renderWithAuth(<DemoPicker />)

    expect(screen.queryByRole('button', { name: /Try as/ })).not.toBeInTheDocument()
  })

  it('keeps the buttons and offers a retry when the server does not answer', async () => {
    const options = {
      registrationEnabled: false,
      demoEnabled: true,
      demoAddresses: [],
      demoCourierLocation: { latitude: 52.515, longitude: 13.415 },
    }
    const fetchMock = vi
      .spyOn(globalThis, 'fetch')
      .mockResolvedValueOnce(new Response(JSON.stringify({ title: 'Not ready' }), { status: 400 }))
      .mockResolvedValueOnce(
        new Response(JSON.stringify(options), {
          status: 200,
          headers: { 'Content-Type': 'application/json' },
        }),
      )
    renderWithAuth(<DemoPicker />, { authOptions: null })

    expect(await screen.findByText(/The server is still starting/)).toBeInTheDocument()
    expect(screen.getAllByRole('button', { name: /Try as/ })).toHaveLength(3)
    await userEvent.click(screen.getByRole('button', { name: 'Try again' }))

    expect(await screen.findByRole('button', { name: /Try as Courier/ })).toBeEnabled()
    expect(fetchMock).toHaveBeenCalledTimes(2)
    fetchMock.mockRestore()
  })

  it('starts a demo session and opens the page for that role', async () => {
    const signInDemo = vi.fn().mockResolvedValue(undefined)
    renderWithAuth(<DemoPicker />, {
      auth: { signInDemo },
      authOptions: { demoEnabled: true },
      extraRoutes: <Route path="/courier" element={<p>Courier page</p>} />,
    })

    expect(screen.getAllByRole('button', { name: /Try as/ })).toHaveLength(3)
    await userEvent.click(screen.getByRole('button', { name: /Try as Courier/ }))

    expect(signInDemo).toHaveBeenCalledWith('Courier')
    expect(await screen.findByText('Courier page')).toBeInTheDocument()
  })
})
