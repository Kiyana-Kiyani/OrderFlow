import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { ConfirmDialog } from '@/components/ConfirmDialog'

function renderDialog() {
  const onConfirm = vi.fn()
  const onOpenChange = vi.fn()
  render(
    <ConfirmDialog
      open
      onOpenChange={onOpenChange}
      title="Cancel this order?"
      description="You cannot undo this."
      confirmLabel="Cancel order"
      destructive
      onConfirm={onConfirm}
    />,
  )
  return { onConfirm, onOpenChange }
}

describe('ConfirmDialog', () => {
  it('runs the action when the user confirms', async () => {
    const { onConfirm } = renderDialog()

    await userEvent.click(screen.getByRole('button', { name: 'Cancel order' }))

    expect(onConfirm).toHaveBeenCalledOnce()
  })

  it('closes without running the action when the user backs out', async () => {
    const { onConfirm, onOpenChange } = renderDialog()

    await userEvent.click(screen.getByRole('button', { name: 'Keep it' }))

    expect(onConfirm).not.toHaveBeenCalled()
    expect(onOpenChange).toHaveBeenCalledWith(false)
  })
})
