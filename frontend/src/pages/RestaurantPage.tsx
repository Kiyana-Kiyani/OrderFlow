import { useState } from 'react'
import { MapPin, Plus } from 'lucide-react'
import { Link, useParams } from 'react-router'
import { useMenuItems, type MenuItem } from '@/api/menu'
import { useRestaurant, type Restaurant } from '@/api/restaurants'
import { useCart } from '@/cart/CartContext'
import { cartCount, cartTotal } from '@/cart/cartReducer'
import { CartPanel } from '@/components/CartPanel'
import { ConfirmDialog } from '@/components/ConfirmDialog'
import { OpenBadge } from '@/components/OpenBadge'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { ApiError } from '@/lib/api'
import { cuisineOf } from '@/lib/cuisine'
import { formatPrice } from '@/lib/format'
import { cn } from '@/lib/utils'

export function RestaurantPage() {
  const { restaurantId = '' } = useParams()
  const restaurant = useRestaurant(restaurantId)
  const menu = useMenuItems(restaurantId)

  if (restaurant.isPending) {
    return (
      <section className="py-12">
        <Skeleton className="h-8 w-48" />
        <Skeleton className="mt-3 h-4 w-64" />
      </section>
    )
  }

  if (restaurant.isError) {
    const notFound = restaurant.error instanceof ApiError && restaurant.error.status === 404
    return (
      <section className="py-12">
        <p className="text-destructive">
          {notFound ? 'This restaurant does not exist.' : 'Could not load the restaurant.'}
        </p>
        <Link to="/restaurants" className="mt-3 inline-block text-sm underline">
          Back to restaurants
        </Link>
      </section>
    )
  }

  const { name, address, description, isActive } = restaurant.data
  const cuisine = cuisineOf(name, description)
  const Icon = cuisine.icon

  return (
    <section className="grid gap-8 pt-8 pb-28 md:grid-cols-[1fr_20rem] md:pb-12">
      <div>
        <Link to="/restaurants" className="text-sm text-muted-foreground hover:underline">
          ← All restaurants
        </Link>

        <div className="mt-3 flex items-center gap-4">
          <span
            className={cn(
              'flex size-16 shrink-0 items-center justify-center rounded-2xl bg-gradient-to-br',
              cuisine.tone,
            )}
          >
            <Icon className="size-8" strokeWidth={1.5} />
          </span>
          <div className="min-w-0">
            <div className="flex flex-wrap items-center gap-2">
              <h1 className="text-3xl font-semibold">{name}</h1>
              <OpenBadge isActive={isActive} />
            </div>
            <p className="mt-1 flex items-center gap-1.5 text-sm text-muted-foreground">
              <MapPin className="size-3.5" />
              {address}
            </p>
          </div>
        </div>
        {description && <p className="mt-4 text-muted-foreground">{description}</p>}
        {!isActive && (
          <p className="mt-4 rounded-lg bg-muted px-4 py-3 text-sm">
            This restaurant is closed right now. You can look at the menu, but not order.
          </p>
        )}

        <h2 className="mt-10 text-lg font-semibold">Menu</h2>
        <div className="mt-3">
          {menu.isPending ? (
            <div className="grid gap-px overflow-hidden rounded-xl border">
              {[1, 2, 3].map((n) => (
                <Skeleton key={n} className="h-20 rounded-none" />
              ))}
            </div>
          ) : menu.isError ? (
            <div className="flex flex-col items-start gap-3">
              <p className="text-destructive">Could not load the menu.</p>
              <Button variant="outline" onClick={() => menu.refetch()}>
                Try again
              </Button>
            </div>
          ) : menu.data.length === 0 ? (
            <p className="text-muted-foreground">No dishes on the menu yet.</p>
          ) : (
            <ul className="divide-y overflow-hidden rounded-xl border bg-card shadow-sm">
              {menu.data.map((item) => (
                <MenuItemRow key={item.id} item={item} restaurant={restaurant.data} />
              ))}
            </ul>
          )}
        </div>
      </div>
      <aside id="cart" className="scroll-mt-6 md:sticky md:top-6 md:self-start">
        <CartPanel />
      </aside>
      <MobileCartBar restaurantId={restaurantId} />
    </section>
  )
}

function MenuItemRow({ item, restaurant }: { item: MenuItem; restaurant: Restaurant }) {
  const { cart, dispatch } = useCart()
  const canAdd = item.isAvailable && restaurant.isActive
  const [switchOpen, setSwitchOpen] = useState(false)

  function addToCart() {
    dispatch({
      type: 'add',
      restaurant: { id: restaurant.id, name: restaurant.name },
      item: { menuItemId: item.id, name: item.name, price: item.price },
    })
  }

  function handleAdd() {
    if (cart.restaurant && cart.restaurant.id !== restaurant.id) {
      setSwitchOpen(true)
      return
    }
    addToCart()
  }

  return (
    <li
      className={cn(
        'flex items-start justify-between gap-4 px-5 py-4',
        !item.isAvailable && 'opacity-60',
      )}
    >
      <div className="min-w-0">
        <p className="font-medium">{item.name}</p>
        {item.description && (
          <p className="mt-0.5 text-sm text-muted-foreground">{item.description}</p>
        )}
        <p className="mt-1.5 text-sm font-semibold">{formatPrice(item.price)}</p>
      </div>
      {item.isAvailable ? (
        <Button
          size="sm"
          variant="outline"
          disabled={!canAdd}
          onClick={handleAdd}
          aria-label={`Add ${item.name}`}
          className="shrink-0"
        >
          <Plus />
          Add
        </Button>
      ) : (
        <span className="shrink-0 rounded-full bg-muted px-2.5 py-1 text-xs font-medium text-muted-foreground">
          Sold out
        </span>
      )}
      <ConfirmDialog
        open={switchOpen}
        onOpenChange={setSwitchOpen}
        title="Start a new cart?"
        description={`Your cart has dishes from ${cart.restaurant?.name ?? 'another restaurant'}. Starting a new cart from ${restaurant.name} removes them.`}
        confirmLabel="Start new cart"
        onConfirm={addToCart}
      />
    </li>
  )
}

function MobileCartBar({ restaurantId }: { restaurantId: string }) {
  const { cart } = useCart()
  const count = cartCount(cart)

  if (cart.restaurant?.id !== restaurantId || count === 0) {
    return null
  }

  return (
    <div className="fixed inset-x-0 bottom-0 z-20 border-t bg-card/95 p-3 shadow-[0_-4px_16px_rgb(0_0_0/0.08)] backdrop-blur md:hidden">
      <div className="mx-auto flex max-w-5xl items-center gap-3">
        <a href="#cart" className="flex-1 text-sm">
          <span className="font-semibold">
            {count} {count === 1 ? 'item' : 'items'}
          </span>
          <span className="text-muted-foreground"> · {formatPrice(cartTotal(cart))}</span>
        </a>
        <Button asChild>
          <Link to="/checkout">Go to checkout</Link>
        </Button>
      </div>
    </div>
  )
}
