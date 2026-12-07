import { useEffect, useMemo, useState, type FormEvent } from "react";
import { Link, useLocation } from "react-router-dom";
import {
  apiClient,
  requestErrorDetail,
} from "../infrastructure/http/apiClient";
import { useFeedback } from "../components/FeedbackDialog";
import { AdminRecordDetailPage } from "../components/AdminRecordDetailPage";
import {
  RecordMediaPreview,
  recordMediaValue,
} from "../components/RecordMediaPreview";
import {
  BackofficeDataGrid,
  type BackofficeGridColumn,
} from "../components/BackofficeDataGrid";
import { BackofficeBulkArchiveButton } from "../components/BackofficeBulkArchiveButton";
import {
  BackofficeEditorForm,
  BackofficeFormSection,
  BackofficeReadOnlyField,
} from "../components/BackofficeEditorForm";
import { downloadTournamentCsv } from "./tournamentAdminExport";

const modules = [
  ["GamePosition", "Posiciones"],
  ["GameMode", "Modalidades"],
  ["GameTimeControl", "Ritmos"],
  ["GameVariant", "Variantes"],
  ["BotCategory", "Categorías de bots"],
  ["Bot", "Bots"],
  ["PuzzleTopic", "Temas de ejercicios"],
  ["Puzzle", "Ejercicios"],
  ["LessonCategory", "Categorías de lecciones"],
  ["Lesson", "Lecciones"],
  ["Study", "Estudios"],
  ["StudyChapter", "Capítulos"],
  ["Tournament", "Torneos"],
] as const;
type Module = (typeof modules)[number][0];
type Item = {
  id: string;
  module: Module;
  parentId: string | null;
  code: string;
  name: string;
  description: string;
  status: string;
  sortOrder: number;
  summary: string;
  details?: Record<string, string>;
};
type AcademyOption = {
  id: string;
  code: string;
  name: string;
  isActive: boolean;
};
type TournamentTrainerOption = {
  id: string;
  email: string;
  displayName: string;
  isActive: boolean;
};
type TournamentTrainerPage = { items: TournamentTrainerOption[] };
type TournamentParticipant = {
  userId: string;
  displayName: string;
  avatarUrl?: string | null;
  status: string;
  rank: number;
  score: number;
  wins: number;
  draws: number;
  losses: number;
  streak: number;
  rating: number;
  isInArenaLobby: boolean;
  hasActiveArenaGame: boolean;
};
const parentModule: Partial<Record<Module, Module>> = {
  GameTimeControl: "GameMode",
  Bot: "BotCategory",
  Puzzle: "PuzzleTopic",
  Lesson: "LessonCategory",
  StudyChapter: "Study",
};
const childModule: Partial<Record<Module, Module>> = {
  GameMode: "GameTimeControl",
  BotCategory: "Bot",
  PuzzleTopic: "Puzzle",
  LessonCategory: "Lesson",
  Study: "StudyChapter",
};
const archivable = new Set<Module>([
  "GamePosition",
  "GameMode",
  "GameTimeControl",
  "GameVariant",
  "BotCategory",
  "Bot",
  "PuzzleTopic",
  "Puzzle",
  "LessonCategory",
  "Lesson",
  "Study",
  "Tournament",
]);
// Matriz de medios comprobada en los XML de legacy. No se añade una columna de
// imagen a un catálogo si su tabla original no declara un campo Image.
// ImagenIcono se proyecta como Icono por el contrato local actual.
const legacyMediaFields: Partial<Record<Module, readonly string[]>> = {
  BotCategory: ["Imagen"],
  Bot: ["Imagen"],
  PuzzleTopic: ["Icono"],
  LessonCategory: ["Icono"],
  Lesson: ["Imagen ícono", "Imagen pieza", "ImagenIcono", "ImagenPieza"],
};
const label = (module: Module) =>
  modules.find(([value]) => value === module)![1];
const empty = () => ({
  parentId: "",
  ownerUserId: "",
  createdAtUtc: "",
  code: "",
  name: "",
  description: "",
  status: "Active",
  sortOrder: 0,
  imageUrl: "",
  audioUrl: "",
  fen: "",
  pgn: "",
  initialMove: "",
  finalMove: "",
  solutionMoves: "",
  mode: "",
  hint: "",
  maximumAttempts: 3,
  puzzleDifficulty: "Normal",
  difficulty: 1,
  rating: 1200,
  engineConfiguration: "level: 1, movetime: 100, depth: 5",
  minThinkTimeSeconds: 0,
  maxThinkTimeSeconds: 0,
  maximumMoves: 1,
  startsAtUtc: "",
  endsAtUtc: "",
  tournamentType: "Arena",
  gameMode: "Standard",
  variant: "Standard",
  initialFen: "",
  initialSeconds: 600,
  initialMinutes: 10,
  incrementSeconds: 0,
  rounds: 5,
  minimumRating: 0,
  maximumRating: 3500,
  minimumPlayers: 4,
  maximumPlayers: 500,
  minimumGames: 3,
  minimumStreak: 1,
  streakIncrement: 0.5,
  maximumStreak: 5,
  academyId: "",
  visibility: "Public",
  trainerUserId: "",
  evaluationType: "Evaluated",
  initialPositionId: "",
  manualDurationMinutes: 10,
  manualIncrement: 1,
});
const localDateTimeInput = (value: string | undefined) => {
  const parsed = value ? new Date(value) : null;
  if (!parsed || Number.isNaN(parsed.valueOf())) return "";
  return new Date(parsed.getTime() - parsed.getTimezoneOffset() * 60_000)
    .toISOString()
    .slice(0, 16);
};
const numberDetail = (value: string | undefined, fallback: number) =>
  Number.isFinite(Number(value)) ? Number(value) : fallback;

export function AdminContentPage() {
  const location = useLocation();
  const feedback = useFeedback();
  // The catalog entry point is always the parent.  Child routes remain valid for
  // bookmarked, read-only lookup, but they are intentionally not the navigation's
  // starting point: category → bot, topic → exercise, category → lesson.
  const root: Module =
    (
      {
        "/admin/juego/posiciones": "GamePosition",
        "/admin/juego/modalidades": "GameMode",
        "/admin/juego/variantes": "GameVariant",
        "/admin/bots": "BotCategory",
        "/admin/bots/categorias": "BotCategory",
        "/admin/entrenamiento": "PuzzleTopic",
        "/admin/entrenamiento/temas": "PuzzleTopic",
        "/admin/entrenamiento/ejercicios": "Puzzle",
        "/admin/aprendizaje": "LessonCategory",
        "/admin/aprendizaje/categorias": "LessonCategory",
        "/admin/aprendizaje/lecciones": "Lesson",
        "/admin/estudios": "Study",
        "/admin/torneos": "Tournament",
        "/admin/torneos/catalogo": "Tournament",
      } as Record<string, Module>
    )[location.pathname] ?? "BotCategory";
  const [items, setItems] = useState<Item[]>([]);
  const [academies, setAcademies] = useState<AcademyOption[]>([]);
  const [tournamentTrainers, setTournamentTrainers] = useState<
    TournamentTrainerOption[]
  >([]);
  const [module, setModule] = useState<Module>(root);
  const [scopedParentId, setScopedParentId] = useState("");
  const [form, setForm] = useState(empty);
  const [editorOpen, setEditorOpen] = useState(false);
  const [editing, setEditing] = useState<Item | null>(null);
  const [selected, setSelected] = useState<Item | null>(null);
  const [tournamentParticipants, setTournamentParticipants] = useState<
    TournamentParticipant[]
  >([]);
  const [tournamentParticipantsLoading, setTournamentParticipantsLoading] =
    useState(false);
  const [selectedTournamentParticipant, setSelectedTournamentParticipant] =
    useState<TournamentParticipant | null>(null);
  const [selectedRecordIds, setSelectedRecordIds] = useState<string[]>([]);
  const [pendingPermanentDeletion, setPendingPermanentDeletion] =
    useState<Item | null>(null);
  const [operationInProgress, setOperationInProgress] = useState<string | null>(
    null,
  );
  const [returnFocusRecordId, setReturnFocusRecordId] = useState<string | null>(
    null,
  );
  const [filter, setFilter] = useState("");
  const [tournamentAcademyFilter, setTournamentAcademyFilter] = useState("");
  const [tournamentStatusFilter, setTournamentStatusFilter] = useState("");
  const [tournamentTypeFilter, setTournamentTypeFilter] = useState("");
  const [tournamentVariantFilter, setTournamentVariantFilter] = useState("");
  const reload = async () =>
    setItems((await apiClient.get<Item[]>("/admin/modules")).data);
  useEffect(() => {
    void reload().catch(() =>
      feedback.error(
        "No se pudo cargar",
        "No se pudieron cargar los registros del módulo.",
      ),
    );
  }, [feedback]);
  useEffect(() => {
    if (module !== "Tournament") return;
    void Promise.allSettled([
      apiClient.get<AcademyOption[]>("/admin/academies"),
      apiClient.get<TournamentTrainerPage>(
        "/admin/users?page=1&pageSize=100&sort=name_asc&active=true",
      ),
    ]).then(([academyResult, trainerResult]) => {
      if (
        academyResult.status === "fulfilled" &&
        Array.isArray(academyResult.value.data)
      )
        setAcademies(
          academyResult.value.data.filter(
            (academy) => academy.isActive === true,
          ),
        );
      else
        feedback.error(
          "No se pudieron cargar las academias",
          "El torneo puede guardarse sin academia, pero no se podrá asociar a una academia desde este formulario.",
        );
      if (
        trainerResult.status === "fulfilled" &&
        Array.isArray(trainerResult.value.data?.items)
      )
        setTournamentTrainers(
          trainerResult.value.data.items.filter(
            (user) => user.isActive === true,
          ),
        );
      else setTournamentTrainers([]);
    });
  }, [feedback, module]);
  useEffect(() => {
    setModule(root);
    setScopedParentId("");
    setForm(empty());
    setEditorOpen(false);
    setEditing(null);
    setSelected(null);
    setSelectedRecordIds([]);
  }, [root]);
  useEffect(() => {
    if (
      !selected ||
      selected.module !== "Tournament" ||
      editorOpen ||
      editing
    ) {
      setTournamentParticipants([]);
      setTournamentParticipantsLoading(false);
      return;
    }
    let current = true;
    setTournamentParticipantsLoading(true);
    const request = apiClient.get<TournamentParticipant[]>(
      `/admin/tournaments/${selected.id}/participants`,
    );
    // The HTTP client always returns a promise in the application. Guarding this
    // also makes the detail fail closed if a host integration cannot issue the
    // related-record request; the tournament configuration remains usable.
    if (!request || typeof request.then !== "function") {
      setTournamentParticipantsLoading(false);
      return () => {
        current = false;
      };
    }
    void request
      .then((response) => {
        if (!current) return;
        setTournamentParticipants(
          response.data.filter(
            (item) =>
              typeof item.userId === "string" &&
              typeof item.displayName === "string",
          ),
        );
      })
      .catch(() => {
        if (current) setTournamentParticipants([]);
      })
      .finally(() => {
        if (current) setTournamentParticipantsLoading(false);
      });
    return () => {
      current = false;
    };
  }, [editing, editorOpen, selected]);
  useEffect(() => {
    if (selected || editorOpen || !returnFocusRecordId) return;
    const selector = `[data-record-id="${returnFocusRecordId}"]`;
    const target = document.querySelector<HTMLElement>(selector);
    if (target) target.focus();
    setReturnFocusRecordId(null);
  }, [editorOpen, returnFocusRecordId, selected]);
  const parents = useMemo(
    () =>
      parentModule[module]
        ? items.filter(
            (item) =>
              item.module === parentModule[module] && item.status === "Active",
          )
        : [],
    [items, module],
  );
  // Tournament configuration follows the legacy dependency chain: an active
  // modality owns active rhythms, and a tournament can only use an active
  // server-supported variant.  Keep a stored historical value visible while
  // editing, but never offer it as a new selectable configuration.
  const tournamentModes = useMemo(
    () =>
      items.filter(
        (item) => item.module === "GameMode" && item.status === "Active",
      ),
    [items],
  );
  const tournamentVariants = useMemo(
    () =>
      items.filter(
        (item) => item.module === "GameVariant" && item.status === "Active",
      ),
    [items],
  );
  const tournamentPositions = useMemo(
    () =>
      items.filter(
        (item) => item.module === "GamePosition" && item.status === "Active",
      ),
    [items],
  );
  const tournamentMode = useMemo(
    () =>
      items.find(
        (item) =>
          item.module === "GameMode" &&
          item.code.toLocaleLowerCase() === form.gameMode.toLocaleLowerCase(),
      ),
    [items, form.gameMode],
  );
  const tournamentRhythms = useMemo(
    () =>
      items.filter(
        (item) =>
          item.module === "GameTimeControl" &&
          item.status === "Active" &&
          item.parentId === tournamentMode?.id,
      ),
    [items, tournamentMode],
  );
  const tournamentRhythmValue = `${Math.floor(form.initialSeconds / 60)}+${form.incrementSeconds}`;
  const tournamentConfigurationLocked = Boolean(
    editing && ["Running", "Finished", "Cancelled"].includes(editing.status),
  );
  const parentName = (item: Item) =>
    item.parentId
      ? (items.find((parent) => parent.id === item.parentId)?.name ??
        item.parentId)
      : "";
  const configuration = (item: Item) => {
    if (!parentName(item)) return item.summary || "Sin detalle";
    if (item.module === "Bot" || item.module === "Lesson")
      return `${item.summary} · Categoría: ${parentName(item)}`;
    if (item.module === "Puzzle")
      return `${item.summary} · Tema: ${parentName(item)}`;
    if (item.module === "GameTimeControl")
      return `${item.summary} · Modalidad: ${parentName(item)}`;
    return item.summary || "Sin detalle";
  };
  const rows = useMemo(
    () =>
      items.filter((item) => {
        if (
          item.module !== module ||
          (scopedParentId && item.parentId !== scopedParentId) ||
          !`${item.code} ${item.name} ${item.description} ${item.summary} ${parentName(item)} ${Object.values(item.details ?? {}).join(" ")}`
            .toLocaleLowerCase()
            .includes(filter.toLocaleLowerCase())
        )
          return false;
        if (module !== "Tournament") return true;
        return (
          (!tournamentAcademyFilter ||
            item.details?.AcademiaId === tournamentAcademyFilter) &&
          (!tournamentStatusFilter || item.status === tournamentStatusFilter) &&
          (!tournamentTypeFilter ||
            item.details?.Tipo === tournamentTypeFilter) &&
          (!tournamentVariantFilter ||
            item.details?.Variante === tournamentVariantFilter)
        );
      }),
    [
      items,
      module,
      scopedParentId,
      filter,
      tournamentAcademyFilter,
      tournamentStatusFilter,
      tournamentTypeFilter,
      tournamentVariantFilter,
    ],
  );
  const selectedChildren = useMemo(
    () =>
      selected && childModule[selected.module]
        ? items.filter(
            (item) =>
              item.module === childModule[selected.module] &&
              item.parentId === selected.id,
          )
        : [],
    [items, selected],
  );
  const mediaFieldsFor = (target: Module) => legacyMediaFields[target] ?? [];
  const hasLegacyMedia = (target: Module) => mediaFieldsFor(target).length > 0;
  const itemMedia = (item: Item) =>
    recordMediaValue(item.details, mediaFieldsFor(item.module));
  const detailValue = (item: Item, key: string, value: string) => {
    const normalized = value || "No registrado";
    const media = mediaFieldsFor(item.module).some(
      (field) =>
        field.localeCompare(key, "es", { sensitivity: "accent" }) === 0,
    );
    const chessText = /^(fen|pgn|secuencia de solución)$/i.test(key);
    if (media)
      return (
        <RecordMediaPreview
          value={normalized}
          alt={`${key} de ${item.name}`}
          fallback={item.name.slice(0, 1).toUpperCase()}
          variant="detail"
        />
      );
    if (chessText) return <code>{normalized}</code>;
    return normalized;
  };
  const isArchived = (item: Item) =>
    item.status === "Archived" ||
    (item.module === "Tournament" && item.status === "Cancelled");
  const canArchive = (item: Item) =>
    archivable.has(item.module) &&
    (item.module !== "Tournament" ||
      item.status === "Draft" ||
      item.status === "Scheduled");
  const catalogColumns: BackofficeGridColumn<Item>[] = [
    {
      id: "image",
      title: "Imagen",
      render: (item) => (
        <RecordMediaPreview
          value={itemMedia(item)}
          alt={`Imagen de ${item.name}`}
          fallback={item.name.slice(0, 1).toUpperCase()}
        />
      ),
    },
    {
      id: "record",
      title: "Registro",
      sortValue: (item) => item.name,
      render: (item) => (
        <div className="record-primary">
          <span>
            <strong>{item.name}</strong>
            <small>{item.description || "Sin descripción"}</small>
          </span>
        </div>
      ),
    },
    {
      id: "code",
      title: "Código",
      sortValue: (item) => item.code,
      render: (item) => <code>{item.code || "—"}</code>,
    },
    {
      id: "configuration",
      title: "Configuración",
      sortValue: (item) => configuration(item),
      render: (item) => configuration(item),
    },
    {
      id: "status",
      title: "Estado",
      sortValue: (item) => item.status,
      render: (item) => (
        <span
          className={
            item.status === "Active" ? "status-active" : "status-inactive"
          }
        >
          {item.status}
        </span>
      ),
    },
  ];
  const tournamentColumns: BackofficeGridColumn<Item>[] = [
    {
      id: "code",
      title: "Código",
      sortValue: (item) => item.code,
      render: (item) => <code>{item.code || "—"}</code>,
    },
    {
      id: "academy",
      title: "Academia",
      sortValue: (item) => item.details?.Academia ?? "",
      render: (item) => item.details?.Academia ?? "Sin academia",
    },
    {
      id: "record",
      title: "Nombre",
      sortValue: (item) => item.name,
      render: (item) => <strong>{item.name}</strong>,
    },
    {
      id: "starts",
      title: "Fecha inicio",
      sortValue: (item) => item.details?.Inicio ?? "",
      render: (item) =>
        item.details?.Inicio
          ? new Date(item.details.Inicio).toLocaleString("es-PE")
          : "—",
    },
    {
      id: "ends",
      title: "Fecha fin",
      sortValue: (item) => item.details?.Fin ?? "",
      render: (item) =>
        item.details?.Fin
          ? new Date(item.details.Fin).toLocaleString("es-PE")
          : "—",
    },
    {
      id: "type",
      title: "Tipo",
      sortValue: (item) => item.details?.Tipo ?? "",
      render: (item) => item.details?.Tipo ?? "—",
    },
    {
      id: "mode",
      title: "Modalidad",
      sortValue: (item) => item.details?.Modalidad ?? "",
      render: (item) => item.details?.Modalidad ?? "—",
    },
    {
      id: "rhythm",
      title: "Ritmo",
      sortValue: (item) =>
        `${item.details?.["Ritmo inicial"] ?? ""}+${item.details?.Incremento ?? ""}`,
      render: (item) =>
        `${Math.floor(Number(item.details?.["Ritmo inicial"] ?? 0) / 60)} + ${item.details?.Incremento ?? 0}`,
    },
    {
      id: "status",
      title: "Estado",
      sortValue: (item) => item.status,
      render: (item) => (
        <span
          className={
            item.status === "Scheduled" || item.status === "Running"
              ? "status-active"
              : "status-inactive"
          }
        >
          {item.status}
        </span>
      ),
    },
  ];
  const columnsFor = (target: Module) => {
    const baseColumns =
      target === "Tournament" ? tournamentColumns : catalogColumns;
    const visibleColumns = hasLegacyMedia(target)
      ? baseColumns
      : baseColumns.filter((column) => column.id !== "image");
    if (!parentModule[target]) return visibleColumns;
    const parentColumn: BackofficeGridColumn<Item> = {
      id: "parent",
      title: label(parentModule[target]!),
      sortValue: parentName,
      render: (item) => parentName(item) || "Sin padre asociado",
    };
    const recordIndex = visibleColumns.findIndex(
      (column) => column.id === "record",
    );
    return [
      ...visibleColumns.slice(0, recordIndex + 1),
      parentColumn,
      ...visibleColumns.slice(recordIndex + 1),
    ];
  };
  const set = (name: string, value: string | number) =>
    setForm((current) => ({ ...current, [name]: value }));
  const selectModule = (next: Module, parentId = "") => {
    setModule(next);
    setScopedParentId(parentId);
    setForm({ ...empty(), parentId });
    setEditing(null);
    setSelected(null);
    setSelectedRecordIds([]);
    setFilter("");
    setTournamentAcademyFilter("");
    setTournamentStatusFilter("");
    setTournamentTypeFilter("");
    setTournamentVariantFilter("");
    setEditorOpen(false);
  };
  const openDetail = (item: Item) => {
    setReturnFocusRecordId(item.id);
    setEditorOpen(false);
    setEditing(null);
    if (item.parentId && parentModule[item.module]) {
      setModule(item.module);
      setScopedParentId(item.parentId);
    }
    setSelected(item);
  };
  const openEdit = (item: Item) => {
    const details = item.details ?? {};
    setReturnFocusRecordId(item.id);
    setSelected(item);
    setModule(item.module);
    setScopedParentId(item.parentId ?? "");
    setForm({
      ...empty(),
      parentId: item.parentId ?? "",
      ownerUserId: details.Propietario ?? "",
      createdAtUtc: details.Creado ?? "",
      code: item.code,
      name: item.name,
      description: item.description,
      status: item.status,
      sortOrder: item.sortOrder,
      imageUrl:
        details.Imagen === "No registrado"
          ? ""
          : (details.Imagen ?? details.Icono === "No registrado")
            ? ""
            : (details.Icono ?? ""),
      audioUrl: details.Audio === "No registrado" ? "" : (details.Audio ?? ""),
      fen: details.FEN === "No registrado" ? "" : (details.FEN ?? ""),
      pgn: details.PGN ?? "",
      initialMove: details["Movimiento inicial"] ?? "",
      finalMove: details["Movimiento final"] ?? "",
      solutionMoves:
        details["Secuencia de solución"] === "No registrado"
          ? ""
          : (details["Secuencia de solución"] ?? ""),
      mode: details.Modo ?? details.Orientación ?? "",
      hint: details.Pista ?? "",
      maximumAttempts: numberDetail(details["Máximo de intentos"], 3),
      puzzleDifficulty: details["Dificultad de Rush"] ?? "Normal",
      difficulty: numberDetail(details.Dificultad, 1),
      rating: numberDetail(details.Elo, 1200),
      engineConfiguration: details.Motor ?? "level: 1, movetime: 100, depth: 5",
      minThinkTimeSeconds: numberDetail(details["Espera mínima"], 0),
      maxThinkTimeSeconds: numberDetail(details["Espera máxima"], 0),
      maximumMoves: numberDetail(details["Máximo de movimientos"], 1),
      startsAtUtc: localDateTimeInput(details.Inicio),
      endsAtUtc: localDateTimeInput(details.Fin),
      tournamentType: details.Tipo ?? "Arena",
      gameMode: details.Modalidad ?? "Standard",
      variant: details.Variante ?? "standard",
      initialFen:
        details["FEN inicial"] === "No registrado"
          ? ""
          : (details["FEN inicial"] ?? ""),
      initialSeconds: numberDetail(details["Ritmo inicial"], 600),
      initialMinutes: numberDetail(details["Tiempo (minutos)"], 10),
      incrementSeconds: numberDetail(
        details.Incremento ?? details["Incremento (segundos)"],
        0,
      ),
      rounds: numberDetail(details.Rondas, 5),
      minimumRating: numberDetail(details["Elo mínimo"], 0),
      maximumRating: numberDetail(details["Elo máximo"], 3500),
      minimumPlayers: numberDetail(details["Jugadores mínimos"], 4),
      maximumPlayers: numberDetail(details["Jugadores máximos"], 500),
      minimumGames: numberDetail(details["Mínimo de partidas"], 3),
      minimumStreak: numberDetail(details["Min racha"], 1),
      streakIncrement: numberDetail(details["Incremento racha"], 0.5),
      maximumStreak: numberDetail(details["Max racha"], 5),
      academyId: details.AcademiaId ?? "",
      visibility: details.Visibilidad ?? "Public",
      trainerUserId: details.EntrenadorId ?? "",
      evaluationType: details["Tipo de evaluación"] ?? "Evaluated",
      initialPositionId: details["Posición inicial Id"] ?? "",
      manualDurationMinutes: numberDetail(details["Duración manual"], 10),
      manualIncrement: numberDetail(details["Incremento manual"], 1),
    });
    setEditing(item);
    setEditorOpen(true);
  };
  const archive = async (item: Item) => {
    const isTournament = item.module === "Tournament";
    const body = isTournament
      ? `${item.name} se cancelará y dejará de estar disponible para inscripciones u operación. Solo podrá eliminarse definitivamente si no tiene dependencias.`
      : `${item.name} dejará de estar disponible para nuevas operaciones. No se borrará y podrás restaurarlo después.`;
    if (
      operationInProgress ||
      !(await feedback.confirm(
        isTournament ? "¿Archivar torneo?" : "¿Archivar registro?",
        body,
        { confirmLabel: "Archivar", cancelLabel: "Conservar" },
      ))
    )
      return;
    setOperationInProgress(item.id);
    try {
      await apiClient.delete(`/admin/modules/${item.id}`, {
        params: { module: item.module },
      });
      await reload();
      setSelected(null);
      feedback.success(
        isTournament ? "Torneo archivado" : "Registro archivado",
        isTournament
          ? `${item.name} fue cancelado y ya no está disponible para el público.`
          : `${item.name} dejó de estar disponible para nuevas operaciones. Puedes restaurarlo desde la grilla.`,
      );
    } catch (error) {
      feedback.error(
        isTournament ? "No se pudo archivar el torneo" : "No se pudo archivar",
        requestErrorDetail(error) ??
          (isTournament
            ? "Solo se pueden archivar torneos en borrador o programados."
            : "Archiva primero los registros hijos o revisa los permisos del administrador."),
      );
    } finally {
      setOperationInProgress(null);
    }
  };
  const restore = async (item: Item) => {
    if (
      operationInProgress ||
      !(await feedback.confirm(
        "¿Restaurar registro?",
        `${item.name} volverá a estar disponible. Sus relaciones padre deben encontrarse activas.`,
        { confirmLabel: "Restaurar", cancelLabel: "Cancelar" },
      ))
    )
      return;
    setOperationInProgress(item.id);
    try {
      await apiClient.post(`/admin/modules/${item.id}/restore`, undefined, {
        params: { module: item.module },
      });
      await reload();
      setSelected(null);
      feedback.success(
        "Registro restaurado",
        `${item.name} volvió a estar disponible para operaciones nuevas.`,
      );
    } catch (error) {
      feedback.error(
        "No se pudo restaurar",
        requestErrorDetail(error) ??
          "Activa primero el registro padre o revisa las dependencias.",
      );
    } finally {
      setOperationInProgress(null);
    }
  };
  const permanentlyDelete = async () => {
    const item = pendingPermanentDeletion;
    if (!item) return;
    if (operationInProgress) return;
    setOperationInProgress(item.id);
    try {
      await apiClient.delete(`/admin/modules/${item.id}/permanent`, {
        params: { module: item.module },
      });
      await reload();
      setSelected(null);
      setPendingPermanentDeletion(null);
      feedback.success(
        "Registro eliminado definitivamente",
        `${item.name} no tenía dependencias y fue retirado de la base local.`,
      );
    } catch (error) {
      setPendingPermanentDeletion(null);
      feedback.error(
        "No se puede eliminar definitivamente",
        requestErrorDetail(error) ??
          "El registro todavía tiene dependencias o no fue archivado previamente.",
      );
    } finally {
      setOperationInProgress(null);
    }
  };
  const selectedRecords = items.filter((item) =>
    selectedRecordIds.includes(item.id),
  );
  const bulkRecordOperation = async (permanent: boolean) => {
    const eligible = selectedRecords.filter((item) =>
      permanent ? isArchived(item) : canArchive(item) && !isArchived(item),
    );
    if (eligible.length === 0) {
      feedback.validation(
        "No hay registros elegibles",
        permanent
          ? "Selecciona registros archivados y sin dependencias."
          : "Selecciona registros activos que admitan archivo.",
      );
      return;
    }
    if (
      !(await feedback.confirm(
        permanent
          ? "¿Eliminar registros definitivamente?"
          : "¿Archivar registros seleccionados?",
        `${eligible.length} registro(s) serán procesados. Las dependencias y estados se validarán individualmente.`,
        {
          confirmLabel: permanent ? "Eliminar definitivamente" : "Archivar",
          cancelLabel: "Cancelar",
        },
      ))
    )
      return;
    setOperationInProgress("record-bulk");
    const results = await Promise.allSettled(
      eligible.map((item) =>
        apiClient.delete(
          `/admin/modules/${item.id}${permanent ? "/permanent" : ""}`,
          { params: { module: item.module } },
        ),
      ),
    );
    const completed = results.filter(
      (result) => result.status === "fulfilled",
    ).length;
    const failed = results.length - completed;
    await reload();
    setSelectedRecordIds((current) =>
      current.filter((id) => !eligible.some((item) => item.id === id)),
    );
    setOperationInProgress(null);
    if (failed > 0)
      feedback.error(
        "Operación masiva incompleta",
        `${completed} registro(s) procesados y ${failed} rechazados por estado o dependencias.`,
      );
    else
      feedback.success(
        permanent ? "Registros eliminados" : "Registros archivados",
        `${completed} registro(s) fueron procesados correctamente.`,
      );
  };
  const tournamentValidationError = () => {
    if (module !== "Tournament") return null;
    const startsAt = new Date(form.startsAtUtc).valueOf();
    const endsAt = new Date(form.endsAtUtc).valueOf();
    if (
      !Number.isFinite(startsAt) ||
      !Number.isFinite(endsAt) ||
      endsAt <= startsAt
    )
      return "La fecha y hora de fin deben ser posteriores al inicio.";
    if (form.minimumRating > form.maximumRating)
      return "El ELO máximo debe ser igual o mayor que el ELO mínimo.";
    if (form.maximumPlayers < form.minimumPlayers)
      return "El cupo máximo debe ser igual o mayor que el cupo mínimo.";
    if (form.tournamentType === "Swiss" && form.rounds < 1)
      return "Un torneo suizo debe tener al menos una ronda.";
    if (
      form.tournamentType === "Arena" &&
      form.maximumStreak < form.minimumStreak
    )
      return "La racha máxima debe ser igual o mayor que la racha mínima.";
    if (
      form.manualDurationMinutes <= 0 ||
      form.manualDurationMinutes > 1440 ||
      form.manualIncrement < 0 ||
      form.manualIncrement > 600
    )
      return "La duración e incremento manual están fuera del rango permitido.";
    if (
      !tournamentModes.some(
        (item) =>
          item.code.toLocaleLowerCase() === form.gameMode.toLocaleLowerCase(),
      )
    )
      return "Selecciona una modalidad activa para el torneo.";
    if (!tournamentRhythms.some((item) => item.code === tournamentRhythmValue))
      return "Selecciona un ritmo activo que pertenezca a la modalidad elegida.";
    return null;
  };
  const submit = async (event: FormEvent) => {
    event.preventDefault();
    const validationError = tournamentValidationError();
    if (validationError) {
      feedback.validation("Configuración de torneo inválida", validationError);
      return;
    }
    try {
      if (editing)
        await apiClient.put(`/admin/modules/${editing.id}`, {
          module: editing.module,
          code: form.code,
          name: form.name,
          description: form.description,
          status: form.status,
          ...(editing.module === "GameTimeControl"
            ? {
                initialMinutes: form.initialMinutes,
                incrementSeconds: form.incrementSeconds,
              }
            : editing.module === "BotCategory" ||
                editing.module === "PuzzleTopic" ||
                editing.module === "LessonCategory"
              ? {
                  sortOrder: form.sortOrder,
                  imageUrl: form.imageUrl,
                  ...(editing.module === "LessonCategory"
                    ? { audioUrl: form.audioUrl }
                    : {}),
                }
              : editing.module === "Bot"
                ? {
                    imageUrl: form.imageUrl,
                    difficulty: form.difficulty,
                    rating: form.rating,
                    engineConfiguration: form.engineConfiguration,
                    minThinkTimeSeconds: form.minThinkTimeSeconds,
                    maxThinkTimeSeconds: form.maxThinkTimeSeconds,
                  }
                : editing.module === "Puzzle"
                  ? {
                      sortOrder: form.sortOrder,
                      fen: form.fen,
                      pgn: form.pgn,
                      initialMove: form.initialMove,
                      finalMove: form.finalMove,
                      solutionMoves: form.solutionMoves,
                      mode: form.mode,
                      puzzleDifficulty: form.puzzleDifficulty,
                      hint: form.hint || null,
                      maximumAttempts: form.maximumAttempts,
                    }
                  : editing.module === "Lesson"
                    ? { fen: form.fen, maximumMoves: form.maximumMoves }
                    : editing.module === "Study"
                      ? { visibility: form.visibility }
                      : editing.module === "StudyChapter"
                        ? {
                            sortOrder: form.sortOrder,
                            fen: form.fen,
                            pgn: form.pgn,
                            mode: form.mode,
                          }
                        : editing.module === "Tournament"
                          ? {
                              academyId: form.academyId || null,
                              replaceAcademyAssignment: true,
                              startsAtUtc: form.startsAtUtc
                                ? new Date(form.startsAtUtc).toISOString()
                                : null,
                              endsAtUtc: form.endsAtUtc
                                ? new Date(form.endsAtUtc).toISOString()
                                : null,
                              tournamentType: form.tournamentType,
                              gameMode: form.gameMode,
                              variant: form.variant,
                              initialFen: form.initialFen || null,
                              initialSeconds: form.initialSeconds,
                              incrementSeconds: form.incrementSeconds,
                              rounds: form.rounds,
                              minimumRating: form.minimumRating,
                              maximumRating: form.maximumRating,
                              minimumPlayers: form.minimumPlayers,
                              maximumPlayers: form.maximumPlayers,
                              minimumGames: form.minimumGames,
                              minimumStreak: form.minimumStreak,
                              streakIncrement: form.streakIncrement,
                              maximumStreak: form.maximumStreak,
                              visibility: form.visibility,
                              trainerUserId: form.trainerUserId || null,
                              evaluationType: form.evaluationType,
                              initialPositionId: form.initialPositionId || null,
                              manualDurationMinutes: form.manualDurationMinutes,
                              manualIncrement: form.manualIncrement,
                              replaceLegacyConfiguration: true,
                            }
                          : {}),
        });
      else
        await apiClient.post("/admin/modules", {
          ...form,
          module,
          parentId: form.parentId || null,
          academyId:
            module === "Tournament" ? form.academyId || null : undefined,
          startsAtUtc: form.startsAtUtc
            ? new Date(form.startsAtUtc).toISOString()
            : null,
          endsAtUtc: form.endsAtUtc
            ? new Date(form.endsAtUtc).toISOString()
            : null,
        });
      await reload();
      feedback.success(
        editing ? "Registro actualizado" : "Registro guardado",
        `${label(module)} se ${editing ? "actualizó" : "guardó"} correctamente.`,
      );
      setForm(empty());
      setEditing(null);
      setEditorOpen(false);
    } catch (error) {
      feedback.error(
        editing ? "No se pudo actualizar" : "No se pudo guardar",
        requestErrorDetail(error) ??
          "Revisa los campos obligatorios y las relaciones.",
      );
    }
  };
  const has = (...values: Module[]) => values.includes(module);
  if (selected && !editorOpen)
    return (
      <AdminRecordDetailPage
        eyebrow={`Detalle de ${label(selected.module)}`}
        title={selected.name}
        subtitle={`${selected.code || "Sin código"} · ${selected.status}`}
        onBack={() => setSelected(null)}
        actions={
          <>
            {!isArchived(selected) && (
              <button
                type="button"
                className="button button-green"
                onClick={() => openEdit(selected)}
              >
                Editar registro
              </button>
            )}
            {canArchive(selected) && !isArchived(selected) && (
              <button
                type="button"
                className="button button-ghost"
                disabled={operationInProgress !== null}
                onClick={() => void archive(selected)}
              >
                Archivar registro
              </button>
            )}
            {isArchived(selected) && selected.module !== "Tournament" && (
              <button
                type="button"
                className="button button-ghost"
                disabled={operationInProgress !== null}
                onClick={() => void restore(selected)}
              >
                Restaurar registro
              </button>
            )}
            {isArchived(selected) && (
              <button
                type="button"
                className="button button-danger"
                disabled={operationInProgress !== null}
                onClick={() => setPendingPermanentDeletion(selected)}
              >
                Eliminar definitivamente
              </button>
            )}
          </>
        }
      >
        <section className="admin-panel">
          <dl className="record-detail-grid">
            <div>
              <dt>Código</dt>
              <dd>{selected.code || "No aplica"}</dd>
            </div>
            <div>
              <dt>Estado</dt>
              <dd>
                <span
                  className={
                    selected.status === "Active"
                      ? "status-active"
                      : "status-inactive"
                  }
                >
                  {selected.status}
                </span>
              </dd>
            </div>
            <div>
              <dt>Configuración</dt>
              <dd>{selected.summary || "No registrada"}</dd>
            </div>
            <div>
              <dt>Orden</dt>
              <dd>{selected.sortOrder}</dd>
            </div>
            {selected.parentId && (
              <div>
                <dt>{label(parentModule[selected.module]!)}</dt>
                <dd>
                  {items.find((item) => item.id === selected.parentId)?.name ??
                    selected.parentId}
                </dd>
              </div>
            )}
            {Object.entries(selected.details ?? {}).map(([key, value]) => (
              <div
                key={key}
                className={
                  value.length > 120 ||
                  /^(fen|pgn|secuencia de solución)$/i.test(key)
                    ? "record-detail-wide"
                    : ""
                }
              >
                <dt>{key}</dt>
                <dd
                  className={
                    value.length > 120 ||
                    /^(fen|pgn|secuencia de solución)$/i.test(key)
                      ? "record-detail-code"
                      : ""
                  }
                >
                  {detailValue(selected, key, value)}
                </dd>
              </div>
            ))}
            <div className="record-detail-wide">
              <dt>Descripción</dt>
              <dd>{selected.description || "Sin descripción"}</dd>
            </div>
          </dl>
        </section>
        {childModule[selected.module] && (
          <section className="admin-panel record-detail-children">
            <div className="record-editor-heading">
              <div>
                <span>Registros relacionados</span>
                <h2>{label(childModule[selected.module]!)}</h2>
                <p>
                  {selectedChildren.length} registro
                  {selectedChildren.length === 1 ? "" : "s"} hijo
                  {selectedChildren.length === 1 ? "" : "s"} de {selected.name}.
                </p>
              </div>
              <div className="record-toolbar-actions">
                <BackofficeBulkArchiveButton
                  selectedCount={selectedRecordIds.length}
                  eligibleCount={
                    selectedChildren.filter(
                      (item) =>
                        selectedRecordIds.includes(item.id) &&
                        canArchive(item) &&
                        !isArchived(item),
                    ).length
                  }
                  busy={operationInProgress !== null}
                  onArchive={() => void bulkRecordOperation(false)}
                />
                <button
                  type="button"
                  className="button button-small button-green"
                  onClick={() => {
                    selectModule(childModule[selected.module]!, selected.id);
                    setEditorOpen(true);
                  }}
                >
                  Nuevo {label(childModule[selected.module]!)}
                </button>
              </div>
            </div>
            <BackofficeDataGrid
              rows={selectedChildren}
              columns={columnsFor(childModule[selected.module]!)}
              rowKey={(item) => item.id}
              rowLabel={(item) => item.name}
              label={`hijos de ${selected.name}`}
              emptyMessage="Aún no hay registros hijos configurados."
              initialSort={{ columnId: "record" }}
              onRowActivate={openDetail}
              selectedKeys={selectedRecordIds}
              onSelectedKeysChange={setSelectedRecordIds}
              isRowSelectable={(item) => canArchive(item) && !isArchived(item)}
            />
          </section>
        )}
        {selected.module === "Tournament" && (
          <section className="admin-panel record-detail-children">
            <div className="record-editor-heading">
              <div>
                <span>Registros relacionados</span>
                <h2>Jugadores y partidas</h2>
                <p>
                  La ficha de legacy separa los inscritos de las
                  partidas/rondas. Ambos se consultan desde el torneo
                  seleccionado.
                </p>
              </div>
              <Link
                className="button button-small button-green"
                to={`/admin/torneos/operacion?tournamentId=${selected.id}`}
              >
                Operar torneo
              </Link>
            </div>
            <div className="record-grid-scroll">
              <table className="record-grid">
                <thead>
                  <tr>
                    <th>Jugador</th>
                    <th>Estado</th>
                    <th>Puesto</th>
                    <th>Puntos</th>
                    <th>V-T-D</th>
                    <th>Racha</th>
                    <th>Elo</th>
                    <th>Acciones</th>
                  </tr>
                </thead>
                <tbody>
                  {tournamentParticipantsLoading ? (
                    <tr>
                      <td colSpan={8}>Cargando jugadores inscritos…</td>
                    </tr>
                  ) : tournamentParticipants.length === 0 ? (
                    <tr>
                      <td colSpan={8}>Aún no hay jugadores inscritos.</td>
                    </tr>
                  ) : (
                    tournamentParticipants.map((item) => (
                      <tr key={item.userId}>
                        <td>
                          <strong>{item.displayName}</strong>
                        </td>
                        <td>
                          {item.status === "Active" ? "Activo" : "Retirado"}
                        </td>
                        <td>{item.rank > 0 ? item.rank : "—"}</td>
                        <td>{item.score}</td>
                        <td>
                          {item.wins}-{item.draws}-{item.losses}
                        </td>
                        <td>{item.streak > 0 ? item.streak : "—"}</td>
                        <td>{item.rating}</td>
                        <td>
                          <button
                            type="button"
                            className="button button-small button-ghost"
                            onClick={() =>
                              setSelectedTournamentParticipant(item)
                            }
                          >
                            Ver detalle
                          </button>
                        </td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>
            <p className="status-copy">
              Partidas: {selected.details?.Partidas ?? 0}. Ronda activa:{" "}
              {selected.details?.["Ronda actual"] ?? "Aún no iniciada"}. Abre{" "}
              <strong>Operar torneo</strong> para revisar emparejamientos y
              rondas sin mezclar la configuración del registro.
            </p>
          </section>
        )}
        {selectedTournamentParticipant && (
          <div className="feedback-backdrop" role="presentation">
            <section
              className="feedback-dialog"
              role="dialog"
              aria-modal="true"
              aria-labelledby="participant-detail-title"
            >
              <h2 id="participant-detail-title">
                {selectedTournamentParticipant.displayName}
              </h2>
              <dl className="record-detail-grid">
                <div>
                  <dt>Estado</dt>
                  <dd>
                    {selectedTournamentParticipant.status === "Active"
                      ? "Activo"
                      : "Retirado"}
                  </dd>
                </div>
                <div>
                  <dt>Puesto</dt>
                  <dd>{selectedTournamentParticipant.rank || "Sin puesto"}</dd>
                </div>
                <div>
                  <dt>Puntos</dt>
                  <dd>{selectedTournamentParticipant.score}</dd>
                </div>
                <div>
                  <dt>Victorias / tablas / derrotas</dt>
                  <dd>
                    {selectedTournamentParticipant.wins} /{" "}
                    {selectedTournamentParticipant.draws} /{" "}
                    {selectedTournamentParticipant.losses}
                  </dd>
                </div>
                <div>
                  <dt>Racha</dt>
                  <dd>{selectedTournamentParticipant.streak}</dd>
                </div>
                <div>
                  <dt>Elo</dt>
                  <dd>{selectedTournamentParticipant.rating}</dd>
                </div>
                <div>
                  <dt>Arena</dt>
                  <dd>
                    {selectedTournamentParticipant.hasActiveArenaGame
                      ? "En partida"
                      : selectedTournamentParticipant.isInArenaLobby
                        ? "En lobby"
                        : "Fuera de lobby"}
                  </dd>
                </div>
              </dl>
              <div className="record-drawer-actions">
                <button
                  type="button"
                  className="button button-ghost"
                  onClick={() => setSelectedTournamentParticipant(null)}
                >
                  Cerrar
                </button>
                <Link
                  className="button button-green"
                  to={`/admin/torneos/operacion?tournamentId=${selected.id}&participantId=${selectedTournamentParticipant.userId}`}
                >
                  Ver operación
                </Link>
              </div>
            </section>
          </div>
        )}
        {pendingPermanentDeletion && (
          <div className="feedback-backdrop" role="presentation">
            <section
              className="feedback-dialog feedback-dialog-error"
              role="alertdialog"
              aria-modal="true"
              aria-labelledby="detail-permanent-delete-title"
            >
              <span className="feedback-symbol" aria-hidden="true">
                !
              </span>
              <h2 id="detail-permanent-delete-title">
                Eliminar definitivamente
              </h2>
              <p>
                <strong>{pendingPermanentDeletion.name}</strong> será eliminado
                de forma irreversible sólo si no tiene dependencias. Esta acción
                no borra registros relacionados.
              </p>
              <div className="record-drawer-actions">
                <button
                  type="button"
                  disabled={operationInProgress !== null}
                  className="button button-ghost"
                  onClick={() => setPendingPermanentDeletion(null)}
                >
                  Cancelar
                </button>
                <button
                  type="button"
                  disabled={operationInProgress !== null}
                  className="button button-danger"
                  onClick={() => void permanentlyDelete()}
                >
                  {operationInProgress
                    ? "Eliminando…"
                    : "Eliminar definitivamente"}
                </button>
              </div>
            </section>
          </div>
        )}
      </AdminRecordDetailPage>
    );
  // Crear y editar son recorridos exclusivos: la grilla queda fuera de la
  // pantalla mientras se captura el registro, como en los demás catálogos.
  return (
    <div
      className={editorOpen ? "admin-page record-editor-page" : "admin-page"}
    >
      <div className="admin-page-heading">
        <span>Configuración operativa</span>
        <h1>{label(root)}</h1>
        <p>
          {childModule[root]
            ? `Configura primero ${label(root).toLocaleLowerCase()}, luego administra sus ${label(childModule[root]!).toLocaleLowerCase()} desde el detalle.`
            : "Consulta registros, revisa su detalle y crea nuevos elementos respetando la jerarquía del módulo."}
        </p>
      </div>
      <div className="module-tabs" role="tablist">
        {module === root ? (
          <button className="active" type="button">
            {label(root)}
          </button>
        ) : (
          <>
            <button type="button" onClick={() => selectModule(root)}>
              {label(root)}
            </button>
            <button className="active" type="button">
              {label(module)}
            </button>
          </>
        )}
      </div>
      {scopedParentId && parentModule[module] && (
        <section className="admin-panel record-context-note" aria-label="Registro padre en contexto">
          <span>Registro padre</span>
          <strong>
            {items.find((item) => item.id === scopedParentId)?.name ??
              scopedParentId}
          </strong>
          <small>
            La grilla muestra únicamente {label(module).toLocaleLowerCase()} de
            este registro.
          </small>
        </section>
      )}
      <section className="admin-panel record-toolbar">
        <div>
          <h2>Registros: {label(module)}</h2>
          <p>
            {rows.length} visibles de{" "}
            {
              items.filter(
                (item) =>
                  item.module === module &&
                  (!scopedParentId || item.parentId === scopedParentId),
              ).length
            }
            {selectedRecordIds.length > 0
              ? ` · ${selectedRecordIds.length} seleccionados`
              : ""}
          </p>
        </div>
        <div className="record-toolbar-actions">
          {module === "Tournament" && (
            <>
              <Link
                className="button button-ghost button-small"
                to="/admin/torneos/operacion"
              >
                Operar torneo
              </Link>
              <button
                type="button"
                className="button button-ghost button-small"
                onClick={() => downloadTournamentCsv(rows)}
              >
                Exportar filtrados
              </button>
            </>
          )}
          <BackofficeBulkArchiveButton
            selectedCount={selectedRecordIds.length}
            eligibleCount={
              rows.filter(
                (item) =>
                  selectedRecordIds.includes(item.id) &&
                  canArchive(item) &&
                  !isArchived(item),
              ).length
            }
            busy={operationInProgress !== null}
            onArchive={() => void bulkRecordOperation(false)}
          />
          <label className="record-search">
            Buscar
            <input
              value={filter}
              onChange={(event) => setFilter(event.target.value)}
              placeholder="Código, nombre o detalle"
            />
          </label>
          <button
            type="button"
            className="button button-green"
            onClick={() => {
              setForm({ ...empty(), parentId: scopedParentId });
              setEditing(null);
              setEditorOpen(true);
            }}
          >
            Nuevo {label(module)}
          </button>
        </div>
      </section>
      {module === "Tournament" && !editorOpen && (
        <section
          className="admin-panel tournament-grid-filters"
          aria-label="Filtros de torneos"
        >
          <label>
            Academia
            <select
              value={tournamentAcademyFilter}
              onChange={(event) =>
                setTournamentAcademyFilter(event.target.value)
              }
            >
              <option value="">Todas</option>
              {academies.map((academy) => (
                <option key={academy.id} value={academy.id}>
                  {academy.name}
                </option>
              ))}
            </select>
          </label>
          <label>
            Estado
            <select
              value={tournamentStatusFilter}
              onChange={(event) =>
                setTournamentStatusFilter(event.target.value)
              }
            >
              <option value="">Todos</option>
              {["Draft", "Scheduled", "Running", "Finished", "Cancelled"].map(
                (value) => (
                  <option key={value} value={value}>
                    {value}
                  </option>
                ),
              )}
            </select>
          </label>
          <label>
            Tipo
            <select
              value={tournamentTypeFilter}
              onChange={(event) => setTournamentTypeFilter(event.target.value)}
            >
              <option value="">Todos</option>
              {["Arena", "Swiss"].map((value) => (
                <option key={value} value={value}>
                  {value === "Swiss" ? "Suizo" : value}
                </option>
              ))}
            </select>
          </label>
          <label>
            Variante
            <select
              value={tournamentVariantFilter}
              onChange={(event) =>
                setTournamentVariantFilter(event.target.value)
              }
            >
              <option value="">Todas</option>
              {tournamentVariants.map((variant) => (
                <option key={variant.id} value={variant.code}>
                  {variant.name}
                </option>
              ))}
            </select>
          </label>
        </section>
      )}
      <section className="admin-panel record-grid-panel">
        <BackofficeDataGrid
          rows={rows}
          columns={columnsFor(module)}
          rowKey={(item) => item.id}
          rowLabel={(item) => item.name}
          label={label(module)}
          emptyMessage="No hay registros para mostrar. Crea el primero con el botón superior."
          initialSort={{
            columnId: module === "Tournament" ? "starts" : "record",
          }}
          onRowActivate={openDetail}
          selectedKeys={selectedRecordIds}
          onSelectedKeysChange={setSelectedRecordIds}
          isRowSelectable={(item) => canArchive(item) && !isArchived(item)}
        />
      </section>
      {selected && !editorOpen && (
        <aside className="record-drawer">
          <div className="record-drawer-heading">
            <div>
              <span>Detalle completo de registro</span>
              <h2>{selected.name}</h2>
              <p>{label(selected.module)}</p>
            </div>
            <button
              type="button"
              className="button button-small button-ghost"
              onClick={() => setSelected(null)}
            >
              Cerrar
            </button>
          </div>
          <dl className="record-detail-grid">
            <div>
              <dt>Código</dt>
              <dd>{selected.code || "No aplica"}</dd>
            </div>
            <div>
              <dt>Estado</dt>
              <dd>{selected.status}</dd>
            </div>
            <div>
              <dt>Configuración</dt>
              <dd>{selected.summary || "No registrada"}</dd>
            </div>
            <div>
              <dt>Orden</dt>
              <dd>{selected.sortOrder}</dd>
            </div>
            {Object.entries(selected.details ?? {}).map(([key, value]) => (
              <div
                key={key}
                className={value.length > 120 ? "record-detail-wide" : ""}
              >
                <dt>{key}</dt>
                <dd className={value.length > 120 ? "record-detail-code" : ""}>
                  {value || "No registrado"}
                </dd>
              </div>
            ))}
            <div className="record-detail-wide">
              <dt>Descripción</dt>
              <dd>{selected.description || "Sin descripción"}</dd>
            </div>
          </dl>
          {childModule[selected.module] && (
            <div className="record-drawer-actions">
              <button
                type="button"
                className="button button-green"
                onClick={() => {
                  selectModule(childModule[selected.module]!, selected.id);
                  setEditorOpen(true);
                }}
              >
                Gestionar {label(childModule[selected.module]!)}
              </button>
            </div>
          )}
        </aside>
      )}
      {editorOpen && (
        <section className="admin-panel record-editor">
          <BackofficeEditorForm
            eyebrow={editing ? "Edición" : "Nuevo registro"}
            title={editing ? `Editar ${editing.name}` : label(module)}
            description={
              editing
                ? module === "Puzzle" ||
                  module === "StudyChapter" ||
                  module === "Tournament"
                  ? "Actualiza los datos generales y la configuración especializada del registro."
                  : "Actualiza los datos generales y el estado del registro."
                : parentModule[module]
                  ? `Selecciona el padre para mantener la jerarquía de ${label(module)}.`
                  : "Completa los datos del nuevo registro."
            }
            submitLabel={
              editing ? "Guardar cambios" : `Guardar ${label(module)}`
            }
            onSubmit={submit}
            onCancel={() => {
              setEditorOpen(false);
              setEditing(null);
            }}
          >
            <BackofficeFormSection
              title={
                module === "Tournament"
                  ? "Datos generales"
                  : "Información general"
              }
              description={
                module === "Tournament"
                  ? "Código, academia, nombre y estado del torneo, según la ficha legacy."
                  : "Los campos marcados como obligatorios se validan antes de guardar."
              }
            >
              {parentModule[module] && (
                <label>
                  {label(parentModule[module]!)}
                  <select
                    aria-label={label(parentModule[module]!)}
                    required
                    value={form.parentId}
                    disabled={Boolean(editing || scopedParentId)}
                    onChange={(e) => set("parentId", e.target.value)}
                  >
                    <option value="">Selecciona una opción</option>
                    {parents.map((item) => (
                      <option key={item.id} value={item.id}>
                        {item.name}
                      </option>
                    ))}
                  </select>
                  {(editing || scopedParentId) && (
                    <small>
                      La relación padre está protegida para conservar la
                      jerarquía del registro y evitar mezclar hijos de otras
                      ramas.
                    </small>
                  )}
                </label>
              )}
              {module !== "Study" &&
                module !== "StudyChapter" &&
                module !== "GameTimeControl" && (
                  <label>
                    Código
                    <input
                      required
                      minLength={3}
                      maxLength={80}
                      pattern="[A-Za-z0-9._-]+"
                      title="Usa letras, números, punto, guion o guion bajo."
                      value={form.code}
                      onChange={(e) => set("code", e.target.value)}
                    />
                  </label>
                )}
              {(module === "Study" || module === "StudyChapter") && (
                <BackofficeReadOnlyField
                  label="Código"
                  value="No aplica a este tipo de registro"
                />
              )}
              {module === "GameTimeControl" ? (
                <BackofficeReadOnlyField
                  label="Ritmo calculado"
                  value={`${form.initialMinutes} + ${form.incrementSeconds}`}
                />
              ) : (
                <label>
                  {module === "Study" ? "Título" : "Nombre"}
                  <input
                    required
                    minLength={3}
                    maxLength={160}
                    value={form.name}
                    onChange={(e) => set("name", e.target.value)}
                  />
                </label>
              )}
              {module === "Tournament" && (
                <label>
                  Academia
                  <select
                    disabled={tournamentConfigurationLocked}
                    value={form.academyId}
                    onChange={(e) => set("academyId", e.target.value)}
                  >
                    <option value="">Sin academia</option>
                    {academies.map((academy) => (
                      <option key={academy.id} value={academy.id}>
                        {academy.code} · {academy.name}
                      </option>
                    ))}
                  </select>
                  <small>
                    Una academia es opcional en legacy. Si se selecciona, el
                    torneo también queda disponible en su espacio de gestión.
                  </small>
                </label>
              )}
              {module === "Tournament" && (
                <label>
                  Entrenador
                  <select
                    aria-label="Entrenador"
                    disabled={tournamentConfigurationLocked}
                    value={form.trainerUserId}
                    onChange={(e) => set("trainerUserId", e.target.value)}
                  >
                    <option value="">Sin entrenador</option>
                    {form.trainerUserId &&
                      !tournamentTrainers.some(
                        (user) => user.id === form.trainerUserId,
                      ) && (
                        <option value={form.trainerUserId}>
                          {editing?.details?.Entrenador ??
                            "Entrenador registrado"}
                        </option>
                      )}
                    {tournamentTrainers.map((user) => (
                      <option key={user.id} value={user.id}>
                        {user.displayName} · {user.email}
                      </option>
                    ))}
                  </select>
                  <small>
                    Legacy permite asociar un entrenador, pero no lo exige para
                    publicar el torneo.
                  </small>
                </label>
              )}
              {module !== "StudyChapter" && module !== "Tournament" && (
                <label>
                  Descripción
                  <textarea
                    value={form.description}
                    onChange={(e) => set("description", e.target.value)}
                  />
                </label>
              )}
              <BackofficeReadOnlyField
                label="Configuración"
                value={
                  editing?.summary || `Se configurará como ${label(module)}`
                }
              />
              {editing &&
              module !== "StudyChapter" &&
              module !== "Tournament" ? (
                <label>
                  Estado
                  <select
                    value={form.status}
                    onChange={(e) => set("status", e.target.value)}
                  >
                    <option value="Active">Activo</option>
                    <option value="Draft">Borrador</option>
                    <option value="Archived">Archivado</option>
                  </select>
                </label>
              ) : (
                <label>
                  Estado inicial
                  <input
                    readOnly
                    value={
                      module === "Tournament"
                        ? (editing?.details?.["Estado legacy"] ??
                          "Público: Pendiente · Privado: Borrador")
                        : module === "StudyChapter"
                          ? "Activo"
                          : "Activo"
                    }
                  />
                </label>
              )}
            </BackofficeFormSection>
            {module !== "Tournament" && (
              <BackofficeFormSection
                title="Configuración específica"
                description="Los valores de esta sección dependen del tipo de registro seleccionado."
              >
                {module === "GamePosition" && (
                  <small>
                    Equivalencia de `FENPosicion`: conserva Top/Bottom como
                    opciones de torneo; el FEN personalizado se valida en el
                    flujo de Handicap y no se almacena aquí.
                  </small>
                )}
                {module === "GameTimeControl" && (
                  <>
                    <label>
                      Tiempo (minutos)
                      <input
                        required
                        type="number"
                        min="1"
                        max="600"
                        value={form.initialMinutes}
                        onChange={(e) =>
                          set("initialMinutes", Number(e.target.value))
                        }
                      />
                    </label>
                    <label>
                      Incremento (segundos)
                      <input
                        required
                        type="number"
                        min="0"
                        max="59"
                        value={form.incrementSeconds}
                        onChange={(e) =>
                          set("incrementSeconds", Number(e.target.value))
                        }
                      />
                    </label>
                  </>
                )}
                {module === "GameVariant" && (
                  <small>
                    El código debe corresponder a una variante con motor
                    servidor. Los registros inactivos se excluyen de la
                    selección pública.
                  </small>
                )}
                {module === "Study" && (
                  <>
                    <label>
                      Visibilidad
                      <select
                        value={form.visibility}
                        onChange={(e) => set("visibility", e.target.value)}
                      >
                        <option value="Private">Privado</option>
                        <option value="Public">Público</option>
                      </select>
                    </label>
                    <label>
                      Propietario
                      <input
                        readOnly
                        value={
                          editing
                            ? form.ownerUserId || "No registrado"
                            : "Usuario autenticado actual"
                        }
                      />
                    </label>
                    <label>
                      Creado
                      <input
                        readOnly
                        value={
                          editing
                            ? form.createdAtUtc || "No registrado"
                            : "Se genera al guardar"
                        }
                      />
                    </label>
                  </>
                )}
                {module === "BotCategory" && (
                  <label>
                    URL de imagen
                    <input
                      type="text"
                      inputMode="url"
                      placeholder="https://... o /assets/..."
                      value={form.imageUrl}
                      onChange={(e) => set("imageUrl", e.target.value)}
                    />
                    {form.imageUrl && (
                      <RecordMediaPreview
                        value={form.imageUrl}
                        alt="Vista previa de categoría"
                        fallback="?"
                        variant="detail"
                      />
                    )}
                  </label>
                )}
                {module === "PuzzleTopic" && (
                  <label>
                    URL de ícono
                    <input
                      type="text"
                      inputMode="url"
                      placeholder="https://... o /assets/..."
                      value={form.imageUrl}
                      onChange={(e) => set("imageUrl", e.target.value)}
                    />
                    {form.imageUrl && (
                      <RecordMediaPreview
                        value={form.imageUrl}
                        alt="Vista previa de tema"
                        fallback="?"
                        variant="detail"
                      />
                    )}
                  </label>
                )}
                {module === "LessonCategory" && (
                  <>
                    <label>
                      URL de ícono
                      <input
                        type="text"
                        inputMode="url"
                        placeholder="https://... o /assets/..."
                        value={form.imageUrl}
                        onChange={(e) => set("imageUrl", e.target.value)}
                      />
                      {form.imageUrl && (
                        <RecordMediaPreview
                          value={form.imageUrl}
                          alt="Vista previa de categoría"
                          fallback="?"
                          variant="detail"
                        />
                      )}
                    </label>
                    <label>
                      URL de audio
                      <input
                        type="text"
                        inputMode="url"
                        placeholder="https://... o /assets/..."
                        value={form.audioUrl}
                        onChange={(e) => set("audioUrl", e.target.value)}
                      />
                    </label>
                  </>
                )}
                {(module === "Bot" ||
                  module === "Puzzle" ||
                  module === "Lesson" ||
                  module === "StudyChapter" ||
                  has("BotCategory", "PuzzleTopic", "LessonCategory")) && (
                  <>
                    {has(
                      "BotCategory",
                      "PuzzleTopic",
                      "Puzzle",
                      "LessonCategory",
                      "StudyChapter",
                    ) && (
                      <label>
                        Orden
                        <input
                          type="number"
                          min="0"
                          value={form.sortOrder}
                          onChange={(e) =>
                            set("sortOrder", Number(e.target.value))
                          }
                        />
                      </label>
                    )}
                    {module === "Bot" && (
                      <>
                        <label>
                          URL de imagen
                          <input
                            type="text"
                            inputMode="url"
                            placeholder="https://... o /assets/..."
                            value={form.imageUrl}
                            onChange={(e) => set("imageUrl", e.target.value)}
                          />
                          {form.imageUrl && (
                            <RecordMediaPreview
                              value={form.imageUrl}
                              alt="Vista previa del bot"
                              fallback="?"
                              variant="detail"
                            />
                          )}
                        </label>
                        <label>
                          Dificultad
                          <input
                            type="number"
                            min="1"
                            value={form.difficulty}
                            onChange={(e) =>
                              set("difficulty", Number(e.target.value))
                            }
                          />
                        </label>
                        <label>
                          Elo
                          <input
                            type="number"
                            min="0"
                            value={form.rating}
                            onChange={(e) =>
                              set("rating", Number(e.target.value))
                            }
                          />
                        </label>
                        <label>
                          Configuración de motor
                          <textarea
                            value={form.engineConfiguration}
                            onChange={(e) =>
                              set("engineConfiguration", e.target.value)
                            }
                          />
                        </label>
                        <label>
                          Espera mínima (segundos)
                          <input
                            type="number"
                            min="0"
                            value={form.minThinkTimeSeconds}
                            onChange={(e) =>
                              set("minThinkTimeSeconds", Number(e.target.value))
                            }
                          />
                        </label>
                        <label>
                          Espera máxima (segundos)
                          <input
                            type="number"
                            min="0"
                            value={form.maxThinkTimeSeconds}
                            onChange={(e) =>
                              set("maxThinkTimeSeconds", Number(e.target.value))
                            }
                          />
                        </label>
                      </>
                    )}
                    {module === "Puzzle" && (
                      <>
                        <label>
                          FEN inicial
                          <textarea
                            required
                            value={form.fen}
                            onChange={(e) => set("fen", e.target.value)}
                            placeholder="Posición inicial válida del ejercicio"
                          />
                          <small>
                            Obligatorio: los ejercicios se resuelven en el
                            tablero, no con una respuesta de texto aislada.
                          </small>
                        </label>
                        <label>
                          PGN
                          <textarea
                            required
                            value={form.pgn}
                            onChange={(e) => set("pgn", e.target.value)}
                          />
                        </label>
                        <label>
                          Movimiento inicial
                          <input
                            required
                            value={form.initialMove}
                            onChange={(e) => set("initialMove", e.target.value)}
                          />
                        </label>
                        <label>
                          Movimiento final
                          <input
                            required
                            value={form.finalMove}
                            onChange={(e) => set("finalMove", e.target.value)}
                          />
                        </label>
                        <label>
                          Secuencia de solución (opcional)
                          <textarea
                            value={form.solutionMoves}
                            onChange={(e) =>
                              set("solutionMoves", e.target.value)
                            }
                            placeholder="Ej.: e2e4 e7e5 g1f3"
                          />
                        </label>
                        <label>
                          Máximo de intentos
                          <input
                            required
                            type="number"
                            min="1"
                            max="20"
                            value={form.maximumAttempts}
                            onChange={(e) =>
                              set("maximumAttempts", Number(e.target.value))
                            }
                          />
                        </label>
                        <label>
                          Modo
                          <input
                            required
                            value={form.mode}
                            onChange={(e) => set("mode", e.target.value)}
                          />
                        </label>
                        <label>
                          Dificultad de Rush/Battle
                          <select
                            aria-label="Dificultad de Rush/Battle"
                            value={form.puzzleDifficulty}
                            onChange={(e) =>
                              set("puzzleDifficulty", e.target.value)
                            }
                          >
                            <option value="Easy">Fácil</option>
                            <option value="Normal">Normal</option>
                            <option value="Hard">Difícil</option>
                          </select>
                        </label>
                        <label>
                          Pista
                          <textarea
                            value={form.hint}
                            onChange={(e) => set("hint", e.target.value)}
                          />
                        </label>
                      </>
                    )}
                    {module === "Lesson" && (
                      <>
                        <label>
                          FEN
                          <input
                            required
                            value={form.fen}
                            onChange={(e) => set("fen", e.target.value)}
                          />
                        </label>
                        <label>
                          Máximo de movimientos
                          <input
                            type="number"
                            min="1"
                            value={form.maximumMoves}
                            onChange={(e) =>
                              set("maximumMoves", Number(e.target.value))
                            }
                          />
                        </label>
                      </>
                    )}
                    {module === "StudyChapter" && (
                      <>
                        <label>
                          FEN
                          <input
                            required
                            value={form.fen}
                            onChange={(e) => set("fen", e.target.value)}
                          />
                        </label>
                        <label>
                          PGN
                          <textarea
                            required
                            value={form.pgn}
                            onChange={(e) => set("pgn", e.target.value)}
                          />
                        </label>
                        <label>
                          Orientación
                          <select
                            value={form.mode}
                            onChange={(e) => set("mode", e.target.value)}
                          >
                            <option value="white">Blancas</option>
                            <option value="black">Negras</option>
                          </select>
                        </label>
                      </>
                    )}
                  </>
                )}
              </BackofficeFormSection>
            )}
            {module === "Tournament" && (
              <>
                <BackofficeFormSection
                  title="Programación"
                  description="Legacy separa la ventana operativa del torneo. Al iniciar o finalizar, estos datos quedan protegidos."
                >
                  <label>
                    Inicio
                    <input
                      disabled={tournamentConfigurationLocked}
                      required
                      type="datetime-local"
                      value={form.startsAtUtc}
                      onChange={(e) => set("startsAtUtc", e.target.value)}
                    />
                  </label>
                  <label>
                    Fin
                    <input
                      disabled={tournamentConfigurationLocked}
                      required
                      type="datetime-local"
                      value={form.endsAtUtc}
                      onChange={(e) => set("endsAtUtc", e.target.value)}
                    />
                  </label>
                  <label>
                    Visibilidad
                    <select
                      disabled={tournamentConfigurationLocked}
                      value={form.visibility}
                      onChange={(e) => set("visibility", e.target.value)}
                    >
                      <option value="Public">Público</option>
                      <option value="Private">Privado</option>
                    </select>
                  </label>
                </BackofficeFormSection>
                <BackofficeFormSection
                  title="Partida"
                  description="Define el tipo de competencia y la posición con la que se crearán las partidas."
                >
                  <label>
                    Tipo
                    <select
                      disabled={tournamentConfigurationLocked}
                      value={form.tournamentType}
                      onChange={(e) => set("tournamentType", e.target.value)}
                    >
                      <option value="Arena">Arena</option>
                      <option value="Swiss">Suizo</option>
                    </select>
                  </label>
                  <label>
                    Evaluación
                    <select
                      aria-label="Evaluación"
                      disabled={tournamentConfigurationLocked}
                      value={form.evaluationType}
                      onChange={(e) => set("evaluationType", e.target.value)}
                    >
                      <option value="Evaluated">Evaluada</option>
                      <option value="NotEvaluated">No evaluada</option>
                    </select>
                    <small>
                      Equivale a TipoEvaluacion de legacy y queda conservado en
                      la ficha del torneo.
                    </small>
                  </label>
                  <label>
                    Variante
                    <select
                      disabled={tournamentConfigurationLocked}
                      aria-label="Variante"
                      value={form.variant}
                      onChange={(e) => set("variant", e.target.value)}
                    >
                      <option value={form.variant}>
                        {items.find(
                          (item) =>
                            item.module === "GameVariant" &&
                            item.code.toLocaleLowerCase() ===
                              form.variant.toLocaleLowerCase(),
                        )?.name ?? form.variant}
                      </option>
                      {tournamentVariants
                        .filter(
                          (item) =>
                            item.code.toLocaleLowerCase() !==
                            form.variant.toLocaleLowerCase(),
                        )
                        .map((item) => (
                          <option key={item.id} value={item.code}>
                            {item.name}
                          </option>
                        ))}
                    </select>
                    <small>
                      Solo se muestran variantes activas y soportadas por el
                      servidor.
                    </small>
                  </label>
                  <label>
                    Posición inicial
                    <select
                      aria-label="Posición inicial"
                      disabled={tournamentConfigurationLocked}
                      required={tournamentPositions.length > 0}
                      value={form.initialPositionId}
                      onChange={(e) => set("initialPositionId", e.target.value)}
                    >
                      <option value="">Selecciona una posición</option>
                      {form.initialPositionId &&
                        !tournamentPositions.some(
                          (position) => position.id === form.initialPositionId,
                        ) && (
                          <option value={form.initialPositionId}>
                            {editing?.details?.["Posición inicial"] ??
                              "Posición registrada"}
                          </option>
                        )}
                      {tournamentPositions.map((position) => (
                        <option key={position.id} value={position.id}>
                          {position.name}
                        </option>
                      ))}
                    </select>
                    <small>
                      Selector equivalente a FENPosicion de legacy; determina la
                      orientación/configuración de inicio catalogada.
                    </small>
                  </label>
                  <label>
                    FEN personalizado
                    <textarea
                      disabled={tournamentConfigurationLocked}
                      aria-label="FEN inicial de torneo"
                      value={form.initialFen}
                      onChange={(e) => set("initialFen", e.target.value)}
                      placeholder="Opcional: posición FEN personalizada"
                    />
                    <small>
                      Si se informa, el servidor valida la posición y la usa al
                      crear todas las partidas del torneo.
                    </small>
                  </label>
                </BackofficeFormSection>
                <BackofficeFormSection
                  title="Participantes"
                  description="Criterios de elegibilidad y capacidad del torneo."
                >
                  <label>
                    Elo mínimo
                    <input
                      disabled={tournamentConfigurationLocked}
                      type="number"
                      min="0"
                      value={form.minimumRating}
                      onChange={(e) =>
                        set("minimumRating", Number(e.target.value))
                      }
                    />
                  </label>
                  <label>
                    Elo máximo
                    <input
                      disabled={tournamentConfigurationLocked}
                      type="number"
                      min="0"
                      value={form.maximumRating}
                      onChange={(e) =>
                        set("maximumRating", Number(e.target.value))
                      }
                    />
                  </label>
                  <label>
                    Cupo mínimo
                    <input
                      disabled={tournamentConfigurationLocked}
                      type="number"
                      min="2"
                      value={form.minimumPlayers}
                      onChange={(e) =>
                        set("minimumPlayers", Number(e.target.value))
                      }
                    />
                  </label>
                  <label>
                    Cupo máximo
                    <input
                      disabled={tournamentConfigurationLocked}
                      type="number"
                      min="2"
                      value={form.maximumPlayers}
                      onChange={(e) =>
                        set("maximumPlayers", Number(e.target.value))
                      }
                    />
                  </label>
                  <label>
                    Mínimo de partidas
                    <input
                      disabled={tournamentConfigurationLocked}
                      type="number"
                      min="0"
                      value={form.minimumGames}
                      onChange={(e) =>
                        set("minimumGames", Number(e.target.value))
                      }
                    />
                  </label>
                </BackofficeFormSection>
                <BackofficeFormSection
                  title="Reglas"
                  description={
                    form.tournamentType === "Swiss"
                      ? "Suizo utiliza rondas; el emparejamiento se opera desde la consola del torneo."
                      : "Arena usa lobby continuo y puntuación por participante; no genera rondas suizas."
                  }
                >
                  {form.tournamentType === "Swiss" ? (
                    <label>
                      Rondas
                      <input
                        disabled={tournamentConfigurationLocked}
                        type="number"
                        min="1"
                        value={form.rounds}
                        onChange={(e) => set("rounds", Number(e.target.value))}
                      />
                    </label>
                  ) : (
                    <BackofficeReadOnlyField
                      label="Rondas"
                      value="No aplica para Arena"
                    />
                  )}
                  {editing && (
                    <BackofficeReadOnlyField
                      label="Ronda actual"
                      value={
                        editing.details?.["Ronda actual"] ?? "Aún no iniciada"
                      }
                    />
                  )}
                  {form.tournamentType === "Arena" && (
                    <>
                      <label>
                        Min racha
                        <input
                          disabled={tournamentConfigurationLocked}
                          type="number"
                          min="1"
                          value={form.minimumStreak}
                          onChange={(e) =>
                            set("minimumStreak", Number(e.target.value))
                          }
                        />
                      </label>
                      <label>
                        Incremento racha
                        <input
                          disabled={tournamentConfigurationLocked}
                          type="number"
                          min="0"
                          step="0.1"
                          value={form.streakIncrement}
                          onChange={(e) =>
                            set("streakIncrement", Number(e.target.value))
                          }
                        />
                      </label>
                      <label>
                        Max racha
                        <input
                          disabled={tournamentConfigurationLocked}
                          type="number"
                          min={form.minimumStreak}
                          value={form.maximumStreak}
                          onChange={(e) =>
                            set("maximumStreak", Number(e.target.value))
                          }
                        />
                      </label>
                    </>
                  )}
                </BackofficeFormSection>
                <BackofficeFormSection
                  title="Modalidad y ritmo"
                  description="La modalidad define los ritmos disponibles; sólo se ofrecen catálogos activos."
                >
                  <label>
                    Modalidad
                    <select
                      disabled={tournamentConfigurationLocked}
                      aria-label="Modalidad"
                      required
                      value={form.gameMode}
                      onChange={(e) => {
                        set("gameMode", e.target.value);
                        const firstRhythm = items.find(
                          (item) =>
                            item.module === "GameTimeControl" &&
                            item.status === "Active" &&
                            item.parentId ===
                              items.find(
                                (mode) =>
                                  mode.module === "GameMode" &&
                                  mode.code === e.target.value,
                              )?.id,
                        );
                        if (firstRhythm) {
                          const [minutes, increment] = firstRhythm.code
                            .split("+")
                            .map(Number);
                          setForm((current) => ({
                            ...current,
                            gameMode: e.target.value,
                            initialSeconds: minutes * 60,
                            incrementSeconds: increment,
                          }));
                        }
                      }}
                    >
                      <option value={form.gameMode}>
                        {tournamentMode?.name ?? form.gameMode}
                      </option>
                      {tournamentModes
                        .filter(
                          (item) =>
                            item.code.toLocaleLowerCase() !==
                            form.gameMode.toLocaleLowerCase(),
                        )
                        .map((item) => (
                          <option key={item.id} value={item.code}>
                            {item.name}
                          </option>
                        ))}
                    </select>
                  </label>
                  <label>
                    Ritmo
                    <select
                      disabled={tournamentConfigurationLocked}
                      aria-label="Ritmo"
                      value={tournamentRhythmValue}
                      onChange={(e) => {
                        const [minutes, increment] = e.target.value
                          .split("+")
                          .map(Number);
                        setForm((current) => ({
                          ...current,
                          initialSeconds: minutes * 60,
                          incrementSeconds: increment,
                        }));
                      }}
                    >
                      <option value={tournamentRhythmValue}>
                        {tournamentRhythmValue}
                      </option>
                      {tournamentRhythms
                        .filter((item) => item.code !== tournamentRhythmValue)
                        .map((item) => (
                          <option key={item.id} value={item.code}>
                            {item.name}
                          </option>
                        ))}
                    </select>
                  </label>
                  <label>
                    Duración manual (minutos)
                    <input
                      aria-label="Duración manual (minutos)"
                      disabled={tournamentConfigurationLocked}
                      required
                      type="number"
                      min="0.01"
                      max="1440"
                      step="0.01"
                      value={form.manualDurationMinutes}
                      onChange={(e) =>
                        set("manualDurationMinutes", Number(e.target.value))
                      }
                    />
                    <small>
                      Conserva DuracionMinutos de legacy sin reemplazar el ritmo
                      operativo seleccionado.
                    </small>
                  </label>
                  <label>
                    Incremento manual
                    <input
                      aria-label="Incremento manual"
                      disabled={tournamentConfigurationLocked}
                      required
                      type="number"
                      min="0"
                      max="600"
                      step="0.01"
                      value={form.manualIncrement}
                      onChange={(e) =>
                        set("manualIncrement", Number(e.target.value))
                      }
                    />
                    <small>
                      Conserva DuracionIncremento de legacy como valor
                      explícito.
                    </small>
                  </label>
                  {tournamentConfigurationLocked && (
                    <small>
                      La configuración se bloqueó porque el torneo ya está{" "}
                      {editing?.status === "Running"
                        ? "en curso"
                        : editing?.status === "Finished"
                          ? "finalizado"
                          : "cancelado"}
                      .
                    </small>
                  )}
                </BackofficeFormSection>
              </>
            )}
          </BackofficeEditorForm>
        </section>
      )}
      {pendingPermanentDeletion && (
        <div className="feedback-backdrop" role="presentation">
          <section
            className="feedback-dialog feedback-dialog-error"
            role="alertdialog"
            aria-modal="true"
            aria-labelledby="permanent-delete-title"
          >
            <span className="feedback-symbol" aria-hidden="true">
              !
            </span>
            <h2 id="permanent-delete-title">Eliminar definitivamente</h2>
            <p>
              <strong>{pendingPermanentDeletion.name}</strong> será eliminado de
              forma irreversible sólo si no tiene dependencias. Esta acción no
              borra registros relacionados.
            </p>
            <div className="record-drawer-actions">
              <button
                type="button"
                disabled={operationInProgress !== null}
                className="button button-ghost"
                onClick={() => setPendingPermanentDeletion(null)}
              >
                Cancelar
              </button>
              <button
                type="button"
                disabled={operationInProgress !== null}
                className="button button-danger"
                onClick={() => void permanentlyDelete()}
              >
                {operationInProgress
                  ? "Eliminando…"
                  : "Eliminar definitivamente"}
              </button>
            </div>
          </section>
        </div>
      )}
    </div>
  );
}
