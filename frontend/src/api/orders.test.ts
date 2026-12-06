import { describe, expect, it } from 'vitest'
import { canCancel } from '@/api/orders'

describe('canCancel', () => {
  it('allows cancelling a placed order that is not paid yet', () => {
    expect(canCancel({ status: 'Created', payment: 'Pending' })).toBe(true)
  })

  it('does not allow cancelling a paid order', () => {
    expect(canCancel({ status: 'Created', payment: 'Succeeded' })).toBe(false)
  })

  it('does not allow cancelling once the restaurant has started', () => {
    expect(canCancel({ status: 'Preparing', payment: 'Pending' })).toBe(false)
  })
})
