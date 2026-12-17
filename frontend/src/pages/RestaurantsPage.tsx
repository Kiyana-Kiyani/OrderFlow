import { MapPin } from 'lucide-react'
import { Link } from 'react-router'
import { useRestaurants, type Restaurant } from '@/api/restaurants'
import { OpenBadge } from '@/components/OpenBadge'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { cuisineOf } from '@/lib/cuisine'
import { cn } from '@/lib/utils'

export function RestaurantsPage() {
  const { data: restaurants, isPending, isError, refetch } = useRestaurants()

  return (
    <section className="py-12">
      <h1 className="text-3xl font-semibold">Restaurants</h1>
      <p className="mt-1 text-muted-foreground">
        Pick a kitchen in Berlin and follow your order live.
      </p>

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
          <div className="grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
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
  const cuisine = cuisineOf(restaurant.name, restaurant.description)
  const Icon = cuisine.icon

  return (
    <Link
      to={`/restaurants/${restaurant.id}`}
      className={cn(
        'group flex h-full flex-col overflow-hidden rounded-xl border bg-card shadow-sm transition duration-200 hover:-translate-y-1 hover:shadow-lg focus-visible:ring-3 focus-visible:ring-ring/50 focus-visible:outline-none',
        !restaurant.isActive && 'opacity-75',
      )}
    >
      <div
        className={cn(
          'relative flex h-28 items-center justify-center bg-gradient-to-br',
          cuisine.tone,
        )}
      >
        <Icon className="size-12 transition duration-200 group-hover:scale-110" strokeWidth={1.5} />
        <span className="absolute top-3 left-3 rounded-full bg-white/80 px-2.5 py-0.5 text-xs font-medium text-foreground">
          {cuisine.label}
        </span>
        <span className="absolute top-3 right-3">
          <OpenBadge isActive={restaurant.isActive} />
        </span>
      </div>
      <div className="flex flex-1 flex-col gap-2 p-5">
        <h2 className="font-display text-xl font-semibold tracking-tight">{restaurant.name}</h2>
        {restaurant.description && (
          <p className="line-clamp-2 text-sm text-muted-foreground">{restaurant.description}</p>
        )}
        <p className="mt-auto flex items-center gap-1.5 pt-2 text-xs text-muted-foreground">
          <MapPin className="size-3.5" />
          {restaurant.address}
        </p>
      </div>
    </Link>
  )
}

function LoadingList() {
  return (
    <div className="grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
      {[1, 2, 3, 4, 5, 6].map((n) => (
        <Skeleton key={n} className="h-60 rounded-xl" />
      ))}
    </div>
  )
}
