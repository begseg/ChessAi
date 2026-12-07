import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { afterEach, describe, expect, it, vi } from "vitest";
import { AdminPaymentsPage } from "./AdminPaymentsPage";

const { feedback, get, put, state } = vi.hoisted(() => ({
  feedback: {
    error: vi.fn(),
    success: vi.fn(),
    confirm: vi.fn().mockResolvedValue(true),
  },
  get: vi.fn(),
  put: vi.fn(),
  state: { auth: { user: { roles: ["Administrator"] } } },
}));

vi.mock("../components/FeedbackDialog", () => ({
  useFeedback: () => feedback,
}));
vi.mock("../infrastructure/http/apiClient", () => ({
  apiClient: { get, put },
}));
vi.mock("../app/hooks", () => ({
  useAppSelector: (selector: (value: typeof state) => unknown) =>
    selector(state),
}));

afterEach(() => {
  get.mockReset();
  put.mockReset();
  feedback.error.mockReset();
  feedback.success.mockReset();
  feedback.confirm.mockReset();
  feedback.confirm.mockResolvedValue(true);
});

describe("AdminPaymentsPage", () => {
  it("filters only the already-authorized payment and subscription records", async () => {
    get.mockImplementation((url: string) =>
      Promise.resolve({
        data: url.endsWith("/subscriptions")
          ? [
              {
                id: "subscription-1",
                academyName: "Academia Uno",
                enrollmentId: "enrollment-1",
                studentName: "Ana Suscrita",
                studentEmail: "ana@example.test",
                offeringName: "Curso mensual",
                amount: 50,
                frequency: 1,
                frequencyUnit: "Months",
                status: "PendingProvider",
                createdAtUtc: "2026-11-04T12:00:00Z",
              },
            ]
          : [
              {
                id: "payment-1",
                academyName: "Academia Dos",
                enrollmentId: "enrollment-2",
                studentName: "Bruno Pago",
                studentEmail: "bruno@example.test",
                offeringName: "Curso único",
                amount: 25,
                reference: "REF-BRUNO",
                status: "Submitted",
                reviewNote: "",
                submittedAtUtc: "2026-11-04T12:00:00Z",
              },
            ],
      }),
    );

    render(
      <MemoryRouter>
        <AdminPaymentsPage />
      </MemoryRouter>,
    );

    expect(
      screen.getByText(
        "Revisa pagos manuales y suscripciones de todas las academias.",
      ),
    ).toBeTruthy();
    await waitFor(() => expect(get).toHaveBeenCalledWith("/admin/payments"));
    expect(screen.getByText("Ana Suscrita")).toBeTruthy();
    expect(screen.getByText("Bruno Pago")).toBeTruthy();
    fireEvent.change(
      screen.getByPlaceholderText("Alumno, academia, oferta o referencia"),
      { target: { value: "Ana" } },
    );
    expect(screen.getByText("Ana Suscrita")).toBeTruthy();
    expect(screen.queryByText("Bruno Pago")).toBeNull();
    fireEvent.change(screen.getByLabelText("Filtrar por estado"), {
      target: { value: "Active" },
    });
    expect(
      screen.getByText("No hay suscripciones que coincidan con el filtro."),
    ).toBeTruthy();
  });

  it("does not render a stale unsafe proof link from client state", async () => {
    get.mockImplementation((url: string) =>
      Promise.resolve({
        data: url.endsWith("/subscriptions")
          ? []
          : [
              {
                id: "payment-unsafe",
                academyName: "Academia Dos",
                enrollmentId: "enrollment-unsafe",
                studentName: "Bruno Pago",
                studentEmail: "bruno@example.test",
                offeringName: "Curso único",
                amount: 25,
                reference: "REF-BRUNO",
                proofUrl: "http://historic-proof.example.test/receipt",
                status: "Submitted",
                reviewNote: "",
                submittedAtUtc: "2026-11-04T12:00:00Z",
              },
            ],
      }),
    );

    render(
      <MemoryRouter>
        <AdminPaymentsPage />
      </MemoryRouter>,
    );

    await screen.findByText("Bruno Pago");
    fireEvent.click(screen.getByText("Bruno Pago").closest("tr")!);
    expect(screen.getByText("No se adjuntó comprobante.")).toBeTruthy();
    expect(
      screen.queryByRole("link", { name: "Abrir comprobante" }),
    ).toBeNull();
  });

  it("requires an observation before rejecting a manual payment", async () => {
    get.mockImplementation((url: string) =>
      Promise.resolve({
        data: url.endsWith("/subscriptions")
          ? []
          : [
              {
                id: "payment-review",
                academyName: "Academia Dos",
                enrollmentId: "enrollment-review",
                studentName: "Bruno Pago",
                studentEmail: "bruno@example.test",
                offeringName: "Curso único",
                amount: 25,
                reference: "REF-BRUNO",
                status: "Submitted",
                reviewNote: "",
                submittedAtUtc: "2026-11-04T12:00:00Z",
              },
            ],
      }),
    );
    render(
      <MemoryRouter>
        <AdminPaymentsPage />
      </MemoryRouter>,
    );
    await screen.findByText("Bruno Pago");
    fireEvent.click(screen.getByText("Bruno Pago").closest("tr")!);
    fireEvent.click(screen.getByRole("button", { name: "Observar pago" }));
    expect(feedback.error).toHaveBeenCalledWith(
      "Indica la observación",
      "Explica al alumno qué debe corregir antes de observar su pago.",
    );
    expect(put).not.toHaveBeenCalled();
  });

  it("confirms an approval before activating the enrollment", async () => {
    const payment = {
      id: "payment-approval",
      academyName: "Academia Dos",
      enrollmentId: "enrollment-approval",
      studentName: "Bruno Pago",
      studentEmail: "bruno@example.test",
      offeringName: "Curso único",
      amount: 25,
      reference: "REF-BRUNO",
      status: "Submitted",
      reviewNote: "",
      submittedAtUtc: "2026-11-04T12:00:00Z",
    };
    get.mockImplementation((url: string) =>
      Promise.resolve({
        data: url.endsWith("/subscriptions") ? [] : [payment],
      }),
    );
    put.mockResolvedValue({
      data: {
        ...payment,
        status: "Approved",
        reviewedAtUtc: "2026-11-04T12:10:00Z",
        reviewedByName: "Administrador",
      },
    });
    render(
      <MemoryRouter>
        <AdminPaymentsPage />
      </MemoryRouter>,
    );
    await screen.findByText("Bruno Pago");
    fireEvent.click(screen.getByText("Bruno Pago").closest("tr")!);
    fireEvent.click(screen.getByRole("button", { name: "Aprobar y activar" }));
    await waitFor(() =>
      expect(feedback.confirm).toHaveBeenCalledWith(
        "¿Aprobar este pago?",
        expect.any(String),
        expect.objectContaining({ confirmLabel: "Aprobar y activar" }),
      ),
    );
    await waitFor(() =>
      expect(put).toHaveBeenCalledWith(
        "/admin/payments/payment-approval/review",
        { approve: true, note: null },
      ),
    );
  });

  it("keeps the Consultas route strictly read-only even for an administrator", async () => {
    get.mockImplementation((url: string) =>
      Promise.resolve({
        data: url.endsWith("/subscriptions")
          ? []
          : [
              {
                id: "payment-readonly",
                academyName: "Academia Dos",
                enrollmentId: "enrollment-readonly",
                studentName: "Bruno Pago",
                studentEmail: "bruno@example.test",
                offeringName: "Curso único",
                amount: 25,
                reference: "REF-BRUNO",
                availableSessions: 3,
                status: "Submitted",
                reviewNote: "",
                submittedAtUtc: "2026-11-04T12:00:00Z",
              },
            ],
      }),
    );
    render(
      <MemoryRouter>
        <AdminPaymentsPage readOnly />
      </MemoryRouter>,
    );
    await screen.findByText("Bruno Pago");
    expect(
      screen.getByText(
        "Consulta de solo lectura de pagos manuales y suscripciones.",
      ),
    ).toBeTruthy();
    fireEvent.click(screen.getByText("Bruno Pago").closest("tr")!);
    expect(screen.getByText("Cobranza de Curso único")).toBeTruthy();
    expect(screen.getByText("Sesiones disponibles")).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Observar pago" })).toBeNull();
    expect(
      screen.queryByRole("button", { name: "Aprobar y activar" }),
    ).toBeNull();
    expect(put).not.toHaveBeenCalled();
  });
});
