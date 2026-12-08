import { useEffect, useState } from 'react'
import { useIsFetching, useIsMutating } from '@tanstack/react-query'
import { Loader2 } from 'lucide-react'

export function SlowServerNotice({ delayMs = 5000 }: { delayMs?: number }) {
  const isBusy = useIsFetching() + useIsMutating() > 0
  const [isSlow, setIsSlow] = useState(false)

  useEffect(() => {
    if (!isBusy) {
      return
    }
    const timer = setTimeout(() => setIsSlow(true), delayMs)
    return () => {
      clearTimeout(timer)
      setIsSlow(false)
    }
  }, [isBusy, delayMs])

  if (!isBusy || !isSlow) {
    return null
  }

  return (
    <div role="status" className="border-b bg-amber-50 text-amber-900">
      <p className="mx-auto flex max-w-5xl items-center gap-2 px-6 py-2 text-sm">
        <Loader2 className="size-4 animate-spin" aria-hidden />
        Waking up the server. On the free plan this can take up to a minute, then it is fast.
      </p>
    </div>
  )
}
