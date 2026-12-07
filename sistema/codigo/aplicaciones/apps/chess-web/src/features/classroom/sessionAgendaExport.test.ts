import { describe, expect, it } from "vitest";
import { classroomAgendaIcs } from "./sessionAgendaExport";

describe("classroomAgendaIcs", () => {
  it("exports non-cancelled classroom sessions as an interoperable calendar", () => {
    const ics = classroomAgendaIcs([{ id: "open", startsAtUtc: "2026-11-10T10:00:00Z", endsAtUtc: "2026-11-10T11:00:00Z", status: "Scheduled" }, { id: "cancelled", startsAtUtc: "2026-11-11T10:00:00Z", endsAtUtc: "2026-11-11T11:00:00Z", status: "Cancelled" }]);
    expect(ics).toContain("BEGIN:VCALENDAR");
    expect(ics).toContain("UID:chessface-classroom-open");
    expect(ics).not.toContain("cancelled");
  });
});
