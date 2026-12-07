import { afterEach, describe, expect, it, vi } from 'vitest'
import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { FeedbackProvider } from '../components/FeedbackDialog'
import { AdminSmtpConfigurationPage } from './AdminSmtpConfigurationPage'

const { get, put, post } = vi.hoisted(() => ({ get: vi.fn(), put: vi.fn(), post: vi.fn() }))
vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get, put, post } }))

const smtp = { enabled: true, host: 'smtp.local.test', port: 587, enableSsl: true, userName: 'notifications', hasPassword: true, fromAddress: 'notify@local.test', fromDisplayName: 'ChessFace' }

describe('AdminSmtpConfigurationPage', () => {
  afterEach(() => vi.clearAllMocks())

  it('never renders the stored secret and preserves it when saving other SMTP fields', async () => {
    get.mockResolvedValue({ data: smtp })
    put.mockResolvedValue({ data: smtp })
    render(<FeedbackProvider><AdminSmtpConfigurationPage /></FeedbackProvider>)

    expect(await screen.findByDisplayValue('smtp.local.test')).toBeTruthy()
    expect(screen.getByLabelText(/Contraseña/)).toHaveValue('')
    fireEvent.change(screen.getByLabelText('Alias remitente'), { target: { value: 'ChessFace Local' } })
    fireEvent.click(screen.getByRole('button', { name: 'Guardar configuración' }))

    await waitFor(() => expect(put).toHaveBeenCalledWith('/admin/smtp', expect.objectContaining({ password: null, fromDisplayName: 'ChessFace Local' })))
    expect(screen.queryByDisplayValue(/secret|password/i)).toBeNull()
  })

  it('sends a controlled SMTP test only to the recipient entered by the administrator', async () => {
    get.mockResolvedValue({ data: smtp })
    post.mockResolvedValue({ data: undefined })
    render(<FeedbackProvider><AdminSmtpConfigurationPage /></FeedbackProvider>)

    await screen.findByDisplayValue('smtp.local.test')
    fireEvent.change(screen.getByPlaceholderText('destinatario@ejemplo.com'), { target: { value: 'qa@local.test' } })
    fireEvent.click(screen.getByRole('button', { name: 'Enviar prueba' }))

    await waitFor(() => expect(post).toHaveBeenCalledWith('/admin/smtp/test', { recipientEmail: 'qa@local.test' }))
  })

  it('requires a new secret before enabling an unconfigured local SMTP profile and keeps its test disabled', async () => {
    get.mockResolvedValue({ data: { ...smtp, enabled: false, hasPassword: false, host: '', fromAddress: '', updatedAtUtc: null } })
    render(<FeedbackProvider><AdminSmtpConfigurationPage /></FeedbackProvider>)

    await screen.findByText('Habilita y guarda SMTP antes de enviar una prueba.')
    expect(screen.getByRole('button', { name: 'Enviar prueba' })).toBeDisabled()
    fireEvent.click(screen.getByRole('checkbox', { name: 'Habilitar correo transaccional local' }))
    expect(screen.queryByText('Habilitado')).toBeNull()
    expect(screen.getAllByText('Deshabilitado')).toHaveLength(2)
    expect(screen.getByLabelText(/Contraseña/)).toBeRequired()
    expect(screen.getByLabelText('Host')).toBeRequired()
    expect(screen.getByLabelText('Correo remitente')).toBeRequired()
  })
})
