export type CartLine = {
  menuItemId: string
  name: string
  price: number
  quantity: number
}

export type Cart = {
  restaurant: { id: string; name: string } | null
  lines: CartLine[]
}

export type CartAction =
  | { type: 'add'; restaurant: { id: string; name: string }; item: Omit<CartLine, 'quantity'> }
  | { type: 'increase'; menuItemId: string }
  | { type: 'decrease'; menuItemId: string }
  | { type: 'clear' }

export const emptyCart: Cart = { restaurant: null, lines: [] }

export function cartReducer(cart: Cart, action: CartAction): Cart {
  switch (action.type) {
    case 'add': {
      if (cart.restaurant?.id !== action.restaurant.id) {
        return { restaurant: action.restaurant, lines: [{ ...action.item, quantity: 1 }] }
      }
      const exists = cart.lines.some((line) => line.menuItemId === action.item.menuItemId)
      if (exists) {
        return cartReducer(cart, { type: 'increase', menuItemId: action.item.menuItemId })
      }
      return { ...cart, lines: [...cart.lines, { ...action.item, quantity: 1 }] }
    }
    case 'increase':
      return {
        ...cart,
        lines: cart.lines.map((line) =>
          line.menuItemId === action.menuItemId ? { ...line, quantity: line.quantity + 1 } : line,
        ),
      }
    case 'decrease': {
      const lines = cart.lines
        .map((line) =>
          line.menuItemId === action.menuItemId ? { ...line, quantity: line.quantity - 1 } : line,
        )
        .filter((line) => line.quantity > 0)
      return lines.length === 0 ? emptyCart : { ...cart, lines }
    }
    case 'clear':
      return emptyCart
  }
}

export function cartTotal(cart: Cart) {
  return cart.lines.reduce((sum, line) => sum + line.price * line.quantity, 0)
}

export function cartCount(cart: Cart) {
  return cart.lines.reduce((sum, line) => sum + line.quantity, 0)
}
