import { describe, expect, it } from "vitest";
import { classroomMessageCsv } from "./classroomMessageExport";

describe("classroomMessageExport", () => {
  it("exports the authorized chat using escaped CSV values", () => {
    const csv = classroomMessageCsv([{ senderName: "Ana", body: "Dijo \"hola\"", attachmentFileName: "tablero.pdf", sentAtUtc: "2026-11-09T20:00:00Z" }]);
    expect(csv.startsWith("\uFEFFRemitente,Mensaje,Adjunto,Fecha UTC")).toBe(true);
    expect(csv).toContain('"Ana","Dijo ""hola""","tablero.pdf","2026-11-09T20:00:00Z"');
  });

  it("neutralizes spreadsheet formulas in every user-controlled column", () => {
    const csv = classroomMessageCsv([{ senderName: "=cmd", body: "+SUM(1,1)", attachmentFileName: "@payload.csv", sentAtUtc: "2026-11-09T20:00:00Z" }]);

    expect(csv).toContain('"\'=cmd","\'+SUM(1,1)","\'@payload.csv"');
  });
});
