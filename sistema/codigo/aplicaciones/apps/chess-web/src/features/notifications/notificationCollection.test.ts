import { describe, expect, it } from 'vitest'
import { appendNotification, mergeNotifications } from './notificationCollection'

const first = { id: 'notification-1', title: 'Primero', body: 'Uno', createdAtUtc: '2026-11-03T12:00:00Z', readAtUtc: null }
const second = { id: 'notification-2', title: 'Segundo', body: 'Dos', createdAtUtc: '2026-11-03T12:01:00Z', readAtUtc: null }

describe('notificationCollection', () => {
  it('does not append the same notification twice', () => {
    expect(appendNotification([first], first)).toEqual([first])
  })

  it('preserves a live notification while a stale recovery response completes and keeps a local read monotonic', () => {
    const locallyRead = { ...first, readAtUtc: '2026-11-03T12:02:00Z' }

    expect(mergeNotifications([locallyRead, second], [first])).toEqual([second, locallyRead])
  })
})
