import type { OrderStatus } from '@/api/orders'
import { cn } from 'cn'

const labels: Record<OrderStatus, string> = {
  Created: 'Placed',
  Preparing: 'Preparing',
  ReadyForPickup: 'Ready for pickup',
  OutForDelivery: 'On the way',
  Delivered: 'Delivered',
  Cancelled: 'Cancelled',
}

export function OrderStatusBadge({ status }: { status: OrderStatus }) {
  return (
    <span
      className={cn(
        'inline-flex rounded-full px-2.5 py-0.5 text-xs font-medium',
        status === 'Cancelled' && 'bg-destructive/10 text-destructive',
        status === 'Delivered' && 'bg-green-100 text-green-800',
        status === 'Created' && 'bg-brand/15 text-orange-800',
        status !== 'Created' &&
          status !== 'Cancelled' &&
          status !== 'Delivered' &&
          'bg-muted text-foreground',
      )}
    >
      {labels[status]}
    </span>
  )
}
