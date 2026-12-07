import {
  cleanup,
  fireEvent,
  render,
  screen,
  waitFor,
} from "@testing-library/react";
import { Provider } from "react-redux";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { afterEach, describe, expect, it, vi } from "vitest";
import { store } from "../app/store";
import {
  sessionExpired,
  sessionProfileUpdated,
} from "../features/auth/authSlice";
import { AdminAcademiesPage } from "./AdminAcademiesPage";

const { feedback, get, put, post } = vi.hoisted(() => ({
  feedback: { error: vi.fn(), success: vi.fn(), confirm: vi.fn() },
  get: vi.fn(),
  put: vi.fn(),
  post: vi.fn(),
}));

vi.mock("axios", () => ({
  isAxiosError: (value: unknown) =>
    Boolean((value as { isAxiosError?: boolean })?.isAxiosError),
}));
vi.mock("../components/FeedbackDialog", () => ({
  useFeedback: () => feedback,
}));
vi.mock("../infrastructure/http/apiClient", () => ({
  apiClient: { get, put, post },
  setAccessToken: vi.fn(),
}));

const academy = {
  id: "academy-1",
  code: "000001",
  name: "Academia original",
  description: "",
  websiteUrl: "",
  mobilePhone: "",
  contactEmail: "",
  contactPhone: "",
  owner: {
    id: "owner-1",
    displayName: "Propietario ChessFace",
    userName: "owner.chessface",
  },
};
const detail = (name: string, revision: number) => ({
  ...academy,
  name,
  createdAtUtc: "2026-11-04T00:00:00Z",
  revision,
  owner: {
    id: "owner-1",
    displayName: "Propietario ChessFace",
    userName: "owner.chessface",
  },
  paymentProfile: {
    accountHolder: "",
    accountNumber: "",
    interbankCode: "",
    binanceWallet: "",
  },
});
const tournamentConfiguration = {
  variants: [
    { code: "standard", name: "Estándar", allowsCustomFen: false },
    {
      code: "handicap",
      name: "Posición personalizada / Hándicap",
      allowsCustomFen: true,
    },
  ],
  modes: [
    {
      id: "mode-rapid",
      code: "rapid",
      name: "Rápida",
      timeControls: [
        {
          id: "pace-10-0",
          label: "10 + 0",
          initialMinutes: 10,
          incrementSeconds: 0,
        },
      ],
    },
    {
      id: "mode-blitz",
      code: "blitz",
      name: "Blitz",
      timeControls: [
        {
          id: "pace-3-2",
          label: "3 + 2",
          initialMinutes: 3,
          incrementSeconds: 2,
        },
      ],
    },
  ],
};

const renderPage = (route = "/admin/academias") => {
  store.dispatch(
    sessionProfileUpdated({
      userId: "admin-1",
      email: "admin@local.test",
      displayName: "Administración",
      roles: ["Administrator"],
    }),
  );
  return render(
    <MemoryRouter initialEntries={[route]}>
      <Provider store={store}>
        <Routes>
          <Route path="/admin/academias" element={<AdminAcademiesPage />} />
          <Route
            path="/admin/academias/:academyId"
            element={<AdminAcademiesPage />}
          />
          <Route
            path="/admin/academias/:academyId/:tab"
            element={<AdminAcademiesPage />}
          />
        </Routes>
      </Provider>
    </MemoryRouter>,
  );
};

const openAcademy = (name: string) => {
  const row = screen.getByText(name, { selector: "strong" }).closest("tr");
  if (!row) throw new Error(`No se encontró la fila de ${name}`);
  fireEvent.click(row);
};

afterEach(() => {
  cleanup();
  store.dispatch(sessionExpired());
  get.mockReset();
  put.mockReset();
  post.mockReset();
  feedback.error.mockReset();
  feedback.success.mockReset();
  feedback.confirm.mockReset();
});

describe("AdminAcademiesPage", () => {
  it("shows the academy owner in the grid instead of contact data, as in legacy", async () => {
    get.mockImplementation((path: string) => {
      if (path === "/admin/academies")
        return Promise.resolve({ data: [academy] });
      if (path === "/admin/reference/countries")
        return Promise.resolve({ data: [] });
      throw new Error(`Unexpected GET ${path}`);
    });

    renderPage();

    expect(
      await screen.findByRole("columnheader", { name: "Propietario" }),
    ).toBeTruthy();
    expect(screen.queryByRole("columnheader", { name: "Contacto" })).toBeNull();
    expect(screen.getByText("Propietario ChessFace")).toBeTruthy();
    expect(screen.getByText("owner.chessface")).toBeTruthy();
  });

  it("reloads the current profile after a stale concurrent edit instead of overwriting it", async () => {
    let detailReads = 0;
    get.mockImplementation((path: string) => {
      if (path === "/admin/academies")
        return Promise.resolve({ data: [academy] });
      if (path === "/admin/reference/countries")
        return Promise.resolve({ data: [] });
      if (path === `/admin/academies/${academy.id}`)
        return Promise.resolve({
          data:
            detailReads++ < 2
              ? detail("Academia original", 1)
              : detail("Academia desde otra sesión", 2),
        });
      throw new Error(`Unexpected GET ${path}`);
    });
    put.mockRejectedValue({ isAxiosError: true, response: { status: 409 } });

    renderPage();

    await waitFor(() => expect(screen.getByText(academy.name)).toBeTruthy());
    openAcademy(academy.name);
    fireEvent.click(
      await screen.findByRole("button", { name: "Editar academia" }),
    );
    await waitFor(() =>
      expect(
        screen.getByRole("heading", { name: "Editar Academia original" }),
      ).toBeTruthy(),
    );
    expect(screen.getByLabelText("Código")).toHaveValue("000001");
    expect(
      (screen.getByLabelText("Fecha de creación") as HTMLInputElement).value,
    ).not.toBe("");
    expect(screen.getByLabelText("Revisión")).toHaveValue("1");
    fireEvent.change(screen.getByLabelText("Nombre"), {
      target: { value: "Edición obsoleta" },
    });
    fireEvent.click(screen.getByRole("button", { name: "Guardar cambios" }));

    await waitFor(() =>
      expect(put).toHaveBeenCalledWith(
        `/admin/academies/${academy.id}`,
        expect.objectContaining({
          expectedRevision: 1,
          name: "Edición obsoleta",
        }),
      ),
    );
    await waitFor(() =>
      expect(feedback.error).toHaveBeenCalledWith(
        "La academia cambió en otra sesión",
        expect.stringContaining("recargó"),
      ),
    );
    expect(
      await screen.findByDisplayValue("Academia desde otra sesión"),
    ).toBeTruthy();
  });

  it("does not render stale external academy media from either the grid or the detail", async () => {
    const managedId = "11111111-1111-1111-1111-111111111111";
    const unsafeAcademy = {
      ...academy,
      id: managedId,
      logoPath: "https://untrusted.example/logo.png",
    };
    const unsafeDetail = {
      ...detail("Academia original", 1),
      ...unsafeAcademy,
      bannerPath: "https://untrusted.example/banner.png",
    };
    get.mockImplementation((path: string) => {
      if (path === "/admin/academies")
        return Promise.resolve({ data: [unsafeAcademy] });
      if (path === "/admin/reference/countries")
        return Promise.resolve({ data: [] });
      if (path === `/admin/academies/${managedId}`)
        return Promise.resolve({ data: unsafeDetail });
      throw new Error(`Unexpected GET ${path}`);
    });

    const view = renderPage();

    await waitFor(() =>
      expect(screen.getByText(unsafeAcademy.name)).toBeTruthy(),
    );
    expect(
      view.container.querySelector(
        'img[src="https://untrusted.example/logo.png"]',
      ),
    ).toBeNull();
    openAcademy(unsafeAcademy.name);
    await screen.findByLabelText("Detalle de academia");
    expect(
      view.container.querySelector(
        'img[src="https://untrusted.example/logo.png"]',
      ),
    ).toBeNull();
    expect(
      view.container.querySelector(
        'img[src="https://untrusted.example/banner.png"]',
      ),
    ).toBeNull();
  });

  it("does not render a stale unsafe academy website link from client state", async () => {
    const unsafeDetail = {
      ...detail("Academia original", 1),
      websiteUrl: "javascript:alert(1)",
    };
    get.mockImplementation((path: string) => {
      if (path === "/admin/academies")
        return Promise.resolve({ data: [academy] });
      if (path === "/admin/reference/countries")
        return Promise.resolve({ data: [] });
      if (path === `/admin/academies/${academy.id}`)
        return Promise.resolve({ data: unsafeDetail });
      throw new Error(`Unexpected GET ${path}`);
    });

    const view = renderPage();

    await waitFor(() => expect(screen.getByText(academy.name)).toBeTruthy());
    openAcademy(academy.name);
    await screen.findByLabelText("Detalle de academia");
    expect(
      view.container.querySelector('a[href="javascript:alert(1)"]'),
    ).toBeNull();
  });

  it("changes publication with the revision loaded from the protected academy detail", async () => {
    const published = { ...detail("Academia original", 4), isActive: true };
    const withdrawn = { ...published, revision: 5, isActive: false };
    get.mockImplementation((path: string) => {
      if (path === "/admin/academies")
        return Promise.resolve({ data: [{ ...academy, isActive: true }] });
      if (path === "/admin/reference/countries")
        return Promise.resolve({ data: [] });
      if (path === `/admin/academies/${academy.id}`)
        return Promise.resolve({ data: published });
      throw new Error(`Unexpected GET ${path}`);
    });
    put.mockResolvedValue({ data: withdrawn });

    renderPage();

    await waitFor(() => expect(screen.getByText(academy.name)).toBeTruthy());
    openAcademy(academy.name);
    await screen.findByRole("button", { name: "Retirar del catálogo" });
    fireEvent.click(
      screen.getByRole("button", { name: "Retirar del catálogo" }),
    );

    await waitFor(() =>
      expect(put).toHaveBeenCalledWith(
        `/admin/academies/${academy.id}/publication`,
        { isActive: false, expectedRevision: 4 },
      ),
    );
    await waitFor(() =>
      expect(screen.getByText("Retirada del catálogo")).toBeTruthy(),
    );
  });

  it("selects several academies without opening them and archives the selection with each protected revision", async () => {
    const second = {
      ...academy,
      id: "academy-2",
      code: "000002",
      name: "Academia secundaria",
      isActive: true,
    };
    const first = { ...academy, isActive: true };
    let listReads = 0;
    get.mockImplementation((path: string) => {
      if (path === "/admin/academies") {
        listReads += 1;
        return Promise.resolve({
          data: listReads === 1 ? [first, second] : [],
        });
      }
      if (path === "/admin/reference/countries")
        return Promise.resolve({ data: [] });
      if (path === `/admin/academies/${first.id}`)
        return Promise.resolve({
          data: { ...detail(first.name, 3), isActive: true },
        });
      if (path === `/admin/academies/${second.id}`)
        return Promise.resolve({
          data: {
            ...detail(second.name, 7),
            id: second.id,
            code: second.code,
            isActive: true,
          },
        });
      throw new Error(`Unexpected GET ${path}`);
    });
    feedback.confirm.mockResolvedValue(true);
    put.mockResolvedValue({ data: {} });

    renderPage();

    await screen.findByText(first.name);
    const selection = screen.getAllByRole("checkbox", {
      name: /Seleccionar academia/i,
    });
    fireEvent.click(selection[0]);
    fireEvent.click(selection[1]);
    expect(screen.queryByLabelText("Detalle de academia")).toBeNull();
    fireEvent.click(screen.getByRole("button", { name: "Archivar (2)" }));

    await waitFor(() => expect(put).toHaveBeenCalledTimes(2));
    expect(put).toHaveBeenCalledWith(
      `/admin/academies/${first.id}/publication`,
      { isActive: false, expectedRevision: 3 },
    );
    expect(put).toHaveBeenCalledWith(
      `/admin/academies/${second.id}/publication`,
      { isActive: false, expectedRevision: 7 },
    );
    expect(feedback.success).toHaveBeenCalledWith(
      "Academias archivadas",
      "2 academia(s) fueron retiradas del catálogo público.",
    );
  });

  it("opens the academy workspace with legacy parent tabs and preserves a deep tab route", async () => {
    get.mockImplementation((path: string) => {
      if (path === "/admin/academies")
        return Promise.resolve({ data: [academy] });
      if (path === "/admin/reference/countries")
        return Promise.resolve({ data: [] });
      if (path === `/admin/academies/${academy.id}`)
        return Promise.resolve({ data: detail("Academia original", 1) });
      if (path === `/admin/academies/${academy.id}/courses`)
        return Promise.resolve({
          data: [
            {
              id: "course-1",
              code: "CUR001",
              name: "Curso base",
              description: "Introducción",
              isActive: true,
            },
          ],
        });
      throw new Error(`Unexpected GET ${path}`);
    });

    renderPage(`/admin/academias/${academy.id}/cursos`);

    expect(
      await screen.findByRole("tablist", { name: "Secciones de la academia" }),
    ).toBeTruthy();
    expect(screen.getByRole("tab", { name: "Cursos" })).toHaveAttribute(
      "aria-selected",
      "true",
    );
    expect(await screen.findByText("Curso base")).toBeTruthy();
    fireEvent.click(screen.getByRole("tab", { name: "Información general" }));
    expect(
      await screen.findByText("Propietario ChessFace (owner.chessface)"),
    ).toBeTruthy();
    fireEvent.click(screen.getByRole("tab", { name: "Alumnos" }));
    expect(
      await screen.findByRole("tabpanel", { name: "Alumnos" }),
    ).toBeTruthy();
    fireEvent.click(screen.getByRole("tab", { name: "Torneos" }));
    expect(
      await screen.findByRole("tabpanel", { name: "Torneos" }),
    ).toBeTruthy();
  });

  it("groups tournament creation fields into responsive business sections", async () => {
    get.mockImplementation((path: string) => {
      if (path === "/admin/academies")
        return Promise.resolve({ data: [academy] });
      if (path === "/admin/reference/countries")
        return Promise.resolve({ data: [] });
      if (path === `/admin/academies/${academy.id}`)
        return Promise.resolve({ data: detail("Academia original", 1) });
      if (path === `/admin/academies/${academy.id}/courses`)
        return Promise.resolve({ data: [] });
      if (path === `/admin/academies/${academy.id}/tournaments`)
        return Promise.resolve({ data: [] });
      if (
        path ===
        `/admin/academies/${academy.id}/tournaments/configuration`
      )
        return Promise.resolve({ data: tournamentConfiguration });
      throw new Error(`Unexpected GET ${path}`);
    });

    renderPage(`/admin/academias/${academy.id}/torneos`);

    fireEvent.click(
      await screen.findByRole("button", { name: "Nuevo torneo" }),
    );

    expect(
      screen.getByRole("group", { name: "Datos generales" }),
    ).toBeTruthy();
    expect(
      screen.getByRole("group", { name: "Programación" }),
    ).toBeTruthy();
    expect(
      screen.getByRole("group", { name: "Partida" }),
    ).toBeTruthy();
    expect(
      screen.getByRole("group", { name: "Participantes" }),
    ).toBeTruthy();
    expect(screen.getByRole("group", { name: "Reglas" })).toBeTruthy();
    expect(
      screen.getByRole("group", { name: "Modalidad y ritmo" }),
    ).toBeTruthy();
    expect(screen.getByLabelText("Código")).toBeDisabled();
    expect(screen.getByLabelText("Mínimo de racha")).toBeTruthy();
    expect(screen.queryByLabelText("Rondas")).toBeNull();
    await waitFor(() =>
      expect(screen.getByLabelText("Modalidad")).toHaveValue("rapid"),
    );
    fireEvent.change(screen.getByLabelText("Tipo"), {
      target: { value: "Swiss" },
    });
    expect(screen.getByLabelText("Rondas")).toBeTruthy();
    expect(screen.queryByLabelText("Mínimo de racha")).toBeNull();
    fireEvent.change(screen.getByLabelText("Variante"), {
      target: { value: "handicap" },
    });
    expect(screen.getByLabelText("Posición inicial FEN (opcional)")).toBeTruthy();
    fireEvent.change(screen.getByLabelText("Modalidad"), {
      target: { value: "blitz" },
    });
    expect(screen.getByLabelText("Ritmo")).toHaveValue("pace-3-2");
    expect(screen.getByRole("button", { name: "Cancelar" })).toBeTruthy();
    expect(
      screen.getByRole("button", { name: "Crear torneo" }),
    ).toBeTruthy();
  });

  it("keeps the three legacy information sections, managed media and ChessFace contact read-only in the academy workspace", async () => {
    const managedId = "11111111-1111-1111-1111-111111111111";
    const workspaceAcademy = {
      ...detail("Academia original", 1),
      id: managedId,
      logoPath: "/uploads/academies/11111111111111111111111111111111/logo.png",
      bannerPath:
        "/uploads/academies/11111111111111111111111111111111/banner.png",
      paymentProfile: {
        accountHolder: "Chess Academy SAC",
        accountNumber: "123456789",
        interbankCode: "00212345678901234567",
        binanceWallet: "wallet-local",
      },
      systemContact: {
        name: "Contacto ChessFace",
        mobilePhone: "999111222",
        email: "contacto@chessface.local",
      },
    };
    get.mockImplementation((path: string) => {
      if (path === "/admin/academies")
        return Promise.resolve({ data: [{ ...academy, id: managedId }] });
      if (path === "/admin/reference/countries")
        return Promise.resolve({ data: [] });
      if (path === `/admin/academies/${managedId}`)
        return Promise.resolve({ data: workspaceAcademy });
      if (path === `/admin/academies/${managedId}/courses`)
        return Promise.resolve({ data: [] });
      throw new Error(`Unexpected GET ${path}`);
    });

    renderPage(`/admin/academias/${managedId}/informacion`);

    expect(
      await screen.findByRole("heading", { name: "Información general" }),
    ).toBeTruthy();
    expect(
      screen.getByRole("heading", { name: "Información de cuenta bancaria" }),
    ).toBeTruthy();
    expect(
      screen.getByRole("heading", { name: "Información ChessFace" }),
    ).toBeTruthy();
    expect(screen.getByText("Contacto ChessFace")).toBeTruthy();
    expect(screen.getByAltText("Logo de Academia original")).toHaveAttribute(
      "src",
      expect.stringContaining(
        "/uploads/academies/11111111111111111111111111111111/logo",
      ),
    );
    expect(screen.getByAltText("Portada de Academia original")).toHaveAttribute(
      "src",
      expect.stringContaining(
        "/uploads/academies/11111111111111111111111111111111/banner",
      ),
    );
  });

  it("creates and exposes course children from the academy workspace", async () => {
    const courses = [
      {
        id: "course-1",
        code: "CUR001",
        name: "Curso base",
        description: "Introducción",
        isActive: true,
      },
    ];
    const offerings = [
      {
        id: "offering-1",
        academyId: academy.id,
        courseId: "course-1",
        teacherUserId: "teacher-1",
        name: "Grupo mañana",
        description: "Primera edición",
        startsAtUtc: "2026-11-20T14:00:00Z",
        endsAtUtc: "2026-12-20T14:00:00Z",
        amount: 80,
        sessionCount: 4,
        capacity: 20,
        schedule: "Sábados",
        status: "Open",
        isPublic: true,
        paymentMode: "OneTime",
        paymentFrequency: null,
        paymentFrequencyUnit: null,
        meetingLink: null,
        sessionState: "Inactive",
        classroomMode: "Free",
        classroomAvailableFromUtc: "2026-11-20T15:00:00Z",
      },
    ];
    get.mockImplementation((path: string) => {
      if (path === "/admin/academies")
        return Promise.resolve({ data: [academy] });
      if (path === "/admin/reference/countries")
        return Promise.resolve({ data: [] });
      if (path === `/admin/academies/${academy.id}`)
        return Promise.resolve({ data: detail("Academia original", 1) });
      if (path === `/admin/academies/${academy.id}/courses`)
        return Promise.resolve({ data: courses });
      if (path === `/admin/academies/${academy.id}/courses/course-1/offerings`)
        return Promise.resolve({ data: offerings });
      if (path === `/admin/academies/${academy.id}/offering-teachers`)
        return Promise.resolve({
          data: [
            {
              id: "teacher-1",
              displayName: "Docente Demo",
              email: "docente@example.test",
            },
          ],
        });
      throw new Error(`Unexpected GET ${path}`);
    });
    post.mockImplementation(
      (
        path: string,
        body: { code: string; name: string; description: string },
      ) => {
        expect(path).toBe(`/admin/academies/${academy.id}/courses`);
        courses.push({
          id: "course-2",
          ...body,
          code: "000002",
          isActive: true,
        });
        return Promise.resolve({ data: courses[1] });
      },
    );

    renderPage(`/admin/academias/${academy.id}/cursos`);
    await screen.findByText("Curso base");
    fireEvent.click(screen.getByRole("button", { name: "Nuevo curso" }));
    expect(screen.getByLabelText("Código")).toHaveValue("Se genera al guardar");
    expect(screen.getByLabelText("Código")).toHaveAttribute("readonly");
    fireEvent.change(screen.getByLabelText("Nombre"), {
      target: { value: "Táctica inicial" },
    });
    fireEvent.click(screen.getByRole("button", { name: "Crear curso" }));
    await waitFor(() =>
      expect(post).toHaveBeenCalledWith(
        `/admin/academies/${academy.id}/courses`,
        { code: "", name: "Táctica inicial", description: "" },
      ),
    );
    expect(await screen.findByText("Táctica inicial")).toBeTruthy();
    fireEvent.click(screen.getByText("Curso base").closest("tr")!);
    expect(
      await screen.findByRole("tablist", { name: "Secciones del curso" }),
    ).toBeTruthy();
    expect(
      screen.getByRole("tab", { name: "Grupos y ofertas" }),
    ).toHaveAttribute("aria-selected", "true");
    expect(
      await screen.findByRole("heading", { name: "Elige un grupo ofertado" }),
    ).toBeTruthy();
    expect(
      screen.queryByRole("heading", { name: "Nuevo grupo ofertado" }),
    ).toBeNull();
    expect(
      screen.queryByRole("button", { name: "Editar grupo ofertado" }),
    ).toBeNull();
    expect(
      screen.queryByRole("button", { name: "Retirar oferta del catálogo" }),
    ).toBeNull();
    expect(screen.queryByRole("button", { name: "Cerrar oferta" })).toBeNull();
    fireEvent.click(screen.getByText("Grupo mañana").closest("tr")!);
    expect(
      await screen.findByRole("region", { name: "Detalle de Grupo mañana" }),
    ).toBeTruthy();
    expect(
      screen.queryByRole("heading", { name: "Elige un grupo ofertado" }),
    ).toBeNull();
    expect(
      screen.queryByRole("columnheader", { name: "Grupo ofertado" }),
    ).toBeNull();
    for (const label of [
      "Identificador del grupo",
      "Nombre",
      "Academia",
      "Curso",
      "Docente",
      "Identificador del docente",
      "Descripción",
      "Inicio",
      "Horario",
      "Monto",
      "Modalidad de pago",
      "Frecuencia de pago",
      "Unidad de frecuencia",
      "Sesiones",
      "Modalidad del aula",
      "Cupo",
      "Estado de la oferta",
      "Catálogo",
      "Aula",
      "Enlace configurado",
    ]) {
      expect(screen.getByText(label)).toBeTruthy();
    }
    expect(
      screen.getByText("Docente Demo · docente@example.test"),
    ).toBeTruthy();
    expect(screen.getByText("Único")).toBeTruthy();
    expect(screen.getByText("Pública")).toBeTruthy();
    expect(screen.getByText("Inicio libre del docente")).toBeTruthy();
    expect(screen.getByText("No configurado")).toBeTruthy();
    expect(screen.getByRole("link", { name: "Configurar aula" })).toBeTruthy();
    expect(
      screen.getByRole("button", { name: "Retirar del catálogo" }),
    ).toBeTruthy();
    expect(screen.getByRole("button", { name: "Cerrar oferta" })).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Volver a grupos" }));
    expect(
      await screen.findByRole("heading", { name: "Elige un grupo ofertado" }),
    ).toBeTruthy();
    expect(
      screen.getByRole("columnheader", { name: "Grupo ofertado" }),
    ).toBeTruthy();
    expect(
      screen.queryByRole("region", { name: "Detalle de Grupo mañana" }),
    ).toBeNull();
    fireEvent.click(screen.getByRole("button", { name: "Nuevo grupo" }));
    const modePicker = screen.getByRole("radiogroup", { name: "Modalidad del aula virtual" });
    const conditions = screen.getByRole("group", { name: "Condiciones y acceso" });
    expect(modePicker).toBeTruthy();
    expect(modePicker.compareDocumentPosition(conditions) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(screen.getByRole("radio", { name: /Sesiones programadas/ })).toBeChecked();
    expect(screen.getByLabelText("Horario")).toBeTruthy();
    expect(screen.getByLabelText("Vigencia del grupo desde *")).toBeTruthy();
    expect(screen.getByLabelText("Vigencia del grupo hasta *")).toBeTruthy();
    fireEvent.click(screen.getByRole("radio", { name: /Inicio libre del docente/ }));
    expect(screen.getByLabelText("Vigencia del grupo desde *")).toBeTruthy();
    expect(screen.queryByLabelText("Vigencia del grupo hasta *")).toBeNull();
    expect(screen.queryByLabelText("Disponible para el docente desde *")).toBeNull();
    expect(screen.getByLabelText("Horario")).not.toBeRequired();
    expect(screen.getByText(/El alumno no puede ingresar ni ver el contenido/)).toBeTruthy();
  });

  it("groups academy enrollments by student and exposes the enrollment record contextually", async () => {
    const enrollments = [
      {
        id: "enrollment-1",
        academyId: academy.id,
        courseId: "course-1",
        courseCode: "CUR001",
        courseName: "Curso base",
        offeringId: "offering-1",
        offeringName: "Grupo mañana",
        studentUserId: "student-1",
        studentName: "Ana Alumna",
        studentEmail: "ana@example.test",
        status: "Active",
        amount: 80,
        availableSessions: 4,
        createdAtUtc: "2026-11-10T00:00:00Z",
      },
      {
        id: "enrollment-2",
        academyId: academy.id,
        courseId: "course-2",
        courseCode: "CUR002",
        courseName: "Táctica",
        offeringId: "offering-2",
        offeringName: "Grupo tarde",
        studentUserId: "student-1",
        studentName: "Ana Alumna",
        studentEmail: "ana@example.test",
        status: "Pending",
        amount: 100,
        availableSessions: 0,
        createdAtUtc: "2026-11-09T00:00:00Z",
      },
    ];
    get.mockImplementation((path: string) => {
      if (path === "/admin/academies")
        return Promise.resolve({ data: [academy] });
      if (path === "/admin/reference/countries")
        return Promise.resolve({ data: [] });
      if (path === `/admin/academies/${academy.id}`)
        return Promise.resolve({ data: detail("Academia original", 1) });
      if (path === `/admin/academies/${academy.id}/courses`)
        return Promise.resolve({ data: [] });
      if (path === `/admin/academies/${academy.id}/students`)
        return Promise.resolve({ data: enrollments });
      throw new Error(`Unexpected GET ${path}`);
    });

    renderPage(`/admin/academias/${academy.id}/alumnos`);
    expect(await screen.findByText("Ana Alumna")).toBeTruthy();
    expect(
      screen.getAllByText("Curso base · Grupo mañana").length,
    ).toBeGreaterThan(0);
    fireEvent.click(screen.getByText("Ana Alumna").closest("tr")!);
    expect(
      await screen.findByRole("tabpanel", { name: "Ficha de alumno" }),
    ).toBeTruthy();
    expect(screen.getByText("Táctica")).toBeTruthy();
  });

  it("reviews a submitted payment from the academy enrollment without leaving its context", async () => {
    const enrollment = {
      id: "enrollment-1",
      academyId: academy.id,
      courseId: "course-1",
      courseCode: "CUR001",
      courseName: "Curso base",
      offeringId: "offering-1",
      offeringName: "Grupo mañana",
      studentUserId: "student-1",
      studentName: "Ana Alumna",
      studentEmail: "ana@example.test",
      status: "Pending",
      amount: 80,
      availableSessions: 0,
      createdAtUtc: "2026-11-10T00:00:00Z",
    };
    const payment = {
      id: "payment-1",
      enrollmentId: enrollment.id,
      studentName: enrollment.studentName,
      offeringName: enrollment.offeringName,
      amount: 80,
      reference: "YAPE-001",
      status: "Submitted",
      reviewNote: "",
      submittedAtUtc: "2026-11-10T00:00:00Z",
      hasManagedProof: false,
    };
    get.mockImplementation((path: string) => {
      if (path === "/admin/academies")
        return Promise.resolve({ data: [academy] });
      if (path === "/admin/reference/countries")
        return Promise.resolve({ data: [] });
      if (path === `/admin/academies/${academy.id}`)
        return Promise.resolve({ data: detail("Academia original", 1) });
      if (path === `/admin/academies/${academy.id}/courses`)
        return Promise.resolve({ data: [] });
      if (path === `/admin/academies/${academy.id}/students`)
        return Promise.resolve({ data: [enrollment] });
      if (
        path ===
        `/admin/payments/academies/${academy.id}/enrollments/${enrollment.id}`
      )
        return Promise.resolve({ data: [payment] });
      throw new Error(`Unexpected GET ${path}`);
    });
    put.mockResolvedValue({ data: { ...payment, status: "Approved" } });

    renderPage(`/admin/academias/${academy.id}/alumnos`);
    await screen.findByText("Ana Alumna");
    fireEvent.click(screen.getByText("Ana Alumna").closest("tr")!);
    expect(await screen.findByText("YAPE-001")).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Revisar" }));
    fireEvent.click(screen.getByRole("button", { name: "Aprobar y activar" }));
    await waitFor(() =>
      expect(put).toHaveBeenCalledWith("/admin/payments/payment-1/review", {
        approve: true,
        note: null,
      }),
    );
  });
});
