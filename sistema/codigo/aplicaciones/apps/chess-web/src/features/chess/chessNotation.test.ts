import { describe, expect, it } from 'vitest'
import { applyChessMove, createChess960InitialFen, createChessPosition, createLegacyLessonPosition, isValidFen, normalizePgn } from './chessNotation'

describe('chess notation contract', () => {
  it('returns canonical notation after a valid move', () => {
    const result = applyChessMove(createChessPosition().fen(), { from: 'e2', to: 'e4' })

    expect(result.san).toBe('e4')
    expect(result.uci).toBe('e2e4')
    expect(result.pgn).toContain('1. e4 *')
    expect(result.fen).toContain(' b ')
  })

  it('validates FEN without leaking chess.js implementation errors', () => {
    expect(isValidFen('not-a-fen')).toBe(false)
    expect(() => createChessPosition('not-a-fen')).toThrow('FEN inválido')
  })

  it('loads a structurally valid partial legacy lesson without relaxing game validation', () => {
    const partialLessonFen = '8/1p4n1/8/3p2b1/8/5p2/3R4/1b3n2 w - - 0 1'

    expect(() => createChessPosition(partialLessonFen)).toThrow('FEN inválido')
    expect(createLegacyLessonPosition(partialLessonFen).get('d2')).toEqual({ type: 'r', color: 'w' })
  })

  it('normalizes a PGN from the supplied starting position', () => {
    const result = normalizePgn('1. e4 e5 2. Nf3')

    expect(result.pgn).toContain('1. e4 e5 2. Nf3 *')
    expect(result.moves).toEqual(['e4', 'e5', 'Nf3'])
  })

  it('creates a valid Fischer Random start with king between both rooks', () => {
    const fen = createChess960InitialFen(518)
    const backRank = fen.split(' ')[0].split('/')[7]
    const king = backRank.indexOf('K')
    const rooks = [...backRank].flatMap((piece, file) => piece === 'R' ? [file] : [])

    expect(createChessPosition(fen).fen()).toContain(' w KQkq - 0 1')
    expect(rooks[0]).toBeLessThan(king)
    expect(rooks[1]).toBeGreaterThan(king)
  })
})
