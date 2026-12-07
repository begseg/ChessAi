import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import {
  faBookOpen,
  faArrowLeft,
  faBolt,
  faChessKnight,
  faFire,
  faLeaf,
  faMagnifyingGlass,
  faInbox,
  faPlay,
  faPuzzlePiece,
  faTags,
} from "@fortawesome/free-solid-svg-icons";
import type { HubConnection } from "@microsoft/signalr";
import { useCallback, useEffect, useRef, useState } from "react";
import { Link, useLocation, useNavigate, useParams, useSearchParams } from "react-router-dom";
import { useAppSelector } from "../app/hooks";
import { useFeedback } from "../components/FeedbackDialog";
import { ClassroomChessBoard } from "../features/chess/ClassroomChessBoard";
import { applyChessMove } from "../features/chess/chessNotation";
import { buildAnalysisUrl } from "../features/chess/analysisNavigation";
import { apiClient, requestErrorDetail } from "../infrastructure/http/apiClient";
import { createAuthenticatedHubConnection } from "../infrastructure/realtime/realtimeClient";
import "./LegacyTrainingPage.css";
import "./LegacyTrainingRefinements.css";
import "./LegacyTrainingTopics.css";
import "./LegacyRushPage.css";

type TrainingMode = "exercise" | "rush" | "battle";
type RushMode = "Time" | "Survival";

type Puzzle = {
  id: string;
  topicId: string;
  topicName: string;
  code: string;
  name: string;
  description: string;
  fen: string | null;
  initialMove: string;
  hint: string;
  sortOrder: number;
  mode: string;
  difficulty: string;
  attemptCount: number;
  maximumAttempts: number;
  isSolved: boolean;
  reviewSolution?: string | null;
};
type TrainingProgress = { availablePuzzles: number; solvedPuzzles: number; attemptsUsed: number; score: number; topics: { topicId: string; topicName: string; availablePuzzles: number; solvedPuzzles: number }[] };
type TrainingTopic = { id: string; code: string; name: string; description: string; iconUrl: string | null; sortOrder: number; exerciseCount: number };
type TrainingDifficultyCount = { difficulty: "Easy" | "Normal" | "Hard"; count: number };
type Friend = { userId: string; displayName: string; avatarUrl: string | null; rating: number };
type RandomOpponent = { userId: string; displayName: string };
type BattlePuzzle = {
  id: string;
  topicName: string;
  code: string;
  name: string;
  description: string;
  fen: string | null;
  initialMove: string;
  hint: string;
  sortOrder: number;
};
type Battle = {
  id: string;
  challengerUserId: string;
  opponentUserId: string;
  difficulty: string;
  origin: string;
  status: string;
  durationMinutes: number;
  targetExercises: number;
  maximumErrors: number;
  startedAtUtc: string | null;
  endsAtUtc: string | null;
  winnerUserId: string | null;
  challengerCorrectAnswers: number;
  opponentCorrectAnswers: number;
  challengerErrors: number;
  opponentErrors: number;
  puzzles: BattlePuzzle[];
};
type Rush = {
  id: string;
  difficulty: string;
  mode: RushMode;
  status: string;
  durationMinutes: number;
  targetExercises: number;
  maximumErrors: number;
  correctAnswers: number;
  errors: number;
  endsAtUtc: string;
  puzzles: BattlePuzzle[];
};
type RushRecord = {
  rushId: string;
  difficulty: string;
  correctAnswers: number;
  errors: number;
  targetExercises: number;
  durationMinutes: number;
  finishedAtUtc: string;
};
type Feedback = {
  success: (title: string, message: string) => void;
  error: (title: string, message: string) => void;
  info: (title: string, message: string) => void;
};
type BattleUpdateEnvelope = {
  eventName: string;
  version: number;
  eventId: string;
  payload: Battle;
};

export function TrainingPage() {
  const navigate = useNavigate();
  const location = useLocation();
  const { battleId: routeBattleId } = useParams<{ battleId: string }>();
  const [searchParams] = useSearchParams();
  const user = useAppSelector((state) => state.auth.user);
  const accessToken = useAppSelector((state) => state.auth.accessToken);
  const feedback = useFeedback();
  const [puzzles, setPuzzles] = useState<Puzzle[]>([]);
  const [progress, setProgress] = useState<TrainingProgress | null>(null);
  const [topicFilter, setTopicFilter] = useState("");
  const [modeFilter, setModeFilter] = useState("");
  const [difficultyFilter, setDifficultyFilter] = useState("");
  const [searchTerm, setSearchTerm] = useState("");
  const [topics, setTopics] = useState<[string, string][]>([]);
  const [trainingTopics, setTrainingTopics] = useState<TrainingTopic[]>([]);
  const [topicPickerLoading, setTopicPickerLoading] = useState(false);
  const [topicPickerError, setTopicPickerError] = useState(false);
  const [modes, setModes] = useState<string[]>([]);
  const [answers, setAnswers] = useState<Record<string, string>>({});
  const [sequences, setSequences] = useState<Record<string, string[]>>({});
  const [exerciseBoardVersions, setExerciseBoardVersions] = useState<Record<string, number>>({});
  const [revealedHintIds, setRevealedHintIds] = useState<Record<string, boolean>>({});
  // Legacy opens one puzzle workspace from a bounded candidate catalogue.
  // Keeping its id separate ensures the catalogue never mounts every board.
  const [activePuzzleId, setActivePuzzleId] = useState<string | null>(null);
  const [attemptFeedback, setAttemptFeedback] = useState<Record<string, { correct: boolean; attemptNumber: number }>>({});
  const [submittingPuzzleIds, setSubmittingPuzzleIds] = useState<Record<string, boolean>>({});
  const [loading, setLoading] = useState(false);
  const [friends, setFriends] = useState<Friend[]>([]);
  const [friendSearch, setFriendSearch] = useState("");
  const [battles, setBattles] = useState<Battle[]>([]);
  const [opponentUserId, setOpponentUserId] = useState("");
  const [battleDifficulty, setBattleDifficulty] = useState("Normal");
  const [battleDurationMinutes, setBattleDurationMinutes] = useState(5);
  const [battleTargetExercises, setBattleTargetExercises] = useState(30);
  const [battleMaximumErrors, setBattleMaximumErrors] = useState(3);
  const [randomOpponent, setRandomOpponent] = useState<RandomOpponent | null>(null);
  const [randomSearchState, setRandomSearchState] = useState<"idle" | "searching" | "found">("idle");
  const [creatingBattle, setCreatingBattle] = useState(false);
  const [battleAnswers, setBattleAnswers] = useState<Record<string, string>>(
    {},
  );
  const [battleSequences, setBattleSequences] = useState<
    Record<string, string[]>
  >({});
  const [battleBoardVersions, setBattleBoardVersions] = useState<
    Record<string, number>
  >({});
  const [rushRecord, setRushRecord] = useState<RushRecord | null>(null);
  const [selectedMode, setSelectedMode] = useState<TrainingMode | null>(null);
  const [activeMode, setActiveMode] = useState<TrainingMode | null>(null);
  const [configurationMode, setConfigurationMode] = useState<TrainingMode | null>(null);
  const [exerciseDifficulty, setExerciseDifficulty] = useState<"Easy" | "Normal" | "Hard">("Normal");
  const [exerciseDifficultyCounts, setExerciseDifficultyCounts] = useState<Record<"Easy" | "Normal" | "Hard", number>>({ Easy: 0, Normal: 0, Hard: 0 });
  const [exerciseDifficultyLoading, setExerciseDifficultyLoading] = useState(false);
  const [exerciseTopicId, setExerciseTopicId] = useState("");
  const [topicPickerOpen, setTopicPickerOpen] = useState(false);
  const [rushDifficulty, setRushDifficulty] = useState("Normal");
  const [rushMode, setRushMode] = useState<RushMode>("Time");
  const [rushTimeSelection, setRushTimeSelection] = useState<"3" | "5" | "manual">("3");
  const [rushManualMinutes, setRushManualMinutes] = useState(3);
  const [rushDifficultyCounts, setRushDifficultyCounts] = useState<Record<"Easy" | "Normal" | "Hard", number>>({ Easy: 0, Normal: 0, Hard: 0 });
  const [rushDifficultyLoading, setRushDifficultyLoading] = useState(false);
  const [battleTab, setBattleTab] = useState<"friends" | "random">("friends");
  const [battleNow, setBattleNow] = useState(() => Date.now());
  const battleHubRef = useRef<HubConnection | null>(
    null,
  );
  const battlesRef = useRef<Battle[]>([]);
  const trainingAttemptCommands = useRef<Record<string, { answer: string; commandId: string }>>({});
  const battleCreationCommand = useRef<{ key: string; commandId: string } | null>(null);
  const isBattleWorkspaceRoute = location.pathname.startsWith("/entrenar/battle-rush/") && Boolean(routeBattleId);
  useEffect(() => {
    if (!isBattleWorkspaceRoute && (location.pathname !== "/entrenar" || searchParams.get("mode") !== "battle")) return;
    setSelectedMode("battle");
    setConfigurationMode(null);
    setTopicPickerOpen(false);
    setActiveMode("battle");
  }, [isBattleWorkspaceRoute, location.pathname, searchParams]);
  const load = useCallback(async () => {
    if (!user) return;
    setLoading(true);
    setActivePuzzleId(null);
    try {
      const params = new URLSearchParams();
      if (topicFilter) params.set("topicId", topicFilter);
      if (modeFilter) params.set("mode", modeFilter);
      if (difficultyFilter) params.set("difficulty", difficultyFilter);
      const path =
        params.size === 0
          ? "/training/puzzles"
          : `/training/puzzles?${params.toString()}`;
      const catalogResult = await apiClient.get<Puzzle[]>(path);
      const catalog = catalogResult.data;
      setPuzzles(catalog);
      void Promise.resolve().then(() => apiClient.get<TrainingProgress>('/training/progress')).then(result => {
        setProgress(result.data);
        if (!topicFilter && !modeFilter && !difficultyFilter && catalog.length === 0 && result.data.topics.length > 0)
          setTopics(result.data.topics.map((topic): [string, string] => [topic.topicId, topic.topicName]));
      }).catch(() => setProgress(null));
      if (!topicFilter && !modeFilter && !difficultyFilter) {
        setTopics(
          Array.from(
            new Map(
              catalog.map((puzzle) => [puzzle.topicId, puzzle.topicName]),
            ).entries(),
          ).sort((left, right) => left[1].localeCompare(right[1], "es")),
        );
        setModes(
          Array.from(new Set(catalog.map((puzzle) => puzzle.mode))).sort(
            (left, right) => left.localeCompare(right, "es"),
          ),
        );
      }
    } catch {
      feedback.error(
        "No se pudo cargar el entrenamiento",
        "Inténtalo nuevamente al recuperar la conexión.",
      );
    } finally {
      setLoading(false);
    }
  }, [difficultyFilter, feedback, modeFilter, topicFilter, user]);
  useEffect(() => {
    void load();
  }, [load]);
  useEffect(() => {
    if (!topicPickerOpen || !user) return;
    let cancelled = false;
    setTopicPickerLoading(true);
    setTopicPickerError(false);
    void apiClient.get<TrainingTopic[]>("/training/topics")
      .then((result) => {
        if (!cancelled) setTrainingTopics(result.data);
      })
      .catch(() => {
        if (!cancelled) setTopicPickerError(true);
      })
      .finally(() => {
        if (!cancelled) setTopicPickerLoading(false);
      });
    return () => { cancelled = true; };
  }, [topicPickerOpen, user]);
  const loadBattles = useCallback(async () => {
    if (!user) return;
    const [friendsResult, battlesResult] = await Promise.all([
      apiClient.get<Friend[]>("/session/friends"),
      apiClient.get<Battle[]>("/training/battle-rush"),
    ]);
    setFriends(friendsResult.data);
    setBattles(battlesResult.data);
  }, [user]);
  useEffect(() => {
    void loadBattles().catch(() =>
      feedback.error(
        "No se pudo cargar Battle Rush",
        "Vuelve a intentar al recuperar la conexión.",
      ),
    );
  }, [feedback, loadBattles]);
  useEffect(() => {
    if (!user) return;
    void apiClient.get<RushRecord | null>("/training/rush/record")
      .then((result) => setRushRecord(isRushRecord(result.data) ? result.data : null))
      .catch(() => setRushRecord(null));
  }, [user]);
  useEffect(() => {
    battlesRef.current = battles;
  }, [battles]);
  useEffect(() => {
    const interval = globalThis.setInterval(() => setBattleNow(Date.now()), 1000);
    return () => globalThis.clearInterval(interval);
  }, []);
  useEffect(() => {
    if (activeMode !== "battle" || !battles.some((battle) => battle.status === "Running" && battle.endsAtUtc && new Date(battle.endsAtUtc).getTime() <= battleNow)) return;
    void loadBattles().catch(() => undefined);
  }, [activeMode, battleNow, battles, loadBattles]);
  useEffect(() => {
    if (!user) return;
    const connection = createAuthenticatedHubConnection("/hubs/battle-rush", () => accessToken);
    battleHubRef.current = connection;
    connection.on("battle-rush.updated", (envelope: BattleUpdateEnvelope) => {
      if (
        envelope?.eventName === "battle-rush.updated" &&
        envelope.version === 1 &&
        envelope.payload?.id
      )
        void loadBattles().catch(() => undefined);
    });
    const joinCurrentBattles = () =>
      Promise.all(
        battlesRef.current.filter((battle) => battle.status === "Pending" || battle.status === "Running").map((battle) =>
          connection.invoke("JoinBattle", battle.id).catch(() => undefined),
        ),
      );
    connection.onreconnected(() =>
      joinCurrentBattles()
        .then(() => loadBattles())
        .catch(() => undefined),
    );
    void connection
      .start()
      .then(joinCurrentBattles)
      .catch(() => undefined);
    return () => {
      battleHubRef.current = null;
      connection.off("battle-rush.updated");
      void connection.stop();
    };
  }, [accessToken, loadBattles, user]);
  useEffect(() => {
    const connection = battleHubRef.current;
    if (connection?.state === "Connected")
      void Promise.all(
        battles.filter((battle) => battle.status === "Pending" || battle.status === "Running").map((battle) =>
          connection.invoke("JoinBattle", battle.id).catch(() => undefined),
        ),
      );
  }, [battles]);
  const visiblePuzzles = puzzles.filter((puzzle) => {
    const query = searchTerm.trim().toLocaleLowerCase("es");
    return !query || [puzzle.code, puzzle.name, puzzle.description, puzzle.topicName, puzzle.mode]
      .some((value) => value.toLocaleLowerCase("es").includes(query));
  });
  const topicSummaries = progress?.topics?.length
    ? progress.topics
    : topics.map(([topicId, topicName]) => ({ topicId, topicName, availablePuzzles: puzzles.filter((puzzle) => puzzle.topicId === topicId).length, solvedPuzzles: puzzles.filter((puzzle) => puzzle.topicId === topicId && puzzle.isSolved).length }));
  const submit = async (puzzle: Puzzle) => {
    const answer = (
      puzzle.fen
        ? (sequences[puzzle.id] ?? []).join(" ")
        : (answers[puzzle.id] ?? "")
    ).trim();
    if (!answer || submittingPuzzleIds[puzzle.id]) return;
    const priorCommand = trainingAttemptCommands.current[puzzle.id];
    const commandId = priorCommand?.answer === answer ? priorCommand.commandId : crypto.randomUUID();
    trainingAttemptCommands.current[puzzle.id] = { answer, commandId };
    setSubmittingPuzzleIds((current) => ({ ...current, [puzzle.id]: true }));
    try {
      const result = (
        await apiClient.post<{ isCorrect: boolean; attemptNumber: number }>(
          `/training/puzzles/${puzzle.id}/attempts`,
          { answer, commandId },
        )
      ).data;
      setAnswers((current) => ({ ...current, [puzzle.id]: "" }));
      setSequences((current) => ({ ...current, [puzzle.id]: [] }));
      setExerciseBoardVersions((current) => ({ ...current, [puzzle.id]: (current[puzzle.id] ?? 0) + 1 }));
      setAttemptFeedback((current) => ({ ...current, [puzzle.id]: { correct: result.isCorrect, attemptNumber: result.attemptNumber } }));
      delete trainingAttemptCommands.current[puzzle.id];
      await load();
      if (result.isCorrect)
        feedback.success(
          "¡Correcto!",
          `Resolviste el ejercicio en el intento ${result.attemptNumber}.`,
        );
      else
        feedback.info(
          "Intento registrado",
          `Aún no es la solución. Intento ${result.attemptNumber}.`,
        );
    } catch {
      feedback.error(
        "No se pudo registrar el intento",
        "Puedes reintentar: se conservará la misma operación para evitar consumir otro intento.",
      );
    } finally {
      setSubmittingPuzzleIds((current) => ({ ...current, [puzzle.id]: false }));
    }
  };
  const createBattle = async (origin: "Friend" | "Random" = "Friend", selectedOpponent = opponentUserId) => {
    if (!selectedOpponent || creatingBattle) return false;
    const key = `${origin}:${selectedOpponent}:${battleDifficulty}:${battleDurationMinutes}:${battleTargetExercises}:${battleMaximumErrors}`;
    const commandId = battleCreationCommand.current?.key === key ? battleCreationCommand.current.commandId : crypto.randomUUID();
    battleCreationCommand.current = { key, commandId };
    setCreatingBattle(true);
    try {
      await apiClient.post("/training/battle-rush", {
        opponentUserId: selectedOpponent,
        difficulty: battleDifficulty,
        origin,
        ...(origin === "Friend" ? { durationMinutes: battleDurationMinutes, targetExercises: battleTargetExercises, maximumErrors: battleMaximumErrors } : {}),
        commandId,
      });
      setOpponentUserId("");
      battleCreationCommand.current = null;
      await loadBattles();
      feedback.success(
        "Reto enviado",
        `La batalla ${difficultyLabel(battleDifficulty)} queda pendiente hasta que el rival la acepte.`,
      );
      return true;
    } catch (error) {
      feedback.error(
        "No se pudo crear la batalla",
        requestErrorDetail(error) ?? "No se pudo completar el reto. Verifica que el rival siga disponible e inténtalo nuevamente.",
      );
      return false;
    } finally {
      setCreatingBattle(false);
    }
  };
  const acceptBattle = async (battleId: string) => {
    try {
      await apiClient.post(`/training/battle-rush/${battleId}/accept`);
      await loadBattles();
      navigate(`/entrenar/battle-rush/${encodeURIComponent(battleId)}`);
      feedback.success(
        "Batalla iniciada",
        "El cronómetro ya es autoridad del servidor.",
      );
    } catch {
      feedback.error("No se pudo iniciar", "La batalla ya no está disponible.");
    }
  };
  const cancelBattle = async (battleId: string) => {
    try {
      await apiClient.post(`/training/battle-rush/${battleId}/cancel`);
      await loadBattles();
      feedback.info("Batalla cancelada", "El reto pendiente fue cancelado.");
    } catch {
      feedback.error(
        "No se pudo cancelar",
        "Solo un participante puede cancelar una batalla pendiente.",
      );
    }
  };
  const battleKey = (battleId: string, puzzleId: string) =>
    `${battleId}-${puzzleId}`;
  const submitBattle = async (battle: Battle, puzzle: BattlePuzzle) => {
    const key = battleKey(battle.id, puzzle.id);
    const answer = (
      puzzle.fen
        ? (battleSequences[key] ?? []).join(" ")
        : (battleAnswers[key] ?? "")
    ).trim();
    if (!answer) return;
    try {
      const result = (
        await apiClient.post<{ battle: Battle; isCorrect: boolean }>(
          `/training/battle-rush/${battle.id}/attempts`,
          { puzzleId: puzzle.id, answer },
        )
      ).data;
      setBattleAnswers((current) => ({ ...current, [key]: "" }));
      setBattleSequences((current) => ({ ...current, [key]: [] }));
      setBattleBoardVersions((current) => ({
        ...current,
        [key]: (current[key] ?? 0) + 1,
      }));
      setBattles((current) =>
        current.map((item) => (item.id === battle.id ? result.battle : item)),
      );
      if (result.isCorrect)
        feedback.success(
          "Respuesta correcta",
          "El marcador de Battle Rush fue actualizado por el servidor.",
        );
      else
        feedback.info(
          "Respuesta registrada",
          "El marcador de Battle Rush fue actualizado por el servidor.",
        );
    } catch {
      feedback.error(
        "No se pudo registrar la respuesta",
        "El puzzle ya fue respondido, la batalla terminó o la respuesta no es válida.",
      );
    }
  };
  const openExerciseDifficulty = async (selectedTopicId = "") => {
    setExerciseTopicId(selectedTopicId);
    setConfigurationMode("exercise");
    setExerciseDifficultyLoading(true);
    try {
      const params = selectedTopicId ? `?topicId=${encodeURIComponent(selectedTopicId)}` : "";
      const result = await apiClient.get<TrainingDifficultyCount[]>(`/training/puzzles/difficulty-counts${params}`);
      const counts = result.data.reduce<Record<"Easy" | "Normal" | "Hard", number>>(
        (current, item) => ({ ...current, [item.difficulty]: Math.max(0, item.count) }),
        { Easy: 0, Normal: 0, Hard: 0 },
      );
      setExerciseDifficultyCounts(counts);
      setExerciseDifficulty((current) => counts[current] > 0 ? current : (["Easy", "Normal", "Hard"] as const).find((difficulty) => counts[difficulty] > 0) ?? "Normal");
    } catch {
      setExerciseDifficultyCounts({ Easy: 0, Normal: 0, Hard: 0 });
      feedback.error("No se pudo consultar la dificultad", "No se pudo obtener la disponibilidad real de ejercicios.");
    } finally {
      setExerciseDifficultyLoading(false);
    }
  };
  const openRushConfiguration = async () => {
    setConfigurationMode("rush");
    setRushDifficultyLoading(true);
    try {
      // Legacy counts Rush from the same three difficulty queues used by Exercises.
      const result = await apiClient.get<TrainingDifficultyCount[]>("/training/puzzles/difficulty-counts");
      const counts = result.data.reduce<Record<"Easy" | "Normal" | "Hard", number>>(
        (current, item) => ({ ...current, [item.difficulty]: Math.max(0, item.count) }),
        { Easy: 0, Normal: 0, Hard: 0 },
      );
      setRushDifficultyCounts(counts);
      setRushDifficulty((current) => counts[current as "Easy" | "Normal" | "Hard"] > 0 ? current : (['Easy', 'Normal', 'Hard'] as const).find((difficulty) => counts[difficulty] > 0) ?? "Normal");
    } catch {
      setRushDifficultyCounts({ Easy: 0, Normal: 0, Hard: 0 });
      feedback.error("No se pudo consultar Rush", "No se pudo obtener la disponibilidad real de ejercicios.");
    } finally {
      setRushDifficultyLoading(false);
    }
  };
  const openBattleConfiguration = async () => {
    setConfigurationMode("battle");
    setBattleTab("friends");
    setOpponentUserId("");
    setFriendSearch("");
    setRandomOpponent(null);
    setRandomSearchState("idle");
    setExerciseDifficultyLoading(true);
    try {
      const result = await apiClient.get<TrainingDifficultyCount[]>("/training/puzzles/difficulty-counts");
      setExerciseDifficultyCounts(result.data.reduce<Record<"Easy" | "Normal" | "Hard", number>>((current, item) => ({ ...current, [item.difficulty]: Math.max(0, item.count) }), { Easy: 0, Normal: 0, Hard: 0 }));
    } catch {
      setExerciseDifficultyCounts({ Easy: 0, Normal: 0, Hard: 0 });
      feedback.error("No se pudo preparar Battle Rush", "No se pudo consultar la disponibilidad de ejercicios.");
    } finally {
      setExerciseDifficultyLoading(false);
    }
  };
  const selectMode = (mode: TrainingMode) => {
    setSelectedMode(mode);
    if (mode === "exercise") {
      void openExerciseDifficulty();
      return;
    }
    if (mode === "rush") {
      void openRushConfiguration();
      return;
    }
    void openBattleConfiguration();
  };
  const findRandomOpponent = async () => {
    setRandomSearchState("searching");
    try {
      const connection = battleHubRef.current;
      if (!connection || connection.state !== "Connected") throw new Error("presence unavailable");
      const opponent = await connection.invoke<RandomOpponent | null>("FindAvailableOpponent");
      setRandomOpponent(opponent);
      setRandomSearchState(opponent ? "found" : "idle");
    } catch {
      setRandomOpponent(null);
      setRandomSearchState("idle");
      feedback.info("Sin rival disponible", "No hay amistades conectadas para una batalla aleatoria en este momento.");
    }
  };
  const openTopics = (requestedMode?: TrainingMode) => {
    const mode = requestedMode ?? selectedMode;
    if (!mode) return;
    setSelectedMode(mode);
    setConfigurationMode(null);
    setActiveMode(null);
    setTopicPickerOpen(true);
  };
  const startExercises = (selectedTopicId = exerciseTopicId || topicFilter) => {
    if (exerciseDifficultyCounts[exerciseDifficulty] === 0) return;
    setConfigurationMode(null);
    setTopicPickerOpen(false);
    setActiveMode("exercise");
    setDifficultyFilter(exerciseDifficulty);
    const params = new URLSearchParams();
    if (selectedTopicId) params.set("topicId", selectedTopicId);
    params.set("difficulty", exerciseDifficulty);
    navigate(params.size ? `/entrenar/ejercicios?${params.toString()}` : "/entrenar/ejercicios");
  };
  const startRush = () => {
    if (rushDifficultyCounts[rushDifficulty as "Easy" | "Normal" | "Hard"] === 0) return;
    setConfigurationMode(null);
    setTopicPickerOpen(false);
    setActiveMode("rush");
    const duration = rushTimeSelection === "manual" ? Math.min(60, Math.max(1, rushManualMinutes)) : Number(rushTimeSelection);
    const params = new URLSearchParams({ difficulty: rushDifficulty, mode: rushMode, autostart: "1" });
    if (rushMode === "Time") params.set("duration", String(duration));
    navigate(`/entrenar/rush?${params.toString()}`);
  };
  const requestedBattleId = routeBattleId ?? searchParams.get("battleId");
  const requestedBattle = requestedBattleId ? battles.find((battle) => battle.id === requestedBattleId) : null;
  const visibleBattles = requestedBattle
    ? [requestedBattle]
    : battles.some((battle) => battle.status === "Running")
      ? battles.filter((battle) => battle.status === "Running")
      : battles;
  const selectedTrainingMode = selectedMode ?? "exercise";
  const selectedTrainingModeText = selectedTrainingMode === "rush"
    ? "tu Rush"
    : selectedTrainingMode === "battle"
      ? "tu Battle Rush"
      : "tus ejercicios";
  const solvedTopics = new Map((progress?.topics ?? []).map((topic) => [topic.topicId, topic.solvedPuzzles]));
  const chooseTrainingTopic = (topic: TrainingTopic) => {
    if (topic.exerciseCount === 0) return;
    setTopicFilter(topic.id);
    setModeFilter("");
    setSearchTerm("");
    if (selectedTrainingMode === "exercise") {
      setTopicPickerOpen(false);
      void openExerciseDifficulty(topic.id);
      return;
    }
    setTopicPickerOpen(false);
    setConfigurationMode(selectedTrainingMode);
  };
  if (location.pathname === "/entrenar/rush") {
    const requestedDifficulty = searchParams.get("difficulty") || rushDifficulty;
    const requestedMode: RushMode = searchParams.get("mode") === "Survival" ? "Survival" : "Time";
    const requestedDuration = Number(searchParams.get("duration") || 3);
    return <main id="main-content" className="legacy-rush-page" tabIndex={-1}>
      <button type="button" className="legacy-rush-return" onClick={() => navigate("/entrenar")}><FontAwesomeIcon icon={faArrowLeft} /> Volver a modos de práctica</button>
      <RushPanel key={`${requestedDifficulty}-${requestedMode}-${requestedDuration}`} feedback={feedback} initialDifficulty={requestedDifficulty} initialMode={requestedMode} initialDuration={requestedDuration} autoStart={searchParams.get("autostart") === "1"} />
    </main>;
  }
  if (topicPickerOpen && !isBattleWorkspaceRoute) {
    return (
      <main id="main-content" className="legacy-training-topics-page" tabIndex={-1}>
        <section className="legacy-topics-hero" aria-labelledby="training-topics-title">
          <span>Temas de entrenamiento</span>
          <h1 id="training-topics-title">Elige dónde mejorar</h1>
          <p>Selecciona un tema y enfoca {selectedTrainingModeText} en patrones concretos para avanzar con más claridad.</p>
        </section>
        <section className="legacy-topics-card" aria-labelledby="training-topics-picker-title">
          <h2 id="training-topics-picker-title">Elige tu tema</h2>
          <p className="legacy-topics-subtitle">Selecciona un tema para enfocar tu entrenamiento</p>
          {!user ? (
            <div className="legacy-topics-empty">
              <FontAwesomeIcon icon={faInbox} />
              <p>Inicia sesión para consultar los temas disponibles.</p>
              <Link className="button button-green" to="/login">Iniciar sesión</Link>
            </div>
          ) : topicPickerLoading ? (
            <div className="legacy-topics-loading" role="status">Cargando temas…</div>
          ) : topicPickerError ? (
            <div className="legacy-topics-empty" role="alert">
              <FontAwesomeIcon icon={faInbox} />
              <p>No se pudieron cargar los temas. Vuelve a intentarlo.</p>
            </div>
          ) : trainingTopics.length === 0 ? (
            <div className="legacy-topics-empty">
              <FontAwesomeIcon icon={faInbox} />
              <p>No se encontraron temas disponibles.</p>
            </div>
          ) : (
            <div className="legacy-topics-grid">
              {trainingTopics.map((topic) => {
                const disabled = topic.exerciseCount === 0;
                const solved = solvedTopics.get(topic.id) ?? 0;
                const description = topic.description || (disabled ? "Sin ejercicios asignados" : `${topic.exerciseCount} ejercicio${topic.exerciseCount === 1 ? "" : "s"}`);
                return (
                  <button
                    key={topic.id}
                    type="button"
                    className={disabled ? "is-disabled" : ""}
                    aria-disabled={disabled}
                    onClick={() => chooseTrainingTopic(topic)}
                  >
                    <span className="legacy-topic-icon">
                      {topic.iconUrl ? <img src={topic.iconUrl} alt="" onError={(event) => { event.currentTarget.hidden = true; }} /> : <FontAwesomeIcon icon={faTags} />}
                    </span>
                    <span className="legacy-topic-info">
                      <strong>{topic.name}</strong>
                      <small>{description}{!disabled && ` · ${solved}/${topic.exerciseCount} resueltos`}</small>
                    </span>
                    <span className="legacy-topic-arrow" aria-hidden="true">{disabled ? "⊘" : "›"}</span>
                  </button>
                );
              })}
            </div>
          )}
          <footer className="legacy-topics-actions">
            <button type="button" onClick={() => setTopicPickerOpen(false)}><FontAwesomeIcon icon={faArrowLeft} /> Volver</button>
          </footer>
        </section>
      </main>
    );
  }
  return (
    <main id="main-content" className={`legacy-training-page${isBattleWorkspaceRoute ? " is-battle-route" : ""}`} tabIndex={-1}>
      <div className={`legacy-training-shell${activeMode === "battle" || isBattleWorkspaceRoute ? " is-battle-workspace" : ""}`}>
        {!isBattleWorkspaceRoute && <div className="legacy-training-layout">
          <aside className="legacy-training-sidebar">
            <header className="legacy-training-heading">
              <span>Centro de Entrenamiento</span>
              <h1>Domina tu ajedrez</h1>
              <p>Perfecciona tu táctica, analiza tus errores y compite para llevar tu visión al siguiente nivel.</p>
            </header>
            <nav className="legacy-training-tools" aria-label="Herramientas Pro">
              <h2>Herramientas Pro</h2>
              <Link to={buildAnalysisUrl({ source: 'training', returnTo: '/entrenar', title: 'Análisis de entrenamiento' })} className="legacy-training-tool"><span><FontAwesomeIcon icon={faMagnifyingGlass} /></span><div><strong>Análisis</strong><small>Revisa partidas al detalle</small></div></Link>
              <Link to="/estudios" className="legacy-training-tool"><span><FontAwesomeIcon icon={faBookOpen} /></span><div><strong>Estudio</strong><small>Aprende aperturas y finales</small></div></Link>
            </nav>
          </aside>
          <section className="legacy-training-main" aria-labelledby="training-modes-title">
            <h2 id="training-modes-title">Modos de Práctica</h2>
            <div className="legacy-training-cards">
              <button type="button" className={`legacy-training-card exercise ${selectedMode === "exercise" ? "is-selected" : ""}`} onClick={() => selectMode("exercise")} aria-pressed={selectedMode === "exercise"}><span><FontAwesomeIcon icon={faPuzzlePiece} /></span><div><strong>Ejercicios</strong><p>Entrenamiento clásico, a tu propio ritmo. Ideal para cálculo profundo.</p></div></button>
              <button type="button" className={`legacy-training-card rush ${selectedMode === "rush" ? "is-selected" : ""}`} onClick={() => selectMode("rush")} aria-pressed={selectedMode === "rush"}><span><FontAwesomeIcon icon={faChessKnight} /></span><div><strong>Rush</strong><p>Supera tus récords resolviendo contra el reloj.</p><em>{rushRecord ? `Récord: ${rushRecord.correctAnswers} aciertos · ${difficultyLabel(rushRecord.difficulty)} · ${rushRecord.durationMinutes} min` : "Sin récord aún"}</em></div></button>
              <button type="button" className={`legacy-training-card battle ${selectedMode === "battle" ? "is-selected" : ""}`} onClick={() => selectMode("battle")} aria-pressed={selectedMode === "battle"}><span><FontAwesomeIcon icon={faFire} /></span><div><strong>Battle Rush</strong><p>Compite contra otros jugadores en tiempo real.</p><em>{battles.some((battle) => battle.status === "Running") ? "Batalla en curso" : "Reta a otro jugador"}</em></div></button>
            </div>
          </section>
        </div>}
        {(activeMode || isBattleWorkspaceRoute) && <button type="button" className="legacy-training-back" onClick={() => isBattleWorkspaceRoute ? navigate("/entrenar") : setActiveMode(null)}>← Volver a modos de práctica</button>}
        {!user ? (
          <div className="empty-state academy-empty legacy-training-auth">
            <h3>Inicia sesión para resolver ejercicios</h3>
            <p>Guardaremos tus intentos y soluciones por cuenta.</p>
            <Link to="/login" className="button button-green">
              Iniciar sesión
            </Link>
          </div>
        ) : activeMode === "rush" ? (
          <section className="legacy-training-detail"><RushPanel key={rushDifficulty} feedback={feedback} initialDifficulty={rushDifficulty} /></section>
        ) : activeMode === "battle" || isBattleWorkspaceRoute ? (
          <>
            <section className="record-detail legacy-training-detail legacy-battle-session">
              <header className="legacy-battle-session-intro">
                <div><span>Entrenamiento competitivo</span><h2>Battle Rush</h2><p>Resuelve ejercicios contra otro jugador en tiempo real.</p></div>
                <button className="button button-green button-small" type="button" onClick={() => void openBattleConfiguration()}>Configurar Battle Rush</button>
              </header>
              {battles.length === 0 ? (
                <p>
                  Aún no tienes batallas. La configuración y los ejercicios
                  Battle se administran desde Backoffice.
                </p>
              ) : (
                visibleBattles.map((battle) => {
                  const myCorrect = battle.challengerUserId === user.userId
                    ? battle.challengerCorrectAnswers : battle.opponentCorrectAnswers;
                  const myErrors = battle.challengerUserId === user.userId
                    ? battle.challengerErrors : battle.opponentErrors;
                  const currentPuzzle = battle.puzzles.find((puzzle) => puzzle.sortOrder === myCorrect + myErrors);
                  const startRemaining = battle.status === "Running" && battle.startedAtUtc
                    ? Math.max(0, Math.ceil((new Date(battle.startedAtUtc).getTime() - battleNow) / 1000)) : 0;
                  return <article key={battle.id} className={`legacy-battle-run ${battle.status.toLowerCase()}`}>
                    <span className="tag green">{battle.status}</span>
                    <h3>Battle Rush · {difficultyLabel(battle.difficulty)}</h3>
                    <p>
                      Objetivo: {battle.targetExercises} correctas · máximo:{" "}
                      {battle.maximumErrors} errores · tiempo:{" "}
                      {battle.durationMinutes} min{battle.status === "Running" && battle.endsAtUtc ? ` · restan ${Math.max(0, Math.ceil((new Date(battle.endsAtUtc).getTime() - battleNow) / 1000))}s` : "."}
                    </p>
                    <p>Tu marcador: {myCorrect} correctas · {myErrors} errores.</p>
                    <p>Marcador rival: {battle.challengerUserId === user.userId ? battle.opponentCorrectAnswers : battle.challengerCorrectAnswers} correctas · {battle.challengerUserId === user.userId ? battle.opponentErrors : battle.challengerErrors} errores.</p>
                    {battle.status === "Pending" &&
                      battle.opponentUserId === user.userId && (
                        <button
                          className="button button-green button-small"
                          type="button"
                          onClick={() => void acceptBattle(battle.id)}
                        >
                          Aceptar batalla
                        </button>
                      )}
                    {battle.status === "Pending" && (
                      <button
                        className="button button-ghost button-small"
                        type="button"
                        onClick={() => void cancelBattle(battle.id)}
                      >
                        Cancelar
                      </button>
                    )}
                    {battle.status === "Running" && startRemaining > 0 && <p className="training-config-notice">La batalla comienza en {startRemaining}…</p>}
                    {battle.status === "Running" && startRemaining === 0 && currentPuzzle && (() => {
                        const puzzle = currentPuzzle;
                        const key = battleKey(battle.id, puzzle.id);
                        const playerColor = puzzlePlayerColor(puzzle.fen);
                        return (
                          <div className={`battle-puzzle${puzzle.fen ? " challenge-board-layout" : ""}`} key={puzzle.id}>
                            {puzzle.fen ? (
                              <>
                                <div className="challenge-board-canvas"><ClassroomChessBoard
                                    key={`${key}-${battleBoardVersions[key] ?? 0}`}
                                    mode="exercise"
                                    fen={puzzle.fen}
                                    revision={0}
                                    showSidePanel={false}
                                    title={`Battle Rush ${puzzle.name}`}
                                    displayOrientation={playerColor}
                                    playerColor={playerColor}
                                    controllableColors={[playerColor]}
                                    whitePlayerName={playerColor === "w" ? user.displayName : "Blancas"}
                                    whitePlayerDetail={playerColor === "w" ? "Selecciona una pieza y su destino" : `Battle Rush ${puzzle.name}`}
                                    blackPlayerName={playerColor === "b" ? user.displayName : "Negras"}
                                    blackPlayerDetail={playerColor === "b" ? "Selecciona una pieza y su destino" : `Battle Rush ${puzzle.name}`}
                                    onClientMove={clientMove}
                                    onPositionChange={({ moves }) =>
                                      setBattleSequences((current) => ({
                                        ...current,
                                        [key]: moves,
                                      }))
                                    }
                                  /></div>
                                <aside className="challenge-board-panel">
                                  <span className="challenge-board-kicker">Ejercicio {puzzle.sortOrder + 1}</span>
                                  <h4>{puzzle.name}</h4>
                                  <p>{puzzle.topicName} · {puzzle.hint || "Sin pista"}</p>
                                  <div className="challenge-board-status"><strong>Tu marcador</strong><span>{myCorrect} correctas · {myErrors} errores</span></div>
                                  <p aria-live="polite">Secuencia: {(battleSequences[key] ?? []).join(" ") || "selecciona una jugada"}</p>
                                  <button
                                    className="button button-green"
                                    type="button"
                                    disabled={(battleSequences[key] ?? []).length === 0}
                                    onClick={() => void submitBattle(battle, puzzle)}
                                  >Enviar respuesta</button>
                                </aside>
                              </>
                            ) : (
                              <div className="challenge-text-puzzle"><strong>{puzzle.sortOrder + 1}. {puzzle.name}</strong><span>{puzzle.topicName} · {puzzle.hint || "Sin pista"}</span><input
                                  aria-label={`Respuesta Battle ${puzzle.name}`}
                                  placeholder="Ej.: e2e4 e7e5"
                                  value={battleAnswers[key] ?? ""}
                                  onChange={(event) =>
                                    setBattleAnswers((current) => ({
                                      ...current,
                                      [key]: event.target.value,
                                    }))
                                  }
                                /><button className="button button-small button-outline" type="button" disabled={!(battleAnswers[key] ?? "").trim()} onClick={() => void submitBattle(battle, puzzle)}>Enviar respuesta</button></div>
                            )}
                          </div>
                        );
                      })()}
                    {battle.status === "Finished" && (
                      <p>
                        {battle.winnerUserId === user.userId
                          ? "Ganaste la batalla."
                          : battle.winnerUserId
                            ? "La batalla finalizó: ganó el rival."
                            : "La batalla finalizó en empate."}
                      </p>
                    )}
                  </article>;
                })
              )}
            </section>
          </>
        ) : activeMode === "exercise" ? (
            <section className="record-detail legacy-training-detail">
              <h2>Ejercicios disponibles</h2>
              {progress && <p role="status">Progreso: {progress.solvedPuzzles}/{progress.availablePuzzles} resueltos · {progress.attemptsUsed} intentos · {progress.score} puntos de entrenamiento.</p>}
              {loading ? (
                <p>Cargando ejercicios…</p>
              ) : puzzles.length === 0 && topics.length === 0 ? (
                <p>Aún no hay ejercicios activos configurados.</p>
              ) : (
                <>
                  {topicSummaries.length > 0 && <section className="training-topic-overview" aria-label="Progreso por tema">
                    <h3>Elige un tema</h3>
                    <div className="training-topic-cards">
                      {topicSummaries.map((topic) => <button key={topic.topicId} type="button" className={topicFilter === topic.topicId ? "is-selected" : ""} aria-pressed={topicFilter === topic.topicId} onClick={() => setTopicFilter(current => current === topic.topicId ? "" : topic.topicId)}><strong>{topic.topicName}</strong><span>{topic.solvedPuzzles}/{topic.availablePuzzles} resueltos</span></button>)}
                    </div>
                  </section>}
                  <div
                    className="inline-form"
                    aria-label="Filtros de ejercicios"
                  >
                    <label>
                      Tema
                      <select
                        aria-label="Filtrar ejercicios por tema"
                        value={topicFilter}
                        onChange={(event) => setTopicFilter(event.target.value)}
                      >
                        <option value="">Todos los temas</option>
                        {topics.map(([id, name]) => (
                          <option key={id} value={id}>
                            {name}
                          </option>
                        ))}
                      </select>
                    </label>
                    <label>
                      Modo
                      <select
                        aria-label="Filtrar ejercicios por modo"
                        value={modeFilter}
                        onChange={(event) => setModeFilter(event.target.value)}
                      >
                        <option value="">Todos los modos</option>
                        {modes.map((mode) => (
                          <option key={mode} value={mode}>
                            {mode}
                          </option>
                        ))}
                      </select>
                    </label>
                    <label>
                      Buscar
                      <input aria-label="Buscar ejercicios" value={searchTerm} onChange={(event) => setSearchTerm(event.target.value)} placeholder="Nombre, código o tema" />
                    </label>
                    {(topicFilter || modeFilter || searchTerm) && (
                      <button
                        type="button"
                        className="button button-ghost button-small"
                        onClick={() => {
                          setTopicFilter("");
                          setModeFilter("");
                          setSearchTerm("");
                        }}
                      >
                        Limpiar filtros
                      </button>
                    )}
                  </div>
                  <p className="training-catalogue-notice" role="status">Selecciona un ejercicio para abrir un único tablero de práctica.</p>
                  {visiblePuzzles.length === 0 ? (
                    <p>No hay ejercicios activos para esos filtros.</p>
                  ) : (
                    visiblePuzzles.map((puzzle) => (
                      <article key={puzzle.id}>
                        <span className="tag green">
                          {puzzle.topicName} · {puzzle.mode}
                        </span>
                        <h3>
                          {puzzle.sortOrder + 1}. {puzzle.code} · {puzzle.name}
                        </h3>
                        <p>{puzzle.description}</p>
                        {puzzle.initialMove && (
                          <small>
                            Jugada de contexto: {puzzle.initialMove}
                          </small>
                        )}
                        {puzzle.hint && (
                          <div className="training-puzzle-help">
                            <button
                              className="button button-ghost button-small"
                              type="button"
                              aria-expanded={Boolean(revealedHintIds[puzzle.id])}
                              onClick={() => setRevealedHintIds((current) => ({ ...current, [puzzle.id]: !current[puzzle.id] }))}
                            >
                              {revealedHintIds[puzzle.id] ? "Ocultar pista" : "Ver pista"}
                            </button>
                            {revealedHintIds[puzzle.id] && <p><strong>Pista:</strong> {puzzle.hint}</p>}
                          </div>
                        )}
                        <p>
                          {puzzle.isSolved ? "Resuelto" : "Pendiente"} ·
                          Intentos: {puzzle.attemptCount}/
                          {puzzle.maximumAttempts}
                        </p>
                        {attemptFeedback[puzzle.id] && (
                          <p className={attemptFeedback[puzzle.id].correct ? "training-attempt-feedback is-correct" : "training-attempt-feedback is-incorrect"} role="status">
                            {attemptFeedback[puzzle.id].correct
                              ? `Correcto en el intento ${attemptFeedback[puzzle.id].attemptNumber}.`
                              : puzzle.attemptCount >= puzzle.maximumAttempts
                                ? "No quedan intentos: revisa la solución."
                                : `Aún no es la solución. Te quedan ${puzzle.maximumAttempts - puzzle.attemptCount} intento(s).`}
                          </p>
                        )}
                        {puzzle.fen && activePuzzleId === puzzle.id ? (
                          <>
                            <ClassroomChessBoard
                              key={`${puzzle.id}-${exerciseBoardVersions[puzzle.id] ?? 0}`}
                              mode="exercise"
                              fen={puzzle.fen}
                              revision={0}
                              disabled={
                                puzzle.isSolved ||
                                puzzle.attemptCount >= puzzle.maximumAttempts
                              }
                              title={`Ejercicio ${puzzle.name}`}
                              onClientMove={clientMove}
                              onPositionChange={({ moves }) =>
                                setSequences((current) => ({
                                  ...current,
                                  [puzzle.id]: moves,
                                }))
                              }
                            />
                            <p aria-live="polite">
                              Secuencia seleccionada:{" "}
                              {(sequences[puzzle.id] ?? []).join(" ") ||
                                "aún no hay jugadas"}
                            </p>
                          </>
                        ) : puzzle.fen ? (
                          <div className="inline-form">
                            <button
                              type="button"
                              className="button button-outline button-small"
                              aria-expanded={activePuzzleId === puzzle.id}
                              onClick={() => setActivePuzzleId(puzzle.id)}
                            >
                              Abrir ejercicio en tablero
                            </button>
                          </div>
                        ) : (
                          <input
                            aria-label={`Respuesta para ${puzzle.name}`}
                            placeholder="Ej.: e4 o e2e4"
                            value={answers[puzzle.id] ?? ""}
                            onChange={(event) =>
                              setAnswers((current) => ({
                                ...current,
                                [puzzle.id]: event.target.value,
                              }))
                            }
                          />
                        )}
                        {(!puzzle.fen || activePuzzleId === puzzle.id) && <div className="inline-form">
                          <button
                            className="button button-green button-small"
                            disabled={
                              puzzle.isSolved ||
                              puzzle.attemptCount >= puzzle.maximumAttempts ||
                              submittingPuzzleIds[puzzle.id] ||
                              (puzzle.fen
                                ? (sequences[puzzle.id] ?? []).length === 0
                                : !(answers[puzzle.id] ?? "").trim())
                            }
                            type="button"
                            onClick={() => void submit(puzzle)}
                          >
                            {puzzle.isSolved
                              ? "Resuelto"
                              : puzzle.attemptCount >= puzzle.maximumAttempts
                                ? "Sin intentos"
                                : submittingPuzzleIds[puzzle.id]
                                  ? "Validando…"
                                  : "Validar secuencia"}
                          </button>
                          {puzzle.fen && !puzzle.isSolved && puzzle.attemptCount < puzzle.maximumAttempts && (
                            <button
                              className="button button-ghost button-small"
                              type="button"
                              onClick={() => {
                                setSequences((current) => ({ ...current, [puzzle.id]: [] }));
                                setExerciseBoardVersions((current) => ({ ...current, [puzzle.id]: (current[puzzle.id] ?? 0) + 1 }));
                              }}
                            >
                              Reiniciar tablero
                            </button>
                          )}
                        </div>}
                        {puzzle.reviewSolution && (
                          <section className="training-puzzle-review" aria-label={`Solución de ${puzzle.name}`}>
                            <h4>{puzzle.isSolved ? "Solución confirmada" : "Solución para revisar"}</h4>
                            <code>{puzzle.reviewSolution}</code>
                            <p>{puzzle.isSolved ? "Compara la secuencia enviada con la solución para reforzar el patrón." : "Se habilitó después de agotar los intentos; puedes reiniciar el tablero para estudiarla."}</p>
                          </section>
                        )}
                      </article>
                    ))
                  )}
                </>
              )}
            </section>
        ) : null}
      </div>
      {configurationMode && (
        <div className="training-modal-backdrop" role="presentation" onMouseDown={() => setConfigurationMode(null)}>
          <section className={`training-config-dialog training-config-${configurationMode} ${configurationMode === "exercise" ? "legacy-difficulty-dialog" : ""}`} role="dialog" aria-modal="true" aria-labelledby="training-config-title" onMouseDown={(event) => event.stopPropagation()}>
            <button type="button" className="training-config-close" aria-label="Cerrar configuración" onClick={() => setConfigurationMode(null)}>×</button>
            {configurationMode === "exercise" && <>
              <header className="legacy-difficulty-header"><h2 id="training-config-title"><FontAwesomeIcon icon={faPuzzlePiece} /> Dificultad de ejercicios</h2></header>
              <p className="legacy-difficulty-label">Selecciona la dificultad</p>
              <div className="training-config-grid legacy-difficulty-grid" role="group" aria-label="Dificultad de ejercicios">
                {([
                  ["Easy", "Fácil", faLeaf, "difficulty-easy"],
                  ["Normal", "Normal", faBolt, "difficulty-normal"],
                  ["Hard", "Difícil", faFire, "difficulty-hard"],
                ] as const).map(([difficulty, label, icon, className]) => {
                  const count = exerciseDifficultyCounts[difficulty];
                  const unavailable = exerciseDifficultyLoading || count === 0;
                  return <button key={difficulty} type="button" disabled={unavailable} className={`${className} ${exerciseDifficulty === difficulty ? "is-selected" : ""}`} onClick={() => setExerciseDifficulty(difficulty)}>
                    <FontAwesomeIcon icon={icon} /><strong>{label}</strong><small>{exerciseDifficultyLoading ? "Consultando…" : count > 0 ? `${count} ejercicios` : "Sin ejercicios"}</small>
                  </button>;
                })}
              </div>
              <footer><button type="button" className="button button-outline" onClick={() => openTopics("exercise")}><FontAwesomeIcon icon={faTags} /> Elegir tema</button><button type="button" className="legacy-difficulty-start" disabled={exerciseDifficultyLoading || exerciseDifficultyCounts[exerciseDifficulty] === 0} onClick={() => startExercises()}><FontAwesomeIcon icon={faPlay} /> Comenzar ejercicios</button></footer>
            </>}
            {configurationMode === "rush" && <>
              <span className="training-config-kicker">Rush individual</span>
              <h2 id="training-config-title">Configuración Rush</h2>
              <p>Selecciona dificultad, modo y tiempo antes de comenzar.</p>
              <p className="legacy-difficulty-label">Dificultad</p>
              <div className="training-config-grid legacy-difficulty-grid" role="group" aria-label="Dificultad de Rush">
                {([
                  ["Easy", "Fácil", faLeaf, "difficulty-easy"],
                  ["Normal", "Normal", faBolt, "difficulty-normal"],
                  ["Hard", "Difícil", faFire, "difficulty-hard"],
                ] as const).map(([difficulty, label, icon, className]) => {
                  const count = rushDifficultyCounts[difficulty];
                  return <button key={difficulty} type="button" disabled={rushDifficultyLoading || count === 0} className={`${className} ${rushDifficulty === difficulty ? "is-selected" : ""}`} onClick={() => setRushDifficulty(difficulty)}><FontAwesomeIcon icon={icon} /><strong>{label}</strong><small>{rushDifficultyLoading ? "Consultando…" : count > 0 ? `${count} ejercicios` : "Sin ejercicios"}</small></button>;
                })}
              </div>
              <p className="legacy-difficulty-label">Modo</p>
              <div className="training-config-tabs" role="group" aria-label="Modo Rush"><button type="button" className={rushMode === "Time" ? "is-selected" : ""} onClick={() => setRushMode("Time")}>Tiempo fijo</button><button type="button" className={rushMode === "Survival" ? "is-selected" : ""} onClick={() => setRushMode("Survival")}>Supervivencia</button></div>
              {rushMode === "Time" ? <><p className="legacy-difficulty-label">Tiempo</p><div className="legacy-rush-time-options" role="group" aria-label="Tiempo de Rush">{(["3", "5", "manual"] as const).map((value) => <button key={value} type="button" className={rushTimeSelection === value ? "is-selected" : ""} onClick={() => setRushTimeSelection(value)}>{value === "manual" ? "Manual" : `${value} min`}</button>)}</div>{rushTimeSelection === "manual" && <label className="legacy-rush-manual-time">Minutos (1–60)<input type="number" min="1" max="60" value={rushManualMinutes} onChange={(event) => setRushManualMinutes(Math.min(60, Math.max(1, Number(event.target.value) || 1)))} /></label>}</> : <p className="training-config-notice">En Supervivencia tienes 3 vidas. El tiempo no se detiene.</p>}
              <footer><button type="button" className="button button-ghost" onClick={() => setConfigurationMode(null)}>Cancelar</button><button type="button" className="button button-outline" onClick={() => openTopics("rush")}><FontAwesomeIcon icon={faTags} /> Elegir tema</button><button type="button" className="button button-green" disabled={rushDifficultyLoading || rushDifficultyCounts[rushDifficulty as "Easy" | "Normal" | "Hard"] === 0} onClick={startRush}><FontAwesomeIcon icon={faPlay} /> ¡Comenzar ahora!</button></footer>
            </>}
            {configurationMode === "battle" && <>
              <span className="training-config-kicker">Battle Rush</span>
              <h2 id="training-config-title">Configuración Battle Rush</h2>
              <div className="training-config-tabs" role="tablist" aria-label="Tipo de reto"><button type="button" role="tab" aria-selected={battleTab === "friends"} className={battleTab === "friends" ? "is-selected" : ""} onClick={() => { setBattleTab("friends"); setRandomOpponent(null); setRandomSearchState("idle"); }}>Buscar amigo</button><button type="button" role="tab" aria-selected={battleTab === "random"} className={battleTab === "random" ? "is-selected" : ""} onClick={() => setBattleTab("random")}>Aleatorio</button></div>
              {battleTab === "friends" && <section className="battle-friend-picker"><p className="legacy-difficulty-label">Selecciona un amigo</p><input aria-label="Buscar amigo" placeholder="Buscar por nombre..." value={friendSearch} onChange={(event) => setFriendSearch(event.target.value)} />
                <div className="battle-friend-list" role="list">{friends.filter((friend) => friend.displayName.toLocaleLowerCase("es").includes(friendSearch.trim().toLocaleLowerCase("es"))).map((friend) => <button key={friend.userId} type="button" role="listitem" aria-label={`${friend.displayName}, ELO: ${friend.rating}`} className={opponentUserId === friend.userId ? "is-selected" : ""} onClick={() => setOpponentUserId(friend.userId)}>{friend.avatarUrl ? <img src={friend.avatarUrl} alt="" /> : <span className="battle-friend-avatar">{friend.displayName.slice(0, 1)}</span>}<span><strong>{friend.displayName}</strong><small>ELO: {friend.rating}</small></span><i aria-label="Sin confirmación de conexión" /></button>)}</div>
                {!friends.length && <p className="training-config-notice">No tienes amistades registradas. Agrega un amigo antes de enviar un reto.</p>}</section>}
              {(battleTab === "random" || opponentUserId) && <><p className="legacy-difficulty-label">Dificultad</p><div className="training-config-grid legacy-difficulty-grid" role="group" aria-label="Dificultad de Battle Rush">{([['Easy', 'Fácil', faLeaf, 'difficulty-easy'], ['Normal', 'Normal', faBolt, 'difficulty-normal'], ['Hard', 'Difícil', faFire, 'difficulty-hard']] as const).map(([value, label, icon, className]) => <button key={value} type="button" disabled={exerciseDifficultyLoading || exerciseDifficultyCounts[value] === 0} className={`${className} ${battleDifficulty === value ? 'is-selected' : ''}`} onClick={() => setBattleDifficulty(value)}><FontAwesomeIcon icon={icon} /><strong>{label}</strong><small>{exerciseDifficultyLoading ? 'Consultando…' : exerciseDifficultyCounts[value] ? `${exerciseDifficultyCounts[value]} ejercicios` : 'Sin ejercicios'}</small></button>)}</div></>}
              {battleTab === "friends" && opponentUserId && <div className="training-config-fields"><label>Tiempo (min)<input aria-label="Tiempo de Battle Rush" type="number" min="1" max="60" value={battleDurationMinutes} onChange={(event) => setBattleDurationMinutes(Math.min(60, Math.max(1, Number(event.target.value) || 1)))} /></label><label>Ejercicios<input aria-label="Ejercicios de Battle Rush" type="number" min="5" max="100" value={battleTargetExercises} onChange={(event) => setBattleTargetExercises(Math.min(100, Math.max(5, Number(event.target.value) || 5)))} /></label><label>Errores máx.<input aria-label="Errores máximos de Battle Rush" type="number" min="1" max="100" value={battleMaximumErrors} onChange={(event) => setBattleMaximumErrors(Math.min(100, Math.max(1, Number(event.target.value) || 1)))} /></label></div>}
              {battleTab === "random" && <section className="training-config-notice"><p>Configuración de partida rápida. Se usarán los parámetros activos para una batalla equilibrada.</p>{randomSearchState === "searching" ? <p>Buscando rival…</p> : randomOpponent ? <p><strong>Rival encontrado:</strong> {randomOpponent.displayName}</p> : <button type="button" className="button button-outline" onClick={() => void findRandomOpponent()}>Buscar rival</button>}</section>}
              <footer><button type="button" className="button button-ghost" onClick={() => setConfigurationMode(null)}>Cancelar</button><button type="button" className="button button-outline" onClick={() => openTopics("battle")}><FontAwesomeIcon icon={faTags} /> Elegir tema</button><button type="button" className="button button-outline" onClick={() => { setConfigurationMode(null); setActiveMode("battle"); }}>Ver mis retos</button><button type="button" className="button button-green" disabled={exerciseDifficultyLoading || exerciseDifficultyCounts[battleDifficulty as "Easy" | "Normal" | "Hard"] === 0 || creatingBattle || (battleTab === "friends" ? !opponentUserId : !randomOpponent)} onClick={() => void createBattle(battleTab === "friends" ? "Friend" : "Random", battleTab === "friends" ? opponentUserId : randomOpponent!.userId).then((created) => { if (created) { setConfigurationMode(null); setActiveMode("battle"); setRandomOpponent(null); } })}>{creatingBattle ? "Enviando reto…" : battleTab === "friends" ? "¡Enviar reto!" : "¡Comenzar batalla!"}</button></footer>
            </>}
          </section>
        </div>
      )}
    </main>
  );
}

const clientMove = async (
  from: string,
  to: string,
  promotion: string | undefined,
  currentRevision: number,
  currentFen: string,
) => ({
  fen: applyChessMove(currentFen, { from, to, promotion }).fen,
  revision: currentRevision + 1,
});

const difficultyLabel = (value: string) =>
  ({ Easy: "Fácil", Normal: "Normal", Hard: "Difícil" })[value] ?? value;

const puzzlePlayerColor = (fen: string | null) =>
  fen?.trim().split(/\s+/)[1] === "b" ? "b" as const : "w" as const;

const isRushRecord = (value: unknown): value is RushRecord =>
  typeof value === "object" && value !== null &&
  "correctAnswers" in value && "targetExercises" in value && "errors" in value;

function RushPanel({ feedback, initialDifficulty, initialMode = "Time", initialDuration = 3, autoStart = false }: { feedback: Feedback; initialDifficulty: string; initialMode?: RushMode; initialDuration?: number; autoStart?: boolean }) {
  const playerName = useAppSelector((state) => state.auth.user?.displayName) ?? "Jugador";
  const [rushes, setRushes] = useState<Rush[]>([]);
  const [record, setRecord] = useState<RushRecord | null>(null);
  const [answers, setAnswers] = useState<Record<string, string>>({});
  const [sequences, setSequences] = useState<Record<string, string[]>>({});
  const [versions, setVersions] = useState<Record<string, number>>({});
  const [starting, setStarting] = useState(false);
  const [difficulty] = useState(initialDifficulty);
  const [mode] = useState<RushMode>(initialMode);
  const [duration] = useState(() => Math.min(60, Math.max(1, initialDuration)));
  const [now, setNow] = useState(() => Date.now());
  const startCommand = useRef<{ difficulty: string; mode: RushMode; duration: number; commandId: string } | null>(null);
  const automaticStartIssued = useRef(false);
  const load = useCallback(async () => {
    const [sessions, best] = await Promise.all([
      apiClient.get<Rush[]>("/training/rush"),
      apiClient.get<RushRecord | null>("/training/rush/record"),
    ]);
    setRushes(sessions.data);
    setRecord(isRushRecord(best.data) ? best.data : null);
  }, []);
  useEffect(() => {
    void load().catch(() =>
      feedback.error(
        "No se pudo cargar Rush",
        "Vuelve a intentarlo al recuperar la conexión.",
      ),
    );
  }, [feedback, load]);
  useEffect(() => {
    const interval = globalThis.setInterval(() => setNow(Date.now()), 1000);
    return () => globalThis.clearInterval(interval);
  }, []);
  useEffect(() => {
    if (!rushes.some((rush) => rush.status === "Running" && new Date(rush.endsAtUtc).getTime() <= now)) return;
    void load().catch(() => undefined);
  }, [load, now, rushes]);
  const start = async () => {
    if (starting) return;
    const commandId = startCommand.current?.difficulty === difficulty && startCommand.current.mode === mode && startCommand.current.duration === duration ? startCommand.current.commandId : crypto.randomUUID();
    startCommand.current = { difficulty, mode, duration, commandId };
    setStarting(true);
    try {
      const { data } = await apiClient.post<Rush>("/training/rush", {
        difficulty, mode, durationMinutes: duration, commandId,
      });
      setRushes((current) => [data, ...current]);
      startCommand.current = null;
      feedback.success(
        "Rush iniciado",
        `El reloj es controlado por el servidor para nivel ${difficultyLabel(difficulty)}.`,
      );
    } catch (error) {
      const code = (error as { response?: { data?: { code?: unknown } } })
        .response?.data?.code;
      feedback.error(
        "No se pudo iniciar Rush",
        code === "rush.insufficient_puzzles"
          ? "No hay ejercicios activos para la dificultad seleccionada. Elige otra dificultad."
          : "No se pudo preparar la sesión. Vuelve a intentarlo.",
      );
    } finally {
      setStarting(false);
    }
  };
  useEffect(() => {
    if (!autoStart || automaticStartIssued.current) return;
    automaticStartIssued.current = true;
    void start();
  // Rush must begin directly after accepting the legacy configuration modal.
  // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [autoStart]);
  const submit = async (rush: Rush, puzzle: BattlePuzzle) => {
    const key = `${rush.id}-${puzzle.id}`;
    const answer = (
      puzzle.fen ? (sequences[key] ?? []).join(" ") : (answers[key] ?? "")
    ).trim();
    if (!answer) return;
    try {
      const { data } = await apiClient.post<{ rush: Rush; isCorrect: boolean }>(
        `/training/rush/${rush.id}/attempts`,
        { puzzleId: puzzle.id, answer },
      );
      setAnswers((current) => ({ ...current, [key]: "" }));
      setSequences((current) => ({ ...current, [key]: [] }));
      setVersions((current) => ({
        ...current,
        [key]: (current[key] ?? 0) + 1,
      }));
      setRushes((current) =>
        current.map((item) => (item.id === rush.id ? data.rush : item)),
      );
      if (data.rush.status === "Finished") await load();
      if (data.isCorrect)
        feedback.success(
          "Respuesta correcta",
          "El servidor actualizó tu Rush.",
        );
      else
        feedback.info("Respuesta registrada", "El servidor actualizó tu Rush.");
    } catch {
      feedback.error(
        "No se pudo registrar la respuesta",
        "La sesión pudo finalizar o el puzzle ya fue respondido.",
      );
    }
  };
  const runningRush = rushes.find((rush) => rush.status === "Running");
  const visibleRushes = runningRush ? [runningRush] : rushes;
  return (
    <section className="legacy-rush-session">
      <header className="legacy-rush-header">
        <div><span>Rush individual</span><h1>Contra el reloj</h1><p>Resuelve ejercicios contra el reloj. El servidor conserva tu resultado y récord.</p></div>
        {runningRush?.mode === "Time" && <div className="legacy-rush-clock" aria-live="polite">{Math.max(0, Math.ceil((new Date(runningRush.endsAtUtc).getTime() - now) / 1000))}s</div>}
      </header>
      {record && !runningRush && (
        <p className="legacy-rush-record">
          <strong>Tu récord</strong> {record.correctAnswers}/
          {record.targetExercises} correctas · {record.errors} errores ·{" "}
          {difficultyLabel(record.difficulty)}
        </p>
      )}
      {!runningRush && <div className="legacy-rush-config">
        <p><strong>{mode === "Survival" ? "Supervivencia" : `${duration} minutos`}</strong> · {mode === "Survival" ? "3 vidas, sin reloj" : "contra el reloj"}</p>
        <button
          className="button button-green button-small"
          type="button"
          disabled={starting}
          onClick={() => void start()}
        >
          {starting ? "Iniciando…" : "Volver a jugar"}
        </button>
      </div>}
      {visibleRushes.map((rush) => {
        const currentPuzzle = rush.puzzles.find((puzzle) => puzzle.sortOrder === rush.correctAnswers + rush.errors);
        return <article key={rush.id} className={`legacy-rush-run ${rush.status.toLowerCase()}`}>
          <header><div><span>{rush.status === "Running" ? "En curso" : "Resultado"}</span><h2>Rush · {difficultyLabel(rush.difficulty)}</h2></div></header>
          <p className="legacy-rush-score">
            Correctas: {rush.correctAnswers}/{rush.targetExercises} · Errores:{" "}
            {rush.errors}/{rush.maximumErrors} · {rush.mode === "Survival" ? "Supervivencia · sin reloj" : `termina ${new Date(rush.endsAtUtc).toLocaleTimeString("es-PE")} · ${rush.status === "Running" ? `restan ${Math.max(0, Math.ceil((new Date(rush.endsAtUtc).getTime() - now) / 1000))}s` : "finalizado"}`}
          </p>
          {rush.status === "Running" && currentPuzzle && (() => {
              const puzzle = currentPuzzle;
              const key = `${rush.id}-${puzzle.id}`;
              const playerColor = puzzlePlayerColor(puzzle.fen);
              return (
                <div className={`legacy-rush-puzzle${puzzle.fen ? " challenge-board-layout" : ""}`} key={puzzle.id}>
                  {puzzle.fen ? (
                    <>
                      <div className="challenge-board-canvas"><ClassroomChessBoard
                          key={`${key}-${versions[key] ?? 0}`}
                          mode="exercise"
                          fen={puzzle.fen}
                          revision={0}
                          showSidePanel={false}
                          title={`Rush ${puzzle.name}`}
                          displayOrientation={playerColor}
                          playerColor={playerColor}
                          controllableColors={[playerColor]}
                          whitePlayerName={playerColor === "w" ? playerName : "Blancas"}
                          whitePlayerDetail={playerColor === "w" ? "Selecciona una pieza y su destino" : `Rush ${puzzle.name}`}
                          blackPlayerName={playerColor === "b" ? playerName : "Negras"}
                          blackPlayerDetail={playerColor === "b" ? "Selecciona una pieza y su destino" : `Rush ${puzzle.name}`}
                          onClientMove={clientMove}
                          onPositionChange={({ moves }) =>
                            setSequences((current) => ({
                              ...current,
                              [key]: moves,
                            }))
                          }
                        /></div>
                      <aside className="challenge-board-panel">
                        <span className="challenge-board-kicker">Ejercicio {puzzle.sortOrder + 1}</span>
                        <h4>{puzzle.name}</h4>
                        <p>{puzzle.topicName} · {puzzle.hint || "Sin pista"}</p>
                        <div className="challenge-board-status"><strong>Progreso</strong><span>{rush.correctAnswers}/{rush.targetExercises} correctas · {rush.errors}/{rush.maximumErrors} errores</span></div>
                        <p aria-live="polite">Secuencia: {(sequences[key] ?? []).join(" ") || "selecciona una jugada"}</p>
                        <button className="button button-green" type="button" disabled={(sequences[key] ?? []).length === 0} onClick={() => void submit(rush, puzzle)}>Enviar respuesta</button>
                      </aside>
                    </>
                  ) : (
                    <div className="challenge-text-puzzle"><strong>{puzzle.sortOrder + 1}. {puzzle.name}</strong><input aria-label={`Respuesta Rush ${puzzle.name}`} value={answers[key] ?? ""} onChange={(event) => setAnswers((current) => ({ ...current, [key]: event.target.value }))} /><button className="button button-small button-outline" type="button" disabled={!(answers[key] ?? "").trim()} onClick={() => void submit(rush, puzzle)}>Enviar respuesta</button></div>
                  )}
                </div>
              );
            })()}
          {rush.status === "Finished" && <section className="legacy-rush-results" role="status"><h3>{rush.correctAnswers >= rush.targetExercises ? "¡Objetivo conseguido!" : "Rush finalizado"}</h3><div><span><b>Ejercicios</b>{rush.correctAnswers}</span><span><b>Precisión</b>{Math.round((rush.correctAnswers / Math.max(1, rush.correctAnswers + rush.errors)) * 100)}%</span><span><b>Errores</b>{rush.errors}</span><span><b>Nivel</b>{difficultyLabel(rush.difficulty)}</span></div><p>Puedes iniciar otro Rush con la misma o una nueva dificultad.</p></section>}
        </article>;
      })}
    </section>
  );
}
