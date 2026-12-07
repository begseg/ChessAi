import { describe, expect, it } from "vitest";
import { enrollmentCsv } from "./enrollmentReport";

describe("enrollmentCsv", () => {
  it("exports the complete enrollment roster and escapes CSV values", () => {
    const csv = enrollmentCsv([{ studentName: 'Ana "Chess"', studentEmail: "ana@example.test", status: "Active", amount: 12.5, availableSessions: 3, createdAtUtc: "2026-11-09T00:00:00Z" }]);
    expect(csv).toContain('"Ana ""Chess"""');
    expect(csv).toContain('"Active","12.5","3"');
  });
});
