import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { DemoBanner } from '@/components/DemoBanner'
import { renderWithAuth, testUser } from '@/test/renderWithAuth'

describe('DemoBanner', () => {
  it('names the current role and switches to another one', async () => {
    const signInDemo = vi.fn().mockResolvedValue(undefined)
    const user = { ...testUser(['Customer']), isDemo: true }
    renderWithAuth(<DemoBanner user={user} />, { auth: { user, signInDemo } })

    expect(screen.getByText('Demo: you are the customer.')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Customer' })).not.toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Restaurant owner' }))

    expect(signInDemo).toHaveBeenCalledWith('Owner')
  })
})
