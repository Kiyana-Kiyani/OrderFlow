import { useEffect, useReducer, useRef, type ReactNode } from 'react'
import { useAuth } from '@/auth/AuthContext'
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
  const { user, isLoading } = useAuth()
  const lastUserId = useRef<string | null | undefined>(undefined)

  useEffect(() => {
    if (isLoading) {
      return
    }
    const userId = user?.userId ?? null
    if (
      lastUserId.current !== undefined &&
      lastUserId.current !== null &&
      lastUserId.current !== userId
    ) {
      dispatch({ type: 'clear' })
    }
    lastUserId.current = userId
  }, [user, isLoading])

  useEffect(() => {
    localStorage.setItem(storageKey, JSON.stringify(cart))
  }, [cart])

  return <CartContext.Provider value={{ cart, dispatch }}>{children}</CartContext.Provider>
}
