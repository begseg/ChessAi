import { afterEach, describe, expect, it } from 'vitest'
import { render, screen } from '@testing-library/react'
import { Provider } from 'react-redux'
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom'
import { store } from '../../app/store'
import { sessionExpired, sessionProfileUpdated } from './authSlice'
import { RequireAuthentication, RequireRole } from './RequireRole'

function LoginProbe() {
  const location = useLocation()
  const from = typeof location.state === 'object' && location.state !== null && 'from' in location.state
    ? (location.state as { from?: string }).from
    : ''
  return <output aria-label="Destino conservado">{from}</output>
}

describe('RequireAuthentication', () => {
  afterEach(() => store.dispatch(sessionExpired()))

  it('redirige una sesión anónima a login con la misma ruta y consulta de legacy, sin hash', () => {
    store.dispatch(sessionExpired())

    render(
      <Provider store={store}>
        <MemoryRouter initialEntries={['/inicio?tab=academias#inscripciones']}>
          <Routes>
            <Route path="/inicio" element={<RequireAuthentication><h1>Inicio protegido</h1></RequireAuthentication>} />
            <Route path="/login" element={<LoginProbe />} />
          </Routes>
        </MemoryRouter>
      </Provider>,
    )

    expect(screen.getByLabelText('Destino conservado')).toHaveTextContent('/inicio?tab=academias')
    expect(screen.queryByRole('heading', { name: 'Inicio protegido' })).not.toBeInTheDocument()
  })

  it('acepta Arquitecto en rutas declaradas para administración global', () => {
    store.dispatch(sessionProfileUpdated({ userId: 'architect-1', email: 'architect@local.test', displayName: 'Arquitecto', roles: ['Architect'] }))

    render(
      <Provider store={store}>
        <MemoryRouter initialEntries={['/admin/torneos/operacion']}>
          <Routes>
            <Route path="/admin/torneos/operacion" element={<RequireRole roles={['Administrator']}><h1>Operación de torneos</h1></RequireRole>} />
            <Route path="/acceso-denegado" element={<h1>Acceso denegado</h1>} />
          </Routes>
        </MemoryRouter>
      </Provider>,
    )

    expect(screen.getByRole('heading', { name: 'Operación de torneos' })).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Acceso denegado' })).not.toBeInTheDocument()
  })
})
