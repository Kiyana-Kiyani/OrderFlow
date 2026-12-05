import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import type { OrderDetails } from '@/api/orders'
import { OrderTimeline } from '@/components/OrderTimeline'

function order(timeline: Partial<OrderDetails['timeline']>): OrderDetails {
  return {
    orderId: 'o1',
    restaurantId: 'r1',
    restaurantName: 'Demo Pizza',
    status: 'Created',
    payment: 'Pending',
    totalAmount: 11,
    createdAtUtc: '2026-12-05T12:00:00Z',
    customerAddress: 'Torstraße 1, Berlin',
    courierUserId: null,
    items: [],
    timeline: {
      paidAtUtc: null,
      acceptedAtUtc: null,
      readyAtUtc: null,
      courierAssignedAtUtc: null,
      pickedUpAtUtc: null,
      deliveredAtUtc: null,
      cancelledAtUtc: null,
      ...timeline,
    },
  }
}

describe('OrderTimeline', () => {
  it('shows every step, with a time only for the steps that happened', () => {
    render(<OrderTimeline order={order({ paidAtUtc: '2026-12-05T12:01:00Z' })} />)

    expect(screen.getAllByRole('listitem')).toHaveLength(7)
    expect(screen.getAllByRole('time')).toHaveLength(2)
  })

  it('ends with Cancelled and hides the steps that will never happen', () => {
    render(<OrderTimeline order={order({ cancelledAtUtc: '2026-12-05T12:02:00Z' })} />)

    expect(screen.getByText('Cancelled')).toBeInTheDocument()
    expect(screen.queryByText('Delivered')).not.toBeInTheDocument()
    expect(screen.getAllByRole('listitem')).toHaveLength(2)
  })
})
