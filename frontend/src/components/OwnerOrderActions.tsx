import { useState, type FormEvent } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import {
  availableActions,
  runOwnerAction,
  type OwnerAction,
  type RestaurantOrder,
} from '@/api/owner'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { useAuth } from '@/auth/AuthContext'
import { ApiError } from '@/lib/api'

export function OwnerOrderActions({ order }: { order: RestaurantOrder }) {
  const queryClient = useQueryClient()
  const [isRejecting, setIsRejecting] = useState(false)
  const [reason, setReason] = useState('')
  const { user } = useAuth()

  const action = useMutation({
    mutationFn: ({ type, reason }: { type: OwnerAction; reason?: string }) =>
      runOwnerAction(order.orderId, type, reason),
    onSuccess: () => setIsRejecting(false),
    onSettled: () => queryClient.invalidateQueries({ queryKey: ['owner', 'restaurants'] }),
  })

  const actions = availableActions(order)
  if (actions.length === 0) {
    return null
  }

  function handleReject(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    action.mutate({ type: 'reject', reason: reason.trim() })
  }

  const error = action.isError && (
    <p role="alert" className="w-full text-sm text-destructive">
      {action.error instanceof ApiError ? action.error.message : 'Something went wrong.'}
    </p>
  )

  if (isRejecting) {
    return (
      <form onSubmit={handleReject} className="flex w-full flex-wrap items-center gap-2">
        <Input
          aria-label="Reason for rejecting"
          placeholder={
            user?.isDemo ? 'Reason: locked in the demo' : 'Reason (optional), e.g. out of dough'
          }
          title={user?.isDemo ? 'Real owners can tell the customer why.' : undefined}
          disabled={user?.isDemo}
          maxLength={200}
          value={reason}
          onChange={(e) => setReason(e.target.value)}
          className="max-w-xs"
        />
        <Button type="submit" variant="destructive" size="sm" disabled={action.isPending}>
          Reject order
        </Button>
        <Button type="button" variant="ghost" size="sm" onClick={() => setIsRejecting(false)}>
          Back
        </Button>
        {error}
      </form>
    )
  }

  return (
    <div className="flex w-full flex-wrap items-center gap-2">
      {actions.includes('accept') && (
        <Button
          size="sm"
          disabled={action.isPending}
          onClick={() => action.mutate({ type: 'accept' })}
        >
          Accept
        </Button>
      )}
      {actions.includes('reject') && (
        <Button
          variant="outline"
          size="sm"
          disabled={action.isPending}
          onClick={() => setIsRejecting(true)}
        >
          Reject
        </Button>
      )}
      {actions.includes('ready') && (
        <Button
          size="sm"
          disabled={action.isPending}
          onClick={() => action.mutate({ type: 'ready' })}
        >
          Ready for pickup
        </Button>
      )}
      {error}
    </div>
  )
}
