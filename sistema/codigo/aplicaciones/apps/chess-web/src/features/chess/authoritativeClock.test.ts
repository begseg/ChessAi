import { describe, expect, it } from 'vitest'
import { displayClockMs } from './authoritativeClock'

describe('displayClockMs', () => {
  const startedAt = '2026-11-03T17:00:00.000Z'

  it('interpolates only the side whose turn is active', () => {
    const snapshot = { status: 'Active', clockStartedAtUtc: startedAt, expectedPly: 0, whiteTimeMs: 30_000, blackTimeMs: 45_000 }
    expect(displayClockMs(snapshot, 'white', Date.parse(startedAt) + 4_250)).toBe(25_750)
    expect(displayClockMs(snapshot, 'black', Date.parse(startedAt) + 4_250)).toBe(45_000)
  })

  it('never creates time locally and freezes finished or malformed snapshots', () => {
    const snapshot = { status: 'Active', clockStartedAtUtc: startedAt, expectedPly: 1, whiteTimeMs: 30_000, blackTimeMs: 2_000 }
    expect(displayClockMs(snapshot, 'black', Date.parse(startedAt) + 9_000)).toBe(0)
    expect(displayClockMs({ ...snapshot, status: 'Finished' }, 'black', Date.parse(startedAt) + 9_000)).toBe(2_000)
    expect(displayClockMs({ ...snapshot, isClockPaused: true }, 'black', Date.parse(startedAt) + 9_000)).toBe(2_000)
    expect(displayClockMs({ ...snapshot, clockStartedAtUtc: 'not-a-date' }, 'black', Date.parse(startedAt) + 9_000)).toBe(2_000)
  })
})
