import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { Provider } from 'react-redux'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { store } from '../app/store'
import { sessionExpired, sessionProfileUpdated, sessionRefreshed } from '../features/auth/authSlice'
import { apiClient } from '../infrastructure/http/apiClient'
import { PublicLayout } from './PublicLayout'
import { NotFoundPage } from '../routes/NotFoundPage'

const feedback = vi.hoisted(() => ({ confirm: vi.fn().mockResolvedValue(true), loading: vi.fn(() => vi.fn()) }))
vi.mock('../components/FeedbackDialog', () => ({ useFeedback: () => feedback }))
vi.mock('../infrastructure/http/apiClient', () => ({
  apiClient: { get: vi.fn().mockResolvedValue({ data: [] }) },
  setAccessToken: vi.fn(),
}))

describe('PublicLayout', () => {
  afterEach(() => { store.dispatch(sessionExpired()); feedback.confirm.mockReset().mockResolvedValue(true) })

  it('uses the standalone LMSCourse viewport without the global ChessFace header', () => {
    store.dispatch(sessionProfileUpdated({ userId: 'teacher-1', email: 'teacher@local.test', displayName: 'Docente', roles: ['Teacher'] }))

    render(
      <Provider store={store}>
        <MemoryRouter initialEntries={['/docente/aula/session-1']}>
          <Routes>
            <Route element={<PublicLayout />}>
              <Route path="/docente/aula/:sessionId" element={<h1>Aula docente</h1>} />
            </Route>
          </Routes>
        </MemoryRouter>
      </Provider>,
    )

    expect(document.querySelector('.site-shell')).toHaveClass('classroom-route-shell')
    expect(document.querySelector('.cf-header')).toBeNull()
    expect(screen.getByRole('main')).toContainElement(screen.getByRole('heading', { name: 'Aula docente' }))
    expect(screen.queryByRole('button', { name: 'Configurar tablero' })).not.toBeInTheDocument()
  })

  it('expone un salto de teclado y lleva el foco al contenido al navegar entre rutas públicas', async () => {
    store.dispatch(sessionProfileUpdated({ userId: 'player-1', email: 'player@local.test', displayName: 'Jugador', roles: ['Player'] }))

    render(
      <Provider store={store}>
        <MemoryRouter initialEntries={['/inicio']}>
          <Routes>
            <Route element={<PublicLayout />}>
              <Route path="/inicio" element={<h1>Inicio ChessFace</h1>} />
              <Route path="/jugar" element={<h1>Jugar ChessFace</h1>} />
            </Route>
          </Routes>
        </MemoryRouter>
      </Provider>,
    )

    expect(screen.getByRole('link', { name: 'Saltar al contenido principal' })).toHaveAttribute('href', '#main-content')
    expect(screen.getByRole('main')).toHaveAttribute('id', 'main-content')
    expect(screen.getByRole('main')).toHaveAttribute('tabindex', '-1')
    expect(screen.getByRole('main')).toHaveClass('cf-template-main', 'xt-cont-main', 'chess-main-container')
    expect(screen.getByRole('main').querySelector('.cf-template-body.xt-cont-body')).toBeInTheDocument()
    expect(document.querySelector('.site-shell')).toHaveClass('xt-body')
    expect(screen.getByRole('heading', { name: 'Inicio ChessFace' })).toBeInTheDocument()

    fireEvent.click(screen.getByRole('link', { name: 'Jugar' }))
    await waitFor(() => expect(screen.getByRole('heading', { name: 'Jugar ChessFace' })).toBeInTheDocument())
    expect(screen.getByRole('link', { name: 'Jugar' })).toHaveClass('menu-active', 'active')
    expect(screen.getByRole('link', { name: 'Entrenar' })).not.toHaveClass('menu-active', 'active')
    expect(screen.getByRole('main')).toHaveFocus()
  })

  it('anuncia, controla y permite seleccionar las opciones del menú de la cuenta autenticada', async () => {
    store.dispatch(sessionProfileUpdated({ userId: 'user-1', email: 'ada@local.test', displayName: 'Ada', roles: ['Player'] }))

    render(
      <Provider store={store}>
        <MemoryRouter initialEntries={['/inicio']}>
          <Routes>
            <Route element={<PublicLayout />}>
              <Route path="/inicio" element={<h1>Inicio ChessFace</h1>} />
              <Route path="/perfil" element={<h1>Perfil ChessFace</h1>} />
            </Route>
          </Routes>
        </MemoryRouter>
      </Provider>,
    )

    const trigger = screen.getByRole('button', { name: /Ada/ })
    expect(document.querySelector('.cf-header')).toHaveClass('cf-header-app', 'cf-unified-header', 'cf-header-authenticated')
    expect(document.querySelector('.cf-header')).toHaveAttribute('data-header-mode', 'app')
    expect(within(screen.getByRole('navigation', { name: 'Navegación principal' })).getByRole('link', { name: 'Jugar' })).toHaveAttribute('href', '/jugar')
    expect(screen.getByRole('link', { name: 'Entrenar' })).toHaveAttribute('href', '/entrenar')
    expect(screen.getByRole('link', { name: 'Aprender' })).toHaveAttribute('href', '/aprender')
    expect(screen.getByRole('link', { name: 'Academias' })).toHaveAttribute('href', '/academias')
    expect(screen.getByRole('button', { name: 'Configurar tablero' }).closest('.profile-menu')).toBeNull()
    expect(document.querySelector('.notification-trigger')).toBeNull()
    expect(trigger.querySelector('.avatar')).toBeNull()
    expect(document.querySelector('.xt-header-right-side .xt-hamburger')).toBeInTheDocument()
    expect(document.querySelector('.xt-header-right-side .xt-hamburger')).toBe(document.querySelector('.xt-header-right-side')?.lastElementChild)
    expect(within(screen.getByRole('navigation', { name: 'Navegación principal' })).getAllByRole('link')).toHaveLength(4)
    expect(document.querySelector('.xt-menu-center > .dropdown > .dropdown-toggle')).toBeInTheDocument()
    expect(trigger).toHaveAttribute('aria-expanded', 'false')
    fireEvent.click(trigger)
    expect(screen.getByRole('menu', { name: 'Menú de cuenta' })).toHaveTextContent('Mi Perfil')
    expect(screen.getByRole('menuitem', { name: 'Mi Perfil' })).toHaveAttribute('href', '/perfil')
    expect(screen.getByRole('menuitem', { name: 'Pagos' })).toHaveAttribute('href', '/pagos')
    expect(screen.getByRole('menuitem', { name: 'Suscripciones' })).toHaveAttribute('href', '/suscripciones')
    expect(screen.getByRole('menuitem', { name: 'Mensajes' })).toHaveAttribute('href', '/mensajes')
    expect(screen.queryByRole('menuitem', { name: 'Backoffice' })).not.toBeInTheDocument()
    expect(screen.getByRole('menuitem', { name: 'Cerrar sesión' })).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Inicio' })).not.toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Ranking' })).not.toBeInTheDocument()
    expect(trigger).toHaveAttribute('aria-expanded', 'true')
    expect(screen.getByRole('menu', { name: 'Menú de cuenta' })).toBeInTheDocument()

    fireEvent.pointerDown(document.body)
    expect(trigger).toHaveAttribute('aria-expanded', 'false')

    fireEvent.click(trigger)
    fireEvent.keyDown(trigger, { key: 'Escape' })
    expect(trigger).toHaveAttribute('aria-expanded', 'false')
    expect(trigger).toHaveFocus()

    fireEvent.click(trigger)

    fireEvent.click(screen.getByRole('menuitem', { name: 'Mi Perfil' }))
    await waitFor(() => expect(screen.getByRole('heading', { name: 'Perfil ChessFace' })).toBeInTheDocument())
    expect(trigger).toHaveAttribute('aria-expanded', 'false')
  })

  it('muestra el acceso al Backoffice sólo cuando el rol tiene una capacidad operativa', () => {
    store.dispatch(sessionProfileUpdated({ userId: 'operator-1', email: 'operator@local.test', displayName: 'Operadora', roles: ['Player', 'Administrator', 'AcademyOwner', 'Teacher'] }))

    render(
      <Provider store={store}>
        <MemoryRouter initialEntries={['/inicio']}>
          <Routes><Route element={<PublicLayout />}><Route path="/inicio" element={<h1>Inicio ChessFace</h1>} /></Route></Routes>
        </MemoryRouter>
      </Provider>,
    )

    fireEvent.click(screen.getByRole('button', { name: /Operadora/ }))
    expect(screen.getByRole('menuitem', { name: 'Backoffice' })).toHaveAttribute('href', '/admin')
    expect(screen.queryByRole('menuitem', { name: /Docencia/ })).toBeNull()
    expect(screen.getByRole('menuitem', { name: 'Mensajes' }).querySelector('#globalChatBadge')).toHaveAttribute('hidden')
    expect(screen.getByRole('button', { name: 'Configurar tablero' })).toBeInTheDocument()
  })

  it('conserva en el landing anónimo la navegación por anclas y el acceso público de ChessLandingPlay', () => {
    render(
      <Provider store={store}>
        <MemoryRouter initialEntries={['/']}>
          <Routes><Route element={<PublicLayout />}><Route path="/" element={<h1>Landing ChessFace</h1>} /></Route></Routes>
        </MemoryRouter>
      </Provider>,
    )

    expect(document.querySelector('.cf-header')).toHaveClass('cf-unified-header', 'cf-header-landing', 'cf-header-guest')
    expect(document.querySelector('.cf-header')).toHaveAttribute('data-header-mode', 'landing')
    expect(screen.getByRole('link', { name: 'Juega' })).toHaveAttribute('href', '#juega')
    expect(screen.getByRole('link', { name: 'Aprende' })).toHaveAttribute('href', '#aprende')
    expect(screen.getByRole('link', { name: 'Enseña' })).toHaveAttribute('href', '#ensena')
    expect(screen.getByRole('link', { name: 'Torneos' })).toHaveAttribute('href', '#torneos')
    expect(screen.getByRole('link', { name: 'Registrarse' })).toHaveAttribute('href', '/registro')
    expect(screen.getByRole('link', { name: 'Registrarse' })).toHaveClass('cf-register')
    expect(document.querySelector('.landing-shell')).toBeInTheDocument()
    expect(document.querySelector('.site-shell')).toHaveClass('cf-visual-system', 'cf-visual-landing')
    expect(document.querySelector('.site-shell')).toHaveAttribute('data-visual-mode', 'landing')
  })

  it('aplica el mismo contrato de cabecera de visitante en rutas públicas fuera del landing', () => {
    render(
      <Provider store={store}>
        <MemoryRouter initialEntries={['/inicio']}>
          <Routes><Route element={<PublicLayout />}><Route path="/inicio" element={<h1>Inicio ChessFace</h1>} /></Route></Routes>
        </MemoryRouter>
      </Provider>,
    )

    expect(document.querySelector('.guest-shell')).toBeInTheDocument()
    expect(document.querySelector('.site-shell')).toHaveClass('cf-visual-application')
    expect(document.querySelector('.cf-header')).toHaveClass('cf-header-app', 'cf-unified-header', 'cf-header-guest')
    expect(document.querySelector('.cf-header')).toHaveAttribute('data-session-state', 'guest')
    expect(document.querySelector('.guest-shell .cf-brand-mark img')).toHaveAttribute('src', '/assets/brand/chessface-original.png')
    expect(document.querySelector('.guest-shell .cf-brand-text')).toHaveTextContent('ChessFace')
    expect(screen.getByRole('link', { name: 'Jugar' })).toHaveAttribute('href', '/jugar')
    expect(screen.getByRole('link', { name: 'Entrenar' })).toHaveAttribute('href', '/entrenar')
    expect(screen.getByRole('link', { name: 'Aprender' })).toHaveAttribute('href', '/aprender')
    expect(screen.getByRole('link', { name: 'Academias' })).toHaveAttribute('href', '/academias')
    expect(screen.queryByRole('link', { name: 'Inicio' })).not.toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Ranking' })).not.toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Puzzles' })).not.toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Estudiar' })).not.toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Iniciar sesión' })).toHaveClass('cf-auth-btn')
    expect(screen.getByRole('link', { name: 'Registrarse' })).toHaveClass('cf-register')
    expect(screen.getByRole('link', { name: 'Jugar' })).toHaveClass('dropdown-toggle')
    expect(document.querySelector('.landing-shell')).not.toBeInTheDocument()
  })

  it('cierra el menú móvil con Escape y devuelve el foco a su control', () => {
    render(
      <Provider store={store}>
        <MemoryRouter initialEntries={['/inicio']}>
          <Routes><Route element={<PublicLayout />}><Route path="/inicio" element={<h1>Inicio ChessFace</h1>} /></Route></Routes>
        </MemoryRouter>
      </Provider>,
    )

    const trigger = screen.getByRole('button', { name: 'Abrir menú' })
    fireEvent.click(trigger)
    expect(trigger).toHaveAttribute('aria-expanded', 'true')
    expect(screen.getByRole('button', { name: 'Cerrar menú' })).toBe(trigger)
    fireEvent.pointerDown(document.body)
    expect(trigger).toHaveAttribute('aria-expanded', 'false')
    fireEvent.click(trigger)
    fireEvent.keyDown(screen.getByRole('link', { name: 'Jugar' }), { key: 'Escape' })
    expect(trigger).toHaveAttribute('aria-expanded', 'false')
    expect(trigger).toHaveFocus()
  })

  it('reproduce el header auth de ChessLogin: marca y retorno, sin menú de aplicación', () => {
    render(
      <Provider store={store}>
        <MemoryRouter initialEntries={['/login']}>
          <Routes><Route element={<PublicLayout />}><Route path="/login" element={<h1>Acceso ChessFace</h1>} /></Route></Routes>
        </MemoryRouter>
      </Provider>,
    )

    expect(document.querySelector('.cf-header')).toHaveClass('cf-header-auth')
    expect(document.querySelector('.site-shell')).toHaveClass('cf-visual-identity')
    expect(document.querySelector('.site-shell')).toHaveAttribute('data-visual-mode', 'identity')
    expect(document.querySelector('.cf-auth-template-body')).toBeInTheDocument()
    expect(document.querySelector('.cf-auth-template-body')).not.toHaveClass('xt-cont-body')
    expect(screen.queryByRole('navigation', { name: 'Navegación principal' })).not.toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Volver' })).toHaveAttribute('href', '/')
  })

  it('muestra en el landing autenticado la marca y el selector de usuario de la cabecera de aplicación', () => {
    store.dispatch(sessionProfileUpdated({ userId: 'agent-1', email: 'agent@local.test', displayName: 'Agent Demo', roles: ['Player'] }))

    render(
      <Provider store={store}>
        <MemoryRouter initialEntries={['/']}>
          <Routes><Route element={<PublicLayout />}><Route path="/" element={<h1>Landing ChessFace</h1>} /></Route></Routes>
        </MemoryRouter>
      </Provider>,
    )

    expect(document.querySelector('.landing-shell .cf-brand-mark img')).toHaveAttribute('src', '/assets/brand/chessface-original.png')
    expect(document.querySelector('.landing-shell .cf-brand-text')).toHaveTextContent('ChessFace')
    expect(document.querySelector('.cf-header')).toHaveAttribute('data-header-mode', 'app')
    expect(screen.getByRole('button', { name: /Agent Demo/ })).toHaveClass('profile-trigger')
    expect(screen.getByRole('button', { name: /Agent Demo/ }).querySelector('.avatar')).toBeNull()
    fireEvent.click(screen.getByRole('button', { name: 'Configurar tablero' }))
    expect(screen.getByRole('dialog', { name: 'Tablero' })).toBeInTheDocument()
    expect(screen.getByRole('grid', { name: 'Vista previa del tablero' })).toBeInTheDocument()
    expect(screen.getByRole('combobox', { name: 'Piezas' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Guardar' })).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Iniciar sesión' })).not.toBeInTheDocument()
  })

  it('mantiene el selector textual de usuario de legacy aunque exista avatar administrado', () => {
    store.dispatch(sessionProfileUpdated({ userId: '11111111111111111111111111111111', email: 'avatar@local.test', displayName: 'Avatar local', roles: ['Player'], avatarUrl: '/uploads/avatars/11111111111111111111111111111111/avatar.png' }))

    const view = render(
      <Provider store={store}>
        <MemoryRouter initialEntries={['/inicio']}>
          <Routes><Route element={<PublicLayout />}><Route path="/inicio" element={<h1>Inicio ChessFace</h1>} /></Route></Routes>
        </MemoryRouter>
      </Provider>,
    )

    expect(view.container.querySelector('.profile-trigger .avatar')).toBeNull()
    expect(screen.getByRole('button', { name: /Avatar local/ })).toBeInTheDocument()
  })

  it('muestra una señal en el usuario y en Mensajes cuando llega una notificación', async () => {
    vi.mocked(apiClient.get).mockResolvedValueOnce({ data: [] })
    store.dispatch(sessionRefreshed({
      accessToken: 'notice-token',
      accessTokenExpiresAtUtc: '2026-11-27T23:59:59Z',
      user: { userId: 'player-notice', email: 'notice@local.test', displayName: 'Paul Begazo', roles: ['Player'] },
    }))
    render(
      <Provider store={store}>
        <MemoryRouter initialEntries={['/inicio']}>
          <Routes><Route element={<PublicLayout />}><Route path="/inicio" element={<h1>Inicio ChessFace</h1>} /></Route></Routes>
        </MemoryRouter>
      </Provider>,
    )

    await waitFor(() => expect(apiClient.get).toHaveBeenCalledWith('/notifications'))
    window.dispatchEvent(new CustomEvent('chess:notification-created', { detail: { id: 'friend-notice', type: 'social.friend_request', targetPath: '/mensajes?tab=amigos&friendRequestId=request-1', readAtUtc: null } }))
    expect(await screen.findByLabelText('1 notificación sin leer')).toHaveTextContent('1')
    fireEvent.click(screen.getByRole('button', { name: /Paul Begazo/i }))
    const messages = screen.getByRole('menuitem', { name: /Mensajes/i })
    expect(messages).toHaveAttribute('href', '/mensajes?tab=amigos')
    expect(messages.querySelector('#globalChatBadge')).not.toHaveAttribute('hidden')
    expect(messages.querySelector('#globalChatBadge')).toHaveTextContent('1')

    window.dispatchEvent(new CustomEvent('chess:notification-read', { detail: { notificationId: 'friend-notice' } }))
    await waitFor(() => expect(screen.queryByLabelText('1 notificación sin leer')).not.toBeInTheDocument())
    expect(messages.querySelector('#globalChatBadge')).toHaveAttribute('hidden')
  })

  it('solicita confirmación antes de cerrar la sesión, como el menú legacy', async () => {
    feedback.confirm.mockResolvedValueOnce(false)
    store.dispatch(sessionProfileUpdated({ userId: 'player-logout', email: 'logout@local.test', displayName: 'Salir', roles: ['Player'] }))

    render(
      <Provider store={store}>
        <MemoryRouter initialEntries={['/inicio']}>
          <Routes><Route element={<PublicLayout />}><Route path="/inicio" element={<h1>Inicio ChessFace</h1>} /></Route></Routes>
        </MemoryRouter>
      </Provider>,
    )

    fireEvent.click(screen.getByRole('button', { name: /Salir/ }))
    fireEvent.click(screen.getByRole('menuitem', { name: 'Cerrar sesión' }))
    await waitFor(() => expect(feedback.confirm).toHaveBeenCalledWith('Cerrar sesión', '¿Estás seguro que deseas cerrar sesión?', { confirmLabel: 'Sí, salir', cancelLabel: 'Cancelar' }))
    expect(screen.getByRole('heading', { name: 'Inicio ChessFace' })).toBeInTheDocument()
  })

  it('mantiene Tablero fuera del perfil y lo oculta durante una partida competitiva', () => {
    store.dispatch(sessionProfileUpdated({ userId: 'player-2', email: 'player2@local.test', displayName: 'Jugadora', roles: ['Player'] }))

    const view = render(
      <Provider store={store}>
        <MemoryRouter initialEntries={['/inicio']}>
          <Routes><Route element={<PublicLayout />}><Route path="/inicio" element={<h1>Inicio ChessFace</h1>} /><Route path="/jugar/partidas/:id" element={<h1>Partida ChessFace</h1>} /></Route></Routes>
        </MemoryRouter>
      </Provider>,
    )

    const boardShortcut = screen.getByRole('button', { name: 'Configurar tablero' })
    expect(boardShortcut.closest('.profile-menu')).toBeNull()
    expect(screen.getByRole('button', { name: /Jugadora/ })).toHaveAttribute('aria-expanded', 'false')
    fireEvent.click(boardShortcut)
    expect(screen.getByRole('dialog', { name: 'Tablero' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: /Jugadora/ })).toHaveAttribute('aria-expanded', 'false')

    view.unmount()
    render(
      <Provider store={store}>
        <MemoryRouter initialEntries={['/jugar/partidas/partida-1']}>
          <Routes><Route element={<PublicLayout />}><Route path="/inicio" element={<h1>Inicio ChessFace</h1>} /><Route path="/jugar/partidas/:id" element={<h1>Partida ChessFace</h1>} /></Route></Routes>
        </MemoryRouter>
      </Provider>,
    )
    expect(screen.queryByRole('button', { name: 'Configurar tablero' })).not.toBeInTheDocument()
  })

  it('conserva la cabecera global en una ruta pública no encontrada', () => {
    render(
      <Provider store={store}>
        <MemoryRouter initialEntries={['/ruta-no-existe']}>
          <Routes><Route element={<PublicLayout />}><Route path="*" element={<NotFoundPage />} /></Route></Routes>
        </MemoryRouter>
      </Provider>,
    )

    expect(screen.getByRole('heading', { name: 'Esta casilla no existe' })).toBeInTheDocument()
    expect(document.querySelector('.cf-header')).toHaveClass('cf-header-app')
    expect(within(screen.getByRole('navigation', { name: 'Navegación principal' })).getByRole('link', { name: 'Jugar' })).toHaveAttribute('href', '/jugar')
    expect(screen.getByRole('link', { name: 'Registrarse' })).toHaveAttribute('href', '/registro')
  })
})
