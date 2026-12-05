import type { ReactNode } from 'react'
import { render } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router'
import type { CurrentUser } from '@/api/auth'
import { AuthContext, type AuthContextValue } from '@/auth/AuthContext'

type Options = {
  auth?: Partial<AuthContextValue>
  path?: string
  route?: string
  extraRoutes?: ReactNode
}

export function renderWithAuth(ui: ReactNode, options: Options = {}) {
  const auth: AuthContextValue = {
    user: null,
    isLoading: false,
    signIn: async () => {},
    signUp: async () => {},
    signOut: async () => {},
    ...options.auth,
  }

  return render(
    <AuthContext.Provider value={auth}>
      <MemoryRouter initialEntries={[options.route ?? '/']}>
        <Routes>
          <Route path={options.path ?? '/'} element={ui} />
          {options.extraRoutes}
        </Routes>
      </MemoryRouter>
    </AuthContext.Provider>,
  )
}

export function testUser(roles: CurrentUser['roles']): CurrentUser {
  return { userId: 'user-1', email: 'test@example.com', roles }
}
