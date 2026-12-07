import { describe, expect, it } from 'vitest'
import { authReducer, logout, sessionExpired, sessionPreferencesUpdated, sessionProfileUpdated } from './authSlice'
import { defaultUserPreferences } from './preferences'

describe('auth preferences state', () => {
  it('updates preferences and resets the in-memory presentation state when the session expires', () => {
    const preferred = authReducer(undefined, sessionPreferencesUpdated({ boardOrientation: 'Black', reducedMotion: true }))

    expect(preferred.preferences).toEqual({ ...defaultUserPreferences(), boardOrientation: 'Black', reducedMotion: true })

    const expired = authReducer(preferred, sessionExpired())
    expect(expired.preferences).toEqual(defaultUserPreferences())
  })

  it('clears the visible session even when the remote logout request cannot finish', () => {
    const authenticated = authReducer(undefined, sessionProfileUpdated({ userId: 'user-1', email: 'user@local.test', displayName: 'User', roles: ['Player'] }))
    const afterFailedLogout = authReducer({ ...authenticated, accessToken: 'memory-only-token', status: 'authenticated' }, { type: logout.rejected.type })

    expect(afterFailedLogout.user).toBeNull()
    expect(afterFailedLogout.accessToken).toBeNull()
    expect(afterFailedLogout.status).toBe('anonymous')
  })
})
