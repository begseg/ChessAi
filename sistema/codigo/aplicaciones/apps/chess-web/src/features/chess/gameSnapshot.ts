export type RevisionedGameSnapshot = {
  id: string
  revision: number
  expectedPly?: number
  currentFen?: string
  moves?: readonly unknown[]
}

export function acceptsGameSnapshot(current: RevisionedGameSnapshot | null, incoming: RevisionedGameSnapshot): boolean {
  if (!current) return true
  if (current.id !== incoming.id || incoming.revision < current.revision) return false
  if (incoming.revision > current.revision) return true

  // Equal revisions may arrive through HTTP and SignalR in either order. They
  // describe the same durable aggregate and therefore may refresh clocks, but
  // must never remove an already observed move or replace its FEN.
  if (
    current.expectedPly !== undefined &&
    incoming.expectedPly !== undefined &&
    incoming.expectedPly < current.expectedPly
  ) return false
  if (
    current.moves !== undefined &&
    incoming.moves !== undefined &&
    incoming.moves.length < current.moves.length
  ) return false
  if (
    current.expectedPly === incoming.expectedPly &&
    current.moves?.length === incoming.moves?.length &&
    current.currentFen &&
    incoming.currentFen &&
    current.currentFen !== incoming.currentFen
  ) return false
  return true
}
