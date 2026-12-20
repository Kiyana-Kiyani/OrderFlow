import { useState, type FormEvent } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import {
  changeRestaurantDescription,
  changeRestaurantName,
  setRestaurantOpen,
  type Restaurant,
} from '@/api/restaurants'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { ApiError } from '@/lib/api'
import { useAuth } from '@/auth/AuthContext'
import { DemoLocked } from '@/components/DemoLocked'

function errorMessage(error: unknown) {
  return error instanceof ApiError ? error.message : 'Something went wrong.'
}

export function OwnerSettings({ restaurant }: { restaurant: Restaurant }) {
  const queryClient = useQueryClient()
  const { user } = useAuth()

  function refreshRestaurants() {
    queryClient.invalidateQueries({ queryKey: ['restaurants'] })
    queryClient.invalidateQueries({ queryKey: ['owner', 'restaurants'] })
  }

  const toggleOpen = useMutation({
    mutationFn: () => setRestaurantOpen(restaurant.id, !restaurant.isActive),
    onSettled: refreshRestaurants,
  })

  return (
    <div className="grid max-w-xl gap-6">
      <DemoLocked
        locked={user?.isDemo ?? false}
        note="Locked in the demo, so the restaurants stay the same for every visitor. Real owners can open or close their restaurant and edit these details."
      >
        <Card>
          <CardHeader>
            <CardTitle>{restaurant.isActive ? 'Open for orders' : 'Closed'}</CardTitle>
            <CardDescription>
              {restaurant.isActive
                ? 'Customers can find your restaurant and place orders.'
                : 'Your restaurant is hidden and customers cannot order.'}
            </CardDescription>
          </CardHeader>
          <CardContent>
            <Button
              variant={restaurant.isActive ? 'outline' : 'default'}
              disabled={toggleOpen.isPending}
              onClick={() => toggleOpen.mutate()}
            >
              {restaurant.isActive ? 'Close restaurant' : 'Open restaurant'}
            </Button>
            {toggleOpen.isError && (
              <p role="alert" className="mt-2 text-sm text-destructive">
                {errorMessage(toggleOpen.error)}
              </p>
            )}
          </CardContent>
        </Card>

        <DetailsForm restaurant={restaurant} onSaved={refreshRestaurants} />
      </DemoLocked>
    </div>
  )
}

function DetailsForm({ restaurant, onSaved }: { restaurant: Restaurant; onSaved: () => void }) {
  const [name, setName] = useState(restaurant.name)
  const [description, setDescription] = useState(restaurant.description ?? '')

  const save = useMutation({
    mutationFn: async () => {
      if (name.trim() !== restaurant.name) {
        await changeRestaurantName(restaurant.id, name.trim())
      }
      if (description.trim() !== (restaurant.description ?? '')) {
        await changeRestaurantDescription(restaurant.id, description.trim())
      }
    },
    onSettled: onSaved,
  })

  const hasChanges =
    name.trim() !== restaurant.name || description.trim() !== (restaurant.description ?? '')

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    save.mutate()
  }

  return (
    <Card>
      <CardHeader>
        <CardTitle>Details</CardTitle>
      </CardHeader>
      <CardContent>
        <form onSubmit={handleSubmit} className="flex flex-col gap-4">
          <div className="flex flex-col gap-2">
            <Label htmlFor="restaurant-name">Name</Label>
            <Input
              id="restaurant-name"
              required
              maxLength={100}
              value={name}
              onChange={(e) => setName(e.target.value)}
            />
          </div>
          <div className="flex flex-col gap-2">
            <Label htmlFor="restaurant-description">Description</Label>
            <Input
              id="restaurant-description"
              maxLength={500}
              value={description}
              onChange={(e) => setDescription(e.target.value)}
            />
          </div>
          {save.isError && (
            <p role="alert" className="text-sm text-destructive">
              {errorMessage(save.error)}
            </p>
          )}
          {save.isSuccess && !hasChanges && (
            <p role="status" className="text-sm text-muted-foreground">
              Saved.
            </p>
          )}
          <Button type="submit" className="self-start" disabled={!hasChanges || save.isPending}>
            {save.isPending ? 'Saving…' : 'Save changes'}
          </Button>
        </form>
      </CardContent>
    </Card>
  )
}
