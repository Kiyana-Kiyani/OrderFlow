import type { ReactNode } from 'react'
import { DemoNote } from '@/components/DemoNote'

type Props = { locked: boolean; note: ReactNode; children: ReactNode }

export function DemoLocked({ locked, note, children }: Props) {
  if (!locked) {
    return children
  }

  return (
    <div className="grid gap-3">
      <DemoNote>{note}</DemoNote>
      <fieldset disabled className="grid min-w-0 cursor-not-allowed gap-6 opacity-60 grayscale">
        {children}
      </fieldset>
    </div>
  )
}
