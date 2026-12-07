import { apiClient } from '../../infrastructure/http/apiClient'
import { StockfishEngine } from './stockfishEngine'

export type ValidateChessMoveInput = {
  fen: string
  from: string
  to: string
  promotion?: string
  variant?: string
}

export type ValidateChessMoveResponse = {
  san: string
  fenAfter: string
  pgnAfter: string
  isGameOver: boolean
  result: string | null
  // Optional while a browser can still be connected to an API process from before this contract addition.
  terminationReason?: string | null
}

export type AnalyzeChessPositionResponse = {
  evaluator: string
  depth: number
  evaluationCentipawns: number
  mateIn?: number | null
  status?: 'analysis' | 'checkmate' | 'stalemate' | 'insufficient-material' | 'threefold-repetition' | 'draw'
  statusMessage?: string
  wdl?: { white: number; draw: number; black: number }
  progress?: { depth: number; targetDepth: number; nodes: number; nps: number }
  cacheHit?: boolean
  fallback?: boolean
  lines: Array<{ san: string; fenAfter: string; evaluationCentipawns: number; principalVariation?: string; depth?: number; mateIn?: number | null; wdl?: { white: number; draw: number; black: number }; from?: string; to?: string; promotion?: string }>
}

export type AnalyzeChessPositionOptions = {
  variant?: string
  signal?: AbortSignal
  force?: boolean
  onProgress?: (result: AnalyzeChessPositionResponse) => void
}

let analysisEngine: StockfishEngine | null = null

export async function validateChessMove(input: ValidateChessMoveInput) {
  const { data } = await apiClient.post<ValidateChessMoveResponse>('/chess/validate-move', input)
  return data
}

export async function analyzeChessPosition(fen: string, maximumLines = 3, options: AnalyzeChessPositionOptions = {}) {
  // `Views/Analysis` in legacy owns Stockfish in the browser.  Keep analysis
  // local too: no position is persisted or sent to a remote engine.
  analysisEngine ??= new StockfishEngine()
  return analysisEngine.analyze(fen, maximumLines, options.variant, options)
}

export function cancelChessAnalysis(reason = 'Análisis reemplazado.') {
  analysisEngine?.cancel(reason)
}

export function disposeChessAnalysis() {
  analysisEngine?.dispose()
  analysisEngine = null
}
