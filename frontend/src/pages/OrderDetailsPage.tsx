import { Link, useParams } from 'react-router'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { canCancel, cancelOrder, useOrder } from '@/api/orders'
import { OrderStatusBadge } from '@/components/OrderStatusBadge'
import { OrderTimeline } from '@/components/OrderTimeline'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { Skeleton } from '@/components/ui/skeleton'
import { ApiError } from '@/lib/api'
import { formatDateTime, formatPrice } from '@/lib/format'

export function OrderDetailsPage() {
  const { orderId = '' } = useParams()
  const { data: order, isPending, isError, error } = useOrder(orderId)
  const queryClient = useQueryClient()

  const cancel = useMutation({
    mutationFn: () => cancelOrder(orderId),
    onSettled: () => queryClient.invalidateQueries({ queryKey: ['orders'] }),
  })

  function handleCancel() {
    if (window.confirm('Cancel this order?')) {
      cancel.mutate()
    }
  }

  if (isPending) {
    return (
      <section className="grid gap-4 py-12">
        <Skeleton className="h-8 w-56" />
        <Skeleton className="h-64" />
      </section>
    )
  }

  if (isError) {
    const notFound = error instanceof ApiError && (error.status === 404 || error.status === 403)
    return (
      <section className="py-12">
        <p className="text-destructive">
          {notFound ? 'We could not find this order.' : 'Could not load the order.'}
        </p>
        <Link to="/orders" className="mt-3 inline-block text-sm underline">
          Back to my orders
        </Link>
      </section>
    )
  }

  return (
    <section className="py-12">
      <Link to="/orders" className="text-sm text-muted-foreground hover:underline">
        ← My orders
      </Link>
      <div className="mt-2 flex flex-wrap items-center gap-3">
        <h1 className="text-2xl font-semibold">{order.restaurantName}</h1>
        <OrderStatusBadge status={order.status} />
      </div>
      <p className="text-sm text-muted-foreground">
        Ordered {formatDateTime(order.createdAtUtc)} · Deliver to {order.customerAddress}
      </p>

      {canCancel(order) && (
        <Button
          variant="outline"
          className="mt-4"
          disabled={cancel.isPending}
          onClick={handleCancel}
        >
          {cancel.isPending ? 'Cancelling…' : 'Cancel order'}
        </Button>
      )}
      {cancel.isError && (
        <p role="alert" className="mt-2 text-sm text-destructive">
          {cancel.error instanceof ApiError
            ? cancel.error.message
            : 'Could not cancel the order. Please try again.'}
        </p>
      )}

      <div className="mt-8 grid gap-6 md:grid-cols-2">
        <Card>
          <CardHeader>
            <CardTitle>Status</CardTitle>
          </CardHeader>
          <CardContent>
            <OrderTimeline order={order} />
          </CardContent>
        </Card>

        <Card className="md:self-start">
          <CardHeader>
            <CardTitle>Items</CardTitle>
          </CardHeader>
          <CardContent>
            <ul className="grid gap-2 text-sm">
              {order.items.map((item) => (
                <li key={item.menuItemId} className="flex justify-between gap-2">
                  <span>
                    {item.quantity} × {item.menuItemName}
                  </span>
                  <span>{formatPrice(item.lineTotal)}</span>
                </li>
              ))}
            </ul>
            <div className="mt-4 flex justify-between border-t pt-4 font-medium">
              <span>Total</span>
              <span>{formatPrice(order.totalAmount)}</span>
            </div>
          </CardContent>
        </Card>
      </div>
    </section>
  )
}
