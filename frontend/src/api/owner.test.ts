import { describe, expect, it } from 'vitest'
import { availableActions } from '@/api/owner'

describe('availableActions', () => {
  it('lets the owner accept or reject a new order', () => {
    expect(availableActions({ status: 'Created' })).toEqual(['accept', 'reject'])
  })

  it('lets the owner mark an order ready once it is being prepared', () => {
    expect(availableActions({ status: 'Preparing' })).toEqual(['ready'])
  })

  it('offers nothing once the order has left the kitchen', () => {
    expect(availableActions({ status: 'ReadyForPickup' })).toEqual([])
    expect(availableActions({ status: 'Cancelled' })).toEqual([])
  })
})
