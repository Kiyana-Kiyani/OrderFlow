import { Link, useSearchParams } from 'react-router'
import { useMyOrders, type OrderSummary } from '@/api/orders'
import { OrderStatusBadge } from '@/components/OrderStatusBadge'
import { Button } from '@/components/ui/button'
import { Card, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Skeleton } from '@/components/ui/skeleton'
import { formatDateTime, formatPrice } from '@/lib/format'

const pageSize = 5

export function MyOrdersPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const page = Math.max(1, Number(searchParams.get('page')) || 1)
  const { data, isPending, isError, isPlaceholderData, refetch } = useMyOrders(page, pageSize)

  function goToPage(next: number) {
    setSearchParams(next === 1 ? {} : { page: String(next) })
  }

  return (
    <section className="py-12">
      <h1 className="text-2xl font-semibold">My orders</h1>

      <div className="mt-6">
        {isPending ? (
          <div className="grid gap-3">
            {[1, 2, 3].map((n) => (
              <Skeleton key={n} className="h-20" />
            ))}
          </div>
        ) : isError ? (
          <div className="flex flex-col items-start gap-3">
            <p className="text-destructive">Could not load your orders.</p>
            <Button variant="outline" onClick={() => refetch()}>
              Try again
            </Button>
          </div>
        ) : data.totalCount === 0 ? (
          <p className="text-muted-foreground">
            No orders yet.{' '}
            <Link to="/restaurants" className="text-foreground underline">
              Find something to eat
            </Link>
          </p>
        ) : (
          <>
            <ul className={isPlaceholderData ? 'grid gap-3 opacity-60' : 'grid gap-3'}>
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
                  onClick={() => goToPage(page - 1)}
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
                  onClick={() => goToPage(page + 1)}
                >
                  Next
                </Button>
              </div>
            )}
          </>
        )}
      </div>
    </section>
  )
}

function OrderRow({ order }: { order: OrderSummary }) {
  return (
    <Link to={`/orders/${order.orderId}`} className="block rounded-xl">
      <Card className="transition-colors hover:bg-muted/50">
        <CardHeader className="flex flex-row items-center justify-between gap-4">
          <div>
            <CardTitle className="flex items-center gap-2">
              {order.restaurantName}
              <OrderStatusBadge status={order.status} />
            </CardTitle>
            <CardDescription>{formatDateTime(order.createdAtUtc)}</CardDescription>
          </div>
          <span className="font-medium">{formatPrice(order.totalAmount)}</span>
        </CardHeader>
      </Card>
    </Link>
  )
}
