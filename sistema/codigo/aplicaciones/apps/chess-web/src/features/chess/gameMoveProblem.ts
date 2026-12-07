import axios from 'axios'

export type GameMoveProblemKind =
  | 'turn'
  | 'synchronization'
  | 'illegal'
  | 'paused'
  | 'closed'
  | 'identity'
  | 'session'
  | 'connection'
  | 'unknown'

export type GameMoveProblem = {
  kind: GameMoveProblemKind
  title: string
  message: string
}

const problems: Record<GameMoveProblemKind, GameMoveProblem> = {
  turn: { kind: 'turn', title: 'El turno cambió', message: 'La jugada no se envió porque ahora le corresponde mover a tu rival.' },
  synchronization: { kind: 'synchronization', title: 'La partida avanzó', message: 'La posición cambió antes de confirmar tu jugada.' },
  illegal: { kind: 'illegal', title: 'Jugada no válida', message: 'Esa pieza no puede moverse a la casilla seleccionada en la posición actual.' },
  paused: { kind: 'paused', title: 'Reloj pausado', message: 'La partida está pausada por arbitraje y no admite movimientos.' },
  closed: { kind: 'closed', title: 'La partida ya terminó', message: 'No se pueden registrar más jugadas en esta partida.' },
  identity: { kind: 'identity', title: 'No puedes mover en esta partida', message: 'Tu cuenta no corresponde a uno de los participantes autorizados.' },
  session: { kind: 'session', title: 'Sesión vencida', message: 'Vuelve a iniciar sesión para continuar la partida.' },
  connection: { kind: 'connection', title: 'Sin conexión con la partida', message: 'No se pudo enviar la jugada. Revisa tu conexión y vuelve a intentarlo.' },
  unknown: { kind: 'unknown', title: 'No se pudo aplicar la jugada', message: 'Actualiza el tablero e inténtalo nuevamente.' },
}

function responseCode(error: unknown): { code?: string; status?: number } {
  if (!axios.isAxiosError(error)) return {}
  const payload = error.response?.data
  const code = payload && typeof payload === 'object' && 'code' in payload && typeof payload.code === 'string'
    ? payload.code
    : undefined
  return { code, status: error.response?.status }
}

/** Converts the authoritative API rejection into the same actionable states
 * exposed by legacy instead of collapsing turn, session and transport faults
 * into one generic dialog. */
export function gameMoveProblemFrom(error: unknown): GameMoveProblem {
  if (axios.isAxiosError(error) && !error.response) return problems.connection
  const { code, status } = responseCode(error)
  if (status === 401 || code === 'identity.invalid_session') return problems.session
  if (status === 403 || code === 'game.not_participant') return problems.identity
  if (code === 'game.wrong_turn') return problems.turn
  if (code === 'game.ply_conflict' || code === 'game.concurrent_update' || code === 'game.command_conflict') return problems.synchronization
  if (code === 'chess.illegal_move') return problems.illegal
  if (code === 'game.clock_paused') return problems.paused
  if (code === 'game.not_active') return problems.closed
  if (status === 409) return problems.synchronization
  return problems.unknown
}
