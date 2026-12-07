export type PremoveEligibilitySnapshot = {
  variant: string
  status: string
  origin?: string
  whitePlayerId: string
  blackPlayerId: string
  expectedPly: number
  isClockPaused?: boolean
}

export type PremoveEligibilityContext = {
  userId?: string
  atLivePosition: boolean
  realtimeRevoked: boolean
}

/**
 * Premove is a two-player orthodox game capability. It is deliberately a
 * predicate instead of a client-side move permission: the server remains the
 * only authority that can accept the move when the turn arrives.
 */
export function canQueuePremove(
  game: PremoveEligibilitySnapshot,
  context: PremoveEligibilityContext,
) {
  const variant = game.variant.trim().toLowerCase().replace(/[ _-]+/g, '')
  const origin = (game.origin ?? '').trim().toLowerCase()
  const playerIsWhite = context.userId === game.whitePlayerId
  const playerIsBlack = context.userId === game.blackPlayerId
  const isOrdinaryTwoPlayerGame =
    variant === 'standard' &&
    game.whitePlayerId !== game.blackPlayerId &&
    !['bot', 'practice', 'individual', 'classroom'].includes(origin)
  const isPlayersTurn = (game.expectedPly % 2 === 0 && playerIsWhite) ||
    (game.expectedPly % 2 === 1 && playerIsBlack)

  return isOrdinaryTwoPlayerGame &&
    game.status === 'Active' &&
    !game.isClockPaused &&
    context.atLivePosition &&
    !context.realtimeRevoked &&
    (playerIsWhite || playerIsBlack) &&
    !isPlayersTurn
}
