import { render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { describe, expect, it } from 'vitest'
import { NotFoundPage } from './NotFoundPage'
import { Provider } from 'react-redux'
import { configureStore } from '@reduxjs/toolkit'
import { authReducer } from '../features/auth/authSlice'
import { defaultUserPreferences } from '../features/auth/preferences'

function renderNotFound(authenticated = false, content: React.ReactNode = <NotFoundPage />) {
  const store = configureStore({
    reducer: { auth: authReducer },
    preloadedState: { auth: { user: authenticated ? { userId: 'player-1', email: 'player@local.test', displayName: 'Jugador', roles: ['Player'] } : null, accessToken: authenticated ? 'memory-token' : null, status: authenticated ? 'authenticated' as const : 'anonymous' as const, error: null, preferences: defaultUserPreferences() } },
  })
  return render(<Provider store={store}><MemoryRouter>{content}</MemoryRouter></Provider>)
}

describe('NotFoundPage', () => {
  it('offers public recovery routes without replacing the API 404 contract', () => {
    renderNotFound()

    expect(screen.getByRole('heading', { name: 'Esta casilla no existe' })).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Esta casilla no existe' })).toHaveFocus()
    expect(document.title).toBe('Ruta no encontrada | ChessFace')
    expect(screen.getByRole('link', { name: 'Volver al inicio' })).toHaveAttribute('href', '/')
    expect(screen.getByRole('link', { name: 'Jugar' })).toHaveAttribute('href', '/jugar')
    expect(screen.getByRole('link', { name: 'Entrenar' })).toHaveAttribute('href', '/entrenar')
    expect(screen.getByRole('link', { name: 'Academias' })).toHaveAttribute('href', '/academias')
    expect(screen.getByRole('navigation', { name: 'Recuperación de ruta' })).toBeInTheDocument()
  })

  it('matches a deep unknown frontoffice route with the same recovery screen', () => {
    const store = configureStore({ reducer: { auth: authReducer }, preloadedState: { auth: { user: null, accessToken: null, status: 'anonymous' as const, error: null, preferences: defaultUserPreferences() } } })
    render(<Provider store={store}><MemoryRouter initialEntries={['/ruta/profunda/inexistente']}><Routes><Route path="*" element={<NotFoundPage />} /></Routes></MemoryRouter></Provider>)

    expect(screen.getByRole('heading', { name: 'Esta casilla no existe' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Volver al inicio' })).toHaveAttribute('href', '/')
  })

  it('returns an authenticated player to ChessInicio rather than the public landing', () => {
    renderNotFound(true)

    expect(screen.getByRole('link', { name: 'Volver al inicio' })).toHaveAttribute('href', '/inicio')
  })
})
