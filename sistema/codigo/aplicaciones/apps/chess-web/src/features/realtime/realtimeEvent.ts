export type RealtimeEventEnvelope<T> = {
  eventName: string
  version: number
  eventId: string
  occurredAtUtc: string
  payload: T
}

export function acceptRealtimeEvent<T>(value: unknown, expectedName: string, seen: Set<string>): T | null {
  if (!value || typeof value !== 'object') return null
  const event = value as Partial<RealtimeEventEnvelope<T>>
  if (event.eventName !== expectedName || event.version !== 1 || typeof event.eventId !== 'string' || !event.eventId || event.payload === undefined) return null
  if (seen.has(event.eventId)) return null
  seen.add(event.eventId)
  if (seen.size > 500) seen.delete(seen.values().next().value as string)
  return event.payload
}
