import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { DemoLocked } from '@/components/DemoLocked'

describe('DemoLocked', () => {
  it('shows the controls greyed out and disabled, with a note', () => {
    render(
      <DemoLocked locked note="Locked in the demo.">
        <button type="button">Save changes</button>
      </DemoLocked>,
    )

    expect(screen.getByText('Locked in the demo.')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Save changes' })).toBeDisabled()
  })

  it('leaves the controls untouched for real users', () => {
    render(
      <DemoLocked locked={false} note="Locked in the demo.">
        <button type="button">Save changes</button>
      </DemoLocked>,
    )

    expect(screen.queryByText('Locked in the demo.')).not.toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Save changes' })).toBeEnabled()
  })
})
