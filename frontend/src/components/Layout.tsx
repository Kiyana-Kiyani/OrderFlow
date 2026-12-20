import { Link, NavLink, Outlet, useNavigate } from 'react-router'
import { ShoppingCart, UtensilsCrossed } from 'lucide-react'
import { useAuth } from '@/auth/AuthContext'
import { useCart } from '@/cart/CartContext'
import { cartCount } from '@/cart/cartReducer'
import { DemoBanner } from '@/components/DemoBanner'
import { SlowServerNotice } from '@/components/SlowServerNotice'
import { Button } from '@/components/ui/button'
import { useLiveOrderUpdates } from '@/realtime/useLiveOrderUpdates'

function navClass({ isActive }: { isActive: boolean }) {
  return isActive ? 'font-medium text-foreground' : 'text-muted-foreground hover:text-foreground'
}

export function Layout() {
  const { user, signOut } = useAuth()
  const { cart } = useCart()
  const itemsInCart = cartCount(cart)
  useLiveOrderUpdates(user)
  const navigate = useNavigate()

  async function handleSignOut() {
    navigate('/', { replace: true })
    await signOut()
  }

  return (
    <div className="flex min-h-screen flex-col">
      <header className="border-b bg-card">
        <nav className="mx-auto flex max-w-5xl flex-wrap items-center gap-x-6 gap-y-2 px-4 py-3 sm:flex-nowrap sm:px-6 sm:py-4">
          <Link to="/" className="flex items-center gap-2 text-lg font-bold">
            <span className="flex size-8 items-center justify-center rounded-lg bg-brand text-white">
              <UtensilsCrossed className="size-4" />
            </span>
            OrderFlow
          </Link>
          <div className="order-last flex w-full gap-5 overflow-x-auto text-sm whitespace-nowrap sm:order-none sm:w-auto sm:gap-6 sm:text-base">
            <NavLink to="/restaurants" className={navClass}>
              Restaurants
            </NavLink>
            {user?.roles.includes('Customer') && (
              <NavLink to="/orders" className={navClass}>
                My orders
              </NavLink>
            )}
            {user?.roles.includes('Owner') && (
              <NavLink to="/owner" className={navClass}>
                My restaurants
              </NavLink>
            )}
            {user?.roles.includes('Courier') && (
              <NavLink to="/courier" className={navClass}>
                Deliveries
              </NavLink>
            )}
          </div>
          <div className="ml-auto flex items-center gap-3 sm:gap-4">
            {cart.restaurant && (
              <Link
                to={`/restaurants/${cart.restaurant.id}`}
                className="flex items-center gap-1 text-sm"
                aria-label={`Cart, ${itemsInCart} items`}
              >
                <ShoppingCart className="size-4" />
                <span className="rounded-full bg-brand px-1.5 text-xs font-semibold text-white">
                  {itemsInCart}
                </span>
              </Link>
            )}
            {user ? (
              <>
                <span
                  role="img"
                  aria-label={`Signed in as ${user.email ?? 'user'}`}
                  title={user.email ?? undefined}
                  className="flex size-8 items-center justify-center rounded-full bg-secondary text-sm font-semibold text-secondary-foreground uppercase"
                >
                  {user.email?.[0] ?? '?'}
                </span>
                <span className="hidden text-sm text-muted-foreground md:inline">{user.email}</span>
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
      {user?.isDemo && <DemoBanner user={user} />}
      <SlowServerNotice />
      <main className="mx-auto w-full max-w-5xl flex-1 px-4 sm:px-6">
        <Outlet />
      </main>
      <footer className="mx-auto mt-12 flex w-full max-w-5xl flex-wrap gap-x-6 gap-y-2 border-t px-4 py-6 text-sm text-muted-foreground sm:px-6">
        <span>OrderFlow · portfolio demo</span>
        <Link to="/privacy" className="hover:text-foreground hover:underline">
          Privacy
        </Link>
      </footer>
    </div>
  )
}
