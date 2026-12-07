import { describe, expect, it } from 'vitest'
import { acceptsGameSnapshot } from './gameSnapshot'

describe('acceptsGameSnapshot', () => {
  it('accepts the first authoritative snapshot', () => {
    expect(acceptsGameSnapshot(null, { id: 'game-a', revision: 1 })).toBe(true)
  })

  it('rejects a snapshot from another game or an earlier revision', () => {
    expect(acceptsGameSnapshot({ id: 'game-a', revision: 8 }, { id: 'game-b', revision: 9 })).toBe(false)
    expect(acceptsGameSnapshot({ id: 'game-a', revision: 8 }, { id: 'game-a', revision: 7 })).toBe(false)
  })

  it('accepts the current or a newer authoritative revision', () => {
    expect(acceptsGameSnapshot({ id: 'game-a', revision: 8 }, { id: 'game-a', revision: 8 })).toBe(true)
    expect(acceptsGameSnapshot({ id: 'game-a', revision: 8 }, { id: 'game-a', revision: 9 })).toBe(true)
  })

  it('rejects an equal-revision snapshot that rolls the durable move position back', () => {
    const current = { id: 'game-a', revision: 8, expectedPly: 7, currentFen: 'fen-7', moves: Array(7).fill(null) }
    expect(acceptsGameSnapshot(current, { ...current, expectedPly: 6, currentFen: 'fen-6', moves: Array(6).fill(null) })).toBe(false)
    expect(acceptsGameSnapshot(current, { ...current, currentFen: 'different-fen' })).toBe(false)
    expect(acceptsGameSnapshot(current, { ...current, currentFen: 'fen-7' })).toBe(true)
  })
})
