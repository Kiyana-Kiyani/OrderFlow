import { useEffect, useReducer, type ReactNode } from 'react'
import { CartContext } from '@/cart/CartContext'
import { cartReducer, emptyCart, type Cart } from '@/cart/cartReducer'

const storageKey = 'orderflow.cart'

function loadCart(): Cart {
  try {
    const saved = localStorage.getItem(storageKey)
    return saved ? (JSON.parse(saved) as Cart) : emptyCart
  } catch {
    return emptyCart
  }
}

export function CartProvider({ children }: { children: ReactNode }) {
  const [cart, dispatch] = useReducer(cartReducer, undefined, loadCart)

  useEffect(() => {
    localStorage.setItem(storageKey, JSON.stringify(cart))
  }, [cart])

  return <CartContext.Provider value={{ cart, dispatch }}>{children}</CartContext.Provider>
}
