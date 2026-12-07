import { render, screen } from '@testing-library/react'
import { createMemoryRouter, RouterProvider } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { ClearRouteLoadRecovery, isOutdatedModuleError, RouteLoadFailure, routeLoadRecoveryKey } from './RouteLoadFailure'
import { Provider } from 'react-redux'
import { store } from '../app/store'
import { sessionExpired, sessionProfileUpdated } from '../features/auth/authSlice'

describe('RouteLoadFailure support', () => {
  afterEach(() => store.dispatch(sessionExpired()))

  it('recognizes only known stale-module errors, without treating arbitrary failures as a deploy refresh', () => {
    expect(isOutdatedModuleError(new Error('Failed to fetch dynamically imported module'))).toBe(true)
    expect(isOutdatedModuleError('Loading chunk 47 failed')).toBe(true)
    expect(isOutdatedModuleError({ message: 'Importing a module script failed' })).toBe(true)
    expect(isOutdatedModuleError(new Error('Forbidden response from API'))).toBe(false)
    expect(isOutdatedModuleError({ detail: 'Unexpected object' })).toBe(false)
  })

  it('clears the one-time reload guard only after a current route has rendered', () => {
    sessionStorage.setItem(routeLoadRecoveryKey, 'http://localhost:5080/jugar')
    render(<ClearRouteLoadRecovery />)

    expect(sessionStorage.getItem(routeLoadRecoveryKey)).toBeNull()
  })

  it('keeps recovery navigation public and does not depend on an API error payload', () => {
    store.dispatch(sessionExpired())
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => undefined)
    const router = createMemoryRouter([{ path: '/', element: <BrokenRoute />, errorElement: <RouteLoadFailure /> }])
    render(<Provider store={store}><RouterProvider router={router} /></Provider>)
    expect(screen.getByRole('alert')).toHaveTextContent('No se pudo abrir esta pantalla')
    expect(screen.getByRole('link', { name: 'Volver al inicio' })).toHaveAttribute('href', '/')
    expect(screen.queryByRole('button', { name: 'Cerrar sesión' })).not.toBeInTheDocument()
    expect(screen.queryByText('No exponer detalles internos')).toBeNull()
    consoleError.mockRestore()
  })

  it('keeps the legacy error-page session action and returns a signed-in user to ChessInicio', () => {
    store.dispatch(sessionProfileUpdated({ userId: 'player-1', email: 'player@local.test', displayName: 'Jugador', roles: ['Player'] }))
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => undefined)
    const router = createMemoryRouter([{ path: '/', element: <BrokenRoute />, errorElement: <RouteLoadFailure /> }])
    render(<Provider store={store}><RouterProvider router={router} /></Provider>)

    expect(screen.getByRole('link', { name: 'Volver al inicio' })).toHaveAttribute('href', '/inicio')
    expect(screen.getByRole('button', { name: 'Cerrar sesión' })).toBeInTheDocument()
    consoleError.mockRestore()
  })
})

function BrokenRoute(): never {
  throw new Error('No exponer detalles internos')
}
