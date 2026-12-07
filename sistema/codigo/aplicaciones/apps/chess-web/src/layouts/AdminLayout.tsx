import { FontAwesomeIcon } from '@fortawesome/react-fontawesome'
import { faArrowLeft, faBars, faChevronDown, faXmark } from '@fortawesome/free-solid-svg-icons'
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { useEffect, useRef, useState } from 'react'
import { useAppDispatch, useAppSelector } from '../app/hooks'
import { BrandLogo } from '../components/BrandLogo'
import { useFeedback } from '../components/FeedbackDialog'
import { RouteMainFocus } from '../components/RouteMainFocus'
import { getBackofficeAccess } from '../features/auth/backofficeAccess'
import { getBackofficeMenu, type BackofficeMenuNode } from '../features/auth/backofficeMenu'
import { logout } from '../features/auth/authSlice'

function branchForPath(nodes: BackofficeMenuNode[], pathname: string, parents: string[] = []): string[] {
  for (const node of nodes) {
    if (node.type === 'item' && node.route === pathname) return parents
    if (node.type === 'group') { const found = branchForPath(node.children, pathname, [...parents, node.id]); if (found.length) return found }
  }
  return []
}

function containsPath(node: BackofficeMenuNode, pathname: string): boolean {
  return node.type === 'item' ? pathname === node.route || pathname.startsWith(`${node.route}/`) : node.children.some(child => containsPath(child, pathname))
}

function BackofficeNavigation({ nodes, onNavigate, expanded, onToggle, pathname, depth = 0 }: { nodes: BackofficeMenuNode[]; onNavigate: () => void; expanded: ReadonlySet<string>; onToggle: (id: string) => void; pathname: string; depth?: number }) {
  return nodes.map(node => node.type === 'item'
    ? <NavLink key={node.id} to={node.route} onClick={onNavigate} data-access-mode={node.accessMode} className={depth > 0 ? 'admin-nav-child' : undefined}>
      {node.icon && <FontAwesomeIcon icon={node.icon} />} {node.title}
    </NavLink>
    : <section key={node.id} className={`admin-nav-group admin-nav-depth-${depth} ${expanded.has(node.id) ? 'is-expanded' : ''} ${containsPath(node, pathname) ? 'has-active-route' : ''}`} aria-label={node.title}>
      <button type="button" className="admin-nav-label" aria-expanded={expanded.has(node.id)} aria-controls={`admin-nav-group-${node.id}`} onClick={() => onToggle(node.id)}>{node.icon && <FontAwesomeIcon icon={node.icon} />}<span>{node.title}</span><FontAwesomeIcon icon={faChevronDown} /></button>
      <div id={`admin-nav-group-${node.id}`} className="admin-nav-children"><BackofficeNavigation nodes={node.children} onNavigate={onNavigate} expanded={expanded} onToggle={onToggle} pathname={pathname} depth={depth + 1} /></div>
    </section>,
  )
}

export function AdminLayout() {
  const user = useAppSelector((state) => state.auth.user)
  const dispatch = useAppDispatch()
  const navigate = useNavigate()
  const feedback = useFeedback()
  const access = getBackofficeAccess(user?.roles)
  const navigation = getBackofficeMenu(access.capabilities)
  const location = useLocation()
  const [isNavigationOpen, setIsNavigationOpen] = useState(false)
  const [isAccountOpen, setIsAccountOpen] = useState(false)
  const [expandedGroups, setExpandedGroups] = useState<Set<string>>(() => new Set(branchForPath(navigation, location.pathname)))
  const accountMenuRef = useRef<HTMLDivElement>(null)
  const accountTriggerRef = useRef<HTMLButtonElement>(null)
  useEffect(() => { setExpandedGroups(current => new Set([...current, ...branchForPath(navigation, location.pathname)])) }, [location.pathname])
  useEffect(() => { setIsNavigationOpen(false); setIsAccountOpen(false) }, [location.pathname])
  useEffect(() => {
    if (!isAccountOpen) return
    const closeFromOutside = (event: PointerEvent) => {
      if (!accountMenuRef.current?.contains(event.target as Node)) setIsAccountOpen(false)
    }
    document.addEventListener('pointerdown', closeFromOutside)
    return () => document.removeEventListener('pointerdown', closeFromOutside)
  }, [isAccountOpen])
  const closeNavigation = () => setIsNavigationOpen(false)
  const toggleGroup = (id: string) => setExpandedGroups(current => { const next = new Set(current); next.has(id) ? next.delete(id) : next.add(id); return next })
  const closeAccountFromKeyboard = (event: React.KeyboardEvent<HTMLDivElement>) => {
    if (event.key !== 'Escape') return
    event.preventDefault()
    setIsAccountOpen(false)
    accountTriggerRef.current?.focus()
  }
  const signOut = async () => {
    const confirmed = await feedback.confirm('Cerrar sesión', '¿Estás seguro que deseas cerrar sesión?', { confirmLabel: 'Sí, salir', cancelLabel: 'Cancelar' })
    if (!confirmed) return
    const closeLoading = feedback.loading('Cerrando sesión...', 'Por favor espere')
    try {
      await dispatch(logout())
    } finally {
      closeLoading()
      navigate('/login', { replace: true })
    }
  }
  return (
    <div className="admin-shell">
      <RouteMainFocus />
      <a className="skip-link" href="#main-content">Saltar al contenido principal</a>
      <header className="admin-header">
        <NavLink to="/inicio" className="admin-brand">
          <BrandLogo wordmarkAlt="" />
          <span className="admin-brand-copy"><small>BACKOFFICE</small></span>
        </NavLink>
        <div className="admin-header-end">
          <div ref={accountMenuRef} className={`admin-account-menu ${isAccountOpen ? 'is-open' : ''}`} onKeyDown={closeAccountFromKeyboard}>
            <button ref={accountTriggerRef} type="button" className="admin-account admin-account-trigger" aria-haspopup="menu" aria-expanded={isAccountOpen} aria-controls="admin-account-dropdown" onClick={() => setIsAccountOpen(open => !open)}>
              <span>{access.roleLabel}</span>
              <strong>{user?.displayName}</strong>
              <FontAwesomeIcon icon={faChevronDown} aria-hidden="true" />
            </button>
            <div id="admin-account-dropdown" className="admin-account-dropdown" role="menu" aria-label="Menú de cuenta">
              <NavLink to="/perfil" role="menuitem">Configurar perfil</NavLink>
              <button type="button" role="menuitem" onClick={() => void signOut()}>Cerrar sesión</button>
            </div>
          </div>
          <button type="button" className="admin-menu-toggle" aria-expanded={isNavigationOpen} aria-controls="admin-navigation" onClick={() => setIsNavigationOpen(open => !open)}>
            <FontAwesomeIcon icon={isNavigationOpen ? faXmark : faBars} />
            <span>{isNavigationOpen ? 'Cerrar menú' : 'Abrir menú'}</span>
          </button>
        </div>
      </header>
      <aside className="admin-sidebar">
        <nav id="admin-navigation" className={isNavigationOpen ? 'is-open' : undefined} aria-label="Administración">
          <BackofficeNavigation nodes={navigation} onNavigate={closeNavigation} expanded={expandedGroups} onToggle={toggleGroup} pathname={location.pathname} />
        </nav>
        <NavLink to="/inicio" className="admin-back"><FontAwesomeIcon icon={faArrowLeft} /> Volver al sitio</NavLink>
      </aside>
      <div className="admin-content">
        <main id="main-content" tabIndex={-1}><Outlet /></main>
      </div>
    </div>
  )
}
