import { configureStore } from '@reduxjs/toolkit'
import { render, screen } from '@testing-library/react'
import { Provider } from 'react-redux'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it } from 'vitest'
import { authReducer } from '../features/auth/authSlice'
import { defaultUserPreferences } from '../features/auth/preferences'
import { AccessDeniedPage } from './AccessDeniedPage'

function renderDenied(user: { userId: string; email: string; displayName: string; roles: string[] } | null, state?: object) {
  const store = configureStore({
    reducer: { auth: authReducer },
    preloadedState: { auth: { user, accessToken: user ? 'local-token' : null, status: user ? 'authenticated' as const : 'anonymous' as const, error: null, preferences: defaultUserPreferences() } },
  })
  return render(<Provider store={store}><MemoryRouter initialEntries={[{ pathname: '/acceso-denegado', state }]}><AccessDeniedPage /></MemoryRouter></Provider>)
}

describe('AccessDeniedPage', () => {
  it('explains an academy restriction and sends an authenticated account to its safe management entry point', () => {
    renderDenied({ userId: 'player-1', email: 'player@local.test', displayName: 'Jugador', roles: ['Player'] }, { reason: 'academy', from: '/admin/academias' })

    expect(screen.getByRole('heading', { name: 'Esta sección no está disponible para tu perfil' })).toHaveFocus()
    expect(screen.getByText(/no tienes una academia para administrar/i)).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Ir a Mi gestión' })).toHaveAttribute('href', '/admin/mi-gestion')
    expect(document.title).toBe('Acceso no disponible | ChessFace')
  })

  it('does not expose a protected target to an anonymous visitor', () => {
    renderDenied(null, { reason: 'role', from: '/admin/usuarios' })

    expect(screen.getByRole('link', { name: 'Iniciar sesión' })).toHaveAttribute('href', '/login')
    expect(screen.getByRole('link', { name: 'Volver al inicio' })).toHaveAttribute('href', '/')
  })
})
