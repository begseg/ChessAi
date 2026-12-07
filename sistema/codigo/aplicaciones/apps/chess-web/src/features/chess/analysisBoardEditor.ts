import { Chess, type Color, type PieceSymbol, type Square } from 'chess.js'

export type AnalysisEditorPiece = { color: Color; type: PieceSymbol }
export type AnalysisPositionOptions = { turn: Color; castling: string }
export type AnalysisPositionValidation = { valid: boolean; errors: string[]; warnings: string[] }

const squares = Array.from({ length: 8 }, (_, rank) =>
  Array.from({ length: 8 }, (_, file) => `${String.fromCharCode(97 + file)}${rank + 1}` as Square),
).flat()
const castlingOrder = ['K', 'Q', 'k', 'q'] as const

export class AnalysisBoardEditorError extends Error {
  constructor(message: string, cause?: unknown) {
    super(message)
    this.name = 'AnalysisBoardEditorError'
    this.cause = cause
  }
}

/**
 * The visual editor deliberately accepts an incomplete draft. The draft is
 * isolated from every persisted game and is validated only when it is applied.
 */
export function createAnalysisEditorPosition(fen: string) {
  try {
    if (!fen.trim()) throw new Error('FEN vacío.')
    return new Chess(fen.trim(), { skipValidation: true })
  } catch (error) {
    throw new AnalysisBoardEditorError('No se pudo abrir la posición para editarla.', error)
  }
}

export function placeAnalysisPiece(fen: string, square: Square, piece: AnalysisEditorPiece) {
  const position = createAnalysisEditorPosition(fen)
  position.remove(square)
  if (!position.put(piece, square)) throw new AnalysisBoardEditorError('No se pudo colocar la pieza en esa casilla.')
  return position.fen()
}

export function moveAnalysisPiece(fen: string, from: Square, to: Square) {
  if (from === to) return fen
  const position = createAnalysisEditorPosition(fen)
  const piece = position.get(from)
  if (!piece) return fen
  position.remove(from)
  position.remove(to)
  if (!position.put(piece, to)) throw new AnalysisBoardEditorError('No se pudo mover la pieza a esa casilla.')
  return position.fen()
}

export function removeAnalysisPiece(fen: string, square: Square) {
  const position = createAnalysisEditorPosition(fen)
  position.remove(square)
  return position.fen()
}

export function getAnalysisPositionOptions(fen: string): AnalysisPositionOptions {
  const parts = fen.trim().split(/\s+/)
  if (parts.length < 4) throw new AnalysisBoardEditorError('El FEN debe incluir tablero, turno, enroques y captura al paso.')
  return { turn: parts[1] === 'b' ? 'b' : 'w', castling: parts[2] && parts[2] !== '-' ? parts[2] : '' }
}

export function updateAnalysisPositionOptions(fen: string, options: AnalysisPositionOptions) {
  const parts = fen.trim().split(/\s+/)
  if (parts.length < 4) throw new AnalysisBoardEditorError('El FEN debe incluir tablero, turno, enroques y captura al paso.')
  parts[1] = options.turn
  parts[2] = castlingOrder.filter(right => options.castling.includes(right)).join('') || '-'
  if (!parts[4]) parts[4] = '0'
  if (!parts[5]) parts[5] = '1'
  return parts.join(' ')
}

export function clearAnalysisPosition(fen: string) {
  const options = getAnalysisPositionOptions(fen)
  return `8/8/8/8/8/8/8/8 ${options.turn} - - 0 1`
}

export function validateAnalysisPosition(fen: string): AnalysisPositionValidation {
  let position: Chess
  try { position = createAnalysisEditorPosition(fen) }
  catch (error) { return { valid: false, errors: [error instanceof Error ? error.message : 'El FEN no es válido.'], warnings: [] } }

  const counts = new Map<string, number>()
  for (const square of squares) {
    const piece = position.get(square)
    if (piece) counts.set(`${piece.color}${piece.type}`, (counts.get(`${piece.color}${piece.type}`) ?? 0) + 1)
  }
  const errors: string[] = []
  const warnings: string[] = []
  if ((counts.get('wk') ?? 0) !== 1 || (counts.get('bk') ?? 0) !== 1) errors.push('La posición debe contener exactamente un rey blanco y un rey negro.')
  const edgePawns = [...squares.filter(square => square.endsWith('1')), ...squares.filter(square => square.endsWith('8'))]
    .some(square => position.get(square)?.type === 'p')
  if (edgePawns) errors.push('Los peones no pueden colocarse en la primera ni en la octava fila.')

  const options = getAnalysisPositionOptions(fen)
  const castlingRequirements: Record<string, [Square, Square, string]> = {
    K: ['e1', 'h1', 'El enroque blanco corto requiere rey en e1 y torre en h1.'],
    Q: ['e1', 'a1', 'El enroque blanco largo requiere rey en e1 y torre en a1.'],
    k: ['e8', 'h8', 'El enroque negro corto requiere rey en e8 y torre en h8.'],
    q: ['e8', 'a8', 'El enroque negro largo requiere rey en e8 y torre en a8.'],
  }
  for (const right of castlingOrder) {
    if (!options.castling.includes(right)) continue
    const [kingSquare, rookSquare, message] = castlingRequirements[right]
    const color: Color = right === right.toUpperCase() ? 'w' : 'b'
    if (position.get(kingSquare)?.type !== 'k' || position.get(kingSquare)?.color !== color || position.get(rookSquare)?.type !== 'r' || position.get(rookSquare)?.color !== color) errors.push(message)
  }

  const limits: Record<PieceSymbol, number> = { p: 8, n: 2, b: 2, r: 2, q: 1, k: 1 }
  for (const color of ['w', 'b'] as const) {
    const expanded = (Object.keys(limits) as PieceSymbol[]).some(type => (counts.get(`${color}${type}`) ?? 0) > limits[type])
    const total = (Object.keys(limits) as PieceSymbol[]).reduce((sum, type) => sum + (counts.get(`${color}${type}`) ?? 0), 0)
    if (expanded || total > 16) warnings.push(`${color === 'w' ? 'Blancas' : 'Negras'} tienen material adicional; la posición se tratará como configuración especial.`)
  }

  if (!errors.length) {
    try { new Chess(fen) }
    catch { errors.push('La posición no es legal: revisa reyes, turno, jaques y captura al paso.') }
  }
  return { valid: errors.length === 0, errors, warnings }
}
