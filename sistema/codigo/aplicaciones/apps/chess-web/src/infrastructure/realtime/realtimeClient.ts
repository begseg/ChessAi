import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr'

export type AccessTokenProvider = () => string | null | undefined

type SynchronizableHubConnection = {
  start: () => Promise<void>
  onreconnected: (callback: () => void) => void
  onclose: (callback: () => void) => void
}

type HubSynchronizationOptions = {
  onSynchronized?: () => void
  onUnavailable?: () => void
  schedule?: (callback: () => void, delayMs: number) => ReturnType<typeof setTimeout>
  cancelScheduled?: (timer: ReturnType<typeof setTimeout>) => void
}

/**
 * Keeps a private hub joined and its durable snapshot reconciled. SignalR's
 * automatic reconnect does not retry a failed initial start and a successful
 * transport reconnect does not guarantee that joining/recovery succeeded.
 */
export function maintainHubSynchronization(
  connection: SynchronizableHubConnection,
  synchronize: () => Promise<void>,
  options: HubSynchronizationOptions = {},
) {
  const schedule = options.schedule ?? ((callback, delayMs) => setTimeout(callback, delayMs))
  const cancelScheduled = options.cancelScheduled ?? ((timer) => clearTimeout(timer))
  let disposed = false
  let needsStart = true
  let running = false
  let queued = false
  let retryCount = 0
  let retryTimer: ReturnType<typeof setTimeout> | null = null

  const queueRetry = () => {
    if (disposed || retryTimer !== null) return
    const delayMs = Math.min(5_000, 500 * (2 ** Math.min(retryCount, 4)))
    retryCount += 1
    retryTimer = schedule(() => {
      retryTimer = null
      void run()
    }, delayMs)
  }

  const run = async () => {
    if (disposed) return
    if (running) {
      queued = true
      return
    }
    running = true
    try {
      if (needsStart) {
        await connection.start()
        needsStart = false
      }
      await synchronize()
      retryCount = 0
      options.onSynchronized?.()
    } catch {
      options.onUnavailable?.()
      queueRetry()
    } finally {
      running = false
      if (queued && !disposed) {
        queued = false
        void run()
      }
    }
  }

  connection.onreconnected(() => {
    needsStart = false
    retryCount = 0
    void run()
  })
  connection.onclose(() => {
    needsStart = true
    options.onUnavailable?.()
    queueRetry()
  })
  void run()

  return () => {
    disposed = true
    queued = false
    if (retryTimer !== null) cancelScheduled(retryTimer)
    retryTimer = null
  }
}

/**
 * Shared SignalR transport boundary. Feature modules still own subscriptions,
 * reconnection recovery and hub commands; this layer owns authenticated wiring.
 */
export function createAuthenticatedHubConnection(path: string, getAccessToken: AccessTokenProvider) {
  return new HubConnectionBuilder()
    .withUrl(path, { accessTokenFactory: () => getAccessToken() ?? '' })
    .withAutomaticReconnect({
      nextRetryDelayInMilliseconds: (context) => Math.min(5_000, 500 * (2 ** Math.min(context.previousRetryCount, 4))),
    })
    .configureLogging(LogLevel.Warning)
    .build()
}

/** Public hubs deliberately receive no access token. Resource authorization stays server-side. */
export function createPublicHubConnection(path: string) {
  return new HubConnectionBuilder()
    .withUrl(path)
    .withAutomaticReconnect({
      nextRetryDelayInMilliseconds: (context) => Math.min(5_000, 500 * (2 ** Math.min(context.previousRetryCount, 4))),
    })
    .configureLogging(LogLevel.Warning)
    .build()
}
