import { describe, expect, it } from 'vitest'
import { clearAnalysisPosition, createAnalysisEditorPosition, getAnalysisPositionOptions, moveAnalysisPiece, placeAnalysisPiece, removeAnalysisPiece, updateAnalysisPositionOptions, validateAnalysisPosition } from './analysisBoardEditor'

const initialFen = 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1'

describe('analysisBoardEditor', () => {
  it('moves a piece freely without applying competitive move rules', () => {
    const fen = moveAnalysisPiece(initialFen, 'e2', 'e5')
    const position = createAnalysisEditorPosition(fen)
    expect(position.get('e2')).toBeUndefined()
    expect(position.get('e5')).toEqual({ color: 'w', type: 'p' })
  })

  it('places, replaces and removes pieces in an isolated draft', () => {
    const placed = placeAnalysisPiece(initialFen, 'e4', { color: 'b', type: 'q' })
    expect(createAnalysisEditorPosition(placed).get('e4')).toEqual({ color: 'b', type: 'q' })
    const removed = removeAnalysisPiece(placed, 'e4')
    expect(createAnalysisEditorPosition(removed).get('e4')).toBeUndefined()
    expect(createAnalysisEditorPosition(initialFen).get('e4')).toBeUndefined()
  })

  it('serializes turn and castling rights without losing the remaining FEN fields', () => {
    const changed = updateAnalysisPositionOptions(initialFen, { turn: 'b', castling: 'Qk' })
    expect(changed).toBe('rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR b Qk - 0 1')
    expect(getAnalysisPositionOptions(changed)).toEqual({ turn: 'b', castling: 'Qk' })
  })

  it('clears the board while preserving the selected turn and disabling castling', () => {
    expect(clearAnalysisPosition(updateAnalysisPositionOptions(initialFen, { turn: 'b', castling: 'KQkq' }))).toBe('8/8/8/8/8/8/8/8 b - - 0 1')
  })

  it('reports kings, edge pawns and inconsistent castling with actionable messages', () => {
    const empty = validateAnalysisPosition('8/8/8/8/8/8/8/8 w KQ - 0 1')
    expect(empty.valid).toBe(false)
    expect(empty.errors).toContain('La posición debe contener exactamente un rey blanco y un rey negro.')
    expect(empty.errors).toContain('El enroque blanco corto requiere rey en e1 y torre en h1.')

    const edgePawn = validateAnalysisPosition('4k3/8/8/8/8/8/8/P3K3 w - - 0 1')
    expect(edgePawn.errors).toContain('Los peones no pueden colocarse en la primera ni en la octava fila.')
  })

  it('accepts the initial position and warns about expanded material', () => {
    expect(validateAnalysisPosition(initialFen)).toEqual({ valid: true, errors: [], warnings: [] })
    const expanded = validateAnalysisPosition('4k3/8/8/8/8/8/QQQQQQQQ/3QK3 w - - 0 1')
    expect(expanded.warnings[0]).toContain('material adicional')
  })
})
