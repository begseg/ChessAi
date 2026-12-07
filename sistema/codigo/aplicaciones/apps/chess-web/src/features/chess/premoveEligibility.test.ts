import { describe, expect, it } from 'vitest'
import { canQueuePremove } from './premoveEligibility'

const game = {
  variant: 'standard', status: 'Active', origin: 'Direct',
  whitePlayerId: 'white', blackPlayerId: 'black', expectedPly: 0, isClockPaused: false,
}

describe('canQueuePremove', () => {
  it('allows only the identified rival player in a live standard two-player game', () => {
    expect(canQueuePremove(game, { userId: 'black', atLivePosition: true, realtimeRevoked: false })).toBe(true)
    expect(canQueuePremove(game, { userId: 'white', atLivePosition: true, realtimeRevoked: false })).toBe(false)
  })

  it('rejects spectators, non-standard modes, single-player origins and unavailable states', () => {
    const context = { userId: 'black', atLivePosition: true, realtimeRevoked: false }
    expect(canQueuePremove(game, { ...context, userId: 'spectator' })).toBe(false)
    expect(canQueuePremove({ ...game, variant: 'chess960' }, context)).toBe(false)
    expect(canQueuePremove({ ...game, origin: 'Bot' }, context)).toBe(false)
    expect(canQueuePremove({ ...game, origin: 'Classroom' }, context)).toBe(false)
    expect(canQueuePremove({ ...game, whitePlayerId: 'black' }, context)).toBe(false)
    expect(canQueuePremove({ ...game, status: 'Finished' }, context)).toBe(false)
    expect(canQueuePremove({ ...game, isClockPaused: true }, context)).toBe(false)
    expect(canQueuePremove(game, { ...context, atLivePosition: false })).toBe(false)
    expect(canQueuePremove(game, { ...context, realtimeRevoked: true })).toBe(false)
  })
})
