import { screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { RegisterPage } from '@/pages/RegisterPage'
import { renderWithAuth } from '@/test/renderWithAuth'

describe('RegisterPage', () => {
  it('shows the form while sign-up is open', () => {
    renderWithAuth(<RegisterPage />)

    expect(screen.getByRole('button', { name: 'Create account' })).toBeInTheDocument()
  })

  it('greys out the form and offers the demo accounts when sign-up is closed', () => {
    renderWithAuth(<RegisterPage />, {
      authOptions: { registrationEnabled: false, demoEnabled: true },
    })

    expect(screen.getByText(/Sign-up is closed on the public demo/)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Create account' })).toBeDisabled()
    expect(screen.getByLabelText('Email')).toBeDisabled()
    expect(screen.getAllByRole('button', { name: /Try as/ })).toHaveLength(3)
  })
})
