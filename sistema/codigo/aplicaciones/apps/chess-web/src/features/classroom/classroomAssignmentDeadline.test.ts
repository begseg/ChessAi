import { describe, expect, it } from "vitest";
import { classroomAssignmentDeadline, localDateTimeMinimum } from "./classroomAssignmentDeadline";

describe("classroomAssignmentDeadline", () => {
  it("distingue plazo vencido, próximo y sin fecha", () => {
    const now = Date.parse("2026-11-09T10:00:00Z");
    expect(classroomAssignmentDeadline(null, now)).toBeNull();
    expect(classroomAssignmentDeadline("2026-11-09T10:00:00Z", now)).toEqual({ isExpired: true, isPending: false, message: "Tiempo finalizado", remainingSeconds: 0 });
    expect(classroomAssignmentDeadline("2026-11-09T10:45:00Z", now)?.message).toBe("Tiempo restante 45:00");
    expect(classroomAssignmentDeadline("2026-11-10T09:00:00Z", now)?.message).toBe("Tiempo restante 23:00:00");
  });

  it("usa el inicio común antes de habilitar el ejercicio", () => {
    const now = Date.parse("2026-11-09T10:00:00Z");
    expect(classroomAssignmentDeadline("2026-11-09T10:03:02Z", now, "2026-11-09T10:00:02Z")).toEqual({
      isExpired: false,
      isPending: true,
      message: "Comienza en 00:02",
      remainingSeconds: 2,
    });
  });

  it("genera un mínimo datetime-local sin convertirlo a UTC visible", () => {
    expect(localDateTimeMinimum(new Date("2026-11-09T10:02:30.000Z"))).toMatch(/^2026-11-09T\d{2}:\d{2}$/);
  });
});
