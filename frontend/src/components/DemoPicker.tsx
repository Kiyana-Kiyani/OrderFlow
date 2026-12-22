import { useState } from 'react'
import { useNavigate } from 'react-router'
import { useAuthOptions, type DemoRole } from '@/api/auth'
import { useAuth } from '@/auth/AuthContext'
import { ApiError } from '@/lib/api'
import { cn } from '@/lib/utils'
import { demoRoles } from '@/lib/demo'

type Props = { title?: string; stacked?: boolean; className?: string }

export function DemoPicker({
  title = 'Try the demo, no sign-up needed',
  stacked = false,
  className,
}: Props) {
  const {
    data: options,
    isPending: isLoadingOptions,
    isError: optionsFailed,
    isFetching: isRetryingOptions,
    refetch: retryOptions,
  } = useAuthOptions()
  const { signInDemo } = useAuth()
  const navigate = useNavigate()
  const [pending, setPending] = useState<DemoRole | null>(null)
  const [error, setError] = useState<string | null>(null)

  if (options && !options.demoEnabled) {
    return null
  }

  async function start(role: DemoRole, home: string) {
    setPending(role)
    setError(null)
    try {
      await signInDemo(role)
      navigate(home)
    } catch (err) {
      setError(
        err instanceof ApiError ? err.message : 'Could not start the demo. Please try again.',
      )
    } finally {
      setPending(null)
    }
  }

  return (
    <section
      aria-labelledby="demo-title"
      aria-busy={isLoadingOptions}
      className={cn('flex w-full flex-col gap-3', className)}
    >
      <h2 id="demo-title" className="text-sm font-semibold">
        {title}
      </h2>
      <div className={stacked ? 'grid gap-2' : 'grid gap-3 sm:grid-cols-3'}>
        {demoRoles.map((info) => (
          <button
            key={info.role}
            type="button"
            disabled={pending !== null || !options}
            onClick={() => start(info.role, info.home)}
            className="flex flex-col items-start gap-1 rounded-xl border bg-card p-4 text-left transition hover:-translate-y-0.5 hover:border-primary hover:shadow-md focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none disabled:opacity-60"
          >
            <span className="flex items-center gap-2 font-semibold">
              <info.icon className="size-4 text-primary" aria-hidden="true" />
              {pending === info.role ? 'Starting…' : `Try as ${info.label}`}
            </span>
            <span className="text-sm text-muted-foreground">{info.text}</span>
          </button>
        ))}
      </div>
      {isLoadingOptions && (
        <p className="text-sm text-muted-foreground">Waking up the server, one moment…</p>
      )}
      {optionsFailed && (
        <div role="alert" className="flex flex-wrap items-center gap-3 text-sm">
          <span className="text-muted-foreground">
            The server is still starting. On the free plan this can take a minute or two.
          </span>
          <button
            type="button"
            disabled={isRetryingOptions}
            onClick={() => retryOptions()}
            className="font-medium underline disabled:opacity-60"
          >
            {isRetryingOptions ? 'Trying…' : 'Try again'}
          </button>
        </div>
      )}
      {error && (
        <p role="alert" className="text-sm text-destructive">
          {error}
        </p>
      )}
    </section>
  )
}
