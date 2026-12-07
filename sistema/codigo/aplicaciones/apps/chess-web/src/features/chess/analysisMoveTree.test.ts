import { describe, expect, it } from 'vitest'
import { addAnalysisMove, analysisMoveMainline, analysisMoveSnapshots, canPromoteAnalysisVariation, deleteAnalysisVariation, findAnalysisMoveNode, flattenAnalysisMoveTree, isAnalysisMoveNode, lastAnalysisMoveInLine, parseAnalysisMoveTree, promoteAnalysisVariation, serializeAnalysisMoveTree, siblingAnalysisMove } from './analysisMoveTree'

const initial = 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1'

describe('analysisMoveTree', () => {
  it('builds the principal line and nested alternatives with their own positions', () => {
    const tree = parseAnalysisMoveTree('1. e4 $1 {principal} e5 (1... c5 2. Nf3 (2. Bc4)) 2. Nf3 *', initial)
    const main = analysisMoveMainline(tree)
    expect(main.map(node => node.san)).toEqual(['e4', 'e5', 'Nf3'])
    expect(main[0].comment).toBe('principal')
    expect(main[0].nags).toEqual(['$1'])
    expect(main[0].children.map(node => node.san)).toEqual(['e5', 'c5'])
    expect(main[0].children[1].children.map(node => node.san)).toEqual(['Nf3', 'Bc4'])
    expect(new Set(tree.nodes.map(node => node.fen)).size).toBe(tree.nodes.length)
  })

  it('creates the mainline snapshots without flattening variations into it', () => {
    const tree = parseAnalysisMoveTree('1. e4 (1. d4 d5) e5 2. Nf3 *', initial)
    expect(analysisMoveSnapshots(tree).map(item => item.label)).toEqual(['Posición inicial', '1. e4', '1… e5', '2. Nf3'])
    expect(flattenAnalysisMoveTree(tree)).toHaveLength(6)
  })

  it('navigates parents, siblings and the final node of the active line', () => {
    const tree = parseAnalysisMoveTree('1. e4 (1. d4 d5) e5 2. Nf3 *', initial)
    const e4 = tree.root.children[0]
    const d4 = siblingAnalysisMove(e4, 1)
    expect(isAnalysisMoveNode(d4) && d4.san).toBe('d4')
    expect(siblingAnalysisMove(d4, -1)).toBe(e4)
    const last = lastAnalysisMoveInLine(d4)
    expect(isAnalysisMoveNode(last) && last.san).toBe('d5')
    expect(findAnalysisMoveNode(tree, e4.id)).toBe(e4)
    expect(findAnalysisMoveNode(tree, 'missing')).toBe(tree.root)
  })

  it('rejects malformed branches and illegal moves instead of losing nodes', () => {
    expect(() => parseAnalysisMoveTree('1. e4 (1. d4', initial)).toThrow(/sin cerrar/i)
    expect(() => parseAnalysisMoveTree('1. e5', initial)).toThrow(/no es válida/i)
  })

  it('creates a local branch from the visible ply and reuses an existing position', () => {
    const original = parseAnalysisMoveTree('1. e4 e5 2. Nf3 *', initial)
    const e4 = original.root.children[0]
    const branch = addAnalysisMove(original, e4.id, 'c7', 'c5')
    expect(original.root.children[0].children.map(node => node.san)).toEqual(['e5'])
    expect(findAnalysisMoveNode(branch.tree, e4.id).children.map(node => node.san)).toEqual(['e5', 'c5'])
    expect(branch.changed).toBe(true)
    const existing = addAnalysisMove(branch.tree, e4.id, 'c7', 'c5')
    expect(existing.changed).toBe(false)
    expect(findAnalysisMoveNode(existing.tree, e4.id).children).toHaveLength(2)
  })

  it('promotes a variation through every ancestor and serializes the new principal line', () => {
    const tree = parseAnalysisMoveTree('1. e4 (1. d4 d5 (1... Nf6)) e5 *', initial)
    const d4 = tree.root.children[1]
    const nf6 = d4.children[1]
    expect(canPromoteAnalysisVariation(nf6)).toBe(true)
    const promoted = promoteAnalysisVariation(tree, nf6.id)
    expect(promoted.tree.root.children[0].san).toBe('d4')
    expect(promoted.tree.root.children[0].children[0].san).toBe('Nf6')
    const pgn = serializeAnalysisMoveTree(promoted.tree, '[Event "Prueba"]\n\n1. e4 e5 *')
    expect(pgn).toContain('[Event "Prueba"]')
    expect(pgn).toMatch(/1\. d4 \(1\. e4 e5\) Nf6/)
    expect(pgn).toContain('(1. e4 e5)')
  })

  it('deletes a complete subtree and returns selection to its parent without mutating the input', () => {
    const tree = parseAnalysisMoveTree('1. e4 (1. d4 d5 2. c4) e5 *', initial)
    const d4 = tree.root.children[1]
    const removedIds = [d4.id, d4.children[0].id, d4.children[0].children[0].id]
    const result = deleteAnalysisVariation(tree, d4.id)
    expect(result.selectedId).toBe('root')
    expect(result.tree.nodes.some(node => removedIds.includes(node.id))).toBe(false)
    expect(result.tree.root.children.map(node => node.san)).toEqual(['e4'])
    expect(tree.root.children.map(node => node.san)).toEqual(['e4', 'd4'])
  })
})
