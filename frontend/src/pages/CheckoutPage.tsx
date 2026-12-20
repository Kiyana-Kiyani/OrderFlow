import { useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useAuthOptions, type DemoAddress } from '@/api/auth'
import { placeOrder } from '@/api/orders'
import { useAuth } from '@/auth/AuthContext'
import { useCart } from '@/cart/CartContext'
import { cartTotal } from '@/cart/cartReducer'
import { FieldError } from '@/components/FieldError'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { ApiError } from '@/lib/api'
import { formatPrice } from '@/lib/format'

const berlinCenter = { latitude: 52.52, longitude: 13.405 }

export function CheckoutPage() {
  const { cart, dispatch } = useCart()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [address, setAddress] = useState('')
  const { user } = useAuth()
  const { data: options } = useAuthOptions()
  const sampleAddresses = user?.isDemo ? (options?.demoAddresses ?? []) : []
  const [sampleIndex, setSampleIndex] = useState(0)

  const order = useMutation({
    mutationFn: placeOrder,
    onSuccess: (result) => {
      dispatch({ type: 'clear' })
      queryClient.invalidateQueries({ queryKey: ['orders'] })
      navigate(`/orders/${result.orderId}`, { replace: true })
    },
  })

  if (!cart.restaurant || cart.lines.length === 0) {
    return (
      <section className="py-12">
        <h1 className="text-2xl font-semibold">Checkout</h1>
        <p className="mt-2 text-muted-foreground">Your cart is empty.</p>
        <Link to="/restaurants" className="mt-3 inline-block text-sm underline">
          Browse restaurants
        </Link>
      </section>
    )
  }

  const restaurant = cart.restaurant
  const total = formatPrice(cartTotal(cart))
  const error = order.error instanceof ApiError ? order.error : null

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const sample: DemoAddress | undefined = sampleAddresses[sampleIndex]
    order.mutate({
      restaurantId: restaurant.id,
      items: cart.lines.map((line) => ({ menuItemId: line.menuItemId, quantity: line.quantity })),
      customerAddress: sample ? sample.address : address.trim(),
      customerLatitude: sample ? sample.latitude : berlinCenter.latitude,
      customerLongitude: sample ? sample.longitude : berlinCenter.longitude,
    })
  }

  return (
    <section className="grid gap-8 py-12 md:grid-cols-[1fr_18rem]">
      <div>
        <h1 className="text-2xl font-semibold">Checkout</h1>
        <form onSubmit={handleSubmit} className="mt-6 flex max-w-md flex-col gap-4">
          {user?.isDemo ? (
            <fieldset className="flex flex-col gap-2">
              <legend className="mb-2 text-sm font-medium">Delivery address</legend>
              {sampleAddresses.map((sample, index) => (
                <label
                  key={sample.address}
                  className="flex cursor-pointer items-center gap-3 rounded-lg border p-3 text-sm has-checked:border-primary has-checked:bg-brand/5"
                >
                  <input
                    type="radio"
                    name="sampleAddress"
                    checked={sampleIndex === index}
                    onChange={() => setSampleIndex(index)}
                    className="accent-primary"
                  />
                  {sample.address}
                </label>
              ))}
              <FieldError messages={error?.fieldErrors.CustomerAddress} />
              <p className="text-sm text-muted-foreground">
                Demo orders go to a sample address, so no real address is stored.
              </p>
            </fieldset>
          ) : (
            <div className="flex flex-col gap-2">
              <Label htmlFor="address">Delivery address</Label>
              <Input
                id="address"
                autoComplete="street-address"
                placeholder="Street and number, Berlin"
                required
                maxLength={250}
                value={address}
                onChange={(e) => setAddress(e.target.value)}
              />
              <FieldError messages={error?.fieldErrors.CustomerAddress} />
              <p className="text-sm text-muted-foreground">We deliver in Berlin only.</p>
            </div>
          )}

          {order.isError && (
            <p role="alert" className="text-sm text-destructive">
              {error?.message ?? 'Something went wrong. Please try again.'}
            </p>
          )}

          <Button type="submit" disabled={order.isPending}>
            {order.isPending ? 'Placing order…' : `Place order · ${total}`}
          </Button>
        </form>
      </div>

      <Card className="md:self-start">
        <CardHeader>
          <CardTitle>{restaurant.name}</CardTitle>
        </CardHeader>
        <CardContent>
          <ul className="grid gap-2 text-sm">
            {cart.lines.map((line) => (
              <li key={line.menuItemId} className="flex justify-between gap-2">
                <span>
                  {line.quantity} × {line.name}
                </span>
                <span>{formatPrice(line.price * line.quantity)}</span>
              </li>
            ))}
          </ul>
          <div className="mt-4 flex justify-between border-t pt-4 font-medium">
            <span>Total</span>
            <span>{total}</span>
          </div>
        </CardContent>
      </Card>
    </section>
  )
}
