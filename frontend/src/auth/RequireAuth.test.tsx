import { screen } from '@testing-library/react'
import { Route } from 'react-router'
import { describe, expect, it } from 'vitest'
import { RequireAuth } from '@/auth/RequireAuth'
import { renderWithAuth, testUser } from '@/test/renderWithAuth'

function renderOwnerPage(user: ReturnType<typeof testUser> | null) {
  return renderWithAuth(
    <RequireAuth roles={['Owner']}>
      <p>Owner page</p>
    </RequireAuth>,
    {
      auth: { user },
      path: '/owner',
      route: '/owner',
      extraRoutes: <Route path="/login" element={<p>Login page</p>} />,
    },
  )
}

describe('RequireAuth', () => {
  it('sends signed-out users to the login page', () => {
    renderOwnerPage(null)

    expect(screen.getByText('Login page')).toBeInTheDocument()
    expect(screen.queryByText('Owner page')).not.toBeInTheDocument()
  })

  it('blocks users without the required role', () => {
    renderOwnerPage(testUser(['Customer']))

    expect(screen.getByText('Not allowed')).toBeInTheDocument()
    expect(screen.queryByText('Owner page')).not.toBeInTheDocument()
  })

  it('shows the page to users with the required role', () => {
    renderOwnerPage(testUser(['Owner']))

    expect(screen.getByText('Owner page')).toBeInTheDocument()
  })
})
