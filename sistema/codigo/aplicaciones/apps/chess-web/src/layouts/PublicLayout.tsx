import { FontAwesomeIcon } from '@fortawesome/react-fontawesome'
import { faChessKnight, faChevronDown } from '@fortawesome/free-solid-svg-icons'
import { useEffect, useRef, useState } from 'react'
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { useAppDispatch, useAppSelector } from '../app/hooks'
import { logout } from '../features/auth/authSlice'
import { BrandLogo } from '../components/BrandLogo'
import { RouteMainFocus } from '../components/RouteMainFocus'
import { GlobalBoardSettingsDialog } from '../features/chess/GlobalBoardSettingsDialog'
import { useFeedback } from '../components/FeedbackDialog'
import { BattleRushInvitation } from '../features/training/BattleRushInvitation'
import { canAccessBackoffice } from '../features/auth/backofficeAccess'
import { apiClient } from '../infrastructure/http/apiClient'

type HeaderNotification = { id: string; type?: string; targetPath?: string; readAtUtc?: string | null }

export function PublicLayout() {
  const [menuOpen, setMenuOpen] = useState(false)
  const [profileMenuOpen, setProfileMenuOpen] = useState(false)
  const [boardSettingsOpen, setBoardSettingsOpen] = useState(false)
  const [unreadNotifications, setUnreadNotifications] = useState<HeaderNotification[]>([])
  const profileMenuRef = useRef<HTMLDivElement>(null)
  const profileTriggerRef = useRef<HTMLButtonElement>(null)
  const mobileMenuTriggerRef = useRef<HTMLButtonElement>(null)
  const mobileMenuRef = useRef<HTMLElement>(null)
  const auth = useAppSelector((state) => state.auth)
  const dispatch = useAppDispatch()
  const navigate = useNavigate()
  const feedback = useFeedback()
  const location = useLocation()
  const isGuest = !auth.user
  const hasBackofficeAccess = canAccessBackoffice(auth.user?.roles)
  const isAuthRoute = ['/login', '/registro', '/recuperar-cuenta', '/restablecer-contrasena'].includes(location.pathname)
  const isLanding = location.pathname === '/'
  const isCompetitiveGame = location.pathname.startsWith('/jugar/partidas/')
  const isClassroomRoute = location.pathname.startsWith('/docente/aula/') || location.pathname.startsWith('/academias/aula/')
  // ChessHeader renders one app header on these routes. We retain that
  // approved contract for visitors as well as authenticated players, while
  // exposing the same structural classes used by the legacy template.
  const headerSessionState = isGuest ? 'guest' : 'authenticated'
  const headerMode = isAuthRoute ? 'auth' : isLanding && isGuest ? 'landing' : 'app'
  const visualMode = isLanding ? 'landing' : isAuthRoute ? 'identity' : 'application'
  const navClass = ({ isActive }: { isActive: boolean }) => `dropdown-toggle${isActive ? ' menu-active active' : ''}`

  const signOut = async () => {
    const confirmed = await feedback.confirm('Cerrar sesión', '¿Estás seguro que deseas cerrar sesión?', { confirmLabel: 'Sí, salir', cancelLabel: 'Cancelar' })
    if (!confirmed) return
    const closeLoading = feedback.loading('Cerrando sesión...', 'Por favor espere')
    try {
      await dispatch(logout())
    } finally {
      closeLoading()
      // ChessGlobal.cerrarSesion returns to ChessLogin. Do not send a signed
      // out user back to the anonymous landing route.
      navigate('/login', { replace: true })
    }
  }
  const closeProfileMenuFromKeyboard = (event: React.KeyboardEvent<HTMLDivElement>) => {
    if (event.key !== 'Escape') return
    event.preventDefault()
    profileTriggerRef.current?.focus()
    setProfileMenuOpen(false)
  }
  const closeMobileMenuFromKeyboard = (event: React.KeyboardEvent<HTMLElement>) => {
    if (event.key !== 'Escape') return
    event.preventDefault()
    mobileMenuTriggerRef.current?.focus()
    setMenuOpen(false)
  }
  useEffect(() => {
    if (!profileMenuOpen) return
    const closeProfileMenuFromOutside = (event: PointerEvent) => {
      if (!profileMenuRef.current?.contains(event.target as Node)) setProfileMenuOpen(false)
    }
    document.addEventListener('pointerdown', closeProfileMenuFromOutside)
    return () => document.removeEventListener('pointerdown', closeProfileMenuFromOutside)
  }, [profileMenuOpen])
  useEffect(() => {
    if (!menuOpen) return
    const closeMobileMenuFromOutside = (event: PointerEvent) => {
      const target = event.target as Node
      if (!mobileMenuRef.current?.contains(target) && !mobileMenuTriggerRef.current?.contains(target)) setMenuOpen(false)
    }
    document.addEventListener('pointerdown', closeMobileMenuFromOutside)
    return () => document.removeEventListener('pointerdown', closeMobileMenuFromOutside)
  }, [menuOpen])
  useEffect(() => {
    setMenuOpen(false)
    setProfileMenuOpen(false)
    setBoardSettingsOpen(false)
  }, [location.pathname])
  useEffect(() => {
    if (!auth.accessToken || !auth.user) { setUnreadNotifications([]); return }
    let active = true
    const loadUnread = () => {
      void apiClient.get<HeaderNotification[]>('/notifications').then(({ data }) => {
        if (active) setUnreadNotifications(data.filter(notification => !notification.readAtUtc))
      }).catch(() => undefined)
    }
    const addUnread = (event: Event) => {
      const notification = (event as CustomEvent<HeaderNotification>).detail
      if (!notification?.id || notification.readAtUtc) return
      setUnreadNotifications(current => current.some(item => item.id === notification.id) ? current : [...current, notification])
    }
    const removeUnread = (event: Event) => {
      const notificationId = (event as CustomEvent<{ notificationId?: string }>).detail?.notificationId
      if (notificationId) setUnreadNotifications(current => current.filter(notification => notification.id !== notificationId))
      else loadUnread()
    }
    loadUnread()
    window.addEventListener('chess:notification-created', addUnread)
    window.addEventListener('chess:notification-read', removeUnread)
    window.addEventListener('chess:notifications-reconnected', loadUnread)
    return () => {
      active = false
      window.removeEventListener('chess:notification-created', addUnread)
      window.removeEventListener('chess:notification-read', removeUnread)
      window.removeEventListener('chess:notifications-reconnected', loadUnread)
    }
  }, [auth.accessToken, auth.user])
  const messagesTarget = unreadNotifications.some(notification => notification.type === 'social.friend_request')
    ? '/mensajes?tab=amigos'
    : '/mensajes'

  return (
    <div className={`site-shell xt-body cf-visual-system cf-visual-${visualMode} ${isLanding ? 'landing-shell' : ''} ${isAuthRoute ? 'auth-route-shell' : ''} ${isClassroomRoute ? 'classroom-route-shell' : ''} ${isGuest ? 'guest-shell' : ''}`} data-visual-mode={visualMode}>
        <RouteMainFocus />
        <a className="skip-link" href="#main-content">Saltar al contenido principal</a>
        {!isClassroomRoute && <header className={`cf-header xt-header-inicio cf-unified-header cf-header-${headerMode} cf-header-${headerSessionState}`} data-header-mode={headerMode} data-session-state={headerSessionState}>
          <div className="cf-header-inner xt-cont-header-inicio">
            <NavLink to={auth.user ? '/inicio' : '/'} className={`cf-brand cf-system-brand ${headerMode === 'auth' ? 'cf-auth-brand' : ''}`} aria-label="ChessFace — Inicio">
              <BrandLogo wordmarkAlt="" className="cf-system-brand" />
            </NavLink>
            {headerMode !== 'auth' && <nav id="menuCenter" ref={mobileMenuRef} className={`cf-nav xt-menu-center ${headerMode === 'landing' ? 'cf-landing-menu' : ''} ${menuOpen ? 'is-open xt-menu-open' : ''}`} aria-label="Navegación principal" onKeyDown={closeMobileMenuFromKeyboard}>
              {headerMode === 'landing' ? <>
                <div className="dropdown"><a className="dropdown-toggle" href="#juega" onClick={() => setMenuOpen(false)}>Juega</a></div>
                <div className="dropdown"><a className="dropdown-toggle" href="#aprende" onClick={() => setMenuOpen(false)}>Aprende</a></div>
                <div className="dropdown"><a className="dropdown-toggle" href="#ensena" onClick={() => setMenuOpen(false)}>Enseña</a></div>
                <div className="dropdown"><a className="dropdown-toggle" href="#torneos" onClick={() => setMenuOpen(false)}>Torneos</a></div>
              </> : <>
                <div className="dropdown"><NavLink to="/jugar" className={navClass} onClick={() => setMenuOpen(false)}>Jugar</NavLink></div>
                <div className="dropdown"><NavLink to="/entrenar" className={navClass} onClick={() => setMenuOpen(false)}>Entrenar</NavLink></div>
                <div className="dropdown"><NavLink to="/aprender" className={navClass} onClick={() => setMenuOpen(false)}>Aprender</NavLink></div>
                <div className="dropdown"><NavLink to="/academias" className={navClass} onClick={() => setMenuOpen(false)}>Academias</NavLink></div>
              </>}
            </nav>}
            <div className="cf-header-actions xt-header-right-side">
              {headerMode === 'auth' ? (
                <NavLink to="/" className="button button-green cf-auth-back">Volver</NavLink>
              ) : auth.user ? (
                <>
                  {/* Legacy renders Tablero before, not inside, the account dropdown.
                      Keeping it as a sibling prevents opening the profile menu while
                      the board settings modal is active. */}
                  {!isCompetitiveGame && <button type="button" className="header-board-shortcut cf-header-board-settings-trigger" aria-label="Configurar tablero" title="Configurar tablero" onClick={() => setBoardSettingsOpen(true)}>
                    <span className="cf-header-board-settings-icon" aria-hidden="true"><FontAwesomeIcon icon={faChessKnight} /></span>
                    <span className="cf-header-board-settings-text">Tablero</span>
                  </button>}
                  <div
                    className={`profile-menu dropdown cf-user-dropdown ${profileMenuOpen ? 'is-open' : ''}`}
                    ref={profileMenuRef}
                    onMouseEnter={() => setProfileMenuOpen(true)}
                    onMouseLeave={() => setProfileMenuOpen(false)}
                    onFocusCapture={() => setProfileMenuOpen(true)}
                    onBlurCapture={(event) => {
                      if (!event.currentTarget.contains(event.relatedTarget)) setProfileMenuOpen(false)
                    }}
                    onKeyDown={closeProfileMenuFromKeyboard}
                  >
                  <button ref={profileTriggerRef} type="button" className="profile-trigger dropdown-toggle xt-menu-right" aria-haspopup="menu" aria-expanded={profileMenuOpen} aria-controls="profile-menu" onClick={() => setProfileMenuOpen((open) => !open)}>
                    <span className="profile-trigger-name">{auth.user.displayName}</span>
                    {unreadNotifications.length > 0 && <span className="cf-profile-notification-dot" aria-label={`${unreadNotifications.length} notificación${unreadNotifications.length === 1 ? '' : 'es'} sin leer`}>{unreadNotifications.length}</span>}
                    <FontAwesomeIcon icon={faChevronDown} />
                  </button>
                  <div id="profile-menu" className={`profile-dropdown dropdown-menu ${profileMenuOpen ? 'is-open' : ''}`} role="menu" aria-label="Menú de cuenta">
                    <NavLink to="/perfil" role="menuitem">Mi Perfil</NavLink>
                    {hasBackofficeAccess && <NavLink to="/admin" role="menuitem">Backoffice</NavLink>}
                    <NavLink to="/pagos" role="menuitem">Pagos</NavLink>
                    <NavLink to="/suscripciones" role="menuitem">Suscripciones</NavLink>
                    <NavLink to={messagesTarget} role="menuitem" className="cf-header-messages-link">Mensajes<span id="globalChatBadge" className="xt-msg-badge" hidden={unreadNotifications.length === 0}>{unreadNotifications.length}</span></NavLink>
                    <button type="button" role="menuitem" onClick={() => void signOut()}>Cerrar sesión</button>
                  </div>
                  </div>
                </>
              ) : (
                <div className="cf-auth-actions">
                  <NavLink to="/login" className="header-link cf-auth-btn cf-auth-login">Iniciar sesión</NavLink>
                  <NavLink to="/registro" className="button button-gold button-small cf-register cf-auth-register">Registrarse</NavLink>
                </div>
              )}
              {headerMode !== 'auth' && <button ref={mobileMenuTriggerRef} className="mobile-menu xt-hamburger" type="button" aria-label={menuOpen ? 'Cerrar menú' : 'Abrir menú'} aria-controls="menuCenter" aria-expanded={menuOpen} onClick={() => setMenuOpen(!menuOpen)}>
                <span />
                <span />
                <span />
              </button>}
            </div>
          </div>
        </header>}
        <main id="main-content" className="cf-template-main xt-cont-main chess-main-container" tabIndex={-1}>
          {/* In ChessLogin/ChessRegister, xt-cont-body is the form card itself.
              Giving that class to this route-wide wrapper created a second card
              and made the responsive rules target two different elements. */}
          <div className={isAuthRoute ? 'cf-template-body cf-auth-template-body' : 'cf-template-body xt-cont-body'}>
            <Outlet />
            <BattleRushInvitation />
          </div>
        </main>
        {auth.user && !isClassroomRoute && <GlobalBoardSettingsDialog open={boardSettingsOpen} onClose={() => setBoardSettingsOpen(false)} />}
    </div>
  )
}

