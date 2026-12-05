import { useMutation, useQueryClient } from '@tanstack/react-query'
import {
  nextDeliveryAction,
  runDeliveryAction,
  useMyDeliveries,
  type Delivery,
  type DeliveryAction,
} from '@/api/courier'
import { OrderStatusBadge } from '@/components/OrderStatusBadge'
import { Button } from '@/components/ui/button'
import { Card, CardContent } from '@/components/ui/card'
import { Skeleton } from '@/components/ui/skeleton'
import { ApiError } from '@/lib/api'
import { formatDateTime, formatPrice } from '@/lib/format'

const actionLabels: Record<DeliveryAction, string> = {
  pickup: 'Picked up',
  complete: 'Delivered',
}

export function MyDeliveries() {
  const { data: deliveries, isPending, isError, refetch } = useMyDeliveries()

  if (isPending) {
    return <Skeleton className="h-24" />
  }

  if (isError) {
    return (
      <div className="flex flex-col items-start gap-3">
        <p className="text-destructive">Could not load your deliveries.</p>
        <Button variant="outline" onClick={() => refetch()}>
          Try again
        </Button>
      </div>
    )
  }

  if (deliveries.length === 0) {
    return <p className="text-muted-foreground">No active deliveries. Accept a job below.</p>
  }

  return (
    <ul className="grid gap-3">
      {deliveries.map((delivery) => (
        <li key={delivery.orderId}>
          <ActiveDelivery delivery={delivery} />
        </li>
      ))}
    </ul>
  )
}

function ActiveDelivery({ delivery }: { delivery: Delivery }) {
  const queryClient = useQueryClient()
  const action = nextDeliveryAction(delivery.status)

  const run = useMutation({
    mutationFn: (next: DeliveryAction) => runDeliveryAction(delivery.orderId, next),
    onSettled: () => queryClient.invalidateQueries({ queryKey: ['courier', 'deliveries'] }),
  })

  return (
    <Card>
      <CardContent className="flex flex-wrap items-center justify-between gap-4">
        <div className="grid gap-1 text-sm">
          <div className="flex items-center gap-2">
            <span className="text-base font-medium">{delivery.restaurantName}</span>
            <OrderStatusBadge status={delivery.status} />
          </div>
          <p>
            <span className="text-muted-foreground">Pick up: </span>
            {delivery.restaurantAddress}
          </p>
          <p>
            <span className="text-muted-foreground">Deliver to: </span>
            {delivery.customerAddress}
          </p>
          <p className="text-muted-foreground">
            Ordered {formatDateTime(delivery.createdAtUtc)} · {formatPrice(delivery.totalAmount)}
          </p>
        </div>
        {action && (
          <Button disabled={run.isPending} onClick={() => run.mutate(action)}>
            {actionLabels[action]}
          </Button>
        )}
        {run.isError && (
          <p role="alert" className="w-full text-sm text-destructive">
            {run.error instanceof ApiError ? run.error.message : 'Something went wrong.'}
          </p>
        )}
      </CardContent>
    </Card>
  )
}
