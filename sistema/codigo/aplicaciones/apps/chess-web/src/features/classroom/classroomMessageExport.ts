export type ExportableClassroomMessage = {
  senderName: string;
  body: string;
  sentAtUtc: string;
  attachmentFileName?: string | null;
};

const neutralizeSpreadsheetFormula = (value: string) => /^[=+\-@\t\r]/.test(value) ? `'${value}` : value;
const escapeCsv = (value: string) => `"${neutralizeSpreadsheetFormula(value).replaceAll('"', '""')}"`;

/** A local, user-initiated export of the messages currently authorized for the classroom. */
export function classroomMessageCsv(messages: readonly ExportableClassroomMessage[]) {
  return ["\uFEFFRemitente,Mensaje,Adjunto,Fecha UTC", ...messages.map((message) =>
    [message.senderName, message.body, message.attachmentFileName ?? "", message.sentAtUtc].map(escapeCsv).join(","),
  )].join("\r\n");
}

export function downloadClassroomMessageCsv(sessionId: string, messages: readonly ExportableClassroomMessage[]) {
  const blob = new Blob([classroomMessageCsv(messages)], { type: "text/csv;charset=utf-8" });
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement("a");
  anchor.href = url;
  anchor.download = `chessface-chat-${sessionId.replace(/[^a-zA-Z0-9_-]/g, "_")}.csv`;
  anchor.click();
  window.setTimeout(() => URL.revokeObjectURL(url), 0);
}
