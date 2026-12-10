import { fireEvent, render, screen } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import { MemoryRouter } from 'react-router-dom'
import { Provider } from 'react-redux'
import { FeedbackProvider } from '../components/FeedbackDialog'
import { store } from '../app/store'
import { AuthFrame, LoginPage } from './LoginPage'

const { requestPasswordReset } = vi.hoisted(() => ({ requestPasswordReset: vi.fn() }))
vi.mock('../features/auth/authApi', () => ({ authApi: { requestPasswordReset } }))

describe('AuthFrame', () => {
  it('conserva la composición de acceso con presentación y tarjeta separadas', () => {
    render(<AuthFrame title="Bienvenido de vuelta" subtitle="Continúa tu partida."><form aria-label="Formulario de acceso" /></AuthFrame>)

    expect(screen.getByRole('heading', { level: 1, name: 'Entra a tu tablero ChessFace' })).toBeInTheDocument()
    expect(screen.getByText('BIENVENIDO DE VUELTA')).toBeInTheDocument()
    expect(screen.getByLabelText('Beneficios ChessFace')).toHaveTextContent('125K+ jugadores')
    expect(screen.getByRole('heading', { level: 2, name: 'Bienvenido de vuelta' })).toBeInTheDocument()
    expect(screen.getByRole('form', { name: 'Formulario de acceso' })).toBeInTheDocument()
  })

  it('mantiene Google antes del acceso por correo y permite revelar la contraseña', () => {
    render(<Provider store={store}><MemoryRouter><FeedbackProvider><LoginPage /></FeedbackProvider></MemoryRouter></Provider>)

    const google = screen.getByRole('link', { name: 'Continuar con Google' })
    const email = screen.getByLabelText('Correo electrónico')
    expect(google.compareDocumentPosition(email) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
    expect(google).toHaveAttribute('href', '/api/v1/auth/google?returnUrl=%2Finicio')
    expect(email).toHaveAttribute('placeholder', 'Correo electrónico')

    const password = screen.getByLabelText('Contraseña')
    expect(password).toHaveAttribute('type', 'password')
    expect(password).toHaveAttribute('placeholder', 'Contraseña')
    fireEvent.click(screen.getByRole('button', { name: 'Mostrar contraseña' }))
    expect(password).toHaveAttribute('type', 'text')
  })

  it('usa los textos y la jerarquía del formulario ChessLogin', () => {
    render(<Provider store={store}><MemoryRouter><FeedbackProvider><LoginPage /></FeedbackProvider></MemoryRouter></Provider>)

    expect(screen.getByRole('heading', { level: 2, name: 'Ingresa' })).toBeInTheDocument()
    expect(screen.getByText('Usa tus redes o ingresa con tu correo para continuar.')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: /Ingresar/i })).toBeInTheDocument()
    expect(document.querySelector('[data-template="ChessLogin"]')).toHaveClass('auth-page--login')
  })

  it('muestra validaciones de acceso equivalentes antes de enviar credenciales', () => {
    const { container } = render(<Provider store={store}><MemoryRouter><FeedbackProvider><LoginPage /></FeedbackProvider></MemoryRouter></Provider>)
    fireEvent.submit(container.querySelector('form')!)
    expect(screen.getByText('El correo electrónico es requerido.')).toBeInTheDocument()
    expect(screen.getByText('La contraseña es requerida.')).toBeInTheDocument()
  })

  it('abre el modal legacy de recuperación y prellena el correo sin enumerar cuentas', async () => {
    requestPasswordReset.mockResolvedValueOnce(undefined)
    render(<Provider store={store}><MemoryRouter><FeedbackProvider><LoginPage /></FeedbackProvider></MemoryRouter></Provider>)

    fireEvent.change(screen.getByLabelText('Correo electrónico'), { target: { value: 'jugador@example.test' } })
    fireEvent.click(screen.getByRole('button', { name: '¿Olvidaste tu contraseña?' }))
    expect(screen.getByRole('dialog', { name: 'Recuperar contraseña' })).toBeInTheDocument()
    expect(screen.getByLabelText('Correo electrónico', { selector: '#login-recovery-email' })).toHaveValue('jugador@example.test')
    fireEvent.submit(screen.getByRole('button', { name: 'Enviar' }).closest('form')!)

    expect(await screen.findByRole('status')).toHaveTextContent('Si existe una cuenta activa')
    expect(requestPasswordReset).toHaveBeenCalledWith('jugador@example.test')
  })

  it('presenta la recuperación sobre la aplicación y permite cerrarla con sus acciones accesibles', () => {
    render(<Provider store={store}><MemoryRouter><FeedbackProvider><LoginPage /></FeedbackProvider></MemoryRouter></Provider>)

    const trigger = screen.getByRole('button', { name: '¿Olvidaste tu contraseña?' })
    fireEvent.click(trigger)

    const dialog = screen.getByRole('dialog', { name: 'Recuperar contraseña' })
    expect(dialog.parentElement?.parentElement).toBe(document.body)
    fireEvent.keyDown(document, { key: 'Escape' })
    expect(screen.queryByRole('dialog', { name: 'Recuperar contraseña' })).not.toBeInTheDocument()
    expect(trigger).toHaveFocus()

    fireEvent.click(trigger)
    fireEvent.click(screen.getByRole('button', { name: 'Cerrar recuperación de contraseña' }))
    expect(screen.queryByRole('dialog', { name: 'Recuperar contraseña' })).not.toBeInTheDocument()
  })
})
