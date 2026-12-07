import { useEffect, useRef } from 'react'
import { Link, useLocation } from 'react-router-dom'
import { useAppSelector } from '../app/hooks'
import { useDocumentTitle } from '../features/navigation/useDocumentTitle'
import { routeRecoveryHome } from '../features/navigation/routeRecovery'

type DeniedState = { reason?: 'academy' | 'teacher' | 'role'; from?: string }

export function AccessDeniedPage() {
  useDocumentTitle('Acceso no disponible')
  const user = useAppSelector((state) => state.auth.user)
  const state = (useLocation().state ?? {}) as DeniedState
  const headingRef = useRef<HTMLHeadingElement>(null)
  useEffect(() => { headingRef.current?.focus() }, [])
  const reason = state.reason ?? 'role'
  const message = reason === 'academy'
    ? 'Aún no tienes una academia para administrar. Puedes crear una desde Mi gestión o solicitar que te asignen una academia existente.'
    : reason === 'teacher'
      ? 'Tu perfil no tiene el rol de docente o no cuenta con sesiones asignadas. Solicita la asignación a la academia responsable.'
      : 'Tu perfil no tiene el permiso necesario para abrir esta sección. Puedes continuar con las opciones disponibles para tu cuenta.'
  const target = user ? '/admin/mi-gestion' : '/login'
  return <section className="access-denied-page" aria-labelledby="access-denied-title">
    <span aria-hidden="true">!</span>
    <p className="eyebrow">ACCESO RESTRINGIDO</p>
    <h1 ref={headingRef} tabIndex={-1} id="access-denied-title">Esta sección no está disponible para tu perfil</h1>
    <p>{message}</p>
    <div><Link className="button button-green" to={target}>{user ? 'Ir a Mi gestión' : 'Iniciar sesión'}</Link><Link className="button button-ghost" to={routeRecoveryHome(Boolean(user))}>Volver al inicio</Link></div>
  </section>
}
