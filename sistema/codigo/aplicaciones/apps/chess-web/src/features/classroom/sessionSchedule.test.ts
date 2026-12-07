import { describe, expect, it } from "vitest";
import { classroomArrivalStatus, classroomAttendanceWindow, classroomJoinFailureMessage, formatClassroomDateTime, hasClassroomScheduleConflict, sessionStartReminder, validateClassroomSchedule } from "./sessionSchedule";

describe("sessionSchedule", () => {
  it("detecta cruces, pero permite sesiones consecutivas o canceladas", () => {
    const sessions = [
      { id: "active", startsAtUtc: "2026-11-10T10:00:00Z", endsAtUtc: "2026-11-10T11:00:00Z", status: "Scheduled" },
      { id: "cancelled", startsAtUtc: "2026-11-10T12:00:00Z", endsAtUtc: "2026-11-10T13:00:00Z", status: "Cancelled" },
    ];
    expect(hasClassroomScheduleConflict({ id: "new", startsAtUtc: "2026-11-10T10:30:00Z", endsAtUtc: "2026-11-10T11:30:00Z" }, sessions)).toBe(true);
    expect(hasClassroomScheduleConflict({ id: "next", startsAtUtc: "2026-11-10T11:00:00Z", endsAtUtc: "2026-11-10T12:00:00Z" }, sessions)).toBe(false);
    expect(hasClassroomScheduleConflict({ id: "only-cancelled", startsAtUtc: "2026-11-10T12:15:00Z", endsAtUtc: "2026-11-10T12:45:00Z" }, sessions)).toBe(false);
  });

  it("expone recordatorio de 15 minutos y una fecha segura", () => {
    expect(sessionStartReminder("2026-11-10T10:15:00Z", Date.parse("2026-11-10T10:00:00Z"))).toBe("Comienza en 15 min");
    expect(sessionStartReminder("2026-11-10T10:16:00Z", Date.parse("2026-11-10T10:00:00Z"))).toBeNull();
    expect(formatClassroomDateTime("not-a-date")).toBe("Horario por confirmar");
  });

  it("explica la ventana de ingreso y la tardanza", () => {
    const session = { startsAtUtc: "2026-11-10T10:00:00Z", endsAtUtc: "2026-11-10T11:00:00Z" };
    expect(classroomAttendanceWindow(session, Date.parse("2026-11-10T09:44:00Z")).canJoin).toBe(false);
    expect(classroomAttendanceWindow(session, Date.parse("2026-11-10T10:20:00Z")).message).toContain("tardío");
    expect(classroomAttendanceWindow(session, Date.parse("2026-11-10T11:16:00Z")).canJoin).toBe(false);
    expect(classroomArrivalStatus("2026-11-10T10:05:59Z", session.startsAtUtc)).toBe("Ingreso puntual");
    expect(classroomArrivalStatus("2026-11-10T10:06:00Z", session.startsAtUtc)).toBe("Ingreso tardío (6 min)");
    expect(classroomArrivalStatus("2026-11-10T10:17:00Z", session.startsAtUtc)).toBe("Ingreso tardío (17 min)");
    expect(classroomArrivalStatus("2026-11-10T10:02:00Z", session.startsAtUtc, 8, "Late")).toBe("Ingreso tardío (8 min)");
  });

  it("homologa cada rechazo de acceso con el mensaje visible de legacy", () => {
    const session = { startsAtUtc: "2026-11-10T10:00:00Z", endsAtUtc: "2026-11-10T11:00:00Z" };
    expect(classroomJoinFailureMessage("learning.enrollment_not_active", session)).toContain("matrícula aprobada");
    expect(classroomJoinFailureMessage("enrollment.no_available_sessions", session)).toContain("sesiones disponibles");
    expect(classroomJoinFailureMessage("attendance.classroom_not_open", session)).toContain("docente aún no ha iniciado");
    expect(classroomJoinFailureMessage("learning.classroom_closed", session)).toBe("La sesión ya finalizó.");
    expect(classroomJoinFailureMessage("learning.classroom_join_window_closed", session, Date.parse("2026-11-10T09:44:00Z"))).toBe("El ingreso se habilita 15 min antes del inicio.");
    expect(classroomJoinFailureMessage("learning.classroom_join_window_closed", session, Date.parse("2026-11-10T11:16:00Z"))).toBe("El periodo de ingreso ya finalizó.");
  });

  it("valida toda la recurrencia contra vigencia, cruces y cantidad del grupo", () => {
    const offering = { startsAtUtc: "2026-11-01T00:00:00Z", endsAtUtc: "2026-12-01T00:00:00Z", sessionCount: 3 };
    const valid = { startsAtUtc: "2026-11-03T10:00:00Z", endsAtUtc: "2026-11-03T11:00:00Z", occurrences: 3, intervalDays: 7 };
    expect(validateClassroomSchedule(valid, offering, [])).toBeNull();
    expect(validateClassroomSchedule({ ...valid, occurrences: 4 }, offering, [])).toContain("admite 3 sesiones");
    expect(validateClassroomSchedule({ ...valid, startsAtUtc: "2026-11-25T10:00:00Z", endsAtUtc: "2026-11-25T11:00:00Z" }, offering, [])).toContain("vigencia");
    expect(validateClassroomSchedule(valid, { ...offering, sessionCount: 4 }, [{ id: "existing", startsAtUtc: "2026-11-10T10:30:00Z", endsAtUtc: "2026-11-10T11:30:00Z", status: "Scheduled" }])).toContain("cruza");
  });
});
