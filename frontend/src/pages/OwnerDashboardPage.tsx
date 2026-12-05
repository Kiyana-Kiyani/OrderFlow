import { Link } from 'react-router'
import { useMyRestaurants, type Restaurant } from '@/api/restaurants'
import { OpenBadge } from '@/components/OpenBadge'
import { Button } from '@/components/ui/button'
import { Card, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Skeleton } from '@/components/ui/skeleton'

export function OwnerDashboardPage() {
  const { data: restaurants, isPending, isError, refetch } = useMyRestaurants()

  return (
    <section className="py-12">
      <h1 className="text-2xl font-semibold">My restaurants</h1>

      <div className="mt-6">
        {isPending ? (
          <div className="grid gap-4 sm:grid-cols-2">
            {[1, 2].map((n) => (
              <Skeleton key={n} className="h-28" />
            ))}
          </div>
        ) : isError ? (
          <div className="flex flex-col items-start gap-3">
            <p className="text-destructive">Could not load your restaurants.</p>
            <Button variant="outline" onClick={() => refetch()}>
              Try again
            </Button>
          </div>
        ) : restaurants.length === 0 ? (
          <p className="text-muted-foreground">
            You don't have a restaurant yet. An admin can create one for you.
          </p>
        ) : (
          <div className="grid gap-4 sm:grid-cols-2">
            {restaurants.map((restaurant) => (
              <OwnerRestaurantCard key={restaurant.id} restaurant={restaurant} />
            ))}
          </div>
        )}
      </div>
    </section>
  )
}

function OwnerRestaurantCard({ restaurant }: { restaurant: Restaurant }) {
  return (
    <Link to={`/owner/restaurants/${restaurant.id}`} className="block rounded-xl">
      <Card className="h-full transition-colors hover:bg-muted/50">
        <CardHeader>
          <CardTitle className="flex items-center gap-2">
            {restaurant.name}
            <OpenBadge isActive={restaurant.isActive} />
          </CardTitle>
          <CardDescription>{restaurant.address}</CardDescription>
        </CardHeader>
      </Card>
    </Link>
  )
}
