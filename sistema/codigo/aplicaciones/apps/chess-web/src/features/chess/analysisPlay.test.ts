import { describe, expect, it } from 'vitest'
import { buildAnalysisPlayUrl, createAnalysisPlaySetup, readAnalysisPlaySetup, standardAnalysisPlayFen } from './analysisPlay'

describe('analysisPlay', () => {
  it('preserves all six FEN fields and maps a custom position to Handicap', () => {
    const fen = 'r3k2r/ppp2ppp/2n5/3pp3/3pP3/2N2P2/PPPP2PP/R3K2R b KQkq e3 7 18'
    const setup = createAnalysisPlaySetup(fen, 'standard', '/estudios/analizar?ply=9')
    expect(setup).toEqual({ fen, sourceVariant: 'standard', gameVariant: 'handicap', returnTo: '/estudios/analizar?ply=9', isCustomPosition: true })
  })

  it('keeps the selected variant when the position is its normal initial board', () => {
    expect(createAnalysisPlaySetup(standardAnalysisPlayFen, 'threecheck', '/estudios')).toMatchObject({ gameVariant: 'threecheck', isCustomPosition: false })
  })

  it('round-trips the creator contract and rejects an external return destination', () => {
    const url = buildAnalysisPlayUrl('4k3/8/8/8/8/8/4P3/4K3 w - - 0 1', 'standard', 'https://evil.example')
    const setup = readAnalysisPlaySetup(new URL(url, 'https://chess.local').searchParams)
    expect(setup).toMatchObject({ fen: '4k3/8/8/8/8/8/4P3/4K3 w - - 0 1', gameVariant: 'handicap', returnTo: '/estudios/analizar' })
  })
})
