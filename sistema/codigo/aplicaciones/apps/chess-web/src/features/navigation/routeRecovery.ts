/**
 * A recovery action must not send an anonymous visitor through a protected
 * route. Authenticated users recover in ChessInicio, the modern equivalent of
 * legacy ChessInicio; guests recover in the public landing.
 */
export function routeRecoveryHome(authenticated: boolean) {
  return authenticated ? '/inicio' : '/'
}
