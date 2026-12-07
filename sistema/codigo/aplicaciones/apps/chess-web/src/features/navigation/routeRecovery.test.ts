import { describe, expect, it } from 'vitest'
import { routeRecoveryHome } from './routeRecovery'

describe('routeRecoveryHome', () => {
  it('uses the public landing for guests and ChessInicio for authenticated users', () => {
    expect(routeRecoveryHome(false)).toBe('/')
    expect(routeRecoveryHome(true)).toBe('/inicio')
  })
})
