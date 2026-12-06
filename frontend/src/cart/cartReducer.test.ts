import { describe, expect, it } from 'vitest'
import { cartReducer, cartTotal, emptyCart, type Cart } from '@/cart/cartReducer'

const pizza = { id: 'r1', name: 'Demo Pizza' }
const bowls = { id: 'r2', name: 'Demo Bowls' }
const salami = { menuItemId: 'm1', name: 'Salami', price: 11 }
const tiramisu = { menuItemId: 'm2', name: 'Tiramisu', price: 5.5 }

function add(cart: Cart, item = salami, restaurant = pizza) {
  return cartReducer(cart, { type: 'add', restaurant, item })
}

describe('cartReducer', () => {
  it('adds the same item twice as one line with quantity 2', () => {
    const cart = add(add(emptyCart))

    expect(cart.lines).toEqual([{ ...salami, quantity: 2 }])
  })

  it('starts a new cart when the item is from another restaurant', () => {
    const cart = add(add(emptyCart), { ...tiramisu, menuItemId: 'm9' }, bowls)

    expect(cart.restaurant).toEqual(bowls)
    expect(cart.lines).toHaveLength(1)
  })

  it('removes the line when its quantity goes to zero and empties the cart', () => {
    const cart = cartReducer(add(emptyCart), { type: 'decrease', menuItemId: 'm1' })

    expect(cart).toEqual(emptyCart)
  })

  it('sums price times quantity', () => {
    const cart = add(add(add(emptyCart)), tiramisu)

    expect(cartTotal(cart)).toBe(27.5)
  })
})
