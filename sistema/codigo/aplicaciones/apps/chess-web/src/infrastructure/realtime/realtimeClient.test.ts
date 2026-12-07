import { describe, expect, it, vi } from 'vitest'
import { maintainHubSynchronization } from './realtimeClient'

type Scheduled = { callback: () => void; delayMs: number; id: number }

function setup() {
  const scheduled: Scheduled[] = []
  let reconnected: (() => void) | undefined
  let closed: (() => void) | undefined
  const connection = {
    start: vi.fn().mockResolvedValue(undefined),
    onreconnected: vi.fn((callback: () => void) => { reconnected = callback }),
    onclose: vi.fn((callback: () => void) => { closed = callback }),
  }
  const schedule = vi.fn((callback: () => void, delayMs: number) => {
    const id = scheduled.length + 1
    scheduled.push({ callback, delayMs, id })
    return id as unknown as ReturnType<typeof setTimeout>
  })
  const cancelScheduled = vi.fn()
  return { connection, schedule, cancelScheduled, scheduled, reconnected: () => reconnected?.(), closed: () => closed?.() }
}

describe('maintainHubSynchronization', () => {
  it('retries a failed initial start with bounded exponential delay and then synchronizes', async () => {
    const fixture = setup()
    fixture.connection.start.mockRejectedValueOnce(new Error('offline')).mockResolvedValueOnce(undefined)
    const synchronize = vi.fn().mockResolvedValue(undefined)
    const onUnavailable = vi.fn()

    maintainHubSynchronization(fixture.connection, synchronize, { schedule: fixture.schedule, cancelScheduled: fixture.cancelScheduled, onUnavailable })
    await vi.waitFor(() => expect(fixture.scheduled).toHaveLength(1))
    expect(fixture.scheduled[0].delayMs).toBe(500)
    expect(onUnavailable).toHaveBeenCalledTimes(1)

    fixture.scheduled.shift()!.callback()
    await vi.waitFor(() => expect(synchronize).toHaveBeenCalledTimes(1))
    expect(fixture.connection.start).toHaveBeenCalledTimes(2)
  })

  it('retries snapshot reconciliation without starting an already connected transport again', async () => {
    const fixture = setup()
    const synchronize = vi.fn().mockRejectedValueOnce(new Error('join failed')).mockResolvedValueOnce(undefined)

    maintainHubSynchronization(fixture.connection, synchronize, { schedule: fixture.schedule, cancelScheduled: fixture.cancelScheduled })
    await vi.waitFor(() => expect(fixture.scheduled).toHaveLength(1))
    fixture.scheduled.shift()!.callback()

    await vi.waitFor(() => expect(synchronize).toHaveBeenCalledTimes(2))
    expect(fixture.connection.start).toHaveBeenCalledTimes(1)
  })

  it('rejoins after automatic reconnect and performs a new start after a terminal close', async () => {
    const fixture = setup()
    const synchronize = vi.fn().mockResolvedValue(undefined)

    const dispose = maintainHubSynchronization(fixture.connection, synchronize, { schedule: fixture.schedule, cancelScheduled: fixture.cancelScheduled })
    await vi.waitFor(() => expect(synchronize).toHaveBeenCalledTimes(1))

    fixture.reconnected()
    await vi.waitFor(() => expect(synchronize).toHaveBeenCalledTimes(2))
    expect(fixture.connection.start).toHaveBeenCalledTimes(1)

    fixture.closed()
    expect(fixture.scheduled).toHaveLength(1)
    fixture.scheduled.shift()!.callback()
    await vi.waitFor(() => expect(synchronize).toHaveBeenCalledTimes(3))
    expect(fixture.connection.start).toHaveBeenCalledTimes(2)

    dispose()
  })

  it('cancels a pending recovery when its owning screen is disposed', async () => {
    const fixture = setup()
    fixture.connection.start.mockRejectedValue(new Error('offline'))
    const dispose = maintainHubSynchronization(fixture.connection, vi.fn(), { schedule: fixture.schedule, cancelScheduled: fixture.cancelScheduled })
    await vi.waitFor(() => expect(fixture.scheduled).toHaveLength(1))

    dispose()

    expect(fixture.cancelScheduled).toHaveBeenCalledWith(fixture.scheduled[0].id)
  })
})
