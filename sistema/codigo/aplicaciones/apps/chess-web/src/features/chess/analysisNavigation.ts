export type AnalysisSource = 'replay' | 'practice' | 'tournament' | 'study' | 'training' | 'position'

export type AnalysisNavigation = {
  fen?: string
  pgn?: string
  source: AnalysisSource
  returnTo: string
  ply?: number
  orientation?: 'w' | 'b'
  title?: string
}

const sourceLabels: Record<AnalysisSource, string> = {
  replay: 'Partida guardada',
  practice: 'Partida contra bot',
  tournament: 'Partida de torneo',
  study: 'Estudio',
  training: 'Entrenamiento',
  position: 'Posición libre',
}

export function safeAnalysisReturnPath(value: string | null | undefined, fallback = '/estudios') {
  if (!value || !value.startsWith('/') || value.startsWith('//') || value.includes('\\') || /[\u0000-\u001f]/.test(value)) return fallback
  try {
    const parsed = new URL(value, 'https://chessface.local')
    if (parsed.origin !== 'https://chessface.local') return fallback
    return `${parsed.pathname}${parsed.search}${parsed.hash}`
  } catch {
    return fallback
  }
}

export function analysisSourceLabel(value: string | null | undefined) {
  return sourceLabels[value as AnalysisSource] ?? 'Análisis'
}

export function buildAnalysisUrl({ fen, pgn, source, returnTo, ply, orientation, title }: AnalysisNavigation) {
  const params = new URLSearchParams()
  if (fen) params.set('fen', fen)
  if (pgn) params.set('pgn', pgn)
  params.set('source', source)
  params.set('returnTo', safeAnalysisReturnPath(returnTo))
  if (Number.isInteger(ply) && Number(ply) >= 0) params.set('ply', String(ply))
  if (orientation) params.set('orientation', orientation)
  if (title?.trim()) params.set('title', title.trim().slice(0, 120))
  return `/estudios/analizar?${params.toString()}`
}

export function clampAnalysisPly(value: string | null | undefined, snapshotCount: number) {
  const parsed = Number(value)
  if (!Number.isInteger(parsed) || parsed < 0 || snapshotCount <= 1) return 0
  return Math.min(parsed, snapshotCount - 1)
}
