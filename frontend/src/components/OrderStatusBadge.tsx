import type { OrderStatus } from '@/api/orders'
import { cn } from 'cn'

const styles: Record<OrderStatus, { label: string; badge: string; dot: string }> = {
  Created: { label: 'Placed', badge: 'bg-orange-100 text-orange-800', dot: 'bg-orange-500' },
  Preparing: { label: 'Preparing', badge: 'bg-amber-100 text-amber-800', dot: 'bg-amber-500' },
  ReadyForPickup: {
    label: 'Ready for pickup',
    badge: 'bg-sky-100 text-sky-800',
    dot: 'bg-sky-500',
  },
  OutForDelivery: {
    label: 'On the way',
    badge: 'bg-violet-100 text-violet-800',
    dot: 'bg-violet-500',
  },
  Delivered: { label: 'Delivered', badge: 'bg-green-100 text-green-800', dot: 'bg-green-600' },
  Cancelled: { label: 'Cancelled', badge: 'bg-red-100 text-red-800', dot: 'bg-red-500' },
}

export function OrderStatusBadge({ status }: { status: OrderStatus }) {
  const style = styles[status]

  return (
    <span
      className={cn(
        'inline-flex items-center gap-1.5 rounded-full px-2.5 py-0.5 text-xs font-medium',
        style.badge,
      )}
    >
      <span className={cn('size-1.5 rounded-full', style.dot)} />
      {style.label}
    </span>
  )
}
