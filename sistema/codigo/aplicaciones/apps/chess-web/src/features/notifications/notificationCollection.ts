export type RealtimeNotification = {
  id: string;
  type?: string;
  title: string;
  body: string;
  targetPath?: string | null;
  createdAtUtc: string;
  readAtUtc: string | null;
};

export function appendNotification<T extends RealtimeNotification>(current: readonly T[], notification: T): T[] {
  return current.some((item) => item.id === notification.id) ? [...current] : [notification, ...current];
}

/** Keeps live notifications received while a stale HTTP recovery is in flight. */
export function mergeNotifications<T extends RealtimeNotification>(current: readonly T[], persisted: readonly T[]): T[] {
  const byId = new Map(persisted.map((notification) => [notification.id, notification]));
  for (const notification of current) {
    const recovered = byId.get(notification.id);
    byId.set(notification.id, recovered
      ? { ...recovered, readAtUtc: recovered.readAtUtc ?? notification.readAtUtc }
      : notification);
  }
  return [...byId.values()].sort((left, right) => {
    const createdAtDifference = Date.parse(right.createdAtUtc) - Date.parse(left.createdAtUtc);
    return createdAtDifference || left.id.localeCompare(right.id);
  });
}
