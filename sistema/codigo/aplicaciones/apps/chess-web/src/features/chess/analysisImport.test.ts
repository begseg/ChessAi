import { describe, expect, it } from 'vitest'
import { AnalysisImportError, analysisVariantFromHeader, importAnalysisFen, importAnalysisPgn, parseAnalysisPgnHeaders, stripAnalysisPgnVariations } from './analysisImport'

const standardFen = 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1'

describe('analysisImport', () => {
  it('validates and canonicalizes FEN while preserving its state fields', () => {
    expect(importAnalysisFen(' 4k3/8/8/8/8/8/4P3/4K3 b - - 7 18 ')).toBe('4k3/8/8/8/8/8/4P3/4K3 b - - 7 18')
    expect(() => importAnalysisFen('8/8/8/8/8/8/8/8 w - - 0 1')).toThrow(/rey blanco y un rey negro/)
  })

  it('parses escaped headers and maps supported variants', () => {
    expect(parseAnalysisPgnHeaders('[Event "Club \\"Central\\""]\n[Variant "Chess960"]')).toEqual({ Event: 'Club "Central"', Variant: 'Chess960' })
    expect(analysisVariantFromHeader('Fischer Random')).toBe('chess960')
    expect(analysisVariantFromHeader('3-check')).toBe('threecheck')
  })

  it('keeps the main line while accepting comments, NAG and nested variations', () => {
    const source = '[Event "Análisis"]\n\n1. e4 {principal} (1. d4 d5 (1... Nf6)) e5 $1 2. Nf3 *'
    const imported = importAnalysisPgn(source, standardFen)
    expect(imported.snapshots).toHaveLength(4)
    expect(imported.snapshots.at(-1)?.san).toBe('Nf3')
    expect(imported.source).toBe(source)
    expect(imported.hasComments).toBe(true)
    expect(imported.hasVariations).toBe(true)
    expect(stripAnalysisPgnVariations(source)).not.toContain('d4')
  })

  it('honors FEN even when SetUp is omitted', () => {
    const fen = '4k3/8/8/8/8/8/4P3/4K3 w - - 0 1'
    const imported = importAnalysisPgn(`[FEN "${fen}"]\n[Variant "Handicap"]\n\n1. e4 *`, standardFen)
    expect(imported.initialFen).toBe(fen)
    expect(imported.variant).toBe('handicap')
    expect(imported.snapshots).toHaveLength(2)
  })

  it('rejects malformed branches and Crazyhouse movetext without partial import', () => {
    expect(() => stripAnalysisPgnVariations('1. e4 (1. d4')).toThrow(AnalysisImportError)
    expect(() => importAnalysisPgn('[Variant "Crazyhouse"]\n\n1. e4 *', standardFen)).toThrow(/Crazyhouse/)
  })
})
