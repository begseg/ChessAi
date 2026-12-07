import { describe, expect, it } from 'vitest'
import { acceptRealtimeEvent } from './realtimeEvent'

describe('acceptRealtimeEvent', () => {
  it('accepts a current event once and rejects its redelivery', () => {
    const seen = new Set<string>()
    const event = { eventName: 'game.updated', version: 1, eventId: 'game:1:2', occurredAtUtc: '2026-11-03T00:00:00Z', payload: { revision: 2 } }

    expect(acceptRealtimeEvent(event, 'game.updated', seen)).toEqual({ revision: 2 })
    expect(acceptRealtimeEvent(event, 'game.updated', seen)).toBeNull()
  })

  it('rejects an event with another name or an unsupported version', () => {
    const seen = new Set<string>()

    expect(acceptRealtimeEvent({ eventName: 'game.updated', version: 2, eventId: 'next', payload: {} }, 'game.updated', seen)).toBeNull()
    expect(acceptRealtimeEvent({ eventName: 'classroom.message', version: 1, eventId: 'next', payload: {} }, 'game.updated', seen)).toBeNull()
  })
})
