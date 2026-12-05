import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Route } from 'react-router'
import { describe, expect, it, vi } from 'vitest'
import { ApiError } from '@/lib/api'
import { LoginPage } from '@/pages/LoginPage'
import { renderWithAuth } from '@/test/renderWithAuth'

describe('LoginPage', () => {
  it('signs in with the typed email and password', async () => {
    const signIn = vi.fn().mockResolvedValue(undefined)
    renderWithAuth(<LoginPage />, {
      auth: { signIn },
      path: '/login',
      route: '/login',
      extraRoutes: <Route path="/restaurants" element={<p>Restaurants page</p>} />,
    })

    await userEvent.type(screen.getByLabelText('Email'), 'customer@example.com')
    await userEvent.type(screen.getByLabelText('Password'), 'Secret123')
    await userEvent.click(screen.getByRole('button', { name: 'Sign in' }))

    expect(signIn).toHaveBeenCalledWith('customer@example.com', 'Secret123')
    expect(await screen.findByText('Restaurants page')).toBeInTheDocument()
  })

  it('shows the error message from the API', async () => {
    const signIn = vi.fn().mockRejectedValue(new ApiError(401, 'Invalid email or password.'))
    renderWithAuth(<LoginPage />, { auth: { signIn }, path: '/login', route: '/login' })

    await userEvent.type(screen.getByLabelText('Email'), 'customer@example.com')
    await userEvent.type(screen.getByLabelText('Password'), 'wrong')
    await userEvent.click(screen.getByRole('button', { name: 'Sign in' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Invalid email or password.')
  })
})
