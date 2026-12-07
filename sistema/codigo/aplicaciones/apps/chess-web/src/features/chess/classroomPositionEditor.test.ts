import { describe, expect, it } from 'vitest'
import { applyClassroomEditorSquare, buildClassroomEditorFen, clearClassroomEditorPosition, createClassroomEditorPosition, readClassroomEditorConfig, restoreClassroomEditorPosition, validateClassroomEditorKings } from './classroomPositionEditor'

describe('classroomPositionEditor', () => {
  it('places, overwrites and deletes pieces while preserving the single-king legacy rule', () => {
    let position = createClassroomEditorPosition('4k3/8/8/8/8/8/8/4K3 w - - 0 1')
    position = applyClassroomEditorSquare(position, 'a4', { color: 'w', type: 'q' }, false).position
    expect(position.get('a4')).toMatchObject({ color: 'w', type: 'q' })
    position = applyClassroomEditorSquare(position, 'a4', { color: 'b', type: 'r' }, false).position
    expect(position.get('a4')).toMatchObject({ color: 'b', type: 'r' })
    position = applyClassroomEditorSquare(position, 'a4', null, true).position
    expect(position.get('a4')).toBeUndefined()

    const duplicate = applyClassroomEditorSquare(position, 'a4', { color: 'w', type: 'k' }, false)
    expect(duplicate.error).toBe('Ya existe un rey blanco. No puedes crear más reyes de ese color.')
    expect(duplicate.position.get('a4')).toBeUndefined()
  })

  it('clears and restores the board with the exact standard reset', () => {
    const config = readClassroomEditorConfig('4k3/8/8/8/8/8/8/4K3 b - - 0 1')
    expect(clearClassroomEditorPosition(config).board().flat().filter(Boolean)).toHaveLength(0)
    const restored = restoreClassroomEditorPosition()
    expect(restored.position.fen()).toBe('rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1')
    expect(restored.config.castling).toEqual({ whiteKing: true, whiteQueen: true, blackKing: true, blackQueen: true })
  })

  it('publishes turn and only physically possible castling rights', () => {
    const position = createClassroomEditorPosition('r3k2r/8/8/8/8/8/8/4K2R w - - 0 1')
    const fen = buildClassroomEditorFen(position, { turn: 'b', castling: { whiteKing: true, whiteQueen: true, blackKing: true, blackQueen: true } })
    expect(fen).toBe('r3k2r/8/8/8/8/8/8/4K2R b Kkq - 0 1')
  })

  it('uses the three exact legacy king validation messages', () => {
    expect(validateClassroomEditorKings(createClassroomEditorPosition('8/8/8/8/8/8/8/8 w - - 0 1'))).toContain('1 rey blanco y 1 rey negro')
    expect(validateClassroomEditorKings(createClassroomEditorPosition('4k3/8/8/8/8/8/8/8 w - - 0 1'))).toContain('1 rey blanco.')
    expect(validateClassroomEditorKings(createClassroomEditorPosition('8/8/8/8/8/8/8/4K3 w - - 0 1'))).toContain('1 rey negro.')
  })
})
