import { fireEvent, render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { afterEach, describe, expect, it, vi } from "vitest";
import { AdminEnrollmentQueriesPage } from "./AdminEnrollmentQueriesPage";

const { feedback, get } = vi.hoisted(() => ({
  feedback: { error: vi.fn() },
  get: vi.fn(),
}));
vi.mock("../components/FeedbackDialog", () => ({
  useFeedback: () => feedback,
}));
vi.mock("../infrastructure/http/apiClient", () => ({ apiClient: { get } }));

afterEach(() => {
  feedback.error.mockReset();
  get.mockReset();
});

describe("AdminEnrollmentQueriesPage", () => {
  it("consulta inscripciones y presenta detalle de solo lectura con su cobranza hija", async () => {
    get.mockResolvedValue({
      data: [
        {
          id: "enrollment-1",
          academyName: "Academia Norte",
          offeringName: "Táctica · Grupo A",
          studentName: "Ana Alumna",
          studentEmail: "ana@example.test",
          status: "Active",
          amount: 50,
          availableSessions: 4,
          createdAtUtc: "2026-11-10T12:00:00Z",
          paymentStatus: "Approved",
          paymentReference: "REF-ANA",
          subscriptionStatus: "PendingProvider",
        },
      ],
    });
    render(
      <MemoryRouter>
        <AdminEnrollmentQueriesPage />
      </MemoryRouter>,
    );
    expect(
      await screen.findByRole("heading", { name: "Inscripciones" }),
    ).toBeTruthy();
    expect(screen.getByText("Ana Alumna")).toBeTruthy();
    expect(screen.queryByText(/Nueva inscripción/i)).toBeNull();
    fireEvent.click(screen.getByText("Ana Alumna").closest("tr")!);
    expect(
      await screen.findByRole("heading", { name: "Ana Alumna" }),
    ).toBeTruthy();
    expect(screen.getByText("Cobranza de Táctica · Grupo A")).toBeTruthy();
    expect(screen.getByText("REF-ANA")).toBeTruthy();
    expect(screen.getByText("PendingProvider")).toBeTruthy();
    expect(screen.getByRole("heading", { name: "Cobranzas" })).toBeTruthy();
    expect(
      screen.queryByRole("button", { name: /editar|guardar|aprobar/i }),
    ).toBeNull();
  });
});
