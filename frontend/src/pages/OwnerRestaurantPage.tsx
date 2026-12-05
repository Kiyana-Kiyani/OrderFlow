import { Link, useParams } from 'react-router'
import { useRestaurant } from '@/api/restaurants'
import { OpenBadge } from '@/components/OpenBadge'
import { Skeleton } from '@/components/ui/skeleton'

export function OwnerRestaurantPage() {
  const { restaurantId = '' } = useParams()
  const { data: restaurant, isPending, isError } = useRestaurant(restaurantId)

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

      <p className="mt-8 text-muted-foreground">Incoming orders come next.</p>
    </section>
  )
}
