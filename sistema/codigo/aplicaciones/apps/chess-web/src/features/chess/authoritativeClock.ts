export type AuthoritativeClockSnapshot = {
  status: string
  clockStartedAtUtc?: string
  isClockPaused?: boolean
  expectedPly: number
  whiteTimeMs: number
  blackTimeMs: number
}

/**
 * The server remains authoritative: this only interpolates the side currently
 * to move between persisted snapshots and never adds time on the client.
 */
export function displayClockMs(snapshot: AuthoritativeClockSnapshot, color: 'white' | 'black', nowMs: number): number {
  const stored = color === 'white' ? snapshot.whiteTimeMs : snapshot.blackTimeMs
  if (snapshot.status !== 'Active' || snapshot.isClockPaused || !snapshot.clockStartedAtUtc) return Math.max(0, stored)
  const parsedStart = Date.parse(snapshot.clockStartedAtUtc)
  if (Number.isNaN(parsedStart)) return Math.max(0, stored)
  const whiteToMove = snapshot.expectedPly % 2 === 0
  if ((color === 'white') !== whiteToMove) return Math.max(0, stored)
  return Math.max(0, stored - Math.max(0, nowMs - parsedStart))
}
