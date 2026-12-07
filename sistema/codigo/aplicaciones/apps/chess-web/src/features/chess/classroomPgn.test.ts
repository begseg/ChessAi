import { describe, expect, it } from 'vitest'
import { Chess } from 'chess.js'
import { appendClassroomPgnVariation, classroomPgnFilename, deleteClassroomPgnVariation, exportClassroomPgn, findClassroomPgnNode, navigateClassroomPgnNode, parseClassroomPgn, promoteClassroomPgnVariation } from './classroomPgn'

describe('parseClassroomPgn', () => {
  it('reconstructs headers, the complete mainline and nested RAV variations', () => {
    const parsed = parseClassroomPgn(`[Event "Classroom"]
[SetUp "1"]
[FEN "4k3/8/8/8/8/8/4P3/4K3 w - - 0 1"]

1. e4 (1. e3 Kf7 (1... Kd7)) Kf7 2. Kf2 *`)

    expect(parsed.initialFen).toBe('4k3/8/8/8/8/8/4P3/4K3 w - - 0 1')
    expect(parsed.mainlineMoves).toEqual(['e4', 'Kf7', 'Kf2'])
    expect(parsed.mainlineFens).toHaveLength(4)
    expect(parsed.variationCount).toBe(2)
    expect(parsed.finalFen).toBe(parsed.mainlineFens.at(-1))
  })

  it('rejects an illegal variation instead of silently importing only the mainline', () => {
    expect(() => parseClassroomPgn('1. e4 (1. e5) e5 *')).toThrow()
  })

  it('exports the exact legacy headers, setup FEN and complete variation tree and can import it again', () => {
    const source = `[Site "ignored by legacy export"]
[SetUp "1"]
[FEN "4k3/8/8/8/8/8/4P3/4K3 w - - 0 1"]

1. e4 $1 (1. e3 Kf7 (1... Kd7)) Kf7 2. Kf2 1/2-1/2`

    const exported = exportClassroomPgn(source)
    expect(exported).toBe(`[Event "Classroom"]
[Result "*"]
[SetUp "1"]
[FEN "4k3/8/8/8/8/8/4P3/4K3 w - - 0 1"]

1. e4 (1. e3 Kf7 (1... Kd7)) Kf7 2. Kf2 *`)

    const before = parseClassroomPgn(source)
    const after = parseClassroomPgn(exported)
    expect(after.initialFen).toBe(before.initialFen)
    expect(after.finalFen).toBe(before.finalFen)
    expect(after.mainlineMoves).toEqual(before.mainlineMoves)
    expect(after.variationCount).toBe(before.variationCount)
  })

  it('uses the timestamped filename from legacy', () => {
    expect(classroomPgnFilename(new Date(2026, 10, 21, 7, 8, 9))).toBe('classroom_pgn_20261121_070809.pgn')
  })

  it('builds stable node paths and preserves the selected branch position', () => {
    const parsed = parseClassroomPgn('1. e4 (1. d4 d5) e5 *')
    expect(parsed.selectedPath).toBe('0/0')
    expect(findClassroomPgnNode(parsed.tree, '1')?.san).toBe('d4')
    expect(findClassroomPgnNode(parsed.tree, '1/0')?.san).toBe('d5')
  })

  it('adds, promotes and deletes legacy PGN branches without losing continuations', () => {
    const source = '1. e4 e5 *'
    const board = new Chess()
    board.move('d4')
    const added = appendClassroomPgnVariation(source, 'root', 'd4', board.fen())
    expect(parseClassroomPgn(added.pgn).variationCount).toBe(1)
    expect(findClassroomPgnNode(parseClassroomPgn(added.pgn).tree, added.selectedPath)?.san).toBe('d4')

    const promoted = promoteClassroomPgnVariation(added.pgn, added.selectedPath)
    expect(parseClassroomPgn(promoted.pgn).mainlineMoves[0]).toBe('d4')

    const alternative = parseClassroomPgn(promoted.pgn).tree.children[1]
    const deleted = deleteClassroomPgnVariation(promoted.pgn, alternative.path)
    expect(parseClassroomPgn(deleted.pgn).variationCount).toBe(0)
    expect(parseClassroomPgn(deleted.pgn).mainlineMoves[0]).toBe('d4')
  })

  it('navigates the selected PGN line with the exact legacy arrow semantics', () => {
    const tree = parseClassroomPgn('1. e4 (1. d4 d5) e5 2. Nf3 *').tree

    expect(navigateClassroomPgnNode(tree, '0/0', 'first').path).toBe('root')
    expect(navigateClassroomPgnNode(tree, '0/0', 'previous').path).toBe('0')
    expect(navigateClassroomPgnNode(tree, '0', 'next').path).toBe('0/0')
    expect(navigateClassroomPgnNode(tree, 'root', 'last').path).toBe('0/0/0')
    expect(navigateClassroomPgnNode(tree, '1', 'last').path).toBe('1/0')
    expect(navigateClassroomPgnNode(tree, '1/0', 'next').path).toBe('1/0')
  })
})
