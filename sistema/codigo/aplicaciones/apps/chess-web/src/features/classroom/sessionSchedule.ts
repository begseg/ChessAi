export type ScheduledClassroomSession = {
  id: string;
  startsAtUtc: string;
  endsAtUtc: string;
  status: string;
};

export type ClassroomScheduleDraft = {
  startsAtUtc: string;
  endsAtUtc: string;
  occurrences: number;
  intervalDays: number;
};

export type ClassroomOfferingSchedule = {
  startsAtUtc: string;
  endsAtUtc: string;
  sessionCount: number;
};

export function browserTimeZone() {
  return Intl.DateTimeFormat().resolvedOptions().timeZone || "UTC";
}

export function formatClassroomDateTime(value: string, timeZone = browserTimeZone()) {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return "Horario por confirmar";
  return new Intl.DateTimeFormat("es-PE", {
    dateStyle: "medium",
    timeStyle: "short",
    timeZone,
  }).format(date);
}

export function sessionStartReminder(value: string, now = Date.now()) {
  const startsAt = new Date(value).getTime();
  if (Number.isNaN(startsAt)) return null;
  const minutes = Math.ceil((startsAt - now) / 60_000);
  if (minutes < 0 || minutes > 15) return null;
  return minutes === 0 ? "Comienza ahora" : `Comienza en ${minutes} min`;
}

export function classroomAttendanceWindow(
  session: Pick<ScheduledClassroomSession, "startsAtUtc" | "endsAtUtc">,
  now = Date.now(),
) {
  const startsAt = new Date(session.startsAtUtc).getTime();
  const endsAt = new Date(session.endsAtUtc).getTime();
  if (Number.isNaN(startsAt) || Number.isNaN(endsAt)) return { canJoin: false, message: "Horario por confirmar" };
  if (now < startsAt - 15 * 60_000) return { canJoin: false, message: "El ingreso se habilita 15 min antes del inicio." };
  if (now > endsAt + 15 * 60_000) return { canJoin: false, message: "El periodo de ingreso ya finalizó." };
  return { canJoin: true, message: now >= startsAt + 6 * 60_000 ? "Tu ingreso quedará registrado como tardío." : "Puedes registrar tu ingreso." };
}

export function classroomJoinFailureMessage(
  code: string | undefined,
  session: Pick<ScheduledClassroomSession, "startsAtUtc" | "endsAtUtc">,
  now = Date.now(),
) {
  if (code === "learning.enrollment_not_active") return "No cuenta con una matrícula aprobada para este grupo. Por favor, comuníquese con soporte.";
  if (code === "enrollment.no_available_sessions") return "No cuenta con sesiones disponibles para este grupo. Por favor, comuníquese con soporte.";
  if (code === "learning.classroom_closed") return "La sesión ya finalizó.";
  if (code === "attendance.classroom_not_open") return "El docente aún no ha iniciado la sesión.";
  if (code === "learning.classroom_join_window_closed") return classroomAttendanceWindow(session, now).message;
  return "No se pudo registrar tu asistencia. Inténtalo nuevamente.";
}

export type ClassroomArrivalCode = "OnTime" | "Late";

export function classroomArrivalDetails(
  joinedAtUtc: string | null,
  startsAtUtc: string,
  authoritativeMinutes?: number | null,
  authoritativeStatus?: string | null,
) {
  if (!joinedAtUtc) return null;
  const joinedAt = new Date(joinedAtUtc).getTime();
  const startsAt = new Date(startsAtUtc).getTime();
  if (Number.isNaN(joinedAt) || Number.isNaN(startsAt)) return null;
  const arrivalMinutes = authoritativeMinutes ?? Math.trunc(joinedAt / 60_000) - Math.trunc(startsAt / 60_000);
  const status: ClassroomArrivalCode = authoritativeStatus === "Late" || authoritativeStatus === "OnTime"
    ? authoritativeStatus
    : arrivalMinutes > 5 ? "Late" : "OnTime";
  return { arrivalMinutes, status };
}

export function classroomArrivalStatus(
  joinedAtUtc: string | null,
  startsAtUtc: string,
  authoritativeMinutes?: number | null,
  authoritativeStatus?: string | null,
) {
  const details = classroomArrivalDetails(joinedAtUtc, startsAtUtc, authoritativeMinutes, authoritativeStatus);
  if (!details) return null;
  return details.status === "Late" ? `Ingreso tardío (${details.arrivalMinutes} min)` : "Ingreso puntual";
}

export function hasClassroomScheduleConflict(
  candidate: Pick<ScheduledClassroomSession, "startsAtUtc" | "endsAtUtc"> & { id?: string },
  sessions: ScheduledClassroomSession[],
) {
  const startsAt = new Date(candidate.startsAtUtc).getTime();
  const endsAt = new Date(candidate.endsAtUtc).getTime();
  if (Number.isNaN(startsAt) || Number.isNaN(endsAt) || startsAt >= endsAt) return true;
  return sessions.some((session) => {
    if (session.status === "Cancelled" || session.id === candidate.id) return false;
    const existingStart = new Date(session.startsAtUtc).getTime();
    const existingEnd = new Date(session.endsAtUtc).getTime();
    return !Number.isNaN(existingStart) && !Number.isNaN(existingEnd) && startsAt < existingEnd && endsAt > existingStart;
  });
}

export function validateClassroomSchedule(
  draft: ClassroomScheduleDraft,
  offering: ClassroomOfferingSchedule,
  sessions: ScheduledClassroomSession[],
) {
  const firstStart = new Date(draft.startsAtUtc).getTime();
  const firstEnd = new Date(draft.endsAtUtc).getTime();
  const offeringStart = new Date(offering.startsAtUtc).getTime();
  const offeringEnd = new Date(offering.endsAtUtc).getTime();
  if ([firstStart, firstEnd, offeringStart, offeringEnd].some(Number.isNaN) || firstEnd <= firstStart) {
    return "El fin de la sesión debe ser posterior al inicio.";
  }
  if (!Number.isInteger(draft.occurrences) || draft.occurrences < 1 || draft.occurrences > 52) {
    return "La programación admite entre 1 y 52 sesiones.";
  }
  if (!Number.isInteger(draft.intervalDays) || draft.intervalDays < 1 || draft.intervalDays > 28) {
    return "El intervalo de recurrencia debe estar entre 1 y 28 días.";
  }
  const intervalMs = draft.intervalDays * 86_400_000;
  if (draft.occurrences > 1 && firstEnd - firstStart >= intervalMs) {
    return "Cada sesión debe finalizar antes de que comience la siguiente recurrencia.";
  }
  const activeSessions = sessions.filter((session) => session.status !== "Cancelled");
  if (activeSessions.length + draft.occurrences > offering.sessionCount) {
    return `El grupo admite ${offering.sessionCount} sesiones; quedan ${Math.max(0, offering.sessionCount - activeSessions.length)} por programar.`;
  }
  for (let index = 0; index < draft.occurrences; index += 1) {
    const startsAtUtc = new Date(firstStart + intervalMs * index).toISOString();
    const endsAtUtc = new Date(firstEnd + intervalMs * index).toISOString();
    if (new Date(startsAtUtc).getTime() < offeringStart || new Date(endsAtUtc).getTime() > offeringEnd) {
      return "Todas las sesiones deben quedar dentro de la vigencia del grupo ofertado.";
    }
    if (hasClassroomScheduleConflict({ startsAtUtc, endsAtUtc }, sessions)) {
      return "La programación se cruza con otra sesión activa del grupo.";
    }
  }
  return null;
}
