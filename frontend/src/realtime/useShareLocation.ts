import { useEffect, useState } from 'react'
import { updateLocation } from '@/api/courier'

export type LocationState = 'off' | 'waiting' | 'sharing' | 'blocked' | 'unsupported'

const sendEveryMs = 60_000
const isSupported = typeof navigator !== 'undefined' && 'geolocation' in navigator

export type FixedLocation = { latitude: number; longitude: number }

export function useShareLocation(enabled: boolean, fixedLocation?: FixedLocation): LocationState {
  const [state, setState] = useState<LocationState>('waiting')
  const fixedLatitude = fixedLocation?.latitude
  const fixedLongitude = fixedLocation?.longitude

  useEffect(() => {
    if (!enabled || (!isSupported && fixedLatitude === undefined)) {
      return
    }

    let cancelled = false

    function send() {
      if (fixedLatitude !== undefined && fixedLongitude !== undefined) {
        updateLocation(fixedLatitude, fixedLongitude)
          .then(() => !cancelled && setState('sharing'))
          .catch(() => {})
        return
      }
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
  }, [enabled, fixedLatitude, fixedLongitude])

  if (!enabled) {
    return 'off'
  }
  return isSupported || fixedLatitude !== undefined ? state : 'unsupported'
}
