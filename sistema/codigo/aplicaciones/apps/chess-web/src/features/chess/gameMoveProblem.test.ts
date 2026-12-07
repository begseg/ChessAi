import { describe, expect, it } from 'vitest'
import { gameMoveProblemFrom } from './gameMoveProblem'

function apiError(code?: string, status = 400, withResponse = true) {
  return {
    isAxiosError: true,
    response: withResponse ? { status, data: code ? { code } : {} } : undefined,
  }
}

describe('gameMoveProblemFrom', () => {
  it.each([
    ['game.wrong_turn', 409, 'turn'],
    ['game.ply_conflict', 409, 'synchronization'],
    ['game.concurrent_update', 409, 'synchronization'],
    ['game.command_conflict', 409, 'synchronization'],
    ['chess.illegal_move', 400, 'illegal'],
    ['game.clock_paused', 400, 'paused'],
    ['game.not_active', 400, 'closed'],
    ['game.not_participant', 403, 'identity'],
    ['identity.invalid_session', 401, 'session'],
  ])('maps %s to %s', (code, status, kind) => {
    expect(gameMoveProblemFrom(apiError(code, status))).toMatchObject({ kind })
  })

  it('distinguishes transport failure and preserves a safe unknown fallback', () => {
    expect(gameMoveProblemFrom(apiError(undefined, 0, false))).toMatchObject({ kind: 'connection' })
    expect(gameMoveProblemFrom(new Error('internal detail'))).toEqual({
      kind: 'unknown',
      title: 'No se pudo aplicar la jugada',
      message: 'Actualiza el tablero e inténtalo nuevamente.',
    })
  })
})
