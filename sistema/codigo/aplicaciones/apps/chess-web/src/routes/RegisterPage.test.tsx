import { fireEvent, render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { MemoryRouter } from 'react-router-dom'
import { Provider } from 'react-redux'
import { FeedbackProvider } from '../components/FeedbackDialog'
import { store } from '../app/store'
import { RegisterPage } from './RegisterPage'

const renderPage = () => render(<Provider store={store}><MemoryRouter><FeedbackProvider><RegisterPage /></FeedbackProvider></MemoryRouter></Provider>)

describe('RegisterPage', () => {
  it('reproduce el orden legacy de Google, separador y datos de registro', () => {
    renderPage()

    const google = screen.getByRole('link', { name: 'Continuar con Google' })
    const name = screen.getByLabelText('Nombre visible')
    const userName = screen.getByLabelText(/Nombre de usuario/)
    expect(google).toHaveAttribute('href', '/api/v1/auth/google?returnUrl=%2Finicio')
    expect(google.compareDocumentPosition(name) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
    expect(name.closest('label')?.parentElement).toBe(userName.closest('label')?.parentElement)
    expect(screen.getByRole('heading', { name: 'Regístrate' })).toBeInTheDocument()
    expect(name).toHaveAttribute('placeholder', 'Nombre')
    expect(userName).toHaveAttribute('placeholder', 'Nombre de usuario')
    expect(screen.getByLabelText('Correo electrónico')).toHaveAttribute('placeholder', 'Correo electrónico')
    expect(screen.getByText('¿Ya tienes una cuenta?')).toBeInTheDocument()
    const template = document.querySelector('[data-template="ChessRegister"]')
    expect(template).toHaveClass('auth-page--register', 'xt-bodyx', 'legacy-auth-template')
    expect(template?.querySelector('.xt-auth-shell .xt-auth-copy')).toBeInTheDocument()
    expect(template?.querySelector('.xt-auth-shell .xt-cont-body')).toBeInTheDocument()
  })

  it('expone y actualiza los requisitos de contraseña y su visibilidad', () => {
    renderPage()
    const password = screen.getByLabelText(/Contraseña/)
    expect(screen.queryByLabelText('Requisitos de contraseña')).not.toBeInTheDocument()
    fireEvent.change(password, { target: { value: 'Abc123!!' } })
    expect(screen.getByLabelText('Requisitos de contraseña')).toHaveTextContent('Al menos 3 números')
    expect(screen.getAllByText('Al menos 2 símbolos')).toHaveLength(1)
    fireEvent.click(screen.getByRole('button', { name: 'Mostrar contraseña' }))
    expect(password).toHaveAttribute('type', 'text')
  })

  it('permite iniciar Google antes del consentimiento, como ChessRegister', () => {
    renderPage()
    const google = screen.getByRole('link', { name: 'Continuar con Google' })
    expect(google).not.toHaveAttribute('aria-disabled')
    expect(google).toHaveAttribute('href', '/api/v1/auth/google?returnUrl=%2Finicio')
  })
})
