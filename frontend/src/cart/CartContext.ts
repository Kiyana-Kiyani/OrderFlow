import { createContext, useContext, type Dispatch } from 'react'
import type { Cart, CartAction } from '@/cart/cartReducer'

export type CartContextValue = {
  cart: Cart
  dispatch: Dispatch<CartAction>
}

export const CartContext = createContext<CartContextValue | null>(null)

export function useCart() {
  const value = useContext(CartContext)
  if (!value) {
    throw new Error('useCart must be used inside CartProvider')
  }
  return value
}
