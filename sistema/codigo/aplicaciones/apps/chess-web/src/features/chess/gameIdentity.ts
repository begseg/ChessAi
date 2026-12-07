import { Chess, type Color } from 'chess.js'

export type GameIdentitySnapshot = {
  whitePlayerId: string
  blackPlayerId: string
  initialFen: string
  currentFen: string
  expectedPly: number
  activeColor?: string
  moves: { ply: number; playerId: string; fenAfter: string }[]
}

export function participantColor(snapshot: Pick<GameIdentitySnapshot, 'whitePlayerId' | 'blackPlayerId'>, userId?: string): Color | null {
  if (!userId) return null
  if (userId === snapshot.whitePlayerId) return 'w'
  if (userId === snapshot.blackPlayerId) return 'b'
  return null
}

export function participantOrientation(snapshot: Pick<GameIdentitySnapshot, 'whitePlayerId' | 'blackPlayerId'>, userId: string | undefined, fallback: Color): Color {
  return participantColor(snapshot, userId) ?? fallback
}

function equivalentFen(left: string, right: string) {
  const leftFields = left.trim().split(/\s+/)
  const rightFields = right.trim().split(/\s+/)
  return leftFields.length >= 6 && rightFields.length >= 6 && [0, 1, 2, 3, 4, 5].every((index) => leftFields[index] === rightFields[index])
}

function normalizedActiveColor(value?: string): Color | null {
  const normalized = value?.trim().toLowerCase()
  if (!normalized) return null
  if (normalized === 'white' || normalized === 'w' || normalized === 'blancas') return 'w'
  if (normalized === 'black' || normalized === 'b' || normalized === 'negras') return 'b'
  return null
}

/**
 * Validates the identity/turn contract consumed by the live PvP board.  A
 * contradictory snapshot must never enable either participant: the server is
 * re-read instead of guessing a turn locally.
 */
export function gameIdentityIssue(snapshot: GameIdentitySnapshot): string | null {
  if (!snapshot.whitePlayerId || !snapshot.blackPlayerId || snapshot.whitePlayerId === snapshot.blackPlayerId)
    return 'Los participantes de la partida no son válidos.'
  if (!Number.isInteger(snapshot.expectedPly) || snapshot.expectedPly < 0 || snapshot.expectedPly !== snapshot.moves.length)
    return 'La cantidad de jugadas no coincide con el turno autoritativo.'

  const expectedColor: Color = snapshot.expectedPly % 2 === 0 ? 'w' : 'b'
  const projectedActiveColor = normalizedActiveColor(snapshot.activeColor)
  if (snapshot.activeColor && projectedActiveColor !== expectedColor)
    return 'El color activo no coincide con el turno autoritativo.'

  for (let index = 0; index < snapshot.moves.length; index += 1) {
    const move = snapshot.moves[index]
    const ply = index + 1
    const expectedPlayerId = ply % 2 === 1 ? snapshot.whitePlayerId : snapshot.blackPlayerId
    if (move.ply !== ply || move.playerId !== expectedPlayerId)
      return 'El orden de jugadas no coincide con los participantes.'
  }

  try {
    const initial = new Chess(snapshot.initialFen)
    const expectedFromInitial: Color = snapshot.expectedPly % 2 === 0 ? initial.turn() : initial.turn() === 'w' ? 'b' : 'w'
    const current = new Chess(snapshot.currentFen)
    if (current.turn() !== expectedFromInitial || expectedFromInitial !== expectedColor)
      return 'El turno del FEN no coincide con el participante activo.'
  } catch {
    return 'La posición autoritativa no contiene un FEN válido.'
  }

  const lastMove = snapshot.moves.at(-1)
  if (lastMove && !equivalentFen(lastMove.fenAfter, snapshot.currentFen))
    return 'La última jugada no coincide con la posición actual.'
  return null
}
