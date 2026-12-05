import { useEffect, useState, type ReactNode } from 'react'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { getCurrentUser, login, logout, register } from '@/api/auth'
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

  async function signIn(email: string, password: string) {
    const result = await login(email, password)
    saveTokens({ accessToken: result.token, refreshToken: result.refreshToken })
    await queryClient.fetchQuery({ queryKey: ['currentUser'], queryFn: getCurrentUser })
    setHasTokens(true)
  }

  async function signUp(email: string, password: string) {
    const result = await register(email, password)
    saveTokens({ accessToken: result.token, refreshToken: result.refreshToken })
    await queryClient.fetchQuery({ queryKey: ['currentUser'], queryFn: getCurrentUser })
    setHasTokens(true)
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
      value={{ user: hasTokens ? (user ?? null) : null, isLoading, signIn, signOut, signUp }}
    >
      {children}
    </AuthContext.Provider>
  )
}
