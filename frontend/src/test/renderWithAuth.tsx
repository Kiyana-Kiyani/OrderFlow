import type { ReactNode } from 'react'
import { render } from '@testing-library/react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { MemoryRouter, Route, Routes } from 'react-router'
import type { AuthOptions, CurrentUser } from '@/api/auth'
import { AuthContext, type AuthContextValue } from '@/auth/AuthContext'

type Options = {
  auth?: Partial<AuthContextValue>
  path?: string
  route?: string
  extraRoutes?: ReactNode
  authOptions?: Partial<AuthOptions> | null
}

export const defaultAuthOptions: AuthOptions = {
  registrationEnabled: true,
  demoEnabled: false,
  demoAddresses: [],
  demoCourierLocation: { latitude: 52.515, longitude: 13.415 },
}

export function renderWithAuth(ui: ReactNode, options: Options = {}) {
  const auth: AuthContextValue = {
    user: null,
    isLoading: false,
    signIn: async () => {},
    signUp: async () => {},
    signOut: async () => {},
    signInDemo: async () => {},
    ...options.auth,
  }

  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  if (options.authOptions !== null) {
    queryClient.setQueryData(['auth', 'options'], { ...defaultAuthOptions, ...options.authOptions })
  }

  return render(
    <QueryClientProvider client={queryClient}>
      <AuthContext.Provider value={auth}>
        <MemoryRouter initialEntries={[options.route ?? '/']}>
          <Routes>
            <Route path={options.path ?? '/'} element={ui} />
            {options.extraRoutes}
          </Routes>
        </MemoryRouter>
      </AuthContext.Provider>
    </QueryClientProvider>,
  )
}

export function testUser(roles: CurrentUser['roles']): CurrentUser {
  return { userId: 'user-1', email: 'test@example.com', roles, isDemo: false }
}
