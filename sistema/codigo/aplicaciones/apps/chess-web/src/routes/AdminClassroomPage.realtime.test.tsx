import { fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { AdminClassroomPage } from "./AdminClassroomPage";
import { localDateTimeMinimum } from "../features/classroom/classroomAssignmentDeadline";

const { auth, connection, feedback, get, post, put, del } = vi.hoisted(() => ({
  auth: { accessToken: "backoffice-access-token", user: { displayName: "Administradora", roles: ["Administrator"] } },
  connection: {
    on: vi.fn(),
    off: vi.fn(),
    onreconnected: vi.fn(),
    onclose: vi.fn(),
    invoke: vi.fn().mockResolvedValue(undefined),
    start: vi.fn().mockResolvedValue(undefined),
    stop: vi.fn().mockResolvedValue(undefined),
  },
  feedback: { error: vi.fn(), info: vi.fn(), success: vi.fn(), confirm: vi.fn().mockResolvedValue(true) },
  get: vi.fn<(path: string) => Promise<{ data: unknown }>>(),
  post: vi.fn().mockResolvedValue({ data: {} }),
  put: vi.fn().mockResolvedValue({ data: {} }),
  del: vi.fn().mockResolvedValue({ data: {} }),
}));

vi.mock("@microsoft/signalr", () => ({
  HubConnectionBuilder: class {
    withUrl() {
      return this;
    }
    withAutomaticReconnect() {
      return this;
    }
    configureLogging() {
      return this;
    }
    build() {
      return connection;
    }
  },
  LogLevel: { Warning: 2 },
}));

vi.mock("../app/hooks", () => ({
  useAppSelector: (selector: (state: unknown) => unknown) => selector({ auth }),
}));
vi.mock("../components/FeedbackDialog", () => ({
  useFeedback: () => feedback,
}));
vi.mock("../infrastructure/http/apiClient", () => ({
  apiClient: { get, post, put, delete: del },
  isRequestConflict: () => false,
}));
vi.mock("../features/chess/ClassroomChessBoard", () => ({
  ClassroomChessBoard: ({ fen, revision }: { fen: string; revision: number }) => (
    <output data-testid="admin-classroom-board">{fen} · r{revision}</output>
  ),
}));
vi.mock("../features/classroom/ClassroomRecordingPanel", () => ({
  ClassroomRecordingPanel: () => null,
}));

const academyId = "academy-1";
const courseId = "course-1";
const offeringId = "offering-1";
const sessionId = "session-1";
const persistedFen = "8/8/8/8/8/8/8/K6k w - - 0 1";
const realtimeFen = "8/8/8/8/8/8/8/K5k1 w - - 0 1";

const boardPath = `/admin/academies/${academyId}/offerings/${offeringId}/classroom-sessions/${sessionId}/board`;
const annotationsPath = `${boardPath}/annotations`;
const messagesPath = `/admin/academies/${academyId}/offerings/${offeringId}/classroom-sessions/${sessionId}/messages`;

const getSelectByLabel = (label: string) =>
  screen
    .getAllByLabelText(label)
    .find((element): element is HTMLSelectElement => element instanceof HTMLSelectElement)!;

function configureApi(content: unknown[] = [], overview: unknown[] = [], classroomMode = "Scheduled") {
  get.mockImplementation((path) => {
    if (path === "/admin/academies")
      return Promise.resolve({ data: [{ id: academyId, code: "ACA", name: "Academia de prueba" }] });
    if (path === "/admin/academies/classroom-overview") return Promise.resolve({ data: overview });
    if (path === "/admin/users?take=100" || path === "/admin/modules") return Promise.resolve({ data: [] });
    if (path === `/admin/academies/${academyId}/courses`)
      return Promise.resolve({ data: [{ id: courseId, code: "CUR", name: "Curso de prueba", description: "", isActive: true }] });
    if (path === `/admin/academies/${academyId}/courses/${courseId}/content`) return Promise.resolve({ data: content });
    if (path === `/admin/academies/${academyId}/courses/${courseId}/offerings`)
      return Promise.resolve({ data: [{ id: offeringId, teacherUserId: "teacher-1", name: "Oferta de prueba", description: "", startsAtUtc: "2026-11-04T10:00:00Z", endsAtUtc: classroomMode === "Free" ? "9999-01-01T00:00:00Z" : "2026-11-04T11:00:00Z", amount: 0, sessionCount: 1, capacity: 0, schedule: "", status: "Active", isPublic: false, paymentMode: "OneTime", paymentFrequency: null, paymentFrequencyUnit: null, classroomMode }] });
    if (path === `/admin/academies/${academyId}/offerings/${offeringId}/classroom-sessions`)
      return Promise.resolve({ data: [{ id: sessionId, startsAtUtc: "2026-11-04T10:00:00Z", endsAtUtc: "2026-11-04T11:00:00Z", status: "Open", meetingUrl: "https://jitsi.example/XT.Lexon.Session.C_8387ef37d63c4b8f9107aec68a72db76_S_${sessionId}" }] });
    if (path === `/admin/academies/${academyId}/offerings/${offeringId}/enrollments`) return Promise.resolve({ data: [] });
    if (path.endsWith("/attendance") || path.endsWith("/assignments")) return Promise.resolve({ data: [] });
    if (path.endsWith("/messages")) return Promise.resolve({ data: [] });
    if (path === boardPath)
      return Promise.resolve({ data: { classroomSessionId: sessionId, fen: persistedFen, revision: 1 } });
    if (path === annotationsPath)
      return Promise.resolve({ data: { classroomSessionId: sessionId, revision: 1, annotations: [] } });
    return Promise.reject(new Error(`Unexpected GET ${path}`));
  });
}

afterEach(() => {
  window.history.replaceState({}, "", "/admin/aula-virtual");
  auth.user = { displayName: "Administradora", roles: ["Administrator"] };
  get.mockReset();
  post.mockClear();
  put.mockClear();
  del.mockClear();
  feedback.confirm.mockClear();
  connection.on.mockClear();
  connection.off.mockClear();
  connection.onreconnected.mockClear();
  connection.onclose.mockClear();
  connection.invoke.mockClear();
  connection.start.mockClear();
  connection.stop.mockClear();
});

describe("AdminClassroomPage realtime board", () => {
  it("lists the scoped classrooms and filters them by academy, course, group and owner", async () => {
    const overview = [
      { sessionId: "session-1", academyId, academyName: "Academia Norte", ownerUserId: "owner-1", ownerDisplayName: "Ana Propietaria", ownerUserName: "ana@example.test", courseId, courseCode: "INI", courseName: "Ajedrez inicial", offeringId, offeringName: "Grupo mañana", teacherUserId: "teacher-1", teacherDisplayName: "Docente Uno", startsAtUtc: "2026-11-26T15:00:00Z", endsAtUtc: "2026-11-26T16:00:00Z", status: "Open", transmissionActive: true, enrolledStudents: 12, attendedStudents: 8, meetingUrl: "" },
      { sessionId: "session-2", academyId: "academy-2", academyName: "Academia Sur", ownerUserId: "owner-2", ownerDisplayName: "Bruno Propietario", ownerUserName: "bruno@example.test", courseId: "course-2", courseCode: "AVA", courseName: "Ajedrez avanzado", offeringId: "offering-2", offeringName: "Grupo noche", teacherUserId: "teacher-2", teacherDisplayName: "Docente Dos", startsAtUtc: "2026-11-27T01:00:00Z", endsAtUtc: "2026-11-27T02:00:00Z", status: "Scheduled", transmissionActive: false, enrolledStudents: 9, attendedStudents: 0, meetingUrl: "" },
    ];
    configureApi([], overview);
    render(<AdminClassroomPage />);

    expect(await screen.findByText("Academia Norte")).toBeTruthy();
    expect(screen.getByText("Academia Sur")).toBeTruthy();
    fireEvent.change(screen.getByRole("searchbox", { name: "Propietario" }), { target: { value: "ana" } });
    expect(screen.getByText("Academia Norte")).toBeTruthy();
    expect(screen.queryByText("Academia Sur")).toBeNull();
    fireEvent.change(screen.getByRole("searchbox", { name: "Propietario" }), { target: { value: "" } });
    fireEvent.change(screen.getByRole("searchbox", { name: "Grupo" }), { target: { value: "noche" } });
    expect(screen.getByText("Academia Sur")).toBeTruthy();
    expect(screen.queryByText("Academia Norte")).toBeNull();
    expect(screen.getByRole("link", { name: "Gestionar" })).toHaveAttribute("href", "/admin/aula-virtual/configurar?academyId=academy-2&courseId=course-2&offeringId=offering-2");
  });

  it("opens the classroom with the academy, course and offering supplied by its parent context", async () => {
    configureApi();
    window.history.replaceState({}, "", `/admin/aula-virtual/configurar?academyId=${academyId}&courseId=${courseId}&offeringId=${offeringId}&returnTo=/admin/academias/${academyId}/cursos`);
    render(<AdminClassroomPage />);

    expect(await screen.findByRole("heading", { name: "Oferta de prueba" })).toBeTruthy();
    expect(screen.queryByRole("heading", { name: "Clases virtuales" })).toBeNull();
    expect(screen.getByRole("heading", { name: "Configurar contenido y sesiones" })).toBeTruthy();
    expect(screen.getByRole("heading", { name: "Contenido y actividades" })).toBeTruthy();
    expect(screen.getByRole("heading", { name: "Programación de sesiones" })).toBeTruthy();
    expect(screen.getByText("Academia de prueba")).toBeTruthy();
    expect(screen.getByText("Curso de prueba")).toBeTruthy();
    expect(screen.queryByRole("heading", { name: "1. Academia y curso" })).toBeNull();
    expect(screen.queryByRole("heading", { name: "3. Oferta del curso" })).toBeNull();
    expect(screen.queryByRole("heading", { name: "4. Matrículas de la oferta" })).toBeNull();
    expect(screen.queryByRole("button", { name: "Crear curso" })).toBeNull();
    expect(screen.queryByRole("button", { name: "Crear oferta" })).toBeNull();
    expect(screen.getByRole("link", { name: "Volver a la academia" })).toHaveAttribute("href", `/admin/academias/${academyId}/cursos`);
  });

  it("does not request global administration catalogs when an academy owner configures a group", async () => {
    auth.user = { displayName: "Propietario docente", roles: ["AcademyOwner", "Teacher"] };
    configureApi();
    window.history.replaceState({}, "", `/admin/aula-virtual/configurar?academyId=${academyId}&courseId=${courseId}&offeringId=${offeringId}&returnTo=/academias`);

    render(<AdminClassroomPage />);

    await screen.findByRole("heading", { name: "Oferta de prueba" });
    expect(get).not.toHaveBeenCalledWith("/admin/users?take=100");
    expect(get).not.toHaveBeenCalledWith("/admin/modules");
    expect(screen.getByRole("link", { name: "Volver a mis cursos" })).toHaveAttribute("href", "/academias");
  });

  it("configures free access without exposing content to students before the teacher opens the classroom", async () => {
    configureApi([], [], "Free");
    window.history.replaceState({}, "", `/admin/aula-virtual/configurar?academyId=${academyId}&courseId=${courseId}&offeringId=${offeringId}`);
    render(<AdminClassroomPage />);

    await screen.findByRole("heading", { name: "Programación de sesiones" });
    const availableFrom = await screen.findByLabelText("Disponible para el docente desde");
    const currentLocalMinute = localDateTimeMinimum();
    expect(availableFrom).toHaveAttribute("min", currentLocalMinute);
    fireEvent.change(availableFrom, { target: { value: currentLocalMinute } });
    fireEvent.click(screen.getByRole("button", { name: "Guardar acceso libre" }));

    await waitFor(() => expect(put).toHaveBeenCalledWith(
      `/admin/academies/${academyId}/offerings/${offeringId}/classroom-configuration`,
      { mode: "Free", availableFromUtc: expect.any(String) },
    ));
    expect(screen.getByText(/El alumno no ve el contenido/)).toBeTruthy();
  });

  it("joins its selected private classroom, applies its board event, and rehydrates after reconnect", async () => {
    configureApi();
    render(<AdminClassroomPage />);

    await screen.findByRole("option", { name: "Academia de prueba (ACA)" });
    fireEvent.change(getSelectByLabel("Academia"), { target: { value: academyId } });
    await screen.findByRole("option", { name: "Curso de prueba (CUR)" });
    fireEvent.change(getSelectByLabel("Curso"), { target: { value: courseId } });
    await screen.findByRole("option", { name: /Oferta de prueba/ });
    fireEvent.change(getSelectByLabel("Oferta"), { target: { value: offeringId } });
    await screen.findByRole("option", { name: /Open/ });
    fireEvent.change(getSelectByLabel("Sesión"), { target: { value: sessionId } });

    await waitFor(() => expect(connection.invoke).toHaveBeenCalledWith("JoinClassroom", sessionId));
    const onBoardUpdated = connection.on.mock.calls.find(([name]) => name === "classroom.board.updated")?.[1] as (event: unknown) => void;
    expect(onBoardUpdated).toBeTypeOf("function");
    onBoardUpdated({
      eventId: "admin-board-1",
      eventName: "classroom.board.updated",
      version: 1,
      payload: { classroomSessionId: sessionId, fen: realtimeFen, revision: 2 },
    });
    expect(await screen.findByTestId("admin-classroom-board")).toHaveTextContent(`${realtimeFen} · r2`);
    onBoardUpdated({
      eventId: "admin-board-stale",
      eventName: "classroom.board.updated",
      version: 1,
      payload: { classroomSessionId: sessionId, fen: persistedFen, revision: 1 },
    });
    expect(screen.getByTestId("admin-classroom-board")).toHaveTextContent(`${realtimeFen} · r2`);
    const onMessage = connection.on.mock.calls.find(([name]) => name === "classroom.message")?.[1] as (event: unknown) => void;
    expect(onMessage).toBeTypeOf("function");
    onMessage({
      eventId: "admin-message-1",
      eventName: "classroom.message",
      version: 1,
      payload: { id: "message-1", classroomSessionId: sessionId, senderUserId: "teacher-1", senderName: "Docente", body: "Mensaje en vivo", sentAtUtc: "2026-11-04T10:01:00Z" },
    });
    expect(await screen.findByText("Mensaje en vivo")).toBeTruthy();

    const onReconnected = connection.onreconnected.mock.calls[0]?.[0] as (() => void) | undefined;
    expect(onReconnected).toBeTypeOf("function");
    onReconnected?.();

    await waitFor(() => expect(connection.invoke).toHaveBeenCalledTimes(2));
    await waitFor(() => expect(get.mock.calls.filter(([path]) => path === boardPath)).toHaveLength(3));
    await waitFor(() => expect(get.mock.calls.filter(([path]) => path === messagesPath)).toHaveLength(3));
    expect(screen.getByTestId("admin-classroom-board")).toHaveTextContent(`${realtimeFen} · r2`);
  });

  it("manages modules in the course context with durable order and confirmed deletion", async () => {
    const modules = [
      { id: "module-1", name: "Fundamentos", sortOrder: 1, categories: [] },
      { id: "module-2", name: "Táctica", sortOrder: 2, categories: [] },
    ];
    configureApi(modules);
    window.history.replaceState({}, "", `/admin/aula-virtual?academyId=${academyId}&courseId=${courseId}`);
    render(<AdminClassroomPage />);

    const firstModuleName = await screen.findByText("Fundamentos", { selector: "strong" });
    fireEvent.click(firstModuleName.closest("button")!);

    const editor = await screen.findByRole("dialog", { name: "Módulo" });
    const nameInput = within(editor).getByLabelText("Nombre del módulo");
    expect(nameInput).toBeTruthy();
    fireEvent.change(nameInput, { target: { value: "Fundamentos iniciales" } });
    fireEvent.click(screen.getByRole("button", { name: "Guardar módulo" }));
    await waitFor(() => expect(put).toHaveBeenCalledWith(
      `/admin/academies/${academyId}/courses/${courseId}/modules/module-1`,
      { name: "Fundamentos iniciales", sortOrder: 1 },
    ));

    fireEvent.click(screen.getByRole("button", { name: "Cerrar editor" }));
    fireEvent.click(screen.getByRole("button", { name: /Nuevo módulo/ }));
    fireEvent.change(screen.getByLabelText("Nuevo módulo"), { target: { value: "Finales" } });
    fireEvent.click(screen.getByRole("button", { name: "Crear módulo" }));
    await waitFor(() => expect(post).toHaveBeenCalledWith(
      `/admin/academies/${academyId}/courses/${courseId}/modules`,
      { name: "Finales", sortOrder: 3 },
    ));

    fireEvent.click(screen.getByRole("button", { name: "Bajar Fundamentos" }));
    await waitFor(() => expect(put).toHaveBeenCalledWith(
      `/admin/academies/${academyId}/courses/${courseId}/modules/order`,
      { moduleIds: ["module-2", "module-1"] },
    ));

    fireEvent.click(screen.getByRole("button", { name: "Cerrar editor" }));
    const moduleCard = within(screen.getByLabelText("Contenido del curso")).getByText("Fundamentos", { selector: "strong" }).closest("article");
    fireEvent.click(moduleCard!.querySelector<HTMLButtonElement>(".is-danger")!);
    await waitFor(() => expect(feedback.confirm).toHaveBeenCalledWith(
      "Eliminar módulo",
      expect.stringContaining("Fundamentos"),
      { confirmLabel: "Eliminar", cancelLabel: "Cancelar" },
    ));
    await waitFor(() => expect(del).toHaveBeenCalledWith(`/admin/academies/${academyId}/courses/${courseId}/modules/module-1`));
  });

  it("manages ordered categories inside the selected module without leaving the course", async () => {
    const content = [{
      id: "module-1",
      name: "Fundamentos",
      sortOrder: 1,
      categories: [
        { id: "category-1", name: "Principios", description: "Conceptos iniciales", sortOrder: 1, activities: [] },
        { id: "category-2", name: "Táctica", description: "Patrones", sortOrder: 2, activities: [] },
      ],
    }];
    configureApi(content);
    post.mockResolvedValueOnce({ data: { id: "category-3" } });
    window.history.replaceState({}, "", `/admin/aula-virtual?academyId=${academyId}&courseId=${courseId}`);
    render(<AdminClassroomPage />);

    const outline = await screen.findByLabelText("Contenido del curso");
    const firstCategory = within(outline).getByText("Principios", { selector: "strong" });
    fireEvent.click(firstCategory.closest("button")!);

    const editor = await screen.findByRole("dialog", { name: "Categoría" });
    const editorInputs = editor.querySelectorAll("input, textarea");
    expect(editorInputs).toHaveLength(2);
    fireEvent.change(editorInputs![0], { target: { value: "Principios básicos" } });
    fireEvent.change(editorInputs![1], { target: { value: "Descripción actualizada" } });
    fireEvent.click(screen.getByRole("button", { name: "Guardar categoría" }));
    await waitFor(() => expect(put).toHaveBeenCalledWith(
      `/admin/academies/${academyId}/courses/${courseId}/modules/module-1/categories/category-1`,
      { name: "Principios básicos", description: "Descripción actualizada", sortOrder: 1 },
    ));

    fireEvent.click(screen.getByRole("button", { name: "Cerrar editor" }));
    fireEvent.click(screen.getByRole("button", { name: "Agregar categoría a Fundamentos" }));
    const createDialog = screen.getByRole("dialog", { name: "Categoría" });
    fireEvent.change(within(createDialog).getByLabelText("Nueva categoría"), { target: { value: "Finales" } });
    fireEvent.change(within(createDialog).getByLabelText("Descripción"), { target: { value: "Técnica de finales" } });
    fireEvent.click(screen.getByRole("button", { name: "Crear categoría" }));
    await waitFor(() => expect(post).toHaveBeenCalledWith(
      `/admin/academies/${academyId}/courses/${courseId}/modules/module-1/categories`,
      { name: "Finales", description: "Técnica de finales", sortOrder: 3 },
    ));

    fireEvent.click(screen.getByRole("button", { name: "Bajar Principios" }));
    await waitFor(() => expect(put).toHaveBeenCalledWith(
      `/admin/academies/${academyId}/courses/${courseId}/modules/module-1/categories/order`,
      { categoryIds: ["category-2", "category-1"] },
    ));

    fireEvent.click(screen.getByRole("button", { name: "Cerrar editor" }));
    const categoryCard = within(screen.getByLabelText("Contenido del curso")).getByText("Principios", { selector: "strong" }).closest("article");
    fireEvent.click(categoryCard!.querySelector<HTMLButtonElement>(".is-danger")!);
    await waitFor(() => expect(feedback.confirm).toHaveBeenCalledWith(
      "Eliminar categoría",
      expect.stringContaining("Principios"),
      { confirmLabel: "Eliminar", cancelLabel: "Cancelar" },
    ));
    await waitFor(() => expect(del).toHaveBeenCalledWith(
      `/admin/academies/${academyId}/courses/${courseId}/modules/module-1/categories/category-1`,
    ));
  });

  it("navigates the legacy-style popup from activity to sheet and exposes the direct children", async () => {
    const content = [{
      id: "module-1",
      name: "Fundamentos",
      sortOrder: 1,
      categories: [{
        id: "category-1",
        name: "Táctica",
        description: "Patrones",
        sortOrder: 1,
        activities: [{
          id: "activity-1",
          name: "Ataque doble",
          description: "Ejercicio guiado",
          activityType: "exercise",
          estimatedMinutes: 15,
          maximumQuestions: 5,
          sortOrder: 1,
          isVisible: true,
          sheets: [{ id: "sheet-1", name: "Posición inicial", description: "Encuentra la jugada", text1: null, score: 10, teacherFeedback: "", sortOrder: 1, questionType: "UnaOpcion", timeLimitMinutes: 0, options: [{ id: "option-1", name: "Cf6", description: "", isCorrect: true, sortOrder: 1 }] }],
        }],
      }],
    }];
    configureApi(content);
    window.history.replaceState({}, "", `/admin/aula-virtual?academyId=${academyId}&courseId=${courseId}`);
    render(<AdminClassroomPage />);

    const outline = await screen.findByLabelText("Contenido del curso");
    fireEvent.click(within(outline).getByText("Ataque doble", { selector: "strong" }).closest("button")!);

    const activityDialog = await screen.findByRole("dialog", { name: "Actividad" });
    expect(within(activityDialog).getByRole("heading", { name: "Hojas" })).toBeTruthy();
    expect(within(activityDialog).getByText("Posición inicial")).toBeTruthy();
    fireEvent.click(within(within(activityDialog).getByText("Posición inicial").closest("article")!).getByRole("button", { name: "Editar" }));

    const sheetDialog = await screen.findByRole("dialog", { name: "Hoja" });
    expect(within(sheetDialog).getByRole("heading", { name: "Opciones" })).toBeTruthy();
    expect(within(sheetDialog).getByText("Cf6")).toBeTruthy();
    fireEvent.click(within(sheetDialog).getByRole("button", { name: "Volver" }));
    expect(await screen.findByRole("dialog", { name: "Actividad" })).toBeTruthy();
  });

  it("asks for a PGN on board activities and hides the fields and sheets for other activity types", async () => {
    const content = [{
      id: "module-1", name: "Fundamentos", sortOrder: 1, categories: [{
        id: "category-1", name: "Tableros", description: "", sortOrder: 1, activities: [{
          id: "activity-board", name: "Partida modelo", description: "", activityType: "board", estimatedMinutes: 0,
          maximumQuestions: null, sortOrder: 1, isVisible: true,
          sheets: [{ id: "sheet-board", name: "Tablero", description: "", text1: "1. d4 d5", score: 0, teacherFeedback: "", sortOrder: 1, questionType: "UnaOpcion", timeLimitMinutes: 0, options: [] }],
        }],
      }],
    }];
    configureApi(content);
    window.history.replaceState({}, "", `/admin/aula-virtual?academyId=${academyId}&courseId=${courseId}`);
    render(<AdminClassroomPage />);

    const outline = await screen.findByLabelText("Contenido del curso");
    fireEvent.click(within(outline).getByText("Partida modelo", { selector: "strong" }).closest("button")!);

    const dialog = await screen.findByRole("dialog", { name: "Actividad" });
    expect(within(dialog).getByLabelText("Archivo PGN")).toBeTruthy();
    expect(within(dialog).queryByLabelText("Descripción")).toBeNull();
    expect(within(dialog).queryByLabelText("Minutos")).toBeNull();
    expect(within(dialog).queryByRole("heading", { name: "Hojas" })).toBeNull();

    const file = { name: "modelo.pgn", text: vi.fn().mockResolvedValue("1. e4 e5 2. Nf3 Nc6") } as unknown as File;
    fireEvent.change(within(dialog).getByLabelText("Archivo PGN"), { target: { files: [file] } });
    await waitFor(() => expect(within(dialog).getByText("modelo.pgn")).toBeTruthy());
    fireEvent.click(within(dialog).getByRole("button", { name: "Guardar actividad" }));

    await waitFor(() => expect(put).toHaveBeenCalledWith(
      `/admin/academies/${academyId}/courses/${courseId}/modules/module-1/categories/category-1/activities/activity-board`,
      { name: "Partida modelo", description: "", activityType: "board", estimatedMinutes: 0, maximumQuestions: null, sortOrder: 1, boardPgn: "1. e4 e5 2. Nf3 Nc6" },
    ));
  });
});
