import type { PropsWithChildren } from 'react'
import { Navigate, useLocation } from 'react-router-dom'
import { useAppSelector } from '../../app/hooks'
import { currentAuthReturnPath } from './authNavigation'

interface RequireRoleProps extends PropsWithChildren {
  roles: string[]
}

function RequireSession({ children }: PropsWithChildren) {
  const auth = useAppSelector((state) => state.auth)
  const location = useLocation()

  if (auth.status === 'idle' || auth.status === 'loading') {
    return <div className="route-loader" role="status">Validando sesión…</div>
  }
  if (!auth.user) {
    return <Navigate to="/login" state={{ from: currentAuthReturnPath(location) }} replace />
  }
  return children
}

export function RequireAuthentication({ children }: PropsWithChildren) {
  return <RequireSession>{children}</RequireSession>
}

export function RequireRole({ roles, children }: RequireRoleProps) {
  const auth = useAppSelector((state) => state.auth)
  const location = useLocation()

  if (auth.status === 'idle' || auth.status === 'loading') {
    return <div className="route-loader" role="status">Validando sesión…</div>
  }
  if (!auth.user) {
    return <Navigate to="/login" state={{ from: currentAuthReturnPath(location) }} replace />
  }
  const hasRole = auth.user.roles.some((role) => roles.includes(role))
    || (auth.user.roles.includes('Architect') && roles.includes('Administrator'))
  if (!hasRole) {
    const isAcademyOperation = roles.includes('AcademyOwner') || roles.includes('Administrator')
    const reason = isAcademyOperation ? 'academy' : roles.includes('Teacher') ? 'teacher' : 'role'
    return <Navigate to="/acceso-denegado" state={{ reason, from: location.pathname }} replace />
  }
  return children
}
