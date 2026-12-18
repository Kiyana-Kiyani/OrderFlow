import { Check, X } from 'lucide-react'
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
  const steps = timelineSteps(order)
  const lastDone = steps.findLastIndex((step) => step.at)
  const finished = order.timeline.deliveredAtUtc !== null || order.timeline.cancelledAtUtc !== null

  return (
    <ol>
      {steps.map((step, index) => {
        const done = step.at !== null
        const current = index === lastDone && !finished
        const cancelled = step.label === 'Cancelled'
        const next = steps[index + 1]

        return (
          <li
            key={step.label}
            aria-current={current ? 'step' : undefined}
            className="relative flex gap-4 pb-6 last:pb-0"
          >
            {next && (
              <span
                aria-hidden
                className={cn(
                  'absolute top-6 bottom-0 left-[11px] w-0.5 rounded-full',
                  next.at ? 'bg-primary' : 'bg-border',
                )}
              />
            )}
            <span className="relative flex size-6 shrink-0 items-center justify-center">
              {current && (
                <span className="absolute inline-flex size-full animate-ping rounded-full bg-primary/30" />
              )}
              <span
                className={cn(
                  'relative flex size-6 items-center justify-center rounded-full text-white',
                  done ? 'bg-primary' : 'border-2 border-border bg-card',
                  cancelled && 'bg-destructive',
                  current && 'ring-4 ring-primary/20',
                )}
              >
                {cancelled ? (
                  <X className="size-3.5" strokeWidth={3} />
                ) : (
                  done && <Check className="size-3.5" strokeWidth={3} />
                )}
              </span>
            </span>
            <div className="flex flex-1 items-baseline justify-between gap-3 pt-0.5">
              <span
                className={cn(
                  'text-sm',
                  !done && 'text-muted-foreground',
                  current && 'font-semibold',
                  cancelled && 'font-semibold text-destructive',
                )}
              >
                {step.label}
              </span>
              {step.at && (
                <time dateTime={step.at} className="text-sm text-muted-foreground tabular-nums">
                  {formatTime(step.at)}
                </time>
              )}
            </div>
          </li>
        )
      })}
    </ol>
  )
}
