import { Link, NavLink, Outlet, useNavigate } from 'react-router'
import { useAuth } from '@/auth/AuthContext'
import { Button } from '@/components/ui/button'

function navClass({ isActive }: { isActive: boolean }) {
  return isActive ? 'font-medium text-foreground' : 'text-muted-foreground hover:text-foreground'
}

export function Layout() {
  const { user, signOut } = useAuth()
  const navigate = useNavigate()

  async function handleSignOut() {
    await signOut()
    navigate('/')
  }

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
          <div className="ml-auto flex items-center gap-4">
            {user ? (
              <>
                <span className="text-muted-foreground text-sm">{user.email}</span>
                <Button variant="outline" size="sm" onClick={handleSignOut}>
                  Sign out
                </Button>
              </>
            ) : (
              <NavLink to="/login" className={navClass}>
                Sign in
              </NavLink>
            )}
          </div>
        </nav>
      </header>
      <main className="mx-auto max-w-5xl px-6">
        <Outlet />
      </main>
    </div>
  )
}
