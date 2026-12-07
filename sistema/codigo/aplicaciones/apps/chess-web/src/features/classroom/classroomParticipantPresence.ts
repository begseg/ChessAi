export type ClassroomParticipantState = "Connected" | "Absent" | "Disconnected";

export type ParticipantAttendance = {
  joinedAtUtc?: string | null;
  leftAtUtc?: string | null;
} | null | undefined;

export function classroomParticipantState(attendance: ParticipantAttendance, connected: boolean): ClassroomParticipantState {
  if (connected) return "Connected";
  if (!attendance?.joinedAtUtc) return "Absent";
  return "Disconnected";
}

export function classroomParticipantStateLabel(state: ClassroomParticipantState) {
  if (state === "Connected") return "Matriculado · Conectado";
  if (state === "Disconnected") return "Matriculado · Desconectado";
  return "Matriculado · Ausente";
}
