import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { afterEach, describe, expect, it, vi } from "vitest";
import { AdminClassroomOverviewPage } from "./AdminClassroomOverviewPage";

const { get } = vi.hoisted(() => ({
  get: vi.fn<(path: string) => Promise<{ data: unknown }>>(),
}));
vi.mock("../infrastructure/http/apiClient", () => ({ apiClient: { get } }));

const overview = [
  {
    sessionId: "session-1",
    academyId: "academy-1",
    academyName: "Academia Norte",
    ownerUserId: "owner-1",
    ownerDisplayName: "Ana Propietaria",
    ownerUserName: "ana@example.test",
    courseId: "course-1",
    courseCode: "INI",
    courseName: "Ajedrez inicial",
    offeringId: "offering-1",
    offeringName: "Grupo mañana",
    teacherUserId: "teacher-1",
    teacherDisplayName: "Docente Uno",
    startsAtUtc: "2026-11-26T15:00:00Z",
    endsAtUtc: "2026-11-26T16:00:00Z",
    status: "Open",
    transmissionActive: true,
    enrolledStudents: 1,
    attendedStudents: 1,
    meetingUrl: "",
  },
  {
    sessionId: "session-2",
    academyId: "academy-2",
    academyName: "Academia Sur",
    ownerUserId: "owner-2",
    ownerDisplayName: "Bruno Propietario",
    ownerUserName: "bruno@example.test",
    courseId: "course-2",
    courseCode: "AVA",
    courseName: "Ajedrez avanzado",
    offeringId: "offering-2",
    offeringName: "Grupo noche",
    teacherUserId: "teacher-2",
    teacherDisplayName: "Docente Dos",
    startsAtUtc: "2026-11-27T01:00:00Z",
    endsAtUtc: "2026-11-27T02:00:00Z",
    status: "Scheduled",
    transmissionActive: false,
    enrolledStudents: 0,
    attendedStudents: 0,
    meetingUrl: "",
  },
];

afterEach(() => get.mockReset());

describe("AdminClassroomOverviewPage", () => {
  it("shows only the classroom list and filters it without configuration actions", async () => {
    get.mockResolvedValueOnce({ data: overview });
    render(<MemoryRouter><AdminClassroomOverviewPage /></MemoryRouter>);
    expect(await screen.findByText("Academia Norte")).toBeTruthy();
    expect(screen.getByText("Academia Sur")).toBeTruthy();
    expect(screen.queryByText(/Gestionar academia/i)).toBeNull();
    expect(screen.queryByRole("link", { name: /Gestionar/i })).toBeNull();
    fireEvent.change(screen.getByRole("searchbox", { name: "Propietario" }), {
      target: { value: "ana" },
    });
    expect(screen.getByText("Academia Norte")).toBeTruthy();
    expect(screen.queryByText("Academia Sur")).toBeNull();
  });

  it("opens an informational detail with enrollments and no management controls", async () => {
    get.mockImplementation((path) => {
      if (path === "/admin/academies/classroom-overview")
        return Promise.resolve({ data: overview });
      if (
        path === "/admin/academies/academy-1/offerings/offering-1/enrollments"
      )
        return Promise.resolve({
          data: [
            {
              id: "enrollment-1",
              studentUserId: "student-1",
              studentName: "Alumno Uno",
              studentEmail: "alumno@example.test",
              status: "Active",
              amount: 10,
              availableSessions: 3,
              createdAtUtc: "2026-11-20T15:00:00Z",
            },
          ],
        });
      return Promise.reject(new Error(`Unexpected GET ${path}`));
    });
    render(<MemoryRouter><AdminClassroomOverviewPage /></MemoryRouter>);
    fireEvent.click((await screen.findByText("Academia Norte")).closest("tr")!);
    expect(
      await screen.findByRole("dialog", { name: "Ajedrez inicial" }),
    ).toBeTruthy();
    expect(await screen.findByText("Alumno Uno")).toBeTruthy();
    expect(screen.getByText("alumno@example.test")).toBeTruthy();
    expect(
      screen.queryByRole("button", {
        name: /Registrar|Suspender|Cancelar matrícula|Editar/i,
      }),
    ).toBeNull();
    await waitFor(() =>
      expect(get).toHaveBeenCalledWith(
        "/admin/academies/academy-1/offerings/offering-1/enrollments",
      ),
    );
  });

  it("directs an empty classroom list to assigned courses that still need scheduling", async () => {
    get.mockResolvedValueOnce({ data: [] });
    render(<MemoryRouter><AdminClassroomOverviewPage /></MemoryRouter>);

    expect(await screen.findByText("Aún no hay clases virtuales programadas para tu alcance.")).toBeTruthy();
    expect(screen.getByText(/grupos asignados sin sesiones/i)).toBeTruthy();
    expect(screen.getByRole("link", { name: "Ir a Mis cursos" })).toHaveAttribute("href", "/admin/mis-cursos");
  });
});
