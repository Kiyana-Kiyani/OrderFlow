import { Link } from 'react-router'
import { Button } from '@/components/ui/button'

export function HomePage() {
  return (
    <section className="flex flex-col items-center gap-6 py-24 text-center">
      <h1 className="text-4xl font-bold tracking-tight">OrderFlow</h1>
      <p className="text-muted-foreground">Order food and follow it live.</p>
      <div className="flex gap-3">
        <Button asChild>
          <Link to="/login">Sign in</Link>
        </Button>
        <Button variant="outline" asChild>
          <Link to="/restaurants">Browse restaurants</Link>
        </Button>
      </div>
    </section>
  )
}
