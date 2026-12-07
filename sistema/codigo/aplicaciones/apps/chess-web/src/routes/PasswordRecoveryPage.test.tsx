import { fireEvent, render, screen } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import { MemoryRouter } from 'react-router-dom'
import { FeedbackProvider } from '../components/FeedbackDialog'
import { PasswordRecoveryRequestPage, PasswordRecoveryResetPage } from './PasswordRecoveryPage'

const { requestPasswordReset, resetPassword } = vi.hoisted(() => ({ requestPasswordReset: vi.fn(), resetPassword: vi.fn() }))

vi.mock('../features/auth/authApi', () => ({ authApi: { requestPasswordReset, resetPassword } }))

describe('PasswordRecovery pages', () => {
  it('confirma solicitudes sin revelar la existencia de la cuenta', async () => {
    requestPasswordReset.mockResolvedValueOnce(undefined)
    render(<MemoryRouter><FeedbackProvider><PasswordRecoveryRequestPage /></FeedbackProvider></MemoryRouter>)

    fireEvent.change(screen.getByLabelText(/Correo electrónico/), { target: { value: 'jugador@example.test' } })
    expect(screen.getByRole('heading', { name: 'Recuperar contraseña' })).toBeInTheDocument()
    expect(screen.getByLabelText(/Correo electrónico/)).toHaveAttribute('placeholder', 'Tu correo electrónico')
    fireEvent.submit(screen.getByRole('button', { name: 'Enviar' }).closest('form')!)

    expect(await screen.findByRole('status')).toHaveTextContent('Si existe una cuenta activa')
    expect(requestPasswordReset).toHaveBeenCalledWith('jugador@example.test')
    expect(screen.getByRole('link', { name: 'Volver a iniciar sesión' })).toHaveAttribute('href', '/login')
  })

  it('indica un token ausente y conserva la salida para pedir otro enlace', () => {
    render(<MemoryRouter><FeedbackProvider><PasswordRecoveryResetPage /></FeedbackProvider></MemoryRouter>)

    expect(screen.getByText('El enlace de restablecimiento no incluye un token válido.')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Solicita uno nuevo' })).toHaveAttribute('href', '/recuperar-cuenta')
    expect(screen.getByPlaceholderText('Token de restablecimiento')).toBeInTheDocument()
  })

  it('muestra requisitos de nueva contraseña y permite revelar su contenido', () => {
    const { container } = render(<MemoryRouter initialEntries={['/restablecer-contrasena?token=local-token']}><FeedbackProvider><PasswordRecoveryResetPage /></FeedbackProvider></MemoryRouter>)

    const password = container.querySelector<HTMLInputElement>('#password-reset-new')!
    fireEvent.change(password, { target: { value: 'Nueva123!!' } })
    expect(screen.getByLabelText('Requisitos de contraseña')).toHaveTextContent('Al menos 2 símbolos')
    fireEvent.click(screen.getByRole('button', { name: 'Mostrar contraseña' }))
    expect(password).toHaveAttribute('type', 'text')
  })
})
