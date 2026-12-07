import { describe, expect, it } from 'vitest'
import { gameIdentityIssue, participantColor, participantOrientation, type GameIdentitySnapshot } from './gameIdentity'

const initialFen = 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1'
const afterE4 = 'rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq - 0 1'
const snapshot: GameIdentitySnapshot = {
  whitePlayerId: 'white',
  blackPlayerId: 'black',
  initialFen,
  currentFen: initialFen,
  expectedPly: 0,
  activeColor: 'White',
  moves: [],
}

describe('gameIdentity', () => {
  it('identifies each participant and places that participant at the bottom', () => {
    expect(participantColor(snapshot, 'white')).toBe('w')
    expect(participantColor(snapshot, 'black')).toBe('b')
    expect(participantColor(snapshot, 'spectator')).toBeNull()
    expect(participantOrientation(snapshot, 'white', 'b')).toBe('w')
    expect(participantOrientation(snapshot, 'black', 'w')).toBe('b')
    expect(participantOrientation(snapshot, 'spectator', 'w')).toBe('w')
  })

  it('accepts a consistent turn, FEN, ply and participant sequence', () => {
    expect(gameIdentityIssue(snapshot)).toBeNull()
    expect(gameIdentityIssue({ ...snapshot, currentFen: afterE4, expectedPly: 1, activeColor: 'Black', moves: [{ ply: 1, playerId: 'white', fenAfter: afterE4 }] })).toBeNull()
  })

  it.each([
    [{ ...snapshot, blackPlayerId: 'white' }, 'participantes'],
    [{ ...snapshot, expectedPly: 1 }, 'cantidad de jugadas'],
    [{ ...snapshot, activeColor: 'Black' }, 'color activo'],
    [{ ...snapshot, currentFen: afterE4 }, 'turno del FEN'],
    [{ ...snapshot, currentFen: afterE4, expectedPly: 1, activeColor: 'Black', moves: [{ ply: 1, playerId: 'black', fenAfter: afterE4 }] }, 'orden de jugadas'],
    [{ ...snapshot, currentFen: afterE4, expectedPly: 1, activeColor: 'Black', moves: [{ ply: 1, playerId: 'white', fenAfter: initialFen }] }, 'última jugada'],
  ])('rejects an inconsistent identity snapshot', (value, message) => {
    expect(gameIdentityIssue(value as GameIdentitySnapshot)).toContain(message)
  })
})
