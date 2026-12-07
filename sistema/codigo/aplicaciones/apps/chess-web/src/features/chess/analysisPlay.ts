import { createChessPosition } from './chessNotation'
import type { AnalysisVariant } from './analysisImport'

export const standardAnalysisPlayFen = 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1'

export type AnalysisPlaySetup = {
  fen: string
  sourceVariant: AnalysisVariant
  gameVariant: AnalysisVariant
  returnTo: string
  isCustomPosition: boolean
}

function safeInternalPath(value: string | null | undefined, fallback: string) {
  if (!value?.startsWith('/') || value.startsWith('//') || value.includes('\\')) return fallback
  try {
    const parsed = new URL(value, 'https://chess.local')
    return parsed.origin === 'https://chess.local' ? `${parsed.pathname}${parsed.search}${parsed.hash}` : fallback
  } catch { return fallback }
}

export function createAnalysisPlaySetup(fen: string, sourceVariant: AnalysisVariant, returnTo: string): AnalysisPlaySetup {
  const normalizedFen = fen.trim().split(/\s+/).join(' ')
  createChessPosition(normalizedFen)
  const isCustomPosition = normalizedFen !== standardAnalysisPlayFen
  return {
    fen: normalizedFen,
    sourceVariant,
    gameVariant: isCustomPosition ? 'handicap' : sourceVariant,
    returnTo: safeInternalPath(returnTo, '/estudios/analizar'),
    isCustomPosition,
  }
}

export function buildAnalysisPlayUrl(fen: string, sourceVariant: AnalysisVariant, returnTo: string) {
  const setup = createAnalysisPlaySetup(fen, sourceVariant, returnTo)
  const params = new URLSearchParams({
    origen: 'analisis',
    fen: setup.fen,
    variante: setup.gameVariant,
    varianteOrigen: setup.sourceVariant,
    volverA: setup.returnTo,
  })
  return `/jugar/batalla?${params.toString()}`
}

export function readAnalysisPlaySetup(params: URLSearchParams): AnalysisPlaySetup | null {
  if (params.get('origen') !== 'analisis') return null
  const fen = params.get('fen')
  if (!fen) return null
  const source = params.get('varianteOrigen')
  const allowed = new Set<AnalysisVariant>(['standard', 'chess960', 'crazyhouse', 'threecheck', 'handicap'])
  const sourceVariant = allowed.has(source as AnalysisVariant) ? source as AnalysisVariant : 'standard'
  try {
    const setup = createAnalysisPlaySetup(fen, sourceVariant, safeInternalPath(params.get('volverA'), '/estudios/analizar'))
    const requestedVariant = params.get('variante')
    return { ...setup, gameVariant: setup.isCustomPosition ? 'handicap' : allowed.has(requestedVariant as AnalysisVariant) ? requestedVariant as AnalysisVariant : setup.gameVariant }
  } catch { return null }
}
