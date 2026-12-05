import { useEffect } from 'react'
import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr'
import { useQueryClient } from '@tanstack/react-query'
import type { OrderStatus } from '@/api/orders'
import { getTokens } from '@/lib/tokens'

const baseUrl = import.meta.env.VITE_API_URL ?? ''

type StatusUpdate = {
  orderId: string
  status: OrderStatus
  message: string
}

export function useOrderStatusUpdates(customerId: string | null) {
  const queryClient = useQueryClient()

  useEffect(() => {
    if (!customerId) {
      return
    }

    const connection = new HubConnectionBuilder()
      .withUrl(`${baseUrl}/hubs/orders`, {
        accessTokenFactory: () => getTokens()?.accessToken ?? '',
      })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build()

    function refreshOrders() {
      queryClient.invalidateQueries({ queryKey: ['orders'] })
    }

    connection.on('ReceiveStatusUpdate', (update: StatusUpdate) => {
      queryClient.invalidateQueries({ queryKey: ['orders', update.orderId] })
      queryClient.invalidateQueries({ queryKey: ['orders', 'mine'] })
    })
    connection.onreconnected(refreshOrders)

    connection.start().catch(() => {})

    return () => {
      connection.stop()
    }
  }, [customerId, queryClient])
}
