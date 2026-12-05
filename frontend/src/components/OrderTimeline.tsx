import type { OrderDetails } from '@/api/orders'
import { cn } from 'cn'
import { formatTime } from '@/lib/format'

type Step = { label: string; at: string | null }

function timelineSteps(order: OrderDetails): Step[] {
  const { timeline } = order
  const steps: Step[] = [
    { label: 'Order placed', at: order.createdAtUtc },
    { label: 'Payment received', at: timeline.paidAtUtc },
    { label: 'Restaurant accepted', at: timeline.acceptedAtUtc },
    { label: 'Ready for pickup', at: timeline.readyAtUtc },
    { label: 'Courier assigned', at: timeline.courierAssignedAtUtc },
    { label: 'Picked up', at: timeline.pickedUpAtUtc },
    { label: 'Delivered', at: timeline.deliveredAtUtc },
  ]

  if (timeline.cancelledAtUtc) {
    return [...steps.filter((step) => step.at), { label: 'Cancelled', at: timeline.cancelledAtUtc }]
  }
  return steps
}

export function OrderTimeline({ order }: { order: OrderDetails }) {
  return (
    <ol className="grid gap-3">
      {timelineSteps(order).map((step) => (
        <li key={step.label} className="flex items-center gap-3">
          <span
            className={cn(
              'size-3 rounded-full border-2',
              step.at ? 'border-primary bg-primary' : 'border-muted-foreground/40',
              step.label === 'Cancelled' && 'border-destructive bg-destructive',
            )}
          />
          <span className={cn('flex-1 text-sm', !step.at && 'text-muted-foreground')}>
            {step.label}
          </span>
          {step.at && (
            <time dateTime={step.at} className="text-sm text-muted-foreground">
              {formatTime(step.at)}
            </time>
          )}
        </li>
      ))}
    </ol>
  )
}
