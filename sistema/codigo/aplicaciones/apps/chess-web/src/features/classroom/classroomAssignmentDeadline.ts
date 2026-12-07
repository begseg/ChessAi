export type ClassroomAssignmentDeadline = {
  isExpired: boolean;
  isPending: boolean;
  message: string;
  remainingSeconds: number;
};

export function classroomAssignmentDeadline(
  dueAtUtc: string | null | undefined,
  now = Date.now(),
  startsAtUtc?: string | null,
): ClassroomAssignmentDeadline | null {
  if (!dueAtUtc) return null;
  const dueAt = new Date(dueAtUtc).getTime();
  if (Number.isNaN(dueAt)) return { isExpired: false, isPending: false, message: "Tiempo por confirmar", remainingSeconds: 0 };
  const startsAt = startsAtUtc ? new Date(startsAtUtc).getTime() : Number.NaN;
  if (!Number.isNaN(startsAt) && now < startsAt) {
    const seconds = Math.max(0, Math.ceil((startsAt - now) / 1000));
    return { isExpired: false, isPending: true, message: `Comienza en ${formatClock(seconds)}`, remainingSeconds: seconds };
  }
  if (now >= dueAt) return { isExpired: true, isPending: false, message: "Tiempo finalizado", remainingSeconds: 0 };

  const remainingSeconds = Math.max(0, Math.ceil((dueAt - now) / 1000));
  return { isExpired: false, isPending: false, message: `Tiempo restante ${formatClock(remainingSeconds)}`, remainingSeconds };
}

function formatClock(totalSeconds: number) {
  const hours = Math.floor(totalSeconds / 3600);
  const minutes = Math.floor((totalSeconds % 3600) / 60);
  const seconds = totalSeconds % 60;
  return hours > 0
    ? [hours, minutes, seconds].map((value) => String(value).padStart(2, "0")).join(":")
    : [minutes, seconds].map((value) => String(value).padStart(2, "0")).join(":");
}

export function localDateTimeMinimum(now = new Date()) {
  const local = new Date(now.getTime() - now.getTimezoneOffset() * 60_000);
  return local.toISOString().slice(0, 16);
}
