import type { ReactNode } from 'react'
import { Navigate, useLocation } from 'react-router'
import type { Role } from '@/api/auth'
import { useAuth } from '@/auth/AuthContext'

type Props = {
  roles?: Role[]
  children: ReactNode
}

export function RequireAuth({ roles, children }: Props) {
  const { user, isLoading } = useAuth()
  const location = useLocation()

  if (isLoading) {
    return <p className="text-muted-foreground py-12">Loading…</p>
  }

  if (!user) {
    return <Navigate to="/login" replace state={{ from: location.pathname }} />
  }

  if (roles && !roles.some((role) => user.roles.includes(role))) {
    return (
      <section className="py-12">
        <h1 className="text-2xl font-semibold">Not allowed</h1>
        <p className="text-muted-foreground mt-2">Your account cannot open this page.</p>
      </section>
    )
  }

  return children
}
