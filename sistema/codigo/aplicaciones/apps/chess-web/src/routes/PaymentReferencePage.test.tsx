import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { PaymentReferencePage } from './PaymentReferencePage'

const { feedback, get, post } = vi.hoisted(() => ({ feedback: { error: vi.fn(), success: vi.fn() }, get: vi.fn(), post: vi.fn() }))
vi.mock('../components/FeedbackDialog', () => ({ useFeedback: () => feedback }))
vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get, post } }))

const pending = { enrollmentId: 'enrollment-1', academyName: 'Academia Uno', offeringName: 'Curso seguro', amount: 75, enrollmentStatus: 'Pending', reviewNote: '', paymentInstructions: { accountHolder: 'Academia Uno', accountNumber: '12345', interbankCode: '', binanceWallet: '' } }
const renderPage = (id = 'enrollment-1') => render(<MemoryRouter initialEntries={[`/pagos/referencia/${id}`]}><Routes><Route path="/pagos/referencia/:enrollmentId" element={<PaymentReferencePage />} /></Routes></MemoryRouter>)

describe('PaymentReferencePage', () => {
  afterEach(() => vi.clearAllMocks())

  it('renders a pending payment and validates the private proof before submitting', async () => {
    get.mockResolvedValue({ data: [pending] })
    renderPage()

    expect(await screen.findByRole('heading', { name: 'Referencia de pago' })).toBeTruthy()
    expect(screen.getByText('Titular: Academia Uno')).toBeTruthy()
    fireEvent.change(screen.getByLabelText('Referencia de operación'), { target: { value: 'OK' } })
    fireEvent.click(screen.getByRole('button', { name: 'Enviar referencia de pago' }))
    expect(feedback.error).toHaveBeenCalledWith('Referencia incompleta', 'Ingresa al menos tres caracteres para identificar el pago.')
    expect(post).not.toHaveBeenCalled()
  })

  it('submits a managed private proof and returns to payments', async () => {
    get.mockResolvedValue({ data: [pending] })
    post.mockResolvedValueOnce({ data: { key: 'proof-key' } }).mockResolvedValueOnce({ data: {} })
    renderPage()
    await screen.findByRole('heading', { name: 'Referencia de pago' })
    fireEvent.change(screen.getByLabelText('Referencia de operación'), { target: { value: 'REF-001' } })
    fireEvent.change(screen.getByLabelText('Comprobante privado'), { target: { files: [new File(['%PDF'], 'pago.pdf', { type: 'application/pdf' })] } })
    fireEvent.click(screen.getByRole('button', { name: 'Enviar referencia de pago' }))

    await waitFor(() => expect(post).toHaveBeenNthCalledWith(1, '/learning/payments/enrollment-1/proof', expect.any(FormData)))
    await waitFor(() => expect(post).toHaveBeenNthCalledWith(2, '/learning/payments', { enrollmentId: 'enrollment-1', reference: 'REF-001', proofUrl: null, managedProofKey: 'proof-key' }))
    expect(feedback.success).toHaveBeenCalledWith('Referencia enviada', 'La academia revisará el pago antes de activar tu matrícula.')
  })

  it('shows submitted and approved payment records as read-only states', async () => {
    get.mockResolvedValueOnce({ data: [{ ...pending, paymentStatus: 'Submitted', reference: 'REF-REV' }] })
    const first = renderPage()
    expect(await screen.findByRole('heading', { name: 'Referencia en revisión' })).toBeTruthy()
    expect(screen.getByText('Referencia REF-REV recibida. La academia revisará el pago.')).toBeTruthy()
    expect(screen.queryByRole('button', { name: 'Enviar referencia de pago' })).toBeNull()
    first.unmount()

    get.mockResolvedValueOnce({ data: [{ ...pending, paymentStatus: 'Approved', enrollmentStatus: 'Active' }] })
    renderPage()
    expect(await screen.findByRole('heading', { name: 'Pago aprobado' })).toBeTruthy()
    expect(screen.getByRole('link', { name: 'Ir a mis academias' }).getAttribute('href')).toBe('/academias')
  })

  it('shows a rejected payment observation and a missing enrollment state', async () => {
    get.mockResolvedValueOnce({ data: [{ ...pending, paymentStatus: 'Rejected', reviewNote: 'El comprobante no coincide.' }] })
    const first = renderPage()
    expect(await screen.findByText('Observación: El comprobante no coincide.')).toBeTruthy()
    expect(screen.getByRole('button', { name: 'Reenviar referencia' })).toBeTruthy()
    first.unmount()

    get.mockResolvedValueOnce({ data: [] })
    renderPage('missing')
    expect(await screen.findByRole('heading', { name: 'Pago no disponible' })).toBeTruthy()
  })
})
