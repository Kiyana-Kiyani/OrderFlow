import { Link, NavLink, Outlet, useNavigate } from 'react-router'
import { ShoppingCart, UtensilsCrossed } from 'lucide-react'
import { useAuth } from '@/auth/AuthContext'
import { useCart } from '@/cart/CartContext'
import { cartCount } from '@/cart/cartReducer'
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
    <div className="min-h-screen">
      <header className="border-b bg-card">
        <nav className="mx-auto flex max-w-5xl items-center gap-6 px-6 py-4">
          <Link to="/" className="flex items-center gap-2 text-lg font-bold">
            <span className="flex size-8 items-center justify-center rounded-lg bg-brand text-white">
              <UtensilsCrossed className="size-4" />
            </span>
            OrderFlow
          </Link>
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
          <div className="ml-auto flex items-center gap-4">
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
      <SlowServerNotice />
      <main className="mx-auto max-w-5xl px-6">
        <Outlet />
      </main>
    </div>
  )
}
