import { Link } from 'react-router'
import { Bike, ChefHat, Store, UtensilsCrossed, type LucideIcon } from 'lucide-react'
import type { Role } from '@/api/auth'
import { useAuth } from '@/auth/AuthContext'
import { Button } from '@/components/ui/button'
import { Card, CardContent } from '@/components/ui/card'
import { DemoPicker } from '@/components/DemoPicker'

const roleHome: Record<Role, { to: string; label: string } | null> = {
  Customer: { to: '/orders', label: 'My orders' },
  Owner: { to: '/owner', label: 'My restaurants' },
  Courier: { to: '/courier', label: 'My deliveries' },
  Admin: null,
}

const steps: { icon: LucideIcon; title: string; text: string }[] = [
  { icon: Store, title: 'Pick a restaurant', text: 'Browse menus and fill your cart.' },
  { icon: ChefHat, title: 'The kitchen cooks', text: 'The restaurant accepts and prepares it.' },
  { icon: Bike, title: 'A courier delivers', text: 'Follow every step live, no refresh.' },
]

export function HomePage() {
  const { user } = useAuth()
  const shortcut = user?.roles.map((role) => roleHome[role]).find((link) => link !== null)

  return (
    <section className="flex flex-col items-center gap-6 py-24 text-center">
      <span className="flex size-16 items-center justify-center rounded-2xl bg-brand text-white shadow-lg">
        <UtensilsCrossed className="size-8" />
      </span>
      <h1 className="font-display text-6xl font-semibold tracking-tight">
        Order<span className="text-brand-strong">Flow</span>
      </h1>
      <p className="text-muted-foreground">Order food and follow it live.</p>
      <div className="flex gap-3">
        {!user ? (
          <Button asChild>
            <Link to="/login">Sign in</Link>
          </Button>
        ) : (
          shortcut && (
            <Button asChild>
              <Link to={shortcut.to}>{shortcut.label}</Link>
            </Button>
          )
        )}
        <Button variant="outline" asChild>
          <Link to="/restaurants">Browse restaurants</Link>
        </Button>
      </div>
      {!user && (
        <div className="mt-6 w-full max-w-3xl">
          <DemoPicker />
        </div>
      )}
      <ul className="mt-12 grid w-full gap-4 sm:grid-cols-3">
        {steps.map((step) => (
          <li key={step.title}>
            <Card className="h-full">
              <CardContent className="flex flex-col items-center gap-3">
                <span className="flex size-12 items-center justify-center rounded-full bg-brand/10 text-primary">
                  <step.icon className="size-6" />
                </span>
                <h2 className="font-semibold">{step.title}</h2>
                <p className="text-sm text-muted-foreground">{step.text}</p>
              </CardContent>
            </Card>
          </li>
        ))}
      </ul>
    </section>
  )
}
