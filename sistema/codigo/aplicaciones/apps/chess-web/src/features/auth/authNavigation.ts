/**
 * Keeps the legacy `redirectAfterLogin` behavior without persisting a token or
 * an arbitrary URL in browser storage. Only a same-origin application path can
 * cross login, registration or the OAuth round trip.
 */
export function safeAuthReturnPath(value: unknown, fallback = '/inicio') {
  if (typeof value !== 'string') return fallback
  const candidate = value.trim()
  if (!candidate.startsWith('/') || candidate.startsWith('//') || candidate.startsWith('/\\') || /[\r\n]/.test(candidate)) return fallback
  try {
    const parsed = new URL(candidate, window.location.origin)
    if (parsed.origin !== window.location.origin) return fallback
    // The legacy flow never restores an authentication screen as the final
    // destination. Keeping that guard prevents a stale returnUrl from sending
    // an already authenticated person back into Login/Register in a loop.
    if (['/login', '/registro', '/recuperar-cuenta', '/restablecer-contrasena'].includes(parsed.pathname)) return fallback
    return `${parsed.pathname}${parsed.search}${parsed.hash}`
  } catch {
    return fallback
  }
}

/**
 * Legacy `Auth.redirectToLogin()` stores only pathname + query in
 * `redirectAfterLogin`. Fragments are intentionally navigation-local and are
 * not part of the server-return contract.
 */
export function currentAuthReturnPath(location: Pick<Location, 'pathname' | 'search' | 'hash'> = window.location, fallback = '/inicio') {
  return safeAuthReturnPath(`${location.pathname}${location.search}`, fallback)
}

export function authReturnPath(locationState: unknown, locationSearch: string, fallback = '/inicio') {
  const stateValue = typeof locationState === 'object' && locationState !== null && 'from' in locationState
    ? (locationState as { from?: unknown }).from
    : undefined
  if (typeof stateValue === 'string') return safeAuthReturnPath(stateValue, fallback)
  return safeAuthReturnPath(new URLSearchParams(locationSearch).get('returnUrl'), fallback)
}

export function googleAuthorizationUrl(returnPath: string, termsAccepted = false) {
  const params = new URLSearchParams({ returnUrl: safeAuthReturnPath(returnPath) })
  if (termsAccepted) params.set('termsAccepted', 'true')
  return `/api/v1/auth/google?${params.toString()}`
}
