import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { AdminAuditPage } from "./AdminAuditPage";

const { get, feedback } = vi.hoisted(() => ({ get: vi.fn(), feedback: { error: vi.fn() } }));
vi.mock("../infrastructure/http/apiClient", () => ({ apiClient: { get } }));
vi.mock("../components/FeedbackDialog", () => ({ useFeedback: () => feedback }));

describe("AdminAuditPage", () => {
  afterEach(() => vi.clearAllMocks());

  it("shows automatic recording-retention evidence separately from user writes", async () => {
    get.mockImplementation((url: string) => Promise.resolve({ data: url.includes("recording-retention")
      ? [{ id: "retention-1", classroomRecordingId: "recording-1", classroomSessionId: "classroom-1", fragmentCount: 3, totalBytes: 2048, expiredAtUtc: "2026-11-03T00:00:00Z", removedAtUtc: "2026-11-04T00:00:00Z" }]
      : { items: [{ id: "audit-1", actorDisplayName: "Administradora", method: "GET", route: "/api/v1/admin/academies/a", statusCode: 403, decision: "Denied", correlationId: "corr-1", occurredAtUtc: "2026-11-04T00:00:00Z" }], page: 1, pageSize: 25, totalCount: 1, totalPages: 1 } }));

    render(<AdminAuditPage />);

    expect(await screen.findByText("Retención automática de capturas")).toBeTruthy();
    expect(screen.getByText("3")).toBeTruthy();
    expect(screen.getAllByText("Denegada")).toHaveLength(2);
    expect(screen.getByText("2,048 bytes")).toBeTruthy();
    expect(get).toHaveBeenCalledWith("/admin/audit/search?page=1&pageSize=25");
    expect(get).toHaveBeenCalledWith("/admin/audit/recording-retention?take=100");
  });

  it('sends only safe audit filters to the read-only query and can clear them', async () => {
    get.mockImplementation((url: string) => Promise.resolve({ data: url.includes('recording-retention') ? [] : { items: [], page: 1, pageSize: 25, totalCount: 0, totalPages: 0 } }));
    render(<AdminAuditPage />);
    await screen.findByText('Aún no hay operaciones auditadas con estos filtros.');
    get.mockClear();

    fireEvent.change(screen.getByLabelText('Buscar'), { target: { value: 'correlacion-1' } });
    fireEvent.change(screen.getByLabelText('Método'), { target: { value: 'POST' } });
    fireEvent.change(screen.getByLabelText('Decisión'), { target: { value: 'Denied' } });
    fireEvent.change(screen.getByLabelText('Estado HTTP'), { target: { value: '403x' } });
    fireEvent.click(screen.getByRole('button', { name: 'Buscar' }));

    await waitFor(() => expect(get).toHaveBeenCalledWith('/admin/audit/search?page=1&pageSize=25&search=correlacion-1&method=POST&statusCode=403&decision=Denied'));
    fireEvent.click(screen.getByRole('button', { name: 'Limpiar filtros' }));
    await waitFor(() => expect(get).toHaveBeenCalledWith('/admin/audit/search?page=1&pageSize=25'));
    expect(screen.getByLabelText('Buscar')).toHaveValue('');
    expect(screen.getByLabelText('Decisión')).toHaveValue('');
  });

  it('keeps retention evidence visible when the audit query fails', async () => {
    get.mockImplementation((url: string) => url.includes('recording-retention')
      ? Promise.resolve({ data: [{ id: 'retention-2', classroomRecordingId: 'recording-2', classroomSessionId: 'classroom-2', fragmentCount: 1, totalBytes: 512, expiredAtUtc: '2026-11-03T00:00:00Z', removedAtUtc: '2026-11-04T00:00:00Z' }] })
      : Promise.reject(new Error('Forbidden')));

    render(<AdminAuditPage />);

    expect(await screen.findByRole('alert')).toHaveTextContent('No se pudo consultar los eventos de auditoría.')
    expect(screen.getByText('classroom-2')).toBeTruthy()
    expect(feedback.error).toHaveBeenCalledWith('No se pudo cargar la auditoría', expect.stringContaining('Verifica tus permisos'))
  })
});
