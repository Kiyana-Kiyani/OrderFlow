import { Minus, Plus } from 'lucide-react'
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
          <p className="text-sm text-muted-foreground">Your cart is empty.</p>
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
