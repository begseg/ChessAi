const maxDeliveredNotificationIds = 500

function storageKey(userId: string) {
  return `chessface:notification-inbox:v1:${userId}`
}

function readIds(userId: string, storage: Storage): string[] {
  try {
    const stored = JSON.parse(storage.getItem(storageKey(userId)) ?? '[]')
    return Array.isArray(stored) ? stored.filter((value): value is string => typeof value === 'string' && value.length > 0) : []
  } catch {
    return []
  }
}

/**
 * Records a delivered notification before it is presented. The bounded, account-scoped inbox
 * makes a replay after a client or dispatcher crash harmless without marking the notification read.
 */
export function acceptNotificationDelivery(userId: string | null | undefined, notificationId: string, storage: Storage | null = typeof window === 'undefined' ? null : window.localStorage) {
  if (!userId || !notificationId || !storage) return true

  const ids = readIds(userId, storage)
  if (ids.includes(notificationId)) return false

  try {
    storage.setItem(storageKey(userId), JSON.stringify([...ids.slice(-(maxDeliveredNotificationIds - 1)), notificationId]))
  } catch {
    // Storage can be disabled or full. The per-connection envelope guard remains active.
  }
  return true
}
