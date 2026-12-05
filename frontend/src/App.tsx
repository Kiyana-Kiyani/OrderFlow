import { Button } from '@/components/ui/button'

function App() {
  return (
    <main className="mx-auto flex min-h-screen max-w-3xl flex-col items-center justify-center gap-6 p-6 text-center">
      <h1 className="text-4xl font-bold tracking-tight">OrderFlow</h1>
      <p className="text-muted-foreground">Order food and follow it live.</p>
      <div className="flex gap-3">
        <Button>Sign in</Button>
        <Button variant="outline">Browse restaurants</Button>
      </div>
    </main>
  )
}

export default App
