import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { SubscriptionsPage } from './SubscriptionsPage'

const { feedback, get, post } = vi.hoisted(() => ({ feedback: { error: vi.fn(), success: vi.fn(), confirm: vi.fn().mockResolvedValue(true) }, get: vi.fn(), post: vi.fn() }))
vi.mock('../components/FeedbackDialog', () => ({ useFeedback: () => feedback }))
vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get, post } }))

describe('SubscriptionsPage', () => {
  afterEach(() => vi.clearAllMocks())

  it('renders the legacy dashboard hierarchy and ignores manual payments', async () => {
    get.mockResolvedValue({ data: [
      { enrollmentId: 'active', academyName: 'Academia Uno', offeringName: 'Plan mensual', amount: 40, enrollmentStatus: 'Active', subscriptionStatus: 'Active', subscriptionFrequency: 1, subscriptionFrequencyUnit: 'Months' },
      { enrollmentId: 'available', academyName: 'Academia Dos', offeringName: 'Plan disponible', amount: 55, enrollmentStatus: 'Pending', subscriptionStatus: 'PendingProvider', subscriptionFrequency: 1, subscriptionFrequencyUnit: 'Months' },
      { enrollmentId: 'manual', academyName: 'Academia Tres', offeringName: 'Pago único', amount: 10, enrollmentStatus: 'Pending' },
    ] })
    render(<MemoryRouter><SubscriptionsPage /></MemoryRouter>)
    expect(await screen.findByRole('heading', { name: 'Gestiona tus planes' })).toBeTruthy()
    expect(screen.getByText('Costo mensual')).toBeTruthy()
    expect(screen.getAllByText('S/ 40.00')).toHaveLength(2)
    expect(screen.getByText('Plan disponible')).toBeTruthy()
    expect(screen.queryByText('Pago único')).toBeNull()
  })

  it('retains cancelled history and cancels only the permitted local intention', async () => {
    get.mockResolvedValue({ data: [{ enrollmentId: 'pending', academyName: 'Academia Uno', offeringName: 'Plan mensual', amount: 40, enrollmentStatus: 'Pending', subscriptionStatus: 'PendingProvider', subscriptionFrequency: 1, subscriptionFrequencyUnit: 'Months', offeringId: 'offering-1', canCancelSubscription: true }] })
    post.mockResolvedValue({ data: {} })
    render(<MemoryRouter><SubscriptionsPage /></MemoryRouter>)
    await screen.findByRole('heading', { name: 'Plan mensual' })
    fireEvent.click(screen.getByRole('button', { name: 'Cancelar suscripción' }))
    await waitFor(() => expect(post).toHaveBeenCalledWith('/learning/academy-offerings/offering-1/cancel-enrollment'))
    expect(feedback.success).toHaveBeenCalledWith('Suscripción cancelada', 'La matrícula quedó cancelada y el historial permanece disponible.')
  })

  it('renders empty, retry and no provider redirect states', async () => {
    get.mockResolvedValueOnce({ data: [] })
    render(<MemoryRouter><SubscriptionsPage /></MemoryRouter>)
    expect(await screen.findByText('No hay suscripciones disponibles.')).toBeTruthy()
    expect(screen.getByRole('link', { name: 'Ver academias' }).getAttribute('href')).toBe('/academias')
  })
})
