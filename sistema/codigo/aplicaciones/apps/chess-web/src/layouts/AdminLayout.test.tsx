import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { Provider } from 'react-redux'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { store } from '../app/store'
import { sessionExpired, sessionProfileUpdated } from '../features/auth/authSlice'
import { AdminLayout } from './AdminLayout'

const feedback = vi.hoisted(() => ({ confirm: vi.fn().mockResolvedValue(true), loading: vi.fn(() => vi.fn()) }))
vi.mock('../components/FeedbackDialog', () => ({ useFeedback: () => feedback }))

describe('AdminLayout', () => {
  afterEach(() => { store.dispatch(sessionExpired()); feedback.confirm.mockReset().mockResolvedValue(true) })

  it('permite configurar el perfil y cerrar sesión desde la cuenta del encabezado', async () => {
    store.dispatch(sessionProfileUpdated({ userId: 'admin-account', email: 'account@local.test', displayName: 'Administrador', roles: ['Administrator'] }))

    render(
      <Provider store={store}>
        <MemoryRouter initialEntries={['/admin/resumen']}>
          <Routes>
            <Route element={<AdminLayout />}>
              <Route path="/admin/resumen" element={<h1>Resumen</h1>} />
              <Route path="/perfil" element={<h1>Configuración del perfil</h1>} />
            </Route>
            <Route path="/login" element={<h1>Inicio de sesión</h1>} />
          </Routes>
        </MemoryRouter>
      </Provider>,
    )

    const accountTrigger = screen.getByRole('button', { name: /Administrador/ })
    expect(accountTrigger).toHaveAttribute('aria-expanded', 'false')
    fireEvent.click(accountTrigger)
    expect(accountTrigger).toHaveAttribute('aria-expanded', 'true')
    fireEvent.click(screen.getByRole('menuitem', { name: 'Configurar perfil' }))
    expect(await screen.findByRole('heading', { name: 'Configuración del perfil' })).toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: /Administrador/ }))
    fireEvent.click(screen.getByRole('menuitem', { name: 'Cerrar sesión' }))
    await waitFor(() => expect(feedback.confirm).toHaveBeenCalledWith('Cerrar sesión', '¿Estás seguro que deseas cerrar sesión?', { confirmLabel: 'Sí, salir', cancelLabel: 'Cancelar' }))
    expect(await screen.findByRole('heading', { name: 'Inicio de sesión' })).toBeInTheDocument()
  })

  it('expone un menú de administración accesible y lo cierra al navegar', async () => {
    store.dispatch(sessionProfileUpdated({ userId: 'admin-1', email: 'admin@local.test', displayName: 'Administración', roles: ['Administrator'] }))

    render(
      <Provider store={store}>
        <MemoryRouter initialEntries={['/admin/resumen']}>
          <Routes>
            <Route element={<AdminLayout />}>
              <Route path="/admin/resumen" element={<h1>Resumen</h1>} />
              <Route path="/admin/academias" element={<h1>Academias</h1>} />
            </Route>
          </Routes>
        </MemoryRouter>
      </Provider>,
    )

    const trigger = screen.getByRole('button', { name: 'Abrir menú' })
    const header = screen.getByRole('banner')
    expect(header).toHaveClass('admin-header')
    expect(header.querySelector('.admin-brand .cf-brand-text')).toHaveTextContent('ChessFace')
    expect(header).toContainElement(trigger)
    expect(trigger).toHaveAttribute('aria-controls', 'admin-navigation')
    expect(trigger).toHaveAttribute('aria-expanded', 'false')

    fireEvent.click(trigger)
    expect(trigger).toHaveAttribute('aria-expanded', 'true')
    expect(screen.getByRole('navigation', { name: 'Administración' })).toHaveClass('is-open')

    fireEvent.click(screen.getByRole('link', { name: 'Academias' }))
    await waitFor(() => expect(screen.getByRole('heading', { name: 'Academias' })).toBeInTheDocument())
    expect(screen.getByRole('button', { name: 'Abrir menú' })).toHaveAttribute('aria-expanded', 'false')
  })

  it('muestra una entrada segura sin operaciones a un jugador autenticado', () => {
    store.dispatch(sessionProfileUpdated({ userId: 'player-1', email: 'player@local.test', displayName: 'Jugador', roles: ['Player'] }))

    render(
      <Provider store={store}>
        <MemoryRouter initialEntries={['/admin/mi-gestion']}>
          <Routes>
            <Route element={<AdminLayout />}>
              <Route path="/admin/mi-gestion" element={<h1>Mi gestión</h1>} />
            </Route>
          </Routes>
        </MemoryRouter>
      </Provider>,
    )

    expect(screen.getByRole('link', { name: 'Mi gestión' })).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Academias' })).not.toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Cobranzas' })).not.toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Aula virtual' })).not.toBeInTheDocument()
  })

  it('oculta las herramientas técnicas al Administrador', () => {
    store.dispatch(sessionProfileUpdated({ userId: 'admin-1', email: 'admin@local.test', displayName: 'Administración', roles: ['Administrator'] }))

    render(
      <Provider store={store}>
        <MemoryRouter initialEntries={['/admin/resumen']}>
          <Routes>
            <Route element={<AdminLayout />}>
              <Route path="/admin/resumen" element={<h1>Resumen</h1>} />
            </Route>
          </Routes>
        </MemoryRouter>
      </Provider>,
    )

    expect(screen.queryByText('Herramientas técnicas')).not.toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Operación técnica' })).not.toBeInTheDocument()
    expect(screen.getByText('Catálogos')).toBeInTheDocument()
  })

  it('muestra al Arquitecto la administración global y las herramientas técnicas', () => {
    store.dispatch(sessionProfileUpdated({ userId: 'architect-1', email: 'architect@local.test', displayName: 'Arquitecto', roles: ['Architect'] }))

    render(
      <Provider store={store}>
        <MemoryRouter initialEntries={['/admin/operacion-tecnica']}>
          <Routes>
            <Route element={<AdminLayout />}>
              <Route path="/admin/operacion-tecnica" element={<h1>Estado técnico</h1>} />
            </Route>
          </Routes>
        </MemoryRouter>
      </Provider>,
    )

    expect(screen.getByText('Herramientas técnicas')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Operación técnica' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Entidades' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Aplicación' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Migración local' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Usuarios' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Academias' })).toBeInTheDocument()
  })
})
