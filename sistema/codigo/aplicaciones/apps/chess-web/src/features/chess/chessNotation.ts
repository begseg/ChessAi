import { Chess, type Move, type PieceSymbol, type Square } from 'chess.js'

export type ChessMoveInput = {
  from: string
  to: string
  promotion?: string
}

export type AppliedChessMove = {
  fen: string
  pgn: string
  san: string
  uci: string
}

export class ChessNotationError extends Error {
  constructor(message: string, cause?: unknown) {
    super(message)
    this.name = 'ChessNotationError'
    this.cause = cause
  }
}

/** Creates a validated client position. Server-side authority remains IChessRulesEngine. */
export function createChessPosition(fen?: string) {
  try {
    return new Chess(fen)
  } catch (error) {
    throw new ChessNotationError('FEN inválido.', error)
  }
}

/** Official Scharnagl ordering, kept equivalent to the local server generator. */
export function createChess960InitialFen(index: number) {
  if (!Number.isInteger(index) || index < 0 || index > 959) throw new ChessNotationError('El índice Chess960 debe estar entre 0 y 959.')
  const files = Array<string>(8).fill('')
  const available = () => files.flatMap((piece, file) => piece ? [] : [file])
  files[[0, 2, 4, 6][index % 4]] = 'B'; index = Math.floor(index / 4)
  files[[1, 3, 5, 7][index % 4]] = 'B'; index = Math.floor(index / 4)
  files[available()[index % 6]] = 'Q'; index = Math.floor(index / 6)
  const pair = [[0, 1], [0, 2], [0, 3], [0, 4], [1, 2], [1, 3], [1, 4], [2, 3], [2, 4], [3, 4]][index % 10]
  const knightSlots = available()
  files[knightSlots[pair[0]]] = 'N'
  files[knightSlots[pair[1]]] = 'N'
  const finalSlots = available()
  files[finalSlots[0]] = 'R'; files[finalSlots[1]] = 'K'; files[finalSlots[2]] = 'R'
  const white = files.join('')
  return `${white.toLowerCase()}/pppppppp/8/8/8/8/PPPPPPPP/${white} w KQkq - 0 1`
}

/**
 * Legacy lessons may use a partial teaching position (for example, a rook,
 * pawns and target pieces without both kings). It is safe to render such a
 * position read-only, but it must never be promoted to a competitive game.
 */
export function createLegacyLessonPosition(fen: string) {
  try {
    if (!fen?.trim()) throw new Error('FEN vacío.')
    return new Chess(fen.trim(), { skipValidation: true })
  } catch (error) {
    throw new ChessNotationError('FEN de lección inválido.', error)
  }
}

export function isValidFen(fen: string) {
  try {
    createChessPosition(fen)
    return true
  } catch {
    return false
  }
}

/** Applies a locally previewed move and returns canonical FEN, PGN, SAN and UCI. */
export function applyChessMove(fen: string, input: ChessMoveInput): AppliedChessMove {
  const position = createChessPosition(fen)
  try {
    const move = position.move({
      from: input.from as Square,
      to: input.to as Square,
      promotion: input.promotion as PieceSymbol | undefined,
    })
    return moveResult(position, move)
  } catch (error) {
    throw new ChessNotationError('Jugada inválida para la posición indicada.', error)
  }
}

export function normalizePgn(pgn: string, initialFen?: string) {
  const position = createChessPosition(initialFen)
  try {
    position.loadPgn(pgn)
    return { fen: position.fen(), pgn: position.pgn(), moves: position.history() }
  } catch (error) {
    throw new ChessNotationError('PGN inválido para la posición indicada.', error)
  }
}

function moveResult(position: Chess, move: Move): AppliedChessMove {
  return {
    fen: position.fen(),
    pgn: position.pgn(),
    san: move.san,
    uci: `${move.from}${move.to}${move.promotion ?? ''}`,
  }
}
