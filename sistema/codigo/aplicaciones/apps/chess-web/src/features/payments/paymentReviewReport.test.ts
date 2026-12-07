import { describe, expect, it } from "vitest";
import { paymentReviewCsv } from "./paymentReviewReport";

describe("paymentReviewCsv", () => {
  it("exports the reviewer trace and escapes CSV values", () => {
    const csv = paymentReviewCsv([{ academyName: "Academia", offeringName: "Curso", studentName: 'Ana "Chess"', studentEmail: "ana@example.test", amount: 50, reference: "REF-1", status: "Rejected", reviewNote: "Adjunta recibo", submittedAtUtc: "2026-11-09T00:00:00Z", reviewedAtUtc: "2026-11-09T01:00:00Z", reviewedByName: "Propietario" }]);
    expect(csv).toContain('"Ana ""Chess"""');
    expect(csv).toContain('"Rejected","Adjunta recibo"');
    expect(csv).toContain('"Propietario"');
  });
});
