import { describe, expect, it } from 'vitest'
import { authReturnPath, currentAuthReturnPath, googleAuthorizationUrl, safeAuthReturnPath } from './authNavigation'

describe('auth navigation', () => {
  it('conserva sólo destinos locales completos durante una autenticación', () => {
    expect(authReturnPath({ from: '/torneos/a?tab=jugadores#tabla' }, '')).toBe('/torneos/a?tab=jugadores#tabla')
    expect(authReturnPath(null, '?returnUrl=%2Fadmin%2Facademias%3Ftab%3Dcursos')).toBe('/admin/academias?tab=cursos')
    expect(safeAuthReturnPath('https://outside.example.test')).toBe('/inicio')
    expect(safeAuthReturnPath('//outside.example.test')).toBe('/inicio')
    expect(safeAuthReturnPath('/login?returnUrl=%2Fadmin')).toBe('/inicio')
    expect(safeAuthReturnPath('/registro#social')).toBe('/inicio')
  })

  it('reproduce redirectAfterLogin de legacy: conserva ruta y consulta, no el fragmento', () => {
    expect(currentAuthReturnPath({ pathname: '/torneos/a', search: '?tab=jugadores', hash: '#tabla' })).toBe('/torneos/a?tab=jugadores')
    expect(currentAuthReturnPath({ pathname: '/login', search: '?returnUrl=%2Fadmin', hash: '#formulario' })).toBe('/inicio')
  })

  it('construye el retorno OAuth local y conserva el consentimiento explícito', () => {
    expect(googleAuthorizationUrl('/academias/a-1?tab=ofertas', true)).toBe('/api/v1/auth/google?returnUrl=%2Facademias%2Fa-1%3Ftab%3Dofertas&termsAccepted=true')
    expect(googleAuthorizationUrl('https://outside.example.test')).toBe('/api/v1/auth/google?returnUrl=%2Finicio')
  })
})
