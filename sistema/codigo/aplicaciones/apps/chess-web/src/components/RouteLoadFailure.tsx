import { useEffect, useRef, useState } from 'react'
import { Link, useRouteError } from 'react-router-dom'
import { useDocumentTitle } from '../features/navigation/useDocumentTitle'
import { routeRecoveryHome } from '../features/navigation/routeRecovery'
import { useAppDispatch, useAppSelector } from '../app/hooks'
import { logout } from '../features/auth/authSlice'

export const routeLoadRecoveryKey = 'chessface.dynamic-module-recovery.v1'

export function isOutdatedModuleError(error: unknown) {
  const message = error instanceof Error
    ? error.message
    : typeof error === 'string'
      ? error
      : typeof error === 'object' && error !== null && 'message' in error
        ? String(error.message)
        : ''
  return /failed to fetch dynamically imported module|importing a module script failed|loading chunk/i.test(message)
}

/** Replaces React Router's technical fallback when a deployed Vite chunk changed. */
export function RouteLoadFailure() {
  useDocumentTitle('No se pudo abrir la pantalla')
  const error = useRouteError()
  const needsRefresh = isOutdatedModuleError(error)
  const headingRef = useRef<HTMLHeadingElement>(null)
  const dispatch = useAppDispatch()
  const user = useAppSelector((state) => state.auth.user)
  const [closingSession, setClosingSession] = useState(false)

  useEffect(() => {
    headingRef.current?.focus()
  }, [])

  const reload = () => {
    window.sessionStorage.removeItem(routeLoadRecoveryKey)
    window.location.reload()
  }

  const closeSession = async () => {
    setClosingSession(true)
    try {
      await dispatch(logout())
    } finally {
      // ErrorPage.aspx offers Cerrar sesión. The new API clears the HttpOnly
      // refresh cookie and the reducer clears the in-memory identity even if
      // the request itself is interrupted.
      window.location.assign('/login')
    }
  }

  useEffect(() => {
    if (!needsRefresh || typeof window === 'undefined') return
    const currentUrl = window.location.href
    if (window.sessionStorage.getItem(routeLoadRecoveryKey) === currentUrl) return
    window.sessionStorage.setItem(routeLoadRecoveryKey, currentUrl)
    window.location.reload()
  }, [needsRefresh])

  const title = needsRefresh ? 'Actualizamos ChessFace' : 'No se pudo abrir esta pantalla'
  const detail = needsRefresh
    ? 'Detectamos archivos de una versión anterior. Intentamos actualizar esta pestaña una vez; si el problema continúa, puedes reintentarlo sin perder tu sesión.'
    : 'Ocurrió un problema al abrir esta sección. No se muestran detalles técnicos ni se modificó tu información.'
  return <main className="route-load-failure" role="alert" aria-labelledby="route-load-failure-title"><section>
    <span>{needsRefresh ? 'ACTUALIZACIÓN DISPONIBLE' : 'PANTALLA NO DISPONIBLE'}</span>
    <h1 ref={headingRef} tabIndex={-1} id="route-load-failure-title">{title}</h1>
    <p>{detail}</p>
    <div className="route-load-failure-actions"><button type="button" className="button button-green" onClick={reload}>{needsRefresh ? 'Reintentar carga' : 'Recargar ChessFace'}</button><Link className="button button-ghost" to={routeRecoveryHome(Boolean(user))}>Volver al inicio</Link>{user && <button type="button" className="button button-ghost" disabled={closingSession} onClick={() => void closeSession()}>{closingSession ? 'Cerrando sesión…' : 'Cerrar sesión'}</button>}</div>
  </section></main>
}

/** Clears the recovery guard only after the lazy page itself has rendered. */
export function ClearRouteLoadRecovery() {
  useEffect(() => {
    window.sessionStorage.removeItem(routeLoadRecoveryKey)
  }, [])
  return null
}
