import { describe, expect, it } from "vitest";
import { classroomBoardExportData } from "./classroomBoardExport";

describe("classroomBoardExportData", () => {
  it("exporta el FEN, revisión y anotaciones sin datos de usuario", () => {
    const data = JSON.parse(classroomBoardExportData({ classroomSessionId: "session-1", fen: "fen", revision: 4 }, { revision: 2, annotations: [{ kind: "Arrow" }] }));
    expect(data).toMatchObject({ format: "ChessFaceClassroomBoard/v1", classroomSessionId: "session-1", fen: "fen", boardRevision: 4, annotationRevision: 2, annotations: [{ kind: "Arrow" }] });
  });
});
