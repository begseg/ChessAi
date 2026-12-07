import { afterEach, describe, expect, it } from 'vitest'
import { acceptNotificationDelivery } from './notificationInbox'

describe('acceptNotificationDelivery', () => {
  afterEach(() => window.localStorage.clear())

  it('persists an account-scoped inbox so a redelivery after reload is ignored without marking it read', () => {
    expect(acceptNotificationDelivery('player-a', 'notification-1')).toBe(true)
    expect(acceptNotificationDelivery('player-a', 'notification-1')).toBe(false)
    expect(acceptNotificationDelivery('player-b', 'notification-1')).toBe(true)
  })

  it('fails open when browser storage is unavailable while the envelope guard protects the connection', () => {
    const unavailableStorage = {
      getItem: () => { throw new Error('disabled') },
      setItem: () => { throw new Error('disabled') },
    } as unknown as Storage

    expect(acceptNotificationDelivery('player-a', 'notification-1', unavailableStorage)).toBe(true)
  })
})
