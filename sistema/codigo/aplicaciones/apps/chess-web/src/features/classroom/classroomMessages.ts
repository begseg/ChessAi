export type TimestampedClassroomMessage = { id: string; sentAtUtc: string }

export type PendingClassroomMessageCommand = { fingerprint: string; commandId: string }

export type ClassroomMessageReconciler = {
  request: () => void
  stop: () => void
}

export function mergeClassroomMessages<T extends TimestampedClassroomMessage>(current: readonly T[], incoming: readonly T[]): T[] {
  const byId = new Map(current.map((message) => [message.id, message]))
  incoming.forEach((message) => byId.set(message.id, message))
  return [...byId.values()].sort((left, right) => left.sentAtUtc.localeCompare(right.sentAtUtc) || left.id.localeCompare(right.id))
}

export function prepareClassroomMessageCommand(
  current: PendingClassroomMessageCommand | undefined,
  fingerprint: string,
  createCommandId: () => string = () => globalThis.crypto.randomUUID(),
): PendingClassroomMessageCommand {
  return current?.fingerprint === fingerprint ? current : { fingerprint, commandId: createCommandId() }
}

export function startClassroomMessageReconciliation(
  recover: () => Promise<unknown>,
  intervalMs = 5_000,
): ClassroomMessageReconciler {
  let stopped = false
  let busy = false
  let pending = false

  const flush = async () => {
    if (stopped || busy || !pending) return
    pending = false
    busy = true
    try {
      await recover()
    } catch {
      // El siguiente pulso vuelve a consultar el historial durable.
    } finally {
      busy = false
      if (pending && !stopped) void flush()
    }
  }

  const request = () => {
    if (stopped) return
    pending = true
    void flush()
  }

  const timer = globalThis.setInterval(request, intervalMs)
  request()

  return {
    request,
    stop: () => {
      stopped = true
      pending = false
      globalThis.clearInterval(timer)
    },
  }
}
