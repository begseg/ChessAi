import { fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { FeedbackProvider } from "../components/FeedbackDialog";
import { AdminRolesPage } from "./AdminRolesPage";

const { get, put } = vi.hoisted(() => ({ get: vi.fn(), put: vi.fn() }));
vi.mock("../infrastructure/http/apiClient", () => ({
  apiClient: { get, put },
}));

const teacherRole = {
  code: "Teacher",
  name: "Docente",
  description: "Opera docencia.",
  isBaseRole: false,
  memberCount: 1,
};
const teacher = {
  id: "teacher-1",
  displayName: "Docente Uno",
  email: "docente@local.test",
  isActive: true,
  roles: ["Player", "General", "Teacher"],
  createdAtUtc: "2026-11-01T00:00:00Z",
};

describe("AdminRolesPage", () => {
  afterEach(() => vi.clearAllMocks());

  it("muestra catálogo, miembros y accesos del rol en recorrido separado", async () => {
    get.mockImplementation((path: string) =>
      path === "/admin/security/roles"
        ? Promise.resolve({ data: [teacherRole] })
        : Promise.resolve({
            data: {
              ...teacherRole,
              members: [teacher],
              accesses: ["Teaching: Read, Operate"],
            },
          }),
    );
    render(
      <FeedbackProvider>
        <AdminRolesPage />
      </FeedbackProvider>,
    );
    await screen.findByText("Docente");
    fireEvent.click(screen.getByText("Docente").closest("tr")!);
    expect(await screen.findByText("Usuarios del rol")).toBeTruthy();
    expect(screen.getByText("Teaching: Read, Operate")).toBeTruthy();
    expect(screen.getByText("Docente Uno")).toBeTruthy();
  });

  it("actualiza membresía por la ruta de rol y luego refresca el detalle", async () => {
    const candidate = {
      ...teacher,
      id: "teacher-2",
      displayName: "Docente Dos",
      email: "dos@local.test",
      roles: ["Player", "General"],
    };
    get.mockImplementation((path: string) => {
      if (path === "/admin/security/roles")
        return Promise.resolve({ data: [teacherRole] });
      if (path === "/admin/security/roles/Teacher")
        return Promise.resolve({
          data: { ...teacherRole, members: [teacher], accesses: [] },
        });
      return Promise.resolve({ data: { items: [candidate] } });
    });
    put.mockResolvedValue({
      data: { ...candidate, roles: [...candidate.roles, "Teacher"] },
    });
    render(
      <FeedbackProvider>
        <AdminRolesPage />
      </FeedbackProvider>,
    );
    await screen.findByText("Docente");
    fireEvent.click(screen.getByText("Docente").closest("tr")!);
    await screen.findByText("Usuarios del rol");
    fireEvent.change(screen.getByLabelText("Buscar usuario"), {
      target: { value: "Dos" },
    });
    fireEvent.click(screen.getByRole("button", { name: "Buscar" }));
    expect(await screen.findByText("Docente Dos")).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Asignar" }));
    expect(put).toHaveBeenCalledWith(
      "/admin/security/roles/Teacher/members/teacher-2",
      { isMember: true },
    );
  });
});
