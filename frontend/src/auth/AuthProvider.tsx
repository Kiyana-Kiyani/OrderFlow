import { useEffect, useState, type ReactNode } from 'react'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { demoLogin, getCurrentUser, login, logout, register, type DemoRole } from '@/api/auth'
import { AuthContext } from '@/auth/AuthContext'
import { setSessionExpiredHandler } from '@/lib/api'
import { clearTokens, getTokens, saveTokens } from '@/lib/tokens'

export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient()
  const [hasTokens, setHasTokens] = useState(() => getTokens() !== null)

  useEffect(() => {
    setSessionExpiredHandler(() => {
      setHasTokens(false)
      queryClient.clear()
    })
  }, [queryClient])

  const { data: user, isLoading } = useQuery({
    queryKey: ['currentUser'],
    queryFn: getCurrentUser,
    enabled: hasTokens,
    retry: false,
  })

  async function startSession(result: { token: string; refreshToken: string }) {
    saveTokens({ accessToken: result.token, refreshToken: result.refreshToken })
    await queryClient.fetchQuery({
      queryKey: ['currentUser'],
      queryFn: getCurrentUser,
      staleTime: 0,
    })
    setHasTokens(true)
    void queryClient.resetQueries({
      predicate: (query) => !['auth', 'currentUser'].includes(String(query.queryKey[0])),
    })
  }

  async function signIn(email: string, password: string) {
    await startSession(await login(email, password))
  }

  async function signUp(email: string, password: string) {
    await startSession(await register(email, password))
  }

  async function signInDemo(role: DemoRole) {
    await startSession(await demoLogin(role))
  }

  async function signOut() {
    try {
      await logout()
    } finally {
      clearTokens()
      setHasTokens(false)
      queryClient.clear()
    }
  }

  return (
    <AuthContext.Provider
      value={{
        user: hasTokens ? (user ?? null) : null,
        isLoading,
        signIn,
        signOut,
        signUp,
        signInDemo,
      }}
    >
      {children}
    </AuthContext.Provider>
  )
}
