export type ClassroomAgendaSession = { id: string; startsAtUtc: string; endsAtUtc: string; status: string };

const icsDate = (value: string) => new Date(value).toISOString().replaceAll(/[-:]/g, "").replace(".000", "");

export function classroomAgendaIcs(sessions: ClassroomAgendaSession[]) {
  const events = sessions.filter((session) => session.status !== "Cancelled").map((session) => [
    "BEGIN:VEVENT",
    `UID:chessface-classroom-${session.id}`,
    `DTSTART:${icsDate(session.startsAtUtc)}`,
    `DTEND:${icsDate(session.endsAtUtc)}`,
    "SUMMARY:ChessFace — Aula virtual",
    `DESCRIPTION:Sesión de aula ChessFace (${session.status})`,
    "END:VEVENT",
  ].join("\r\n"));
  return ["BEGIN:VCALENDAR", "VERSION:2.0", "PRODID:-//ChessFace//Aula//ES", ...events, "END:VCALENDAR"].join("\r\n");
}

export function downloadClassroomAgendaIcs(offeringId: string, sessions: ClassroomAgendaSession[]) {
  const blob = new Blob([classroomAgendaIcs(sessions)], { type: "text/calendar;charset=utf-8" });
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement("a");
  anchor.href = url;
  anchor.download = `chessface-aula-${offeringId}.ics`;
  anchor.click();
  window.setTimeout(() => URL.revokeObjectURL(url), 0);
}
