import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { PrivacyPage } from '@/pages/PrivacyPage'

describe('PrivacyPage', () => {
  it('says the demo collects no personal data and shows a contact email', () => {
    render(<PrivacyPage />)

    expect(screen.getByRole('heading', { name: 'Privacy policy' })).toBeInTheDocument()
    expect(screen.getByText(/built to collect no\s+personal data/)).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'mail@kiyanakiyani.de' })).toBeInTheDocument()
  })
})
