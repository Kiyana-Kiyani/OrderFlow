import { Link, useParams } from 'react-router'
import { useMenuItems, type MenuItem } from '@/api/menu'
import { useRestaurant, type Restaurant } from '@/api/restaurants'
import { useCart } from '@/cart/CartContext'
import { CartPanel } from '@/components/CartPanel'
import { Button } from '@/components/ui/button'
import { Card, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Skeleton } from '@/components/ui/skeleton'
import { ApiError } from '@/lib/api'
import { formatPrice } from '@/lib/format'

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

  return (
    <section className="grid gap-8 py-12 md:grid-cols-[1fr_18rem]">
      <div>
        <Link to="/restaurants" className="text-sm text-muted-foreground hover:underline">
          ← All restaurants
        </Link>
        <h1 className="mt-2 text-2xl font-semibold">{name}</h1>
        <p className="text-muted-foreground">{address}</p>
        {description && <p className="mt-2">{description}</p>}
        {!isActive && <p className="mt-4 text-destructive">This restaurant is closed right now.</p>}

        <h2 className="mt-8 text-lg font-semibold">Menu</h2>
        <div className="mt-4">
          {menu.isPending ? (
            <div className="grid gap-3">
              {[1, 2, 3].map((n) => (
                <Skeleton key={n} className="h-20" />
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
            <div className="grid gap-3">
              {menu.data.map((item) => (
                <MenuItemCard key={item.id} item={item} restaurant={restaurant.data} />
              ))}
            </div>
          )}
        </div>
      </div>
      <aside className="md:sticky md:top-6 md:self-start">
        <CartPanel />
      </aside>
    </section>
  )
}

function MenuItemCard({ item, restaurant }: { item: MenuItem; restaurant: Restaurant }) {
  const { cart, dispatch } = useCart()
  const canAdd = item.isAvailable && restaurant.isActive

  function handleAdd() {
    if (cart.restaurant && cart.restaurant.id !== restaurant.id) {
      const startNew = window.confirm(
        `Your cart has items from ${cart.restaurant.name}. Start a new cart from ${restaurant.name}?`,
      )
      if (!startNew) {
        return
      }
    }
    dispatch({
      type: 'add',
      restaurant: { id: restaurant.id, name: restaurant.name },
      item: { menuItemId: item.id, name: item.name, price: item.price },
    })
  }

  return (
    <Card className={item.isAvailable ? undefined : 'opacity-50'}>
      <CardHeader className="flex flex-row items-start justify-between gap-4">
        <div>
          <CardTitle>{item.name}</CardTitle>
          {item.description && <CardDescription>{item.description}</CardDescription>}
          {!item.isAvailable && <p className="mt-1 text-sm">Sold out</p>}
        </div>
        <div className="flex flex-col items-end gap-2">
          <span className="font-medium whitespace-nowrap">{formatPrice(item.price)}</span>
          <Button size="sm" disabled={!canAdd} onClick={handleAdd}>
            Add
          </Button>
        </div>
      </CardHeader>
    </Card>
  )
}
