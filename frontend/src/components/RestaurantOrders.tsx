import { useSearchParams } from 'react-router'
import { cn } from 'cn'
import type { OrderStatus } from '@/api/orders'
import { useRestaurantOrders, type RestaurantOrder } from '@/api/owner'
import { OrderStatusBadge } from '@/components/OrderStatusBadge'
import { OwnerOrderActions } from '@/components/OwnerOrderActions'
import { Button } from '@/components/ui/button'
import { Card, CardContent } from '@/components/ui/card'
import { Skeleton } from '@/components/ui/skeleton'
import { formatDateTime, formatPrice } from '@/lib/format'

const pageSize = 10

const tabs: { label: string; status: OrderStatus | null }[] = [
  { label: 'All', status: null },
  { label: 'New', status: 'Created' },
  { label: 'Preparing', status: 'Preparing' },
  { label: 'Ready', status: 'ReadyForPickup' },
  { label: 'On the way', status: 'OutForDelivery' },
  { label: 'Delivered', status: 'Delivered' },
  { label: 'Cancelled', status: 'Cancelled' },
]

export function RestaurantOrders({ restaurantId }: { restaurantId: string }) {
  const [searchParams, setSearchParams] = useSearchParams()
  const status = tabs.find((tab) => tab.status === searchParams.get('status'))?.status ?? null
  const page = Math.max(1, Number(searchParams.get('page')) || 1)
  const { data, isPending, isError, isPlaceholderData, refetch } = useRestaurantOrders(
    restaurantId,
    status,
    page,
    pageSize,
  )

  function show(next: { status?: OrderStatus | null; page?: number }) {
    const nextStatus = next.status === undefined ? status : next.status
    const nextPage = next.page ?? 1
    const params: Record<string, string> = {}
    if (nextStatus) {
      params.status = nextStatus
    }
    if (nextPage > 1) {
      params.page = String(nextPage)
    }
    setSearchParams(params)
  }

  return (
    <div>
      <div role="tablist" className="flex flex-wrap gap-2">
        {tabs.map((tab) => (
          <Button
            key={tab.label}
            role="tab"
            aria-selected={tab.status === status}
            variant={tab.status === status ? 'default' : 'outline'}
            size="sm"
            onClick={() => show({ status: tab.status })}
          >
            {tab.label}
          </Button>
        ))}
      </div>

      <div className="mt-4">
        {isPending ? (
          <div className="grid gap-3">
            {[1, 2, 3].map((n) => (
              <Skeleton key={n} className="h-20" />
            ))}
          </div>
        ) : isError ? (
          <div className="flex flex-col items-start gap-3">
            <p className="text-destructive">Could not load the orders.</p>
            <Button variant="outline" onClick={() => refetch()}>
              Try again
            </Button>
          </div>
        ) : data.totalCount === 0 ? (
          <p className="text-muted-foreground">No orders here.</p>
        ) : (
          <>
            <ul className={cn('grid gap-3', isPlaceholderData && 'opacity-60')}>
              {data.items.map((order) => (
                <li key={order.orderId}>
                  <OrderRow order={order} />
                </li>
              ))}
            </ul>

            {data.totalPages > 1 && (
              <div className="mt-6 flex items-center gap-3">
                <Button
                  variant="outline"
                  size="sm"
                  disabled={page <= 1}
                  onClick={() => show({ page: page - 1 })}
                >
                  Previous
                </Button>
                <span className="text-sm text-muted-foreground">
                  Page {page} of {data.totalPages}
                </span>
                <Button
                  variant="outline"
                  size="sm"
                  disabled={page >= data.totalPages}
                  onClick={() => show({ page: page + 1 })}
                >
                  Next
                </Button>
              </div>
            )}
          </>
        )}
      </div>
    </div>
  )
}

function OrderRow({ order }: { order: RestaurantOrder }) {
  return (
    <Card>
      <CardContent className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <div className="flex items-center gap-2">
            <span className="font-medium">#{order.orderId.slice(0, 8)}</span>
            <OrderStatusBadge status={order.status} />
          </div>
          <p className="text-sm text-muted-foreground">
            {formatDateTime(order.createdAtUtc)} · {order.itemCount}{' '}
            {order.itemCount === 1 ? 'item' : 'items'} · {order.customerAddress}
          </p>
        </div>
        <span className="font-medium">{formatPrice(order.totalAmount)}</span>
        <OwnerOrderActions order={order} />
      </CardContent>
    </Card>
  )
}
