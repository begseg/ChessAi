import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { afterEach, describe, expect, it, vi } from "vitest";
import { AdminContentPage } from "./AdminContentPage";

const { feedback, get, put, post, remove } = vi.hoisted(() => ({
  feedback: {
    error: vi.fn(),
    success: vi.fn(),
    validation: vi.fn(),
    confirm: vi.fn().mockResolvedValue(true),
  },
  get: vi.fn(),
  put: vi.fn(),
  post: vi.fn(),
  remove: vi.fn(),
}));

vi.mock("../components/FeedbackDialog", () => ({
  useFeedback: () => feedback,
}));
vi.mock("../infrastructure/http/apiClient", () => ({
  apiClient: { get, put, post, delete: remove },
}));

const openRecord = (name: string) =>
  fireEvent.click(
    screen.getByText(name, { selector: "strong" }).closest("tr")!,
  );
const editRecord = async (name: string) => {
  openRecord(name);
  fireEvent.click(
    await screen.findByRole("button", { name: "Editar registro" }),
  );
};

afterEach(() => {
  feedback.error.mockReset();
  feedback.success.mockReset();
  feedback.validation.mockReset();
  feedback.confirm.mockReset();
  feedback.confirm.mockResolvedValue(true);
  get.mockReset();
  put.mockReset();
  post.mockReset();
  remove.mockReset();
});

describe("AdminContentPage", () => {
  it("abre una vista exclusiva del padre y muestra sus hijos sin dejar la grilla principal debajo", async () => {
    const category = {
      id: "bot-category-detail",
      module: "BotCategory",
      parentId: null,
      code: "CAT",
      name: "Categoría principal",
      description: "Bots por nivel",
      status: "Active",
      sortOrder: 1,
      summary: "Categoría de bots",
      details: {},
    };
    const bot = {
      id: "bot-detail",
      module: "Bot",
      parentId: "bot-category-detail",
      code: "BOT-1",
      name: "Bot hijo",
      description: "Nivel inicial",
      status: "Active",
      sortOrder: 1,
      summary: "Elo 1200",
      details: {},
    };
    get.mockResolvedValue({ data: [category, bot] });

    const view = render(
      <MemoryRouter initialEntries={["/admin/bots/categorias"]}>
        <AdminContentPage />
      </MemoryRouter>,
    );

    await waitFor(() =>
      expect(screen.getByText("Categoría principal")).toBeTruthy(),
    );
    openRecord("Categoría principal");

    expect(
      await screen.findByLabelText("Detalle de Categorías de bots"),
    ).toBeTruthy();
    expect(screen.getByText("Bot hijo")).toBeTruthy();
    expect(
      screen.queryByRole("heading", { name: "Registros: Categorías de bots" }),
    ).toBeNull();
    fireEvent.click(screen.getByRole("button", { name: "Editar registro" }));
    expect(
      await screen.findByRole("heading", {
        name: "Editar Categoría principal",
      }),
    ).toBeTruthy();
    expect(view.container.querySelector(".record-editor-page")).toBeTruthy();
    fireEvent.click(screen.getAllByRole("button", { name: "Cancelar" })[0]);
    expect(
      await screen.findByLabelText("Detalle de Categorías de bots"),
    ).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Volver al listado" }));
    expect(
      await screen.findByRole("heading", {
        name: "Registros: Categorías de bots",
      }),
    ).toBeTruthy();
    expect(
      document.querySelector('[data-record-id="bot-category-detail"]'),
    ).toHaveFocus();
  });

  it("edits the complete specialized configuration of a study chapter", async () => {
    const study = {
      id: "study-1",
      module: "Study",
      parentId: null,
      code: "",
      name: "Estudio de prueba",
      description: "",
      status: "Draft",
      sortOrder: 0,
      summary: "Private",
      details: {
        Propietario: "owner-1",
        Visibilidad: "Private",
        Creado: "2026-11-03T00:00:00.0000000Z",
      },
    };
    const chapter = {
      id: "chapter-1",
      module: "StudyChapter",
      parentId: "study-1",
      code: "",
      name: "Capítulo inicial",
      description: "",
      status: "Active",
      sortOrder: 0,
      summary: "white",
      details: {
        Estudio: "study-1",
        Orden: "0",
        FEN: "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
        PGN: "*",
        Orientación: "white",
      },
    };
    get.mockResolvedValue({ data: [study, chapter] });
    put.mockResolvedValue({ data: { ...chapter } });

    render(
      <MemoryRouter initialEntries={["/admin/estudios"]}>
        <AdminContentPage />
      </MemoryRouter>,
    );

    await waitFor(() =>
      expect(screen.getByText("Estudio de prueba")).toBeTruthy(),
    );
    openRecord("Estudio de prueba");
    await waitFor(() =>
      expect(screen.getByText("Capítulo inicial")).toBeTruthy(),
    );
    openRecord("Capítulo inicial");
    fireEvent.click(
      await screen.findByRole("button", { name: "Editar registro" }),
    );
    expect(screen.getByLabelText("FEN")).toBeTruthy();
    expect(screen.getByLabelText("PGN")).toBeTruthy();
    expect(screen.getByLabelText("Orientación")).toBeTruthy();
    fireEvent.change(screen.getByLabelText("PGN"), {
      target: { value: "1. e4" },
    });
    fireEvent.change(screen.getByLabelText("Orientación"), {
      target: { value: "black" },
    });
    fireEvent.change(screen.getByLabelText("Orden"), {
      target: { value: "2" },
    });
    fireEvent.click(screen.getByRole("button", { name: "Guardar cambios" }));

    await waitFor(() =>
      expect(put).toHaveBeenCalledWith(
        "/admin/modules/chapter-1",
        expect.objectContaining({
          module: "StudyChapter",
          fen: chapter.details.FEN,
          pgn: "1. e4",
          mode: "black",
          sortOrder: 2,
        }),
      ),
    );
  });

  it("edits the complete scheduled tournament configuration before operations begin", async () => {
    const tournament = {
      id: "tournament-1",
      module: "Tournament",
      parentId: null,
      code: "CUP-01",
      name: "Copa de prueba",
      description: "",
      status: "Scheduled",
      sortOrder: 0,
      summary: "Swiss · 3 rondas",
      details: {
        Inicio: "2026-11-03T12:00:00.0000000Z",
        Fin: "2026-11-04T12:00:00.0000000Z",
        Tipo: "Swiss",
        Modalidad: "Standard",
        Variante: "Standard",
        "Ritmo inicial": "600",
        Incremento: "0",
        Rondas: "3",
        "Elo mínimo": "0",
        "Elo máximo": "3000",
        "Jugadores mínimos": "2",
        "Jugadores máximos": "20",
        Visibilidad: "Public",
        Entrenador: "Entrenadora Uno",
        EntrenadorId: "trainer-1",
        "Tipo de evaluación": "NotEvaluated",
        "Posición inicial": "Blancas abajo",
        "Posición inicial Id": "position-bottom",
        "Duración manual": "12.5",
        "Incremento manual": "2.25",
        "Estado legacy": "Pendiente",
      },
    };
    const mode = {
      id: "mode-standard",
      module: "GameMode",
      parentId: null,
      code: "Standard",
      name: "Estándar",
      description: "",
      status: "Active",
      sortOrder: 0,
      summary: "Modalidad de juego",
      details: {},
    };
    const rhythm = {
      id: "rhythm-10-0",
      module: "GameTimeControl",
      parentId: "mode-standard",
      code: "10+0",
      name: "10 + 0",
      description: "",
      status: "Active",
      sortOrder: 0,
      summary: "Ritmo",
      details: { "Tiempo (minutos)": "10", "Incremento (segundos)": "0" },
    };
    const variant = {
      id: "variant-standard",
      module: "GameVariant",
      parentId: null,
      code: "Standard",
      name: "Estándar",
      description: "",
      status: "Active",
      sortOrder: 0,
      summary: "Variante de juego",
      details: {},
    };
    const chess960 = {
      id: "variant-960",
      module: "GameVariant",
      parentId: null,
      code: "chess960",
      name: "Ajedrez960",
      description: "",
      status: "Active",
      sortOrder: 0,
      summary: "Variante de juego",
      details: {},
    };
    const position = {
      id: "position-bottom",
      module: "GamePosition",
      parentId: null,
      code: "BOTTOM",
      name: "Blancas abajo",
      description: "",
      status: "Active",
      sortOrder: 0,
      summary: "Posición de juego",
      details: {},
    };
    get.mockImplementation((path: string) => {
      if (path.startsWith("/admin/users"))
        return Promise.resolve({
          data: {
            items: [
              {
                id: "trainer-1",
                email: "trainer@local.test",
                displayName: "Entrenadora Uno",
                isActive: true,
              },
            ],
          },
        });
      if (path === "/admin/academies") return Promise.resolve({ data: [] });
      return Promise.resolve({
        data: [tournament, mode, rhythm, variant, chess960, position],
      });
    });
    put.mockResolvedValue({ data: tournament });

    render(
      <MemoryRouter initialEntries={["/admin/torneos"]}>
        <AdminContentPage />
      </MemoryRouter>,
    );

    await waitFor(() =>
      expect(screen.getByText("Copa de prueba")).toBeTruthy(),
    );
    await editRecord("Copa de prueba");
    expect(screen.getByRole("group", { name: "Datos generales" })).toBeTruthy();
    expect(screen.getByRole("group", { name: "Programación" })).toBeTruthy();
    expect(screen.getByRole("group", { name: "Partida" })).toBeTruthy();
    expect(screen.getByRole("group", { name: "Participantes" })).toBeTruthy();
    expect(screen.getByRole("group", { name: "Reglas" })).toBeTruthy();
    expect(
      screen.getByRole("group", { name: "Modalidad y ritmo" }),
    ).toBeTruthy();
    expect(screen.getByLabelText("Modalidad")).toBeTruthy();
    expect(screen.getByLabelText("Variante")).toHaveValue("Standard");
    expect(screen.getByLabelText("Variante")).not.toBeDisabled();
    expect(screen.getByLabelText("Variante")).toHaveTextContent("Ajedrez960");
    expect(screen.getByLabelText("Ritmo")).toHaveValue("10+0");
    expect(screen.getByLabelText("Visibilidad")).toBeTruthy();
    expect(screen.getByLabelText("Entrenador")).toHaveValue("trainer-1");
    expect(screen.getByLabelText("Evaluación")).toHaveValue("NotEvaluated");
    expect(screen.getByLabelText("Posición inicial")).toHaveValue(
      "position-bottom",
    );
    expect(screen.getByLabelText("Duración manual (minutos)")).toHaveValue(
      12.5,
    );
    expect(screen.getByLabelText("Incremento manual")).toHaveValue(2.25);
    expect(screen.getByLabelText("Estado inicial")).toHaveValue("Pendiente");
    fireEvent.change(screen.getByLabelText("Variante"), {
      target: { value: "chess960" },
    });
    fireEvent.change(screen.getByLabelText("Visibilidad"), {
      target: { value: "Private" },
    });
    fireEvent.click(screen.getByRole("button", { name: "Guardar cambios" }));

    await waitFor(() =>
      expect(put).toHaveBeenCalledWith(
        "/admin/modules/tournament-1",
        expect.objectContaining({
          module: "Tournament",
          academyId: null,
          replaceAcademyAssignment: true,
          initialSeconds: 600,
          incrementSeconds: 0,
          visibility: "Private",
          tournamentType: "Swiss",
          gameMode: "Standard",
          variant: "chess960",
          trainerUserId: "trainer-1",
          evaluationType: "NotEvaluated",
          initialPositionId: "position-bottom",
          manualDurationMinutes: 12.5,
          manualIncrement: 2.25,
          replaceLegacyConfiguration: true,
        }),
      ),
    );
  });

  it("locks the tournament configuration after it has started while preserving its fields for consultation", async () => {
    const tournament = {
      id: "tournament-running",
      module: "Tournament",
      parentId: null,
      code: "RUN-01",
      name: "Torneo en curso",
      description: "",
      status: "Running",
      sortOrder: 0,
      summary: "Arena · activo",
      details: {
        Inicio: "2026-11-03T12:00:00.0000000Z",
        Fin: "2026-11-04T12:00:00.0000000Z",
        Tipo: "Arena",
        Modalidad: "Standard",
        Variante: "Standard",
        "Ritmo inicial": "600",
        Incremento: "0",
        Rondas: "5",
        "Elo mínimo": "0",
        "Elo máximo": "3000",
        "Jugadores mínimos": "2",
        "Jugadores máximos": "20",
        Visibilidad: "Public",
      },
    };
    get.mockResolvedValue({ data: [tournament] });
    render(
      <MemoryRouter initialEntries={["/admin/torneos"]}>
        <AdminContentPage />
      </MemoryRouter>,
    );

    await screen.findByText("Torneo en curso");
    await editRecord("Torneo en curso");
    expect(screen.getByLabelText("Inicio")).toBeDisabled();
    expect(screen.getByLabelText("Variante")).toBeDisabled();
    expect(screen.getByLabelText("Ritmo")).toBeDisabled();
    expect(screen.getByText(/configuración se bloqueó/i)).toBeTruthy();
  });

  it("opens the tournament catalog from the operational configuration route", async () => {
    get.mockResolvedValue({ data: [] });
    render(
      <MemoryRouter initialEntries={["/admin/torneos/catalogo"]}>
        <AdminContentPage />
      </MemoryRouter>,
    );
    expect(
      await screen.findByRole("heading", { name: "Torneos" }),
    ).toBeTruthy();
    expect(screen.getByRole("button", { name: "Nuevo Torneos" })).toBeTruthy();
  });

  it("archives a scheduled tournament from the same grid used to view and edit it", async () => {
    const tournament = {
      id: "tournament-archive",
      module: "Tournament",
      parentId: null,
      code: "ARC-01",
      name: "Torneo archivabile",
      description: "",
      status: "Scheduled",
      sortOrder: 0,
      summary: "Swiss · 3 rondas",
      details: {},
    };
    get.mockResolvedValue({ data: [tournament] });
    remove.mockResolvedValue({ data: undefined });

    render(
      <MemoryRouter initialEntries={["/admin/torneos"]}>
        <AdminContentPage />
      </MemoryRouter>,
    );

    expect(await screen.findByText("Torneo archivabile")).toBeTruthy();
    openRecord("Torneo archivabile");
    fireEvent.click(
      await screen.findByRole("button", { name: "Archivar registro" }),
    );
    await waitFor(() =>
      expect(feedback.confirm).toHaveBeenCalledWith(
        "¿Archivar torneo?",
        expect.stringContaining("Torneo archivabile"),
        expect.objectContaining({ confirmLabel: "Archivar" }),
      ),
    );
    await waitFor(() =>
      expect(remove).toHaveBeenCalledWith("/admin/modules/tournament-archive", {
        params: { module: "Tournament" },
      }),
    );
    expect(feedback.success).toHaveBeenCalledWith(
      "Torneo archivado",
      expect.stringContaining("Torneo archivabile"),
    );
  });

  it("archives the visible tournament selection with per-record guards and one aggregate result", async () => {
    const tournaments = [
      {
        id: "tournament-draft",
        module: "Tournament",
        parentId: null,
        code: "DRF-01",
        name: "Borrador visible",
        description: "",
        status: "Draft",
        sortOrder: 0,
        summary: "Swiss",
        details: {},
      },
      {
        id: "tournament-scheduled",
        module: "Tournament",
        parentId: null,
        code: "SCH-01",
        name: "Programado visible",
        description: "",
        status: "Scheduled",
        sortOrder: 0,
        summary: "Swiss",
        details: {},
      },
      {
        id: "tournament-running",
        module: "Tournament",
        parentId: null,
        code: "RUN-01",
        name: "En curso visible",
        description: "",
        status: "Running",
        sortOrder: 0,
        summary: "Arena",
        details: {},
      },
    ];
    get.mockResolvedValue({ data: tournaments });
    remove.mockResolvedValue({ data: undefined });

    render(
      <MemoryRouter initialEntries={["/admin/torneos"]}>
        <AdminContentPage />
      </MemoryRouter>,
    );

    await screen.findByText("Borrador visible");
    fireEvent.click(
      screen.getByRole("checkbox", { name: "Seleccionar Borrador visible" }),
    );
    fireEvent.click(
      screen.getByRole("checkbox", { name: "Seleccionar Programado visible" }),
    );
    fireEvent.click(
      await screen.findByRole("button", { name: "Archivar (2)" }),
    );

    await waitFor(() =>
      expect(feedback.confirm).toHaveBeenCalledWith(
        "¿Archivar registros seleccionados?",
        expect.stringContaining("2 registro(s)"),
        expect.objectContaining({ confirmLabel: "Archivar" }),
      ),
    );
    await waitFor(() => expect(remove).toHaveBeenCalledTimes(2));
    expect(remove).toHaveBeenCalledWith("/admin/modules/tournament-draft", {
      params: { module: "Tournament" },
    });
    expect(remove).toHaveBeenCalledWith("/admin/modules/tournament-scheduled", {
      params: { module: "Tournament" },
    });
    expect(feedback.success).toHaveBeenCalledWith(
      "Registros archivados",
      expect.stringContaining("2 registro(s)"),
    );
  });

  it("opens a dedicated form screen when creating a tournament", async () => {
    get.mockResolvedValue({ data: [] });

    const view = render(
      <MemoryRouter initialEntries={["/admin/torneos"]}>
        <AdminContentPage />
      </MemoryRouter>,
    );

    fireEvent.click(
      await screen.findByRole("button", { name: "Nuevo Torneos" }),
    );
    expect(await screen.findByText("Nuevo registro")).toBeTruthy();
    expect(view.container.querySelector(".record-editor-page")).toBeTruthy();
    expect(screen.getByLabelText("Inicio")).toBeTruthy();
    expect(screen.getByLabelText("Fin")).toBeTruthy();
  });

  it("creates a tournament with the complete legacy configuration and its active rhythm", async () => {
    const mode = {
      id: "mode-standard",
      module: "GameMode",
      parentId: null,
      code: "Standard",
      name: "Estándar",
      description: "",
      status: "Active",
      sortOrder: 0,
      summary: "",
      details: {},
    };
    const rhythm = {
      id: "rhythm-10-0",
      module: "GameTimeControl",
      parentId: "mode-standard",
      code: "10+0",
      name: "10 + 0",
      description: "",
      status: "Active",
      sortOrder: 0,
      summary: "",
      details: {},
    };
    const variant = {
      id: "variant-standard",
      module: "GameVariant",
      parentId: null,
      code: "Standard",
      name: "Estándar",
      description: "",
      status: "Active",
      sortOrder: 0,
      summary: "",
      details: {},
    };
    get.mockResolvedValue({ data: [mode, rhythm, variant] });
    post.mockResolvedValue({ data: { id: "new-tournament" } });

    render(
      <MemoryRouter initialEntries={["/admin/torneos"]}>
        <AdminContentPage />
      </MemoryRouter>,
    );

    fireEvent.click(
      await screen.findByRole("button", { name: "Nuevo Torneos" }),
    );
    fireEvent.change(screen.getByLabelText("Código"), {
      target: { value: "COPA-2031" },
    });
    fireEvent.change(screen.getByLabelText("Nombre"), {
      target: { value: "Copa de verano" },
    });
    fireEvent.change(screen.getByLabelText("Inicio"), {
      target: { value: "2031-01-10T18:00" },
    });
    fireEvent.change(screen.getByLabelText("Fin"), {
      target: { value: "2031-01-10T21:00" },
    });
    fireEvent.change(screen.getByLabelText("Tipo"), {
      target: { value: "Swiss" },
    });
    fireEvent.change(screen.getByLabelText("Rondas"), {
      target: { value: "4" },
    });
    fireEvent.click(screen.getByRole("button", { name: "Guardar Torneos" }));

    await waitFor(() =>
      expect(post).toHaveBeenCalledWith(
        "/admin/modules",
        expect.objectContaining({
          module: "Tournament",
          code: "COPA-2031",
          name: "Copa de verano",
          tournamentType: "Swiss",
          gameMode: "Standard",
          variant: "Standard",
          initialSeconds: 600,
          incrementSeconds: 0,
          rounds: 4,
          startsAtUtc: new Date("2031-01-10T18:00").toISOString(),
          endsAtUtc: new Date("2031-01-10T21:00").toISOString(),
        }),
      ),
    );
  });

  it("blocks a tournament with an invalid scheduling window before calling the API", async () => {
    const mode = {
      id: "mode-standard",
      module: "GameMode",
      parentId: null,
      code: "Standard",
      name: "Estándar",
      description: "",
      status: "Active",
      sortOrder: 0,
      summary: "",
      details: {},
    };
    const rhythm = {
      id: "rhythm-10-0",
      module: "GameTimeControl",
      parentId: "mode-standard",
      code: "10+0",
      name: "10 + 0",
      description: "",
      status: "Active",
      sortOrder: 0,
      summary: "",
      details: {},
    };
    const variant = {
      id: "variant-standard",
      module: "GameVariant",
      parentId: null,
      code: "Standard",
      name: "Estándar",
      description: "",
      status: "Active",
      sortOrder: 0,
      summary: "",
      details: {},
    };
    get.mockResolvedValue({ data: [mode, rhythm, variant] });

    render(
      <MemoryRouter initialEntries={["/admin/torneos"]}>
        <AdminContentPage />
      </MemoryRouter>,
    );

    fireEvent.click(
      await screen.findByRole("button", { name: "Nuevo Torneos" }),
    );
    fireEvent.change(screen.getByLabelText("Código"), {
      target: { value: "COPA-ERROR" },
    });
    fireEvent.change(screen.getByLabelText("Nombre"), {
      target: { value: "Copa inválida" },
    });
    fireEvent.change(screen.getByLabelText("Inicio"), {
      target: { value: "2031-01-10T21:00" },
    });
    fireEvent.change(screen.getByLabelText("Fin"), {
      target: { value: "2031-01-10T18:00" },
    });
    fireEvent.click(screen.getByRole("button", { name: "Guardar Torneos" }));

    await waitFor(() =>
      expect(feedback.validation).toHaveBeenCalledWith(
        "Configuración de torneo inválida",
        expect.stringContaining("fin"),
      ),
    );
    expect(post).not.toHaveBeenCalled();
  });

  it("edits the complete specialized configuration of a bot", async () => {
    const category = {
      id: "bot-category-1",
      module: "BotCategory",
      parentId: null,
      code: "CAT",
      name: "Categoría",
      description: "",
      status: "Active",
      sortOrder: 0,
      summary: "Categoría de bots",
      details: {},
    };
    const bot = {
      id: "bot-1",
      module: "Bot",
      parentId: "bot-category-1",
      code: "BOT",
      name: "Bot inicial",
      description: "Prueba",
      status: "Active",
      sortOrder: 0,
      summary: "Elo 1200 · dificultad 1",
      details: {
        Categoría: "bot-category-1",
        Dificultad: "1",
        Elo: "1200",
        Motor: "level: 1",
        "Espera mínima": "0",
        "Espera máxima": "2",
      },
    };
    get.mockResolvedValue({ data: [category, bot] });
    put.mockResolvedValue({ data: bot });

    render(
      <MemoryRouter initialEntries={["/admin/bots/categorias"]}>
        <AdminContentPage />
      </MemoryRouter>,
    );

    await waitFor(() => expect(screen.getByText("Categoría")).toBeTruthy());
    openRecord("Categoría");
    await waitFor(() => expect(screen.getByText("Bot inicial")).toBeTruthy());
    openRecord("Bot inicial");
    fireEvent.click(
      await screen.findByRole("button", { name: "Editar registro" }),
    );
    fireEvent.change(screen.getByLabelText("Dificultad"), {
      target: { value: "3" },
    });
    fireEvent.change(screen.getByLabelText("Elo"), {
      target: { value: "1800" },
    });
    fireEvent.change(screen.getByLabelText("Configuración de motor"), {
      target: { value: "level: 6" },
    });
    fireEvent.change(screen.getByLabelText("Espera máxima (segundos)"), {
      target: { value: "4" },
    });
    fireEvent.click(screen.getByRole("button", { name: "Guardar cambios" }));

    await waitFor(() =>
      expect(put).toHaveBeenCalledWith(
        "/admin/modules/bot-1",
        expect.objectContaining({
          module: "Bot",
          difficulty: 3,
          rating: 1800,
          engineConfiguration: "level: 6",
          minThinkTimeSeconds: 0,
          maxThinkTimeSeconds: 4,
        }),
      ),
    );
  });

  it("uses bot categories as the canonical entry point instead of opening child bots first", async () => {
    const category = {
      id: "bot-category-direct",
      module: "BotCategory",
      parentId: null,
      code: "AVANZADO",
      name: "Avanzados",
      description: "",
      status: "Active",
      sortOrder: 1,
      summary: "Categoría de bots",
      details: {},
    };
    const bot = {
      id: "bot-direct",
      module: "Bot",
      parentId: "bot-category-direct",
      code: "TORRE",
      name: "Torre táctica",
      description: "Nivel avanzado",
      status: "Active",
      sortOrder: 0,
      summary: "Elo 1800 · dificultad 7",
      details: {},
    };
    get.mockResolvedValue({ data: [category, bot] });
    render(
      <MemoryRouter initialEntries={["/admin/bots"]}>
        <AdminContentPage />
      </MemoryRouter>,
    );
    expect(
      await screen.findByRole("heading", { name: "Categorías de bots" }),
    ).toBeTruthy();
    expect(screen.getByText("Avanzados")).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Ver Bots" })).toBeNull();
    expect(screen.queryByRole("button", { name: "Nuevo Bots" })).toBeNull();
    openRecord("Avanzados");
    expect(await screen.findByText("Torre táctica")).toBeTruthy();
  });

  it("only offers active parents when a child is created from its parent detail", async () => {
    const active = {
      id: "cat-active",
      module: "BotCategory",
      parentId: null,
      code: "ACTIVE",
      name: "Activa",
      description: "",
      status: "Active",
      sortOrder: 1,
      summary: "Categoría de bots",
      details: {},
    };
    const archived = {
      id: "cat-archived",
      module: "BotCategory",
      parentId: null,
      code: "ARCHIVED",
      name: "Archivada",
      description: "",
      status: "Archived",
      sortOrder: 2,
      summary: "Categoría de bots",
      details: {},
    };
    get.mockResolvedValue({ data: [active, archived] });

    render(
      <MemoryRouter initialEntries={["/admin/bots"]}>
        <AdminContentPage />
      </MemoryRouter>,
    );

    await screen.findByText("Activa");
    openRecord("Activa");
    fireEvent.click(await screen.findByRole("button", { name: "Nuevo Bots" }));
    const parentSelect = screen.getByLabelText("Categorías de bots");
    expect(parentSelect).toHaveTextContent("Activa");
    expect(parentSelect).not.toHaveTextContent("Archivada");
  });

  it("mantiene el padre en contexto y no mezcla hijos de otros registros", async () => {
    const firstCategory = {
      id: "cat-first",
      module: "BotCategory",
      parentId: null,
      code: "FIRST",
      name: "Primera categoría",
      description: "",
      status: "Active",
      sortOrder: 1,
      summary: "Categoría de bots",
      details: {},
    };
    const secondCategory = {
      ...firstCategory,
      id: "cat-second",
      code: "SECOND",
      name: "Segunda categoría",
      sortOrder: 2,
    };
    const firstBot = {
      id: "bot-first",
      module: "Bot",
      parentId: firstCategory.id,
      code: "BOT-FIRST",
      name: "Bot de la primera",
      description: "",
      status: "Active",
      sortOrder: 1,
      summary: "Elo 1200",
      details: {},
    };
    const secondBot = {
      ...firstBot,
      id: "bot-second",
      parentId: secondCategory.id,
      code: "BOT-SECOND",
      name: "Bot de la segunda",
    };
    get.mockResolvedValue({
      data: [firstCategory, secondCategory, firstBot, secondBot],
    });
    post.mockResolvedValue({ data: firstBot });

    render(
      <MemoryRouter initialEntries={["/admin/bots"]}>
        <AdminContentPage />
      </MemoryRouter>,
    );

    await screen.findByText("Primera categoría");
    openRecord("Primera categoría");
    fireEvent.click(await screen.findByRole("button", { name: "Nuevo Bots" }));

    const parentSelect = screen.getByLabelText("Categorías de bots");
    expect(parentSelect).toHaveValue(firstCategory.id);
    expect(parentSelect).toBeDisabled();

    fireEvent.change(screen.getByLabelText("Código"), {
      target: { value: "BOT-NEW" },
    });
    fireEvent.change(screen.getByLabelText("Nombre"), {
      target: { value: "Bot nuevo" },
    });
    fireEvent.click(screen.getByRole("button", { name: "Guardar Bots" }));

    await screen.findByRole("heading", { name: "Registros: Bots" });
    expect(screen.getByText("Bot de la primera")).toBeTruthy();
    expect(screen.queryByText("Bot de la segunda")).toBeNull();
    expect(
      screen.getByLabelText("Registro padre en contexto"),
    ).toHaveTextContent("Primera categoría");
  });

  it("keeps every catalog field visible when editing a category and saves its order", async () => {
    const category = {
      id: "topic-1",
      module: "PuzzleTopic",
      parentId: null,
      code: "TACTIC",
      name: "Tácticas",
      description: "Ejercicios tácticos",
      status: "Active",
      sortOrder: 2,
      summary: "Tema de ejercicios",
      details: { Orden: "2", Icono: "No registrado" },
    };
    get.mockResolvedValue({ data: [category] });
    put.mockResolvedValue({ data: category });

    render(
      <MemoryRouter initialEntries={["/admin/entrenamiento"]}>
        <AdminContentPage />
      </MemoryRouter>,
    );

    await waitFor(() => expect(screen.getByText("Tácticas")).toBeTruthy());
    await editRecord("Tácticas");
    expect(screen.getByDisplayValue("TACTIC")).toBeTruthy();
    expect(screen.getByDisplayValue("Tácticas")).toBeTruthy();
    expect(screen.getByDisplayValue("Ejercicios tácticos")).toBeTruthy();
    expect(screen.getByLabelText("Estado")).toBeTruthy();
    fireEvent.change(screen.getByLabelText("Orden"), {
      target: { value: "7" },
    });
    fireEvent.click(screen.getByRole("button", { name: "Guardar cambios" }));

    await waitFor(() =>
      expect(put).toHaveBeenCalledWith(
        "/admin/modules/topic-1",
        expect.objectContaining({ module: "PuzzleTopic", sortOrder: 7 }),
      ),
    );
  });

  it("abre ejercicios como catálogo hijo separado e identifica su tema padre", async () => {
    const topic = {
      id: "topic-exercises",
      module: "PuzzleTopic",
      parentId: null,
      code: "TACTIC",
      name: "Tácticas",
      description: "",
      status: "Active",
      sortOrder: 1,
      summary: "Tema de ejercicios",
      details: {},
    };
    const puzzle = {
      id: "puzzle-1",
      module: "Puzzle",
      parentId: "topic-exercises",
      code: "PIN-01",
      name: "Clavada básica",
      description: "",
      status: "Active",
      sortOrder: 1,
      summary: "Normal · Easy",
      details: { Tema: "topic-exercises" },
    };
    get.mockResolvedValue({ data: [topic, puzzle] });

    render(
      <MemoryRouter initialEntries={["/admin/entrenamiento/ejercicios"]}>
        <AdminContentPage />
      </MemoryRouter>,
    );

    expect(
      await screen.findByRole("heading", { name: "Registros: Ejercicios" }),
    ).toBeTruthy();
    expect(screen.getByText("Normal · Easy · Tema: Tácticas")).toBeTruthy();
    openRecord("Clavada básica");
    expect(await screen.findByText("Tácticas")).toBeTruthy();
  });

  it("abre lecciones como catálogo hijo separado e identifica su categoría padre", async () => {
    const category = {
      id: "lesson-category-1",
      module: "LessonCategory",
      parentId: null,
      code: "OPEN",
      name: "Aperturas",
      description: "",
      status: "Active",
      sortOrder: 1,
      summary: "Categoría de lecciones",
      details: {},
    };
    const lesson = {
      id: "lesson-1",
      module: "Lesson",
      parentId: "lesson-category-1",
      code: "OPEN-01",
      name: "Control del centro",
      description: "Principios básicos",
      status: "Active",
      sortOrder: 0,
      summary: "3 movimientos",
      details: {
        Categoría: "lesson-category-1",
        FEN: "startpos",
        "Máximo de movimientos": "3",
      },
    };
    get.mockResolvedValue({ data: [category, lesson] });

    render(
      <MemoryRouter initialEntries={["/admin/aprendizaje/lecciones"]}>
        <AdminContentPage />
      </MemoryRouter>,
    );

    expect(
      await screen.findByRole("heading", { name: "Registros: Lecciones" }),
    ).toBeTruthy();
    expect(
      screen.getByText("3 movimientos · Categoría: Aperturas"),
    ).toBeTruthy();
    openRecord("Control del centro");
    expect(await screen.findByText("Aperturas")).toBeTruthy();
  });

  it("shows protected ownership and editable visibility when editing a study", async () => {
    const study = {
      id: "study-visibility",
      module: "Study",
      parentId: null,
      code: "",
      name: "Finales",
      description: "Material de estudio",
      status: "Active",
      sortOrder: 0,
      summary: "Private",
      details: {
        Propietario: "owner-visibility",
        Visibilidad: "Private",
        Creado: "2026-11-03T00:00:00.0000000Z",
      },
    };
    get.mockResolvedValue({ data: [study] });
    put.mockResolvedValue({ data: study });

    render(
      <MemoryRouter initialEntries={["/admin/estudios"]}>
        <AdminContentPage />
      </MemoryRouter>,
    );

    await waitFor(() => expect(screen.getByText("Finales")).toBeTruthy());
    await editRecord("Finales");
    expect(screen.getByLabelText("Propietario")).toHaveValue(
      "owner-visibility",
    );
    expect(screen.getByLabelText("Propietario")).toHaveAttribute("readonly");
    fireEvent.change(screen.getByLabelText("Visibilidad"), {
      target: { value: "Public" },
    });
    fireEvent.click(screen.getByRole("button", { name: "Guardar cambios" }));

    await waitFor(() =>
      expect(put).toHaveBeenCalledWith(
        "/admin/modules/study-visibility",
        expect.objectContaining({ module: "Study", visibility: "Public" }),
      ),
    );
  });

  it("keeps catalog media fields in the editor and sends their complete values", async () => {
    const category = {
      id: "lesson-category-media",
      module: "LessonCategory",
      parentId: null,
      code: "OPEN",
      name: "Aperturas",
      description: "Lecciones",
      status: "Active",
      sortOrder: 1,
      summary: "Categoría de lecciones",
      details: {
        Orden: "1",
        Icono: "/assets/openings.png",
        Audio: "/assets/openings.mp3",
      },
    };
    get.mockResolvedValue({ data: [category] });
    put.mockResolvedValue({ data: category });

    render(
      <MemoryRouter initialEntries={["/admin/aprendizaje"]}>
        <AdminContentPage />
      </MemoryRouter>,
    );

    await waitFor(() => expect(screen.getByText("Aperturas")).toBeTruthy());
    await editRecord("Aperturas");
    expect(screen.getByLabelText("URL de ícono")).toHaveValue(
      "/assets/openings.png",
    );
    expect(screen.getByLabelText("URL de audio")).toHaveValue(
      "/assets/openings.mp3",
    );
    fireEvent.change(screen.getByLabelText("URL de audio"), {
      target: { value: "/assets/updated.mp3" },
    });
    fireEvent.click(screen.getByRole("button", { name: "Guardar cambios" }));

    await waitFor(() =>
      expect(put).toHaveBeenCalledWith(
        "/admin/modules/lesson-category-media",
        expect.objectContaining({
          module: "LessonCategory",
          imageUrl: "/assets/openings.png",
          audioUrl: "/assets/updated.mp3",
        }),
      ),
    );
  });

  it("renders catalog media as a preview in the grid and full detail instead of exposing its URL", async () => {
    const category = {
      id: "category-media-preview",
      module: "BotCategory",
      parentId: null,
      code: "EASY",
      name: "Principiantes",
      description: "Bots iniciales",
      status: "Active",
      sortOrder: 1,
      summary: "Categoría de bots",
      details: { Imagen: "/assets/bots/easy.png" },
    };
    get.mockResolvedValue({ data: [category] });

    render(
      <MemoryRouter initialEntries={["/admin/bots/categorias"]}>
        <AdminContentPage />
      </MemoryRouter>,
    );

    const preview = await screen.findByAltText("Imagen de Principiantes");
    expect(preview).toHaveAttribute("src", "/assets/bots/easy.png");
    expect(screen.queryByText("/assets/bots/easy.png")).toBeNull();
    openRecord("Principiantes");
    expect(await screen.findByAltText("Imagen de Principiantes")).toHaveClass(
      "record-media-detail",
    );
  });

  it("does not invent an image column or preview for a legacy table without a media field", async () => {
    const variant = {
      id: "variant-no-media",
      module: "GameVariant",
      parentId: null,
      code: "STANDARD",
      name: "Estándar",
      description: "Ajedrez clásico",
      status: "Active",
      sortOrder: 1,
      summary: "Disponible",
      details: { Código: "STANDARD" },
    };
    get.mockResolvedValue({ data: [variant] });

    render(
      <MemoryRouter initialEntries={["/admin/juego/variantes"]}>
        <AdminContentPage />
      </MemoryRouter>,
    );

    await screen.findByText("Estándar");
    expect(screen.queryByRole("columnheader", { name: "Imagen" })).toBeNull();
    openRecord("Estándar");
    expect(
      await screen.findByRole("heading", { name: "Estándar" }),
    ).toBeTruthy();
    expect(screen.queryByText("Imagen principal")).toBeNull();
    expect(screen.queryByAltText("Imagen de Estándar")).toBeNull();
  });

  it("offers reversible archiving for studies from the administration grid", async () => {
    const study = {
      id: "study-archive",
      module: "Study",
      parentId: null,
      code: "",
      name: "Estudio archivado",
      description: "Con capítulos",
      status: "Active",
      sortOrder: 0,
      summary: "Public",
      details: {
        Propietario: "owner-1",
        Visibilidad: "Public",
        Creado: "2026-11-03T00:00:00.0000000Z",
      },
    };
    get.mockResolvedValue({ data: [study] });
    remove.mockResolvedValue({ data: undefined });

    render(
      <MemoryRouter initialEntries={["/admin/estudios"]}>
        <AdminContentPage />
      </MemoryRouter>,
    );

    await waitFor(() =>
      expect(screen.getByText("Estudio archivado")).toBeTruthy(),
    );
    openRecord("Estudio archivado");
    fireEvent.click(
      await screen.findByRole("button", { name: "Archivar registro" }),
    );
    await waitFor(() =>
      expect(feedback.confirm).toHaveBeenCalledWith(
        "¿Archivar registro?",
        expect.stringContaining("Estudio archivado"),
        expect.objectContaining({ confirmLabel: "Archivar" }),
      ),
    );
    await waitFor(() =>
      expect(remove).toHaveBeenCalledWith("/admin/modules/study-archive", {
        params: { module: "Study" },
      }),
    );
    expect(feedback.success).toHaveBeenCalledWith(
      "Registro archivado",
      expect.stringContaining("Estudio archivado"),
    );
  });

  it("only exposes permanent deletion for an archived catalog record and confirms it before calling the API", async () => {
    const category = {
      id: "bot-category-delete",
      module: "BotCategory",
      parentId: null,
      code: "EMPTY",
      name: "Categoría vacía",
      description: "",
      status: "Archived",
      sortOrder: 1,
      summary: "Sin bots",
      details: {},
    };
    get.mockResolvedValue({ data: [category] });
    remove.mockResolvedValue({ data: undefined });

    render(
      <MemoryRouter initialEntries={["/admin/bots/categorias"]}>
        <AdminContentPage />
      </MemoryRouter>,
    );

    await screen.findByText("Categoría vacía");
    openRecord("Categoría vacía");
    const deleteButton = await screen.findByRole("button", {
      name: "Eliminar definitivamente",
    });
    fireEvent.click(deleteButton);
    expect(
      screen.getByRole("heading", { name: "Eliminar definitivamente" }),
    ).toBeTruthy();
    expect(remove).not.toHaveBeenCalled();
    fireEvent.click(
      screen.getAllByRole("button", { name: "Eliminar definitivamente" })[1],
    );
    await waitFor(() =>
      expect(remove).toHaveBeenCalledWith(
        "/admin/modules/bot-category-delete/permanent",
        { params: { module: "BotCategory" } },
      ),
    );
    expect(feedback.success).toHaveBeenCalledWith(
      "Registro eliminado definitivamente",
      expect.stringContaining("Categoría vacía"),
    );
  });

  it("restaura explícitamente un catálogo archivado y conserva el borrado físico como opción separada", async () => {
    const category = {
      id: "bot-category-restore",
      module: "BotCategory",
      parentId: null,
      code: "RESTORE",
      name: "Categoría restaurable",
      description: "",
      status: "Archived",
      sortOrder: 1,
      summary: "Sin bots",
      details: {},
    };
    get.mockResolvedValue({ data: [category] });
    post.mockResolvedValue({ data: undefined });
    render(
      <MemoryRouter initialEntries={["/admin/bots/categorias"]}>
        <AdminContentPage />
      </MemoryRouter>,
    );

    await screen.findByText("Categoría restaurable");
    openRecord("Categoría restaurable");
    fireEvent.click(
      await screen.findByRole("button", { name: "Restaurar registro" }),
    );
    await waitFor(() =>
      expect(feedback.confirm).toHaveBeenCalledWith(
        "¿Restaurar registro?",
        expect.stringContaining("Categoría restaurable"),
        expect.objectContaining({ confirmLabel: "Restaurar" }),
      ),
    );
    await waitFor(() =>
      expect(post).toHaveBeenCalledWith(
        "/admin/modules/bot-category-restore/restore",
        undefined,
        { params: { module: "BotCategory" } },
      ),
    );
    expect(
      screen.queryByRole("button", { name: "Eliminar definitivamente" }),
    ).toBeNull();
  });

  it("muestra los hijos operativos de un torneo desde la ficha del registro", async () => {
    const tournament = {
      id: "tournament-children",
      module: "Tournament",
      parentId: null,
      code: "CUP-HIJOS",
      name: "Copa con inscritos",
      description: "",
      status: "Scheduled",
      sortOrder: 0,
      summary: "Arena · Standard · 10+0",
      details: { Partidas: "2", "Ronda actual": "1" },
    };
    const participant = {
      userId: "user-1",
      displayName: "Jugadora inscrita",
      status: "Active",
      rank: 1,
      score: 2,
      wins: 2,
      draws: 0,
      losses: 0,
      streak: 2,
      rating: 1500,
      isInArenaLobby: false,
      hasActiveArenaGame: false,
    };
    get.mockImplementation((path: string) =>
      Promise.resolve({
        data: path.includes("/participants") ? [participant] : [tournament],
      }),
    );

    render(
      <MemoryRouter initialEntries={["/admin/torneos"]}>
        <AdminContentPage />
      </MemoryRouter>,
    );

    await screen.findByText("Copa con inscritos");
    openRecord("Copa con inscritos");
    expect(
      await screen.findByRole("heading", { name: "Jugadores y partidas" }),
    ).toBeTruthy();
    expect(await screen.findByText("Jugadora inscrita")).toBeTruthy();
    expect(screen.getByText(/Partidas: 2/)).toBeTruthy();
    expect(screen.getByRole("link", { name: "Operar torneo" })).toHaveAttribute(
      "href",
      "/admin/torneos/operacion?tournamentId=tournament-children",
    );
    fireEvent.click(screen.getByRole("button", { name: "Ver detalle" }));
    expect(
      screen.getByRole("heading", { name: "Jugadora inscrita" }),
    ).toBeTruthy();
    expect(screen.getByText("2 / 0 / 0")).toBeTruthy();
  });
});
