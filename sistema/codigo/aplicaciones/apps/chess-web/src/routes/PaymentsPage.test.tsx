import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { PaymentsPage } from './PaymentsPage'

const { feedback, get, post } = vi.hoisted(() => ({
  feedback: { error: vi.fn(), success: vi.fn(), confirm: vi.fn().mockResolvedValue(true) },
  get: vi.fn(),
  post: vi.fn(),
}))

vi.mock('../components/FeedbackDialog', () => ({ useFeedback: () => feedback }))
vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get, post } }))

describe('PaymentsPage', () => {
  afterEach(() => vi.clearAllMocks())

  it('submits a manual proof link through the secured payment flow', async () => {
    const payment = { enrollmentId: 'enrollment-1', academyName: 'Academia Uno', offeringName: 'Curso seguro', amount: 75, enrollmentStatus: 'Pending', reviewNote: '', paymentInstructions: { accountHolder: '', accountNumber: '', interbankCode: '', binanceWallet: '' } }
    get.mockResolvedValue({ data: [payment] })
    post.mockResolvedValue({ data: { ...payment, paymentStatus: 'Submitted', reference: 'REF-HTTPS' } })

    render(<MemoryRouter><PaymentsPage /></MemoryRouter>)

    expect(await screen.findByText('Curso seguro')).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Referencia manual' }))
    expect(screen.getByRole('dialog', { name: 'Curso seguro' })).toBeTruthy()
    expect(screen.getByText('Alternativamente, usa una URL HTTPS sin credenciales embebidas.')).toBeTruthy()
    fireEvent.change(screen.getByLabelText('Referencia de operación'), { target: { value: 'REF-HTTPS' } })
    fireEvent.change(screen.getByLabelText(/Enlace seguro del comprobante/), { target: { value: 'https://proof.example.test/receipt' } })
    fireEvent.click(screen.getByRole('button', { name: 'Enviar referencia de pago' }))

    await waitFor(() => expect(post).toHaveBeenCalledWith('/learning/payments', { enrollmentId: 'enrollment-1', reference: 'REF-HTTPS', proofUrl: 'https://proof.example.test/receipt', managedProofKey: null }))
    expect(feedback.success).toHaveBeenCalledWith('Referencia enviada', 'La academia revisará el pago antes de activar tu matrícula.')
  })

  it('uploads a private proof before submitting its generated managed key', async () => {
    const payment = { enrollmentId: 'enrollment-file', academyName: 'Academia Uno', offeringName: 'Curso con archivo', amount: 75, enrollmentStatus: 'Pending', reviewNote: '', paymentInstructions: { accountHolder: '', accountNumber: '', interbankCode: '', binanceWallet: '' } }
    get.mockResolvedValue({ data: [payment] })
    post.mockResolvedValueOnce({ data: { key: '00000000000000000000000000000000/11111111111111111111111111111111/22222222222222222222222222222222.pdf' } }).mockResolvedValueOnce({ data: payment })

    render(<MemoryRouter><PaymentsPage /></MemoryRouter>)
    await screen.findByText('Curso con archivo')
    fireEvent.click(screen.getByRole('button', { name: 'Referencia manual' }))
    fireEvent.change(screen.getByLabelText('Referencia de operación'), { target: { value: 'REF-FILE' } })
    const input = screen.getByLabelText('Comprobante privado') as HTMLInputElement
    fireEvent.change(input, { target: { files: [new File(['%PDF-1.7'], 'comprobante.pdf', { type: 'application/pdf' })] } })
    fireEvent.click(screen.getByRole('button', { name: 'Enviar referencia de pago' }))

    await waitFor(() => expect(post).toHaveBeenNthCalledWith(1, '/learning/payments/enrollment-file/proof', expect.any(FormData)))
    await waitFor(() => expect(post).toHaveBeenNthCalledWith(2, '/learning/payments', { enrollmentId: 'enrollment-file', reference: 'REF-FILE', proofUrl: null, managedProofKey: '00000000000000000000000000000000/11111111111111111111111111111111/22222222222222222222222222222222.pdf' }))
  })

  it('closes the payment dialog without submitting a reference', async () => {
    const payment = { enrollmentId: 'enrollment-close', academyName: 'Academia Uno', offeringName: 'Curso modal', amount: 60, enrollmentStatus: 'Pending', reviewNote: '', paymentInstructions: { accountHolder: '', accountNumber: '', interbankCode: '', binanceWallet: '' } }
    get.mockResolvedValue({ data: [payment] })

    render(<MemoryRouter><PaymentsPage /></MemoryRouter>)
    expect(await screen.findByText('Curso modal')).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Referencia manual' }))
    expect(screen.getByRole('dialog', { name: 'Curso modal' })).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Cerrar pago' }))
    expect(screen.queryByRole('dialog', { name: 'Curso modal' })).toBeNull()
    expect(post).not.toHaveBeenCalled()
  })

  it('shows a cancelled subscription as retained history without offering a payment form', async () => {
    const subscription = { enrollmentId: 'enrollment-subscription', academyName: 'Academia Uno', offeringName: 'Plan mensual', amount: 40, enrollmentStatus: 'Cancelled', reviewNote: '', subscriptionStatus: 'Cancelled', subscriptionFrequency: 1, subscriptionFrequencyUnit: 'Months', paymentInstructions: { accountHolder: '', accountNumber: '', interbankCode: '', binanceWallet: '' } }
    get.mockResolvedValue({ data: [subscription] })

    render(<MemoryRouter initialEntries={['/suscripciones']}><PaymentsPage /></MemoryRouter>)

    expect(await screen.findByRole('heading', { name: 'Plan mensual' })).toBeTruthy()
    expect(screen.getByText('Cancelada')).toBeTruthy()
    expect(screen.getByRole('link', { name: 'Ver historial de matrícula' }).getAttribute('href')).toBe('/academias')
    expect(screen.queryByRole('button', { name: 'Enviar referencia de pago' })).toBeNull()
  })

  it('shows the legacy subscription plan details without attempting an external provider redirect', async () => {
    const subscription = { enrollmentId: 'enrollment-provider', academyName: 'Academia Uno', offeringName: 'Plan mensual', courseName: 'Táctica aplicada', amount: 40, enrollmentStatus: 'Pending', reviewNote: '', subscriptionStatus: 'PendingProvider', subscriptionFrequency: 1, subscriptionFrequencyUnit: 'Months', subscriptionSessionCount: 8, subscriptionCreatedAtUtc: '2026-11-13T00:00:00Z', paymentInstructions: { accountHolder: '', accountNumber: '', interbankCode: '', binanceWallet: '' } }
    get.mockResolvedValue({ data: [subscription] })

    render(<MemoryRouter initialEntries={['/suscripciones']}><PaymentsPage /></MemoryRouter>)

    expect(await screen.findByText('Suscripciones ChessFace')).toBeTruthy()
    expect(screen.getByText('Táctica aplicada')).toBeTruthy()
    expect(screen.getByText('8 sesiones incluidas')).toBeTruthy()
    expect(screen.getByText('Sin proveedor de cobro configurado.')).toBeTruthy()
    expect(screen.queryByRole('button', { name: 'Suscribirse con Mercado Pago' })).toBeNull()
    expect(post).not.toHaveBeenCalled()
  })

  it('cancels only a pending local subscription intention', async () => {
    const subscription = { enrollmentId: 'enrollment-cancel', academyName: 'Academia Uno', offeringName: 'Plan mensual', amount: 40, enrollmentStatus: 'Pending', reviewNote: '', subscriptionStatus: 'PendingProvider', subscriptionFrequency: 1, subscriptionFrequencyUnit: 'Months', offeringId: 'offering-cancel', canCancelSubscription: true, paymentInstructions: { accountHolder: '', accountNumber: '', interbankCode: '', binanceWallet: '' } }
    get.mockResolvedValue({ data: [subscription] })
    post.mockResolvedValue({ data: {} })

    render(<MemoryRouter initialEntries={['/suscripciones']}><PaymentsPage /></MemoryRouter>)
    await screen.findByRole('heading', { name: 'Plan mensual' })
    fireEvent.click(screen.getByRole('button', { name: 'Cancelar intención local' }))

    await waitFor(() => expect(post).toHaveBeenCalledWith('/learning/academy-offerings/offering-cancel/cancel-enrollment'))
    expect(feedback.success).toHaveBeenCalledWith('Suscripción cancelada', 'La matrícula quedó cancelada y el historial permanece disponible.')
  })
})
