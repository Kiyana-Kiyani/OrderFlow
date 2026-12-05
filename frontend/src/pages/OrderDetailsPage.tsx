import { useParams } from 'react-router'

export function OrderDetailsPage() {
  const { orderId } = useParams()

  return (
    <section className="py-12">
      <h1 className="text-2xl font-semibold">Order placed</h1>
      <p className="mt-2 text-muted-foreground">
        Order {orderId}. Its details and status come next.
      </p>
    </section>
  )
}
