import { Link } from 'react-router'
import { Button } from '@/components/ui/button'

export function NotFoundPage() {
  return (
    <section className="flex flex-col items-center gap-4 py-24 text-center">
      <h1 className="text-2xl font-semibold">Page not found</h1>
      <Button variant="outline" asChild>
        <Link to="/">Back to home</Link>
      </Button>
    </section>
  )
}
