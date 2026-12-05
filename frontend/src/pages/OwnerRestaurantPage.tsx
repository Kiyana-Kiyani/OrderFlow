import { Link, useParams, useSearchParams } from 'react-router'
import { useRestaurant } from '@/api/restaurants'
import { OpenBadge } from '@/components/OpenBadge'
import { OwnerMenu } from '@/components/OwnerMenu'
import { OwnerSettings } from '@/components/OwnerSettings'
import { RestaurantOrders } from '@/components/RestaurantOrders'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'

export function OwnerRestaurantPage() {
  const { restaurantId = '' } = useParams()
  const { data: restaurant, isPending, isError } = useRestaurant(restaurantId)
  const [searchParams, setSearchParams] = useSearchParams()
  const requested = searchParams.get('view')
  const view = requested === 'menu' || requested === 'settings' ? requested : 'orders'

  if (isPending) {
    return (
      <section className="py-12">
        <Skeleton className="h-8 w-48" />
        <Skeleton className="mt-3 h-4 w-64" />
      </section>
    )
  }

  if (isError) {
    return (
      <section className="py-12">
        <p className="text-destructive">Could not load the restaurant.</p>
        <Link to="/owner" className="mt-3 inline-block text-sm underline">
          Back to my restaurants
        </Link>
      </section>
    )
  }

  return (
    <section className="py-12">
      <Link to="/owner" className="text-sm text-muted-foreground hover:underline">
        ← My restaurants
      </Link>
      <div className="mt-2 flex items-center gap-3">
        <h1 className="text-2xl font-semibold">{restaurant.name}</h1>
        <OpenBadge isActive={restaurant.isActive} />
      </div>
      <p className="text-muted-foreground">{restaurant.address}</p>

      <nav className="mt-8 flex gap-2 border-b pb-3">
        <Button
          variant={view === 'orders' ? 'secondary' : 'ghost'}
          onClick={() => setSearchParams({})}
        >
          Orders
        </Button>
        <Button
          variant={view === 'menu' ? 'secondary' : 'ghost'}
          onClick={() => setSearchParams({ view: 'menu' })}
        >
          Menu
        </Button>
        <Button
          variant={view === 'settings' ? 'secondary' : 'ghost'}
          onClick={() => setSearchParams({ view: 'settings' })}
        >
          Settings
        </Button>
      </nav>
      <div className="mt-6">
        {view === 'orders' && <RestaurantOrders restaurantId={restaurantId} />}
        {view === 'menu' && <OwnerMenu restaurantId={restaurantId} />}
        {view === 'settings' && <OwnerSettings restaurant={restaurant} />}
      </div>
    </section>
  )
}
