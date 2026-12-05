import { describe, expect, it } from 'vitest'
import { nextDeliveryAction } from '@/api/courier'

describe('nextDeliveryAction', () => {
  it('asks the courier to pick up an accepted job', () => {
    expect(nextDeliveryAction('ReadyForPickup')).toBe('pickup')
  })

  it('asks the courier to complete a job on the way', () => {
    expect(nextDeliveryAction('OutForDelivery')).toBe('complete')
  })

  it('has nothing left to do once delivered', () => {
    expect(nextDeliveryAction('Delivered')).toBeNull()
  })
})
