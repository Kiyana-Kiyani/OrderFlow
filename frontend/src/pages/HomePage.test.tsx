import { screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { HomePage } from '@/pages/HomePage'
import { renderWithAuth, testUser } from '@/test/renderWithAuth'

describe('HomePage', () => {
  it('offers sign in to visitors', () => {
    renderWithAuth(<HomePage />)

    expect(screen.getByRole('link', { name: 'Sign in' })).toBeInTheDocument()
  })

  it('offers a shortcut to the signed-in user instead of sign in', () => {
    renderWithAuth(<HomePage />, { auth: { user: testUser(['Courier']) } })

    expect(screen.queryByRole('link', { name: 'Sign in' })).not.toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'My deliveries' })).toHaveAttribute('href', '/courier')
  })
})
