import { useState } from 'react'
import { useNavigate } from 'react-router'
import type { CurrentUser, DemoRole } from '@/api/auth'
import { useAuth } from '@/auth/AuthContext'
import { ApiError } from '@/lib/api'
import { demoRoleOf, demoRoles } from '@/lib/demo'

export function DemoBanner({ user }: { user: CurrentUser }) {
  const { signInDemo } = useAuth()
  const navigate = useNavigate()
  const [pending, setPending] = useState<DemoRole | null>(null)
  const [error, setError] = useState<string | null>(null)
  const current = demoRoleOf(user.roles)

  if (!current) {
    return null
  }

  async function switchTo(role: DemoRole, home: string) {
    setPending(role)
    setError(null)
    try {
      await signInDemo(role)
      navigate(home)
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not switch. Please try again.')
    } finally {
      setPending(null)
    }
  }

  return (
    <div className="border-b bg-brand/10">
      <div className="mx-auto flex max-w-5xl flex-wrap items-center gap-x-4 gap-y-2 px-4 py-2 text-sm sm:px-6">
        <p>
          <span className="font-semibold">Demo: you are the {current.label.toLowerCase()}.</span>{' '}
          <span className="text-muted-foreground">{current.nextStep}</span>
        </p>
        <div className="ml-auto flex items-center gap-2">
          <span className="text-muted-foreground">Switch to</span>
          {demoRoles
            .filter((info) => info.role !== current.role)
            .map((info) => (
              <button
                key={info.role}
                type="button"
                disabled={pending !== null}
                onClick={() => switchTo(info.role, info.home)}
                className="flex items-center gap-1 rounded-full border bg-card px-3 py-1 font-medium transition hover:border-primary disabled:opacity-60"
              >
                <info.icon className="size-3.5 text-primary" aria-hidden="true" />
                {pending === info.role ? 'Switching…' : info.label}
              </button>
            ))}
        </div>
        {error && (
          <p role="alert" className="w-full text-destructive">
            {error}
          </p>
        )}
      </div>
    </div>
  )
}
