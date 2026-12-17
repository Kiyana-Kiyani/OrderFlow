import { Minus, Plus, ShoppingBasket } from 'lucide-react'
import { Link } from 'react-router'
import { useCart } from '@/cart/CartContext'
import { cartTotal } from '@/cart/cartReducer'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { formatPrice } from '@/lib/format'

export function CartPanel() {
  const { cart, dispatch } = useCart()

  return (
    <Card>
      <CardHeader>
        <CardTitle>Your cart</CardTitle>
        {cart.restaurant && (
          <p className="text-sm text-muted-foreground">From {cart.restaurant.name}</p>
        )}
      </CardHeader>
      <CardContent>
        {cart.lines.length === 0 ? (
          <div className="flex flex-col items-center gap-3 py-6 text-center">
            <span className="relative flex size-16 items-center justify-center rounded-full bg-brand/10 text-primary">
              <ShoppingBasket className="size-8" strokeWidth={1.5} />
              <span className="absolute -top-1 -right-1 size-3 rounded-full bg-highlight" />
              <span className="absolute bottom-0 -left-2 size-2 rounded-full bg-brand/60" />
            </span>
            <div>
              <p className="font-medium">Your cart is empty</p>
              <p className="mt-1 text-sm text-muted-foreground">
                Add a dish from the menu to start.
              </p>
            </div>
          </div>
        ) : (
          <>
            <ul className="grid gap-3">
              {cart.lines.map((line) => (
                <li key={line.menuItemId} className="flex items-center gap-2">
                  <span className="flex-1 text-sm">{line.name}</span>
                  <Button
                    variant="outline"
                    size="icon-xs"
                    aria-label={`Remove one ${line.name}`}
                    onClick={() => dispatch({ type: 'decrease', menuItemId: line.menuItemId })}
                  >
                    <Minus />
                  </Button>
                  <span className="w-5 text-center text-sm">{line.quantity}</span>
                  <Button
                    variant="outline"
                    size="icon-xs"
                    aria-label={`Add one ${line.name}`}
                    onClick={() => dispatch({ type: 'increase', menuItemId: line.menuItemId })}
                  >
                    <Plus />
                  </Button>
                  <span className="w-16 text-right text-sm">
                    {formatPrice(line.price * line.quantity)}
                  </span>
                </li>
              ))}
            </ul>
            <div className="mt-4 flex justify-between border-t pt-4 font-medium">
              <span>Total</span>
              <span>{formatPrice(cartTotal(cart))}</span>
            </div>
            <Button asChild className="mt-4 w-full">
              <Link to="/checkout">Go to checkout</Link>
            </Button>
            <Button
              variant="ghost"
              size="sm"
              className="mt-2 w-full"
              onClick={() => dispatch({ type: 'clear' })}
            >
              Clear cart
            </Button>
          </>
        )}
      </CardContent>
    </Card>
  )
}
