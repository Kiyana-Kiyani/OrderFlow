import { Link, NavLink, Outlet } from 'react-router'

function navClass({ isActive }: { isActive: boolean }) {
  return isActive ? 'font-medium text-foreground' : 'text-muted-foreground hover:text-foreground'
}

export function Layout() {
  return (
    <div className="min-h-screen">
      <header className="border-b">
        <nav className="mx-auto flex max-w-5xl items-center gap-6 px-6 py-4">
          <Link to="/" className="text-lg font-bold">
            OrderFlow
          </Link>
          <NavLink to="/restaurants" className={navClass}>
            Restaurants
          </NavLink>
          <NavLink to="/login" className={navClass}>
            Sign in
          </NavLink>
        </nav>
      </header>
      <main className="mx-auto max-w-5xl px-6">
        <Outlet />
      </main>
    </div>
  )
}
