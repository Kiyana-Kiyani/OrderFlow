import { useEffect, useState } from 'react'
import { updateLocation } from '@/api/courier'

export type LocationState = 'off' | 'waiting' | 'sharing' | 'blocked' | 'unsupported'

const sendEveryMs = 60_000
const isSupported = typeof navigator !== 'undefined' && 'geolocation' in navigator

export function useShareLocation(enabled: boolean): LocationState {
  const [state, setState] = useState<LocationState>('waiting')

  useEffect(() => {
    if (!enabled || !isSupported) {
      return
    }

    let cancelled = false

    function send() {
      navigator.geolocation.getCurrentPosition(
        (position) => {
          updateLocation(position.coords.latitude, position.coords.longitude)
            .then(() => !cancelled && setState('sharing'))
            .catch(() => {})
        },
        () => !cancelled && setState('blocked'),
      )
    }

    send()
    const timer = setInterval(send, sendEveryMs)

    return () => {
      cancelled = true
      clearInterval(timer)
    }
  }, [enabled])

  if (!enabled) {
    return 'off'
  }
  return isSupported ? state : 'unsupported'
}
