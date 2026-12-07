import { describe, expect, it } from "vitest";
import { classroomParticipantState, classroomParticipantStateLabel } from "./classroomParticipantPresence";

describe("classroomParticipantState", () => {
  it("distinguishes the four participant facts used by the legacy classroom roster", () => {
    expect(classroomParticipantState(null, false)).toBe("Absent");
    expect(classroomParticipantState({ joinedAtUtc: "2026-11-20T15:00:00Z" }, false)).toBe("Disconnected");
    expect(classroomParticipantState({ joinedAtUtc: "2026-11-20T15:00:00Z" }, true)).toBe("Connected");
    expect(classroomParticipantStateLabel("Absent")).toBe("Matriculado · Ausente");
    expect(classroomParticipantStateLabel("Disconnected")).toBe("Matriculado · Desconectado");
    expect(classroomParticipantStateLabel("Connected")).toBe("Matriculado · Conectado");
  });
});
