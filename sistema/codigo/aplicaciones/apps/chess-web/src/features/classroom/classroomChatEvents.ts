export type ClassroomChatEventKind =
  | "session-opened"
  | "session-closed"
  | "transmission-started"
  | "transmission-ended"
  | "hand-raised"
  | "microphone-invited"
  | "microphone-revoked";

export type ClassroomChatEvent = {
  id: string;
  classroomSessionId: string;
  kind: ClassroomChatEventKind;
  occurredAtUtc: string;
  participantUserId?: string;
};

export type ClassroomChatEventMap = Record<string, ClassroomChatEvent[]>;

const maximumEventsPerSession = 100;
let localEventSequence = 0;

export const createClassroomChatEvent = (
  classroomSessionId: string,
  kind: ClassroomChatEventKind,
  participantUserId?: string,
  occurredAtUtc = new Date().toISOString(),
  id?: string,
): ClassroomChatEvent => ({
  id: id ?? `${kind}:${classroomSessionId}:${participantUserId ?? "classroom"}:${occurredAtUtc}:${++localEventSequence}`,
  classroomSessionId,
  kind,
  occurredAtUtc,
  participantUserId,
});

export const appendClassroomChatEvent = (
  current: ClassroomChatEvent[],
  event: ClassroomChatEvent,
) => {
  if (current.some((item) => item.id === event.id)) return current;
  const previous = current.at(-1);
  if (previous?.kind === event.kind
    && previous.participantUserId === event.participantUserId
    && Math.abs(Date.parse(event.occurredAtUtc) - Date.parse(previous.occurredAtUtc)) <= 2_000) return current;
  return [...current, event]
    .sort((left, right) => left.occurredAtUtc.localeCompare(right.occurredAtUtc) || left.id.localeCompare(right.id))
    .slice(-maximumEventsPerSession);
};

export const appendClassroomChatEventToMap = (
  current: ClassroomChatEventMap,
  event: ClassroomChatEvent,
): ClassroomChatEventMap => ({
  ...current,
  [event.classroomSessionId]: appendClassroomChatEvent(current[event.classroomSessionId] ?? [], event),
});

export const classroomChatEventDescription = (
  event: ClassroomChatEvent,
  viewerUserId?: string,
  participantName?: string,
) => {
  const isViewer = !!event.participantUserId && event.participantUserId === viewerUserId;
  const name = participantName?.trim() || "Un alumno";
  switch (event.kind) {
    case "session-opened": return "El docente inició la sesión.";
    case "session-closed": return "El docente finalizó la sesión.";
    case "transmission-started": return "El docente inició la transmisión en vivo.";
    case "transmission-ended": return "El docente finalizó la transmisión en vivo.";
    case "hand-raised": return isViewer ? "Levantaste la mano." : `${name} levantó la mano.`;
    case "microphone-invited": return isViewer ? "El docente te invitó a activar el micrófono." : `Invitación de micrófono enviada a ${name}.`;
    case "microphone-revoked": return isViewer ? "El docente retiró tu invitación de micrófono." : `Invitación de micrófono retirada a ${name}.`;
  }
};

