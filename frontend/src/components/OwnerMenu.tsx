import { useState, type FormEvent } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import {
  addMenuItem,
  changeMenuItemPrice,
  setMenuItemAvailable,
  useMenuItems,
  type MenuItem,
} from '@/api/menu'
import { FieldError } from '@/components/FieldError'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Skeleton } from '@/components/ui/skeleton'
import { ApiError } from '@/lib/api'
import { formatPrice } from '@/lib/format'
import { useAuth } from '@/auth/AuthContext'
import { DemoLocked } from '@/components/DemoLocked'

function useRefreshMenu(restaurantId: string) {
  const queryClient = useQueryClient()
  return () =>
    queryClient.invalidateQueries({ queryKey: ['restaurants', restaurantId, 'menu-items'] })
}

function errorMessage(error: unknown) {
  return error instanceof ApiError ? error.message : 'Something went wrong.'
}

export function OwnerMenu({ restaurantId }: { restaurantId: string }) {
  const { data: items, isPending, isError, refetch } = useMenuItems(restaurantId)
  const { user } = useAuth()

  return (
    <div className="grid gap-6 md:grid-cols-[1fr_18rem]">
      <div>
        {isPending ? (
          <div className="grid gap-3">
            {[1, 2, 3].map((n) => (
              <Skeleton key={n} className="h-16" />
            ))}
          </div>
        ) : isError ? (
          <div className="flex flex-col items-start gap-3">
            <p className="text-destructive">Could not load the menu.</p>
            <Button variant="outline" onClick={() => refetch()}>
              Try again
            </Button>
          </div>
        ) : items.length === 0 ? (
          <p className="text-muted-foreground">No dishes yet. Add your first one.</p>
        ) : (
          <ul className="grid gap-3">
            {items.map((item) => (
              <li key={item.id}>
                <MenuItemRow restaurantId={restaurantId} item={item} />
              </li>
            ))}
          </ul>
        )}
      </div>
      <DemoLocked
        locked={user?.isDemo ?? false}
        note="Adding dishes is locked in the demo. You can still change prices (1 to 50 euros) and mark dishes as sold out."
      >
        <AddDishForm restaurantId={restaurantId} />
      </DemoLocked>
    </div>
  )
}

function MenuItemRow({ restaurantId, item }: { restaurantId: string; item: MenuItem }) {
  const { user } = useAuth()
  const refreshMenu = useRefreshMenu(restaurantId)
  const [isEditingPrice, setIsEditingPrice] = useState(false)
  const [price, setPrice] = useState(String(item.price))

  const savePrice = useMutation({
    mutationFn: (newPrice: number) => changeMenuItemPrice(restaurantId, item.id, newPrice),
    onSuccess: () => setIsEditingPrice(false),
    onSettled: refreshMenu,
  })

  const toggle = useMutation({
    mutationFn: () => setMenuItemAvailable(restaurantId, item.id, !item.isAvailable),
    onSettled: refreshMenu,
  })

  function handleSavePrice(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    savePrice.mutate(Number(price))
  }

  function startEditing() {
    setPrice(String(item.price))
    savePrice.reset()
    setIsEditingPrice(true)
  }

  return (
    <Card className={item.isAvailable ? undefined : 'opacity-60'}>
      <CardContent className="flex flex-wrap items-center gap-3">
        <div className="min-w-40 flex-1">
          <p className="font-medium">{item.name}</p>
          {item.description && <p className="text-sm text-muted-foreground">{item.description}</p>}
        </div>

        {isEditingPrice ? (
          <form onSubmit={handleSavePrice} className="flex items-center gap-2">
            <Input
              aria-label={`Price of ${item.name}`}
              type="number"
              min={user?.isDemo ? '1' : '0.01'}
              max={user?.isDemo ? '50' : undefined}
              step="0.01"
              required
              value={price}
              onChange={(e) => setPrice(e.target.value)}
              className="w-24"
            />
            <Button type="submit" size="sm" disabled={savePrice.isPending}>
              Save
            </Button>
            <Button
              type="button"
              variant="ghost"
              size="sm"
              onClick={() => setIsEditingPrice(false)}
            >
              Cancel
            </Button>
          </form>
        ) : (
          <Button variant="ghost" size="sm" onClick={startEditing}>
            {formatPrice(item.price)}
          </Button>
        )}

        <Button
          variant="outline"
          size="sm"
          disabled={toggle.isPending}
          onClick={() => toggle.mutate()}
        >
          {item.isAvailable ? 'Mark sold out' : 'Mark available'}
        </Button>

        {(savePrice.isError || toggle.isError) && (
          <p role="alert" className="w-full text-sm text-destructive">
            {errorMessage(savePrice.error ?? toggle.error)}
          </p>
        )}
      </CardContent>
    </Card>
  )
}

function AddDishForm({ restaurantId }: { restaurantId: string }) {
  const refreshMenu = useRefreshMenu(restaurantId)
  const [name, setName] = useState('')
  const [price, setPrice] = useState('')
  const [description, setDescription] = useState('')

  const add = useMutation({
    mutationFn: () =>
      addMenuItem(restaurantId, {
        name: name.trim(),
        price: Number(price),
        description: description.trim() || null,
      }),
    onSuccess: () => {
      setName('')
      setPrice('')
      setDescription('')
      refreshMenu()
    },
  })

  const fieldErrors = add.error instanceof ApiError ? add.error.fieldErrors : {}

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    add.mutate()
  }

  return (
    <Card className="md:self-start">
      <CardHeader>
        <CardTitle>Add a dish</CardTitle>
      </CardHeader>
      <CardContent>
        <form onSubmit={handleSubmit} className="flex flex-col gap-3">
          <div className="flex flex-col gap-2">
            <Label htmlFor="dish-name">Name</Label>
            <Input
              id="dish-name"
              required
              maxLength={100}
              value={name}
              onChange={(e) => setName(e.target.value)}
            />
            <FieldError messages={fieldErrors.Name} />
          </div>
          <div className="flex flex-col gap-2">
            <Label htmlFor="dish-price">Price (€)</Label>
            <Input
              id="dish-price"
              type="number"
              min="0.01"
              step="0.01"
              required
              value={price}
              onChange={(e) => setPrice(e.target.value)}
            />
            <FieldError messages={fieldErrors.Price} />
          </div>
          <div className="flex flex-col gap-2">
            <Label htmlFor="dish-description">Description (optional)</Label>
            <Input
              id="dish-description"
              maxLength={500}
              value={description}
              onChange={(e) => setDescription(e.target.value)}
            />
            <FieldError messages={fieldErrors.Description} />
          </div>
          {add.isError && (
            <p role="alert" className="text-sm text-destructive">
              {errorMessage(add.error)}
            </p>
          )}
          <Button type="submit" disabled={add.isPending}>
            {add.isPending ? 'Adding…' : 'Add dish'}
          </Button>
        </form>
      </CardContent>
    </Card>
  )
}
