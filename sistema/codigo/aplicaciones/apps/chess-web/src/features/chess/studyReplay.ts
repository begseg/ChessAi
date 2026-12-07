import { createChessPosition } from './chessNotation'

export type ReplaySnapshot = { fen: string; ply: number; label: string; san?: string }

/** Reconstructs a read-only timeline locally. It never writes a study or game. */
export function createReplaySnapshots(initialFen: string, pgn: string): ReplaySnapshot[] {
  try {
    const source = createChessPosition(initialFen)
    if (!pgn.trim() || pgn.trim() === '*') return [{ fen: source.fen(), ply: 0, label: 'Posición inicial' }]
    source.loadPgn(pgn)
    const moves = source.history()
    const replay = createChessPosition(initialFen)
    const snapshots: ReplaySnapshot[] = [{ fen: replay.fen(), ply: 0, label: 'Posición inicial' }]
    for (const [index, san] of moves.entries()) {
      replay.move(san)
      snapshots.push({ fen: replay.fen(), ply: index + 1, label: `${Math.floor(index / 2) + 1}${index % 2 === 0 ? '.' : '…'} ${san}`, san })
    }
    return snapshots
  } catch {
    try {
      const initial = createChessPosition(initialFen)
      return [{ fen: initial.fen(), ply: 0, label: 'Posición inicial' }]
    } catch {
      return []
    }
  }
}

export function readPgnHeader(pgn: string, name: string, fallback: string) {
  const escaped = name.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')
  const found = pgn.match(new RegExp(`\\[${escaped}\\s+"([^"\\r\\n]+)"\\]`, 'i'))
  return found?.[1]?.trim() || fallback
}

export function downloadChessText(filename: string, content: string, type: string) {
  const url = URL.createObjectURL(new Blob([content], { type }))
  const link = document.createElement('a')
  link.href = url
  link.download = filename
  document.body.appendChild(link)
  link.click()
  link.remove()
  URL.revokeObjectURL(url)
}
