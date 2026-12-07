import { describe, expect, it } from "vitest";
import { attendanceSummary, classroomAttendanceCsv } from "./classroomAttendanceReport";

describe("classroomAttendanceReport", () => {
  const students = [{ studentUserId: "1", studentName: "Ana", studentEmail: "ana@test" }, { studentUserId: "2", studentName: "Luis", studentEmail: "luis@test" }];
  const session = { id: "session-1", name: "Clase táctica", startsAtUtc: "2026-11-10T10:00:00Z", endsAtUtc: "2026-11-10T11:00:00Z" };
  it("resume presentes, ausentes y tardanzas", () => {
    expect(attendanceSummary(students, [{ studentUserId: "1", joinedAtUtc: "2026-11-10T10:17:00Z" }], "2026-11-10T10:00:00Z")).toEqual({ registered: 2, present: 1, absent: 1, late: 1 });
    expect(attendanceSummary(students, [{ studentUserId: "1", joinedAtUtc: "2026-11-10T10:05:59Z" }], "2026-11-10T10:00:00Z").late).toBe(0);
    expect(attendanceSummary(students, [{ studentUserId: "1", joinedAtUtc: "2026-11-10T10:02:00Z", arrivalMinutes: 6, arrivalStatus: "Late" }], "2026-11-10T10:00:00Z").late).toBe(1);
  });
  it("exporta sesión, alumno, ingreso, salida, tardanza y ausencias", () => {
    const csv = classroomAttendanceCsv(session, students, [{ studentUserId: "1", joinedAtUtc: "2026-11-10T10:06:00Z", leftAtUtc: "2026-11-10T10:50:00Z", arrivalMinutes: 6, arrivalStatus: "Late" }]);
    expect(csv).toContain("Sesión ID,Sesión,Inicio programado,Fin programado,Alumno,Correo,Estado,Ingreso,Salida,Minutos de llegada");
    expect(csv).toContain('"session-1","Clase táctica","2026-11-10T10:00:00Z","2026-11-10T11:00:00Z","Ana","ana@test","Tardío","2026-11-10T10:06:00Z","2026-11-10T10:50:00Z","6"');
    expect(csv).toContain('"Luis","luis@test","Ausente","","",""');
  });
  it("neutraliza fórmulas de hoja de cálculo en datos administrados", () => {
    const csv = classroomAttendanceCsv(session, [{ studentUserId: "3", studentName: "=HYPERLINK(\"bad\")", studentEmail: "+cmd@test" }], []);
    expect(csv).toContain('"\'=HYPERLINK(""bad"")"');
    expect(csv).toContain('"\'+cmd@test"');
  });
});
