import { describe, expect, it } from 'vitest'
import { cuisineOf } from '@/lib/cuisine'

describe('cuisineOf', () => {
  it('finds the cuisine from the name', () => {
    expect(cuisineOf('Sushi Mitte').label).toBe('Japanese')
    expect(cuisineOf('Kreuzberg Burger Co.').label).toBe('Burgers')
  })

  it('also looks at the description, ignoring case', () => {
    expect(cuisineOf('Anatolia', 'TURKISH grill classics').label).toBe('Grill')
  })

  it('falls back to a general restaurant look', () => {
    expect(cuisineOf('Chez Nous', null).label).toBe('Restaurant')
  })
})
