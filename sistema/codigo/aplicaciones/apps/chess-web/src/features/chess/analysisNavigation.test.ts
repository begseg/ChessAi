import { describe, expect, it } from 'vitest'
import { analysisSourceLabel, buildAnalysisUrl, clampAnalysisPly, safeAnalysisReturnPath } from './analysisNavigation'

describe('analysis navigation', () => {
  it('preserves the source, selected ply and safe return route', () => {
    const url = buildAnalysisUrl({
      fen: 'initial fen',
      pgn: '1. e4 e5',
      source: 'replay',
      returnTo: '/jugar/partidas/game-1?panel=jugadas',
      ply: 2,
      orientation: 'b',
      title: 'Blancas vs. Negras',
    })
    const params = new URL(url, 'https://chessface.local').searchParams
    expect(params.get('fen')).toBe('initial fen')
    expect(params.get('pgn')).toBe('1. e4 e5')
    expect(params.get('source')).toBe('replay')
    expect(params.get('returnTo')).toBe('/jugar/partidas/game-1?panel=jugadas')
    expect(params.get('ply')).toBe('2')
    expect(params.get('orientation')).toBe('b')
  })

  it('rejects external and malformed return destinations', () => {
    expect(safeAnalysisReturnPath('https://example.com/steal')).toBe('/estudios')
    expect(safeAnalysisReturnPath('//example.com/steal')).toBe('/estudios')
    expect(safeAnalysisReturnPath('/jugar\\..\\admin')).toBe('/estudios')
    expect(safeAnalysisReturnPath('/torneos/t-1?tab=partidas')).toBe('/torneos/t-1?tab=partidas')
  })

  it('clamps the requested ply and identifies every supported source', () => {
    expect(clampAnalysisPly('8', 4)).toBe(3)
    expect(clampAnalysisPly('-1', 4)).toBe(0)
    expect(clampAnalysisPly('x', 4)).toBe(0)
    expect(analysisSourceLabel('practice')).toBe('Partida contra bot')
    expect(analysisSourceLabel('tournament')).toBe('Partida de torneo')
  })
})
