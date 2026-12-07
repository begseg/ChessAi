import { classroomArrivalDetails } from "./sessionSchedule";

export type AttendanceStudent = { studentUserId: string; studentName: string; studentEmail: string };
export type AttendanceEntry = { studentUserId: string; joinedAtUtc?: string | null; leftAtUtc?: string | null; arrivalMinutes?: number | null; arrivalStatus?: string | null };
export type AttendanceSession = { id: string; name: string; startsAtUtc: string; endsAtUtc: string };

export function attendanceSummary(students: AttendanceStudent[], entries: AttendanceEntry[], startsAtUtc: string) {
  const present = entries.filter((entry) => !!entry.joinedAtUtc);
  const late = present.filter((entry) => classroomArrivalDetails(entry.joinedAtUtc!, startsAtUtc, entry.arrivalMinutes, entry.arrivalStatus)?.status === "Late");
  return { registered: students.length, present: present.length, absent: Math.max(0, students.length - present.length), late: late.length };
}

const escapeCsv = (value: string) => {
  const spreadsheetSafe = /^[=+\-@]/.test(value) ? `'${value}` : value;
  return `"${spreadsheetSafe.replaceAll('"', '""')}"`;
};

export function classroomAttendanceCsv(session: AttendanceSession, students: AttendanceStudent[], entries: AttendanceEntry[]) {
  const byStudent = new Map(entries.map((entry) => [entry.studentUserId, entry]));
  return [
    "Sesión ID,Sesión,Inicio programado,Fin programado,Alumno,Correo,Estado,Ingreso,Salida,Minutos de llegada",
    ...students.map((student) => {
    const entry = byStudent.get(student.studentUserId);
    const arrival = entry?.joinedAtUtc ? classroomArrivalDetails(entry.joinedAtUtc, session.startsAtUtc, entry.arrivalMinutes, entry.arrivalStatus) : null;
    const status = !arrival ? "Ausente" : arrival.status === "Late" ? "Tardío" : "Puntual";
    return [session.id, session.name, session.startsAtUtc, session.endsAtUtc, student.studentName, student.studentEmail, status, entry?.joinedAtUtc ?? "", entry?.leftAtUtc ?? "", arrival?.arrivalMinutes.toString() ?? ""].map(escapeCsv).join(",");
  })].join("\r\n");
}

export function downloadClassroomAttendanceCsv(session: AttendanceSession, students: AttendanceStudent[], entries: AttendanceEntry[]) {
  const blob = new Blob(["\uFEFF", classroomAttendanceCsv(session, students, entries)], { type: "text/csv;charset=utf-8" });
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement("a");
  anchor.href = url;
  anchor.download = `chessface-asistencia-${session.id}.csv`;
  anchor.click();
  window.setTimeout(() => URL.revokeObjectURL(url), 0);
}
