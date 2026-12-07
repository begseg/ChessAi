import { fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import { PaymentSandboxPage } from './PaymentSandboxPage'

const feedback = { error: vi.fn(), success: vi.fn() }
vi.mock('../components/FeedbackDialog', () => ({ useFeedback: () => feedback }))

describe('PaymentSandboxPage', () => {
  it('validates a local payment fixture without requesting a provider or persisting a payment', () => {
    render(<MemoryRouter><PaymentSandboxPage /></MemoryRouter>)
    fireEvent.click(screen.getByRole('button', { name: 'Ejecutar validación local' }))
    expect(feedback.success).toHaveBeenCalledWith('Sandbox validado', expect.stringContaining('No se creó una preferencia'))
    expect(screen.getByText('Preflight correcto')).toBeTruthy()
    expect(screen.getByText('Sin transacción ni persistencia')).toBeTruthy()
    expect(screen.getByRole('link', { name: 'Volver a cobranzas' }).getAttribute('href')).toBe('/admin/consultas/cobranzas')
  })
})
