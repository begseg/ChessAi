import { afterEach, describe, expect, it } from 'vitest'
import { defaultUserPreferences, normalizeUserPreferences, persistLocalPreferences, readLocalPreferences } from './preferences'

describe('safe local preference fallback', () => {
  afterEach(() => localStorage.clear())

  it('persists only normalized non-sensitive presentation preferences', () => {
    persistLocalPreferences({ boardOrientation: 'Black', reducedMotion: true }, 'player-1')

    expect(readLocalPreferences('player-1')).toEqual({ ...defaultUserPreferences(), boardOrientation: 'Black', reducedMotion: true })
    expect(readLocalPreferences('player-2')).toEqual(defaultUserPreferences())
    expect(localStorage.getItem('chessface.preferences.v2.player-1')).not.toContain('token')
  })

  it('falls back safely for missing or malformed data', () => {
    localStorage.setItem('chessface.preferences.v2.player-1', '{bad json')

    expect(readLocalPreferences('player-1')).toEqual(defaultUserPreferences())
    expect(normalizeUserPreferences({ boardOrientation: 'invalid', reducedMotion: 'yes' })).toEqual(defaultUserPreferences())
  })
})
