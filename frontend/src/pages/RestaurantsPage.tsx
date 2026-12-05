import { Link } from 'react-router'
import { useRestaurants, type Restaurant } from '@/api/restaurants'
import { Button } from '@/components/ui/button'
import { Card, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Skeleton } from '@/components/ui/skeleton'

export function RestaurantsPage() {
  const { data: restaurants, isPending, isError, refetch } = useRestaurants()

  return (
    <section className="py-12">
      <h1 className="text-2xl font-semibold">Restaurants</h1>

      <div className="mt-6">
        {isPending ? (
          <LoadingList />
        ) : isError ? (
          <div className="flex flex-col items-start gap-3">
            <p className="text-destructive">Could not load restaurants.</p>
            <Button variant="outline" onClick={() => refetch()}>
              Try again
            </Button>
          </div>
        ) : restaurants.length === 0 ? (
          <p className="text-muted-foreground">No restaurants yet.</p>
        ) : (
          <div className="grid gap-4 sm:grid-cols-2">
            {restaurants.map((restaurant) => (
              <RestaurantCard key={restaurant.id} restaurant={restaurant} />
            ))}
          </div>
        )}
      </div>
    </section>
  )
}

function RestaurantCard({ restaurant }: { restaurant: Restaurant }) {
  return (
    <Link to={`/restaurants/${restaurant.id}`} className="block rounded-xl">
      <Card className="h-full transition-colors hover:bg-muted/50">
        <CardHeader>
          <CardTitle>{restaurant.name}</CardTitle>
          <CardDescription>{restaurant.address}</CardDescription>
          {restaurant.description && <p className="text-sm">{restaurant.description}</p>}
        </CardHeader>
      </Card>
    </Link>
  )
}

function LoadingList() {
  return (
    <div className="grid gap-4 sm:grid-cols-2">
      {[1, 2, 3, 4].map((n) => (
        <Skeleton key={n} className="h-28" />
      ))}
    </div>
  )
}
