import { afterEach, describe, expect, it, vi } from 'vitest'
import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { FeedbackProvider } from '../components/FeedbackDialog'
import { AdminMercadoPagoConfigurationPage } from './AdminMercadoPagoConfigurationPage'

const { get, put, post } = vi.hoisted(() => ({ get: vi.fn(), put: vi.fn(), post: vi.fn() }))
vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get, put, post } }))

const configuration = { enabled: true, isProduction: false, hasAccessToken: true, hasWebhookSecret: true, publicWebBaseUrl: 'https://chessai.local.test' }

describe('AdminMercadoPagoConfigurationPage', () => {
  afterEach(() => vi.clearAllMocks())

  it('never renders stored credentials and preserves them when their inputs remain empty', async () => {
    get.mockResolvedValue({ data: configuration })
    put.mockResolvedValue({ data: configuration })
    render(<FeedbackProvider><AdminMercadoPagoConfigurationPage /></FeedbackProvider>)
    expect(await screen.findByDisplayValue('https://chessai.local.test')).toBeTruthy()
    expect(screen.getByLabelText(/Access Token/)).toHaveValue('')
    expect(screen.getByLabelText(/Clave secreta del webhook/)).toHaveValue('')
    fireEvent.click(screen.getByRole('button', { name: 'Guardar configuración' }))
    await waitFor(() => expect(put).toHaveBeenCalledWith('/admin/mercadopago', expect.objectContaining({ accessToken: null, webhookSecret: null })))
  })

  it('tests only a saved and enabled configuration', async () => {
    get.mockResolvedValue({ data: configuration })
    post.mockResolvedValue({ data: { connected: true, accountId: '123', environment: 'Prueba' } })
    render(<FeedbackProvider><AdminMercadoPagoConfigurationPage /></FeedbackProvider>)
    await screen.findByDisplayValue('https://chessai.local.test')
    fireEvent.click(screen.getByRole('button', { name: 'Probar conexión' }))
    await waitFor(() => expect(post).toHaveBeenCalledWith('/admin/mercadopago/test'))
  })

  it('requires both credentials when enabling an unconfigured profile', async () => {
    get.mockResolvedValue({ data: { ...configuration, enabled: false, hasAccessToken: false, hasWebhookSecret: false, publicWebBaseUrl: '' } })
    render(<FeedbackProvider><AdminMercadoPagoConfigurationPage /></FeedbackProvider>)
    await screen.findByText('Habilita y guarda Mercado Pago antes de probar la conexión.')
    fireEvent.click(screen.getByRole('checkbox', { name: 'Habilitar Mercado Pago' }))
    expect(screen.getByLabelText(/Access Token/)).toBeRequired()
    expect(screen.getByLabelText(/Clave secreta del webhook/)).toBeRequired()
    expect(screen.getByLabelText('URL pública de ChessAI')).toBeRequired()
  })
})
