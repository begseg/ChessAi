import { useEffect, useRef } from 'react'
import { Link } from 'react-router-dom'
import { useDocumentTitle } from '../features/navigation/useDocumentTitle'
import { useAppSelector } from '../app/hooks'
import { routeRecoveryHome } from '../features/navigation/routeRecovery'

export function NotFoundPage() {
  useDocumentTitle('Ruta no encontrada')
  const user = useAppSelector((state) => state.auth.user)
  const headingRef = useRef<HTMLHeadingElement>(null)
  useEffect(() => { headingRef.current?.focus() }, [])
  return <main className="not-found" aria-labelledby="not-found-title"><span aria-hidden="true">404</span><p className="eyebrow">RUTA NO ENCONTRADA</p><h1 ref={headingRef} tabIndex={-1} id="not-found-title">Esta casilla no existe</h1><p>La ruta solicitada no forma parte del tablero. Puedes continuar desde una sección pública.</p><nav className="not-found-actions" aria-label="Recuperación de ruta"><Link className="button button-green" to={routeRecoveryHome(Boolean(user))}>Volver al inicio</Link><Link className="button button-ghost" to="/jugar">Jugar</Link><Link className="button button-ghost" to="/entrenar">Entrenar</Link><Link className="button button-ghost" to="/academias">Academias</Link></nav></main>
}
