import { describe, expect, it } from "vitest";
import { subscriptionCsv } from "./subscriptionReport";

describe("subscriptionCsv", () => {
  it("exports lifecycle and cancellation trace", () => {
    const csv = subscriptionCsv([{ academyName: "Academia", offeringName: "Plan mensual", studentName: "Ana", studentEmail: "ana@example.test", amount: 50, frequency: 1, frequencyUnit: "Months", status: "Cancelled", createdAtUtc: "2026-11-09T00:00:00Z", updatedAtUtc: "2026-11-09T01:00:00Z", cancellationNote: "Sin proveedor", cancelledByName: "Propietario" }]);
    expect(csv).toContain('"Cancelled","2026-11-09T00:00:00Z"');
    expect(csv).toContain('"Sin proveedor","Propietario"');
  });
});
