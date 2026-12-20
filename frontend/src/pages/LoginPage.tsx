import { useState, type FormEvent } from 'react'
import { Bike, ChefHat, Radio, UtensilsCrossed } from 'lucide-react'
import { Link, Navigate, useLocation, useNavigate } from 'react-router'
import { useAuth } from '@/auth/AuthContext'
import { DemoPicker } from '@/components/DemoPicker'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { ApiError } from '@/lib/api'

export function LoginPage() {
  const { user, signIn } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const from = (location.state as { from?: string } | null)?.from ?? '/restaurants'
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [isSubmitting, setIsSubmitting] = useState(false)

  if (user) {
    return <Navigate to={from} replace />
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)
    setIsSubmitting(true)

    try {
      await signIn(email, password)
      navigate(from, { replace: true })
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Something went wrong. Please try again.')
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <section className="py-10 md:py-16">
      <div className="mx-auto grid max-w-4xl overflow-hidden rounded-2xl border bg-card shadow-sm md:grid-cols-2">
        <div className="relative hidden flex-col justify-between gap-10 overflow-hidden bg-gradient-to-br from-primary to-orange-800 p-10 text-white md:flex">
          <span className="absolute -top-16 -right-16 size-56 rounded-full bg-white/10" />
          <span className="absolute -bottom-20 -left-10 size-64 rounded-full bg-white/10" />
          <span className="relative flex size-12 items-center justify-center rounded-xl bg-white/20">
            <UtensilsCrossed className="size-6" />
          </span>
          <div className="relative">
            <p className="font-display text-3xl font-semibold tracking-tight">
              Good food, followed live.
            </p>
            <ul className="mt-6 grid gap-3 text-sm text-white/90">
              <li className="flex items-center gap-3">
                <ChefHat className="size-4" />
                Restaurants accept and cook your order
              </li>
              <li className="flex items-center gap-3">
                <Bike className="size-4" />A nearby courier picks it up
              </li>
              <li className="flex items-center gap-3">
                <Radio className="size-4" />
                Every step shows up live, no refresh
              </li>
            </ul>
          </div>
        </div>

        <div className="p-8 sm:p-10">
          <h1 className="text-3xl font-semibold">Welcome back</h1>
          <p className="mt-1 mb-8 text-sm text-muted-foreground">
            Sign in to your OrderFlow account.
          </p>
          <form onSubmit={handleSubmit} className="flex flex-col gap-4">
            <div className="flex flex-col gap-2">
              <Label htmlFor="email">Email</Label>
              <Input
                id="email"
                type="email"
                autoComplete="email"
                required
                value={email}
                onChange={(e) => setEmail(e.target.value)}
              />
            </div>
            <div className="flex flex-col gap-2">
              <Label htmlFor="password">Password</Label>
              <Input
                id="password"
                type="password"
                autoComplete="current-password"
                required
                value={password}
                onChange={(e) => setPassword(e.target.value)}
              />
            </div>

            {error && (
              <p role="alert" className="text-destructive text-sm">
                {error}
              </p>
            )}

            <Button type="submit" disabled={isSubmitting}>
              {isSubmitting ? 'Signing in…' : 'Sign in'}
            </Button>

            <p className="text-muted-foreground text-center text-sm">
              No account?{' '}
              <Link to="/register" className="text-foreground underline">
                Create one
              </Link>
            </p>
          </form>
          <DemoPicker title="Or try a demo account" stacked className="mt-8 border-t pt-6" />
        </div>
      </div>
    </section>
  )
}
