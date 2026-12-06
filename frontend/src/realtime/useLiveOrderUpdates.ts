import { useEffect } from 'react'
import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr'
import { useQueryClient } from '@tanstack/react-query'
import type { CurrentUser } from '@/api/auth'
import { getTokens } from '@/lib/tokens'

const baseUrl = import.meta.env.VITE_API_URL ?? ''

type OrderEvent = { orderId: string }

export function useLiveOrderUpdates(user: CurrentUser | null) {
  const queryClient = useQueryClient()
  const userId = user?.userId ?? null
  const isCustomer = user?.roles.includes('Customer') ?? false
  const isOwner = user?.roles.includes('Owner') ?? false
  const isCourier = user?.roles.includes('Courier') ?? false

  useEffect(() => {
    if (!userId || (!isCustomer && !isOwner && !isCourier)) {
      return
    }

    const connection = new HubConnectionBuilder()
      .withUrl(`${baseUrl}/hubs/orders`, {
        accessTokenFactory: () => getTokens()?.accessToken ?? '',
      })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build()

    function refresh(queryKey: unknown[]) {
      queryClient.invalidateQueries({ queryKey })
    }

    if (isCustomer) {
      connection.on('ReceiveStatusUpdate', (event: OrderEvent) => {
        refresh(['orders', event.orderId])
        refresh(['orders', 'mine'])
      })
    }

    if (isOwner) {
      connection.on('ReceiveNewOrder', () => refresh(['owner', 'restaurants']))
      connection.on('ReceiveOrderStatusUpdate', () => refresh(['owner', 'restaurants']))
    }

    if (isCourier) {
      connection.on('ReceiveAvailableOrder', () => refresh(['courier', 'jobs']))
    }

    connection.onreconnected(() => {
      refresh(['orders'])
      refresh(['owner'])
      refresh(['courier'])
    })

    connection.start().catch(() => {})

    return () => {
      connection.stop()
    }
  }, [userId, isCustomer, isOwner, isCourier, queryClient])
}
