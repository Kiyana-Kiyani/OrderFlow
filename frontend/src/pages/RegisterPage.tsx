import { useState, type FormEvent } from 'react'
import { Link, Navigate, useNavigate } from 'react-router'
import { useAuthOptions } from '@/api/auth'
import { useAuth } from '@/auth/AuthContext'
import { DemoLocked } from '@/components/DemoLocked'
import { DemoPicker } from '@/components/DemoPicker'
import { FieldError } from '@/components/FieldError'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { ApiError } from '@/lib/api'

export function RegisterPage() {
  const { user, signUp } = useAuth()
  const navigate = useNavigate()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [confirmPassword, setConfirmPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [fieldErrors, setFieldErrors] = useState<Record<string, string[]>>({})
  const [isSubmitting, setIsSubmitting] = useState(false)
  const { data: options } = useAuthOptions()

  if (user) {
    return <Navigate to="/restaurants" replace />
  }

  const isClosed = options?.registrationEnabled === false

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)
    setFieldErrors({})

    if (password !== confirmPassword) {
      setError('Passwords do not match.')
      return
    }

    setIsSubmitting(true)
    try {
      await signUp(email, password)
      navigate('/restaurants')
    } catch (err) {
      if (err instanceof ApiError) {
        setError(err.message)
        setFieldErrors(err.fieldErrors)
      } else {
        setError('Something went wrong. Please try again.')
      }
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <section className="flex flex-col items-center gap-6 py-12">
      {isClosed && (
        <div className="w-full max-w-3xl">
          <DemoPicker title="Try a demo account instead" />
        </div>
      )}
      <div className="w-full max-w-sm">
        <DemoLocked
          locked={isClosed}
          note="Sign-up is closed on the public demo, so no visitor data is stored. Real users can create an account here."
        >
          <Card className="w-full">
            <CardHeader>
              <CardTitle>Create account</CardTitle>
              <CardDescription>
                At least 8 characters, with an uppercase letter and a digit.
              </CardDescription>
            </CardHeader>
            <CardContent>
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
                  <FieldError messages={fieldErrors.Email} />
                </div>
                <div className="flex flex-col gap-2">
                  <Label htmlFor="password">Password</Label>
                  <Input
                    id="password"
                    type="password"
                    autoComplete="new-password"
                    required
                    value={password}
                    onChange={(e) => setPassword(e.target.value)}
                  />
                  <FieldError messages={fieldErrors.Password} />
                </div>
                <div className="flex flex-col gap-2">
                  <Label htmlFor="confirmPassword">Confirm password</Label>
                  <Input
                    id="confirmPassword"
                    type="password"
                    autoComplete="new-password"
                    required
                    value={confirmPassword}
                    onChange={(e) => setConfirmPassword(e.target.value)}
                  />
                </div>

                {error && (
                  <p role="alert" className="text-destructive text-sm">
                    {error}
                  </p>
                )}

                <Button type="submit" disabled={isSubmitting}>
                  {isSubmitting ? 'Creating account…' : 'Create account'}
                </Button>

                <p className="text-muted-foreground text-center text-sm">
                  Already have an account?{' '}
                  <Link to="/login" className="text-foreground underline">
                    Sign in
                  </Link>
                </p>
              </form>
            </CardContent>
          </Card>
        </DemoLocked>
      </div>
    </section>
  )
}
