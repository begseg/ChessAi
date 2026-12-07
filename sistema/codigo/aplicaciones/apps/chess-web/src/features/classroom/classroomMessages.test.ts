import { afterEach, describe, expect, it, vi } from 'vitest'
import { mergeClassroomMessages, prepareClassroomMessageCommand, startClassroomMessageReconciliation } from './classroomMessages'

afterEach(() => vi.useRealTimers())

describe('mergeClassroomMessages', () => {
  it('deduplicates messages and keeps a stable chronological order when a realtime event arrives late', () => {
    const merged = mergeClassroomMessages(
      [{ id: 'later', sentAtUtc: '2026-11-03T15:00:02.000Z', body: 'segundo' }],
      [
        { id: 'first', sentAtUtc: '2026-11-03T15:00:01.000Z', body: 'primero' },
        { id: 'later', sentAtUtc: '2026-11-03T15:00:02.000Z', body: 'segundo corregido' },
      ],
    )

    expect(merged.map((message) => message.id)).toEqual(['first', 'later'])
    expect(merged[1].body).toBe('segundo corregido')
  })

  it('uses the message identifier as a deterministic tie breaker', () => {
    const merged = mergeClassroomMessages(
      [{ id: 'b', sentAtUtc: '2026-11-03T15:00:00.000Z' }],
      [{ id: 'a', sentAtUtc: '2026-11-03T15:00:00.000Z' }],
    )

    expect(merged.map((message) => message.id)).toEqual(['a', 'b'])
  })

  it('preserves chronological order when an HTTP send response races a realtime event', () => {
    const liveFirst = { id: 'live-first', sentAtUtc: '2026-11-03T15:00:01.000Z', body: 'evento vivo' }
    const httpResponse = { id: 'http-later', sentAtUtc: '2026-11-03T15:00:02.000Z', body: 'respuesta HTTP' }

    expect(mergeClassroomMessages([httpResponse], [liveFirst]).map((message) => message.id)).toEqual(['live-first', 'http-later'])
  })

  it('reuses a command identifier only while retrying the same message', () => {
    const ids = ['command-1', 'command-2']
    const createId = () => ids.shift() ?? 'unexpected'
    const first = prepareClassroomMessageCommand(undefined, 'hola', createId)
    const retry = prepareClassroomMessageCommand(first, 'hola', createId)
    const edited = prepareClassroomMessageCommand(first, 'hola de nuevo', createId)

    expect(retry).toBe(first)
    expect(first.commandId).toBe('command-1')
    expect(edited.commandId).toBe('command-2')
  })

  it('reconciles immediately and every five seconds without overlapping reads', async () => {
    vi.useFakeTimers()
    let releaseFirst: (() => void) | undefined
    const recover = vi.fn()
      .mockImplementationOnce(() => new Promise<void>((resolve) => { releaseFirst = resolve }))
      .mockResolvedValue(undefined)
    const reconciler = startClassroomMessageReconciliation(recover)

    expect(recover).toHaveBeenCalledTimes(1)
    await vi.advanceTimersByTimeAsync(15_000)
    expect(recover).toHaveBeenCalledTimes(1)

    releaseFirst?.()
    await Promise.resolve()
    await Promise.resolve()
    expect(recover).toHaveBeenCalledTimes(2)

    await vi.advanceTimersByTimeAsync(5_000)
    expect(recover).toHaveBeenCalledTimes(3)
    reconciler.stop()
    await vi.advanceTimersByTimeAsync(10_000)
    expect(recover).toHaveBeenCalledTimes(3)
  })

  it('merges repeated snapshots and realtime echoes across prolonged reconnect cycles without duplicates', () => {
    const first = { id: '1', sentAtUtc: '2026-11-20T10:00:00Z' }
    const second = { id: '2', sentAtUtc: '2026-11-20T10:00:01Z' }
    const third = { id: '3', sentAtUtc: '2026-11-20T10:00:02Z' }
    let messages = mergeClassroomMessages([], [first])
    messages = mergeClassroomMessages(messages, [first, second])
    messages = mergeClassroomMessages(messages, [second])
    messages = mergeClassroomMessages(messages, [first, second, third])
    messages = mergeClassroomMessages(messages, [third, second])

    expect(messages.map((message) => message.id)).toEqual(['1', '2', '3'])
  })
})
