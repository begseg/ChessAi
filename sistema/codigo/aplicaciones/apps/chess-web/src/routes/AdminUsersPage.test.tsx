import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { FeedbackProvider } from "../components/FeedbackDialog";
import { AdminUsersPage } from "./AdminUsersPage";

const { get, put, currentRoles } = vi.hoisted(() => ({
  get: vi.fn(),
  put: vi.fn(),
  currentRoles: vi.fn(() => ["Administrator"]),
}));
vi.mock("../infrastructure/http/apiClient", () => ({
  apiClient: { get, put },
}));
vi.mock("../app/hooks", () => ({
  useAppSelector: (selector: (state: unknown) => unknown) =>
    selector({ auth: { user: { roles: currentRoles() } } }),
}));

const page = {
  items: [
    {
      id: "user-1",
      email: "docente@local.test",
      displayName: "Docente Uno",
      userName: "docente.uno",
      avatarUrl: "/uploads/avatars/user-1/avatar.png",
      isEmailConfirmed: true,
      lastLoginAtUtc: "2026-11-02T00:00:00Z",
      isActive: true,
      roles: ["Player", "Teacher"],
      createdAtUtc: "2026-11-01T00:00:00Z",
    },
  ],
  page: 1,
  pageSize: 25,
  totalCount: 26,
  totalPages: 2,
};

describe("AdminUsersPage", () => {
  afterEach(() => {
    vi.clearAllMocks();
    currentRoles.mockReturnValue(["Administrator"]);
  });

  it("uses server-side page, role, state and sort filters instead of downloading a fixed user set", async () => {
    get.mockResolvedValue({ data: page });
    render(
      <FeedbackProvider>
        <AdminUsersPage />
      </FeedbackProvider>,
    );
    await screen.findByText("Docente Uno");
    expect(get).toHaveBeenCalledWith(
      "/admin/users?page=1&pageSize=25&sort=created_desc",
    );

    fireEvent.change(screen.getByRole("combobox", { name: "Filtrar rol" }), {
      target: { value: "Teacher" },
    });
    await waitFor(() =>
      expect(get).toHaveBeenCalledWith(
        "/admin/users?page=1&pageSize=25&sort=created_desc&role=Teacher",
      ),
    );
    fireEvent.change(screen.getByRole("combobox", { name: "Filtrar estado" }), {
      target: { value: "true" },
    });
    await waitFor(() =>
      expect(get).toHaveBeenCalledWith(
        "/admin/users?page=1&pageSize=25&sort=created_desc&role=Teacher&active=true",
      ),
    );
    fireEvent.click(screen.getByRole("button", { name: "Siguiente" }));
    await waitFor(() =>
      expect(get).toHaveBeenCalledWith(
        "/admin/users?page=2&pageSize=25&sort=created_desc&role=Teacher&active=true",
      ),
    );
  });

  it("requires explicit acknowledgement before committing a role assignment", async () => {
    get.mockResolvedValue({ data: page });
    render(
      <FeedbackProvider>
        <AdminUsersPage />
      </FeedbackProvider>,
    );
    await screen.findByText("Docente Uno");
    fireEvent.click(screen.getByText("Docente Uno").closest("tr")!);
    const save = screen.getByRole("button", { name: "Guardar roles" });
    expect(save).toBeDisabled();
    fireEvent.click(
      screen.getByRole("checkbox", { name: /Confirmo que revisé/i }),
    );
    expect(save).not.toBeDisabled();
  });

  it("muestra los datos administrativos de identidad sin exponer secretos", async () => {
    get.mockResolvedValue({ data: page });
    render(
      <FeedbackProvider>
        <AdminUsersPage />
      </FeedbackProvider>,
    );
    await screen.findByText("Docente Uno");
    expect(screen.getByText("@docente.uno · docente@local.test")).toBeTruthy();
    fireEvent.click(screen.getByText("Docente Uno").closest("tr")!);
    expect(screen.getByText("Correo confirmado")).toBeTruthy();
    expect(screen.getByText("Confirmado")).toBeTruthy();
    expect(screen.getByText("Último acceso")).toBeTruthy();
    expect(
      screen.getByRole("img", { name: "Foto de perfil de Docente Uno" }),
    ).toBeTruthy();
    expect(screen.queryByText(/contraseña/i)).toBeNull();
  });

  it("requires a suspension reason before deactivating an account", async () => {
    get.mockResolvedValue({ data: page });
    render(
      <FeedbackProvider>
        <AdminUsersPage />
      </FeedbackProvider>,
    );
    await screen.findByText("Docente Uno");
    fireEvent.click(screen.getByText("Docente Uno").closest("tr")!);
    const deactivate = screen.getByRole("button", {
      name: "Desactivar cuenta",
    });
    expect(deactivate).toBeDisabled();
    fireEvent.change(screen.getByLabelText("Motivo de suspensión"), {
      target: { value: "Incumplimiento de normas" },
    });
    expect(deactivate).not.toBeDisabled();
  });

  it("keeps account and role changes unavailable for a users_select-only role", async () => {
    currentRoles.mockReturnValue(["OperationsAssistant"]);
    get.mockResolvedValue({ data: page });
    render(
      <FeedbackProvider>
        <AdminUsersPage />
      </FeedbackProvider>,
    );
    await screen.findByText("Docente Uno");
    fireEvent.click(screen.getByText("Docente Uno").closest("tr")!);
    expect(screen.getByText("Acceso de consulta")).toBeTruthy();
    expect(
      screen.queryByRole("button", {
        name: /Desactivar cuenta|Activar cuenta/,
      }),
    ).toBeNull();
    expect(screen.queryByRole("button", { name: "Guardar roles" })).toBeNull();
  });
});
