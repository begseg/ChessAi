import { Chess, type Color, type PieceSymbol, type Square } from 'chess.js'

export type ClassroomEditorPiece = { color: Color; type: PieceSymbol }
export type ClassroomEditorCastling = {
  whiteKing: boolean
  whiteQueen: boolean
  blackKing: boolean
  blackQueen: boolean
}
export type ClassroomEditorConfig = { turn: Color; castling: ClassroomEditorCastling }

export const standardClassroomFen = new Chess().fen()

export function createClassroomEditorPosition(fen: string): Chess {
  return new Chess(fen, { skipValidation: true })
}

export function readClassroomEditorConfig(fen: string): ClassroomEditorConfig {
  const parts = fen.trim().split(/\s+/)
  const rights = parts[2] ?? '-'
  return {
    turn: parts[1] === 'b' ? 'b' : 'w',
    castling: {
      whiteKing: rights.includes('K'),
      whiteQueen: rights.includes('Q'),
      blackKing: rights.includes('k'),
      blackQueen: rights.includes('q'),
    },
  }
}

function clone(position: Chess): Chess {
  return createClassroomEditorPosition(buildClassroomEditorFen(position, readClassroomEditorConfig(position.fen())))
}

export function applyClassroomEditorSquare(position: Chess, square: Square, piece: ClassroomEditorPiece | null, deleteMode: boolean): { position: Chess; error?: string } {
  const next = clone(position)
  if (deleteMode) {
    next.remove(square)
    return { position: next }
  }
  if (!piece) return { position: next }
  if (piece.type === 'k') {
    const existing = findKing(next, piece.color)
    if (existing && existing !== square) {
      return { position, error: `Ya existe un rey ${piece.color === 'w' ? 'blanco' : 'negro'}. No puedes crear más reyes de ese color.` }
    }
  }
  next.remove(square)
  next.put(piece, square)
  return { position: next }
}

export function clearClassroomEditorPosition(config: ClassroomEditorConfig): Chess {
  return createClassroomEditorPosition(`8/8/8/8/8/8/8/8 ${config.turn} - - 0 1`)
}

export function restoreClassroomEditorPosition(): { position: Chess; config: ClassroomEditorConfig } {
  return { position: createClassroomEditorPosition(standardClassroomFen), config: readClassroomEditorConfig(standardClassroomFen) }
}

export function validateClassroomEditorKings(position: Chess): string | null {
  const white = countKings(position, 'w')
  const black = countKings(position, 'b')
  if (white !== 1 && black !== 1) return 'No se puede iniciar la partida. Debe existir exactamente 1 rey blanco y 1 rey negro.'
  if (white !== 1) return 'No se puede iniciar la partida. Debe existir exactamente 1 rey blanco.'
  if (black !== 1) return 'No se puede iniciar la partida. Debe existir exactamente 1 rey negro.'
  return null
}

export function buildClassroomEditorFen(position: Chess, config: ClassroomEditorConfig): string {
  const placement = position.board().map((row) => {
    let empty = 0
    let result = ''
    for (const piece of row) {
      if (!piece) { empty += 1; continue }
      if (empty) { result += String(empty); empty = 0 }
      const symbol = piece.type
      result += piece.color === 'w' ? symbol.toUpperCase() : symbol
    }
    return result + (empty ? String(empty) : '')
  }).join('/')
  const rights: string[] = []
  if (config.castling.whiteKing && isPiece(position, 'e1', 'w', 'k') && isPiece(position, 'h1', 'w', 'r')) rights.push('K')
  if (config.castling.whiteQueen && isPiece(position, 'e1', 'w', 'k') && isPiece(position, 'a1', 'w', 'r')) rights.push('Q')
  if (config.castling.blackKing && isPiece(position, 'e8', 'b', 'k') && isPiece(position, 'h8', 'b', 'r')) rights.push('k')
  if (config.castling.blackQueen && isPiece(position, 'e8', 'b', 'k') && isPiece(position, 'a8', 'b', 'r')) rights.push('q')
  return `${placement} ${config.turn} ${rights.join('') || '-'} - 0 1`
}

function isPiece(position: Chess, square: Square, color: Color, type: PieceSymbol) {
  const piece = position.get(square)
  return piece?.color === color && piece.type === type
}

function findKing(position: Chess, color: Color): Square | null {
  for (const row of position.board()) for (const piece of row) if (piece?.type === 'k' && piece.color === color) return piece.square
  return null
}

function countKings(position: Chess, color: Color): number {
  return position.board().flat().filter((piece) => piece?.type === 'k' && piece.color === color).length
}
