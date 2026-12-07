import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import {
  faBackwardStep,
  faChevronLeft,
  faChevronRight,
  faForwardStep,
  faGear,
  faXmark,
} from "@fortawesome/free-solid-svg-icons";
import { useEffect, useLayoutEffect, useMemo, useRef, useState, type FormEvent } from "react";
import type { HubConnection } from "@microsoft/signalr";
import { Link, useNavigate, useParams } from "react-router-dom";
import { Chess, type Color, type PieceSymbol, type Square } from "chess.js";
import { ClassroomChessBoard } from "../features/chess/ClassroomChessBoard";
import { parseAnalysisMoveTree } from "../features/chess/analysisMoveTree";
import { ReplayAnalysisWorkspace } from "../features/chess/ReplayAnalysisWorkspace";
import { GlobalBoardSettingsDialog } from "../features/chess/GlobalBoardSettingsDialog";
import { displayClockMs } from "../features/chess/authoritativeClock";
import { canFlipReplayBoard, replayKeyboardAction, replayPlyAfterKeyboardAction } from "../features/chess/replayKeyboard";
import { canQueuePremove } from "../features/chess/premoveEligibility";
import { acceptsGameSnapshot } from "../features/chess/gameSnapshot";
import { gameIdentityIssue, participantColor, participantOrientation } from "../features/chess/gameIdentity";
import { acceptRealtimeEvent } from "../features/realtime/realtimeEvent";
import { apiClient } from "../infrastructure/http/apiClient";
import { createAuthenticatedHubConnection } from "../infrastructure/realtime/realtimeClient";
import { useFeedback } from "../components/FeedbackDialog";
import { useAppSelector } from "../app/hooks";
import { buildAnalysisUrl } from "../features/chess/analysisNavigation";

type Game = {
  id: string;
  whitePlayerId: string;
  blackPlayerId: string;
  whitePlayer?: { userId: string; displayName: string; avatarUrl?: string };
  blackPlayer?: { userId: string; displayName: string; avatarUrl?: string };
  whiteBoardAppearance?: BoardAppearance;
  blackBoardAppearance?: BoardAppearance;
  variant: string;
  timeControl: string;
  origin?: string;
  isRated?: boolean;
  tournamentId?: string;
  tournamentName?: string;
  status: string;
  initialFen: string;
  currentFen: string;
  pgn: string;
  expectedPly: number;
  activeColor?: string;
  lastMoveAtUtc?: string;
  revision: number;
  result?: string;
  terminationReason?: string;
  drawOfferByPlayerId?: string;
  drawOfferCreatedAtUtc?: string;
  whiteTimeMs: number;
  blackTimeMs: number;
  clockStartedAtUtc?: string;
  isClockPaused?: boolean;
  clockPausedAtUtc?: string;
  createdAtUtc?: string;
  startedAtUtc?: string;
  finishedAtUtc?: string;
  whiteRatingChange?: { previousRating: number; newRating: number; delta: number } | null;
  blackRatingChange?: { previousRating: number; newRating: number; delta: number } | null;
  moves: {
    ply: number;
    playerId: string;
    san: string;
    fenAfter: string;
    createdAtUtc: string;
  }[];
};

/**
 * Legacy keeps a single pending premove. Keeping the replacement operation
 * explicit prevents a future queue implementation from accidentally retaining
 * stale moves while the opponent still owns the turn.
 */
type PremoveIntent = { from: Square; to: Square; promotion?: PieceSymbol };

function replacePremoveIntent(
  _current: PremoveIntent | null,
  next: PremoveIntent,
): PremoveIntent {
  return next;
}

/**
 * A premove is merely an intent until the server snapshot gives its owner the
 * turn. It must be legal in that exact FEN; a rival can capture or pin the
 * intended piece in the meantime. The server remains the final authority.
 */
function canExecutePremoveAgainstSnapshot(
  game: Game,
  userId: string | undefined,
  premove: PremoveIntent,
) {
  const color = userId === game.whitePlayerId ? "w" : userId === game.blackPlayerId ? "b" : null;
  const normalizedVariant = game.variant.trim().toLowerCase().replace(/[ _-]+/g, "");
  const origin = (game.origin ?? "").trim().toLowerCase();
  if (
    !color ||
    normalizedVariant !== "standard" ||
    ["bot", "practice", "individual", "classroom"].includes(origin) ||
    game.status !== "Active" ||
    game.isClockPaused ||
    ((game.expectedPly % 2 === 0 ? "w" : "b") !== color)
  ) return false;
  try {
    const position = new Chess(game.currentFen);
    const moving = position.get(premove.from);
    if (!moving || moving.color !== color || position.turn() !== color) return false;
    position.move({ from: premove.from, to: premove.to, promotion: premove.promotion });
    return true;
  } catch {
    return false;
  }
}
type BoardAppearance = {
  boardThemeId?: string | null;
  boardBorderThemeId?: string | null;
  pieceCollectionId?: string | null;
  pieceVariantId?: string | null;
  pieceSize: number;
  boardCoordinates: "None" | "Inner" | "Outer" | "Full";
};
type RematchRequest = {
  id: string;
  challengerUserId: string;
  opponentUserId: string;
  status: string;
  gameId?: string;
  rematchOfGameId?: string;
};
type GameChatMessage = { gameId: string; senderUserId: string; senderName: string; text: string; sentAtUtc: string };

const gameChatEmojis = ["😊", "😂", "🤣", "❤️", "👍", "🙏", "🔥", "🤔", "👀", "🎉", "👋", "🤝", "♟️", "👑", "💪", "🚀", "⭐", "✨", "😢", "😡"] as const;

function hidesMoveNotation(variant: string) {
  return [
    "blind",
    "ciego",
    "blind-chess",
    "blindchess",
    "phantom",
    "phantom-chess",
    "ghost",
    "fantasma",
  ].includes(variant.trim().toLowerCase().replace(/[ _]+/g, "-"));
}

function sameMovePosition(left: string, right: string) {
  const leftFields = left.trim().split(/\s+/);
  const rightFields = right.trim().split(/\s+/);
  // chess.js omits an en-passant square if no capture is possible. The
  // remaining FEN fields identify the same authoritative move position.
  return [0, 1, 2, 4, 5].every((index) => leftFields[index] === rightFields[index]);
}

function inferMoveBetweenPositions(beforeFen: string, afterFen: string): { from: Square; to: Square } | null {
  try {
    const before = new Chess(beforeFen);
    for (const candidate of before.moves({ verbose: true })) {
      const preview = new Chess(beforeFen);
      preview.move({ from: candidate.from, to: candidate.to, promotion: candidate.promotion });
      if (sameMovePosition(preview.fen(), afterFen)) return { from: candidate.from, to: candidate.to };
    }
  } catch {
    // The board remains usable if an imported/non-orthodox FEN cannot be replayed locally.
  }
  return null;
}

function playerClockLabel(milliseconds: number) {
  const totalSeconds = Math.max(0, Math.ceil(milliseconds / 1000));
  const minutes = Math.floor(totalSeconds / 60);
  const seconds = totalSeconds % 60;
  return `${String(minutes).padStart(2, "0")}:${String(seconds).padStart(2, "0")}`;
}

export function LiveGamePage() {
  const { gameId } = useParams();
  const navigate = useNavigate();
  const feedback = useFeedback();
  const user = useAppSelector((state) => state.auth.user);
  const accessToken = useAppSelector((state) => state.auth.accessToken);
  const viewerBoardPreferences = useAppSelector((state) => state.auth.preferences);
  const showOpponentConfiguration = viewerBoardPreferences.showOpponentConfiguration !== false;
  const preferredBoardOrientation = viewerBoardPreferences.boardOrientation === "Black" ? "b" as Color : "w" as Color;
  const [game, setGame] = useState<Game | null>(null);
  const [identityIssue, setIdentityIssue] = useState<string | null>(null);
  const [loadFailure, setLoadFailure] = useState<
    "not-found" | "forbidden" | "unavailable" | null
  >(null);
  const [loadAttempt, setLoadAttempt] = useState(0);
  const [rematchRequest, setRematchRequest] = useState<RematchRequest | null>(
    null,
  );
  const [chatMessages, setChatMessages] = useState<GameChatMessage[]>([]);
  const [chatText, setChatText] = useState("");
  const [chatSending, setChatSending] = useState(false);
  const [emojiPickerOpen, setEmojiPickerOpen] = useState(false);
  const [sidePanelTab, setSidePanelTab] = useState<"moves" | "chat" | "info" | "analysis">("moves");
  const [dismissedResultGameId, setDismissedResultGameId] = useState<string | null>(null);
  const gameConnection = useRef<HubConnection | null>(null);
  const [rematchAction, setRematchAction] = useState<
    "request" | "accept" | "decline" | null
  >(null);
  const [savingAnalysis, setSavingAnalysis] = useState(false);

  useEffect(() => {
    if (game?.status !== "Active" && sidePanelTab === "chat") setSidePanelTab("moves");
  }, [game?.status, sidePanelTab]);
  const [boardSettingsOpen, setBoardSettingsOpen] = useState(false);
  const [realtimeStatus, setRealtimeStatus] = useState<
    "connected" | "reconnecting" | "revoked" | "closed"
  >("connected");
  const [realtimeAttempt, setRealtimeAttempt] = useState(0);
  const [ply, setPly] = useState(0);
  const [premove, setPremove] = useState<PremoveIntent | null>(null);
  const [boardOrientation, setBoardOrientation] = useState<Color>(preferredBoardOrientation);
  const [closingAction, setClosingAction] = useState<"cancel" | "resign" | null>(null);
  const [drawAction, setDrawAction] = useState<
    "offer" | "accept" | "decline" | "withdraw" | null
  >(null);
  const [pendingGameAction, setPendingGameAction] = useState<"cancel" | "resign" | null>(null);
  const [clockNowMs, setClockNowMs] = useState(() => Date.now());
  const seenRealtimeEvents = useRef(new Set<string>());
  const gameRequestVersion = useRef(0);
  const rematchRequestVersion = useRef(0);
  const activeGameId = useRef<string | undefined>(gameId);
  const moveListRef = useRef<HTMLDivElement | null>(null);
  const selectedMoveRef = useRef<HTMLButtonElement | null>(null);
  const chatListRef = useRef<HTMLDivElement | null>(null);
  const chatInputRef = useRef<HTMLInputElement | null>(null);
  const chatFocusAfterSendRef = useRef(false);
  const premoveExecutionRef = useRef<string | null>(null);

  useLayoutEffect(() => {
    activeGameId.current = gameId;
  }, [gameId]);

  useEffect(() => {
    setPremove(null);
    premoveExecutionRef.current = null;
  }, [gameId]);

  useEffect(() => {
    setBoardOrientation(game
      ? participantOrientation(game, user?.userId, preferredBoardOrientation)
      : preferredBoardOrientation);
  }, [game?.id, gameId, preferredBoardOrientation, user?.userId]);

  // Legacy compatibility: the game chat is deliberately browser-local rather
  // than part of the durable game record. Never reuse a previous game's key.
  useEffect(() => {
    if (!gameId) { setChatMessages([]); return; }
    try {
      const stored = JSON.parse(globalThis.localStorage.getItem(`chessface:game-chat:${gameId}`) ?? "[]") as unknown;
      setChatMessages(Array.isArray(stored) ? stored.filter((item): item is GameChatMessage => Boolean(item) && typeof item === "object" && (item as GameChatMessage).gameId === gameId && typeof (item as GameChatMessage).text === "string") : []);
    } catch { setChatMessages([]); }
    setChatText("");
    setEmojiPickerOpen(false);
    setSidePanelTab("moves");
  }, [gameId]);

  useEffect(() => {
    if (!gameId) return;
    if (game?.status && game.status !== "Active") {
      globalThis.localStorage.removeItem(`chessface:game-chat:${gameId}`);
      setChatMessages((current) => (current.length === 0 ? current : []));
      return;
    }
    globalThis.localStorage.setItem(`chessface:game-chat:${gameId}`, JSON.stringify(chatMessages.slice(-200)));
  }, [chatMessages, game?.status, gameId]);

  useEffect(() => {
    const feed = chatListRef.current;
    if (feed) feed.scrollTop = feed.scrollHeight;
  }, [chatMessages.length]);

  useEffect(() => {
    if (chatSending || !chatFocusAfterSendRef.current || realtimeStatus !== "connected") return;
    chatFocusAfterSendRef.current = false;
    chatInputRef.current?.focus();
  }, [chatSending, realtimeStatus]);

  useEffect(() => {
    if (!gameId) return;
    const requestVersion = ++gameRequestVersion.current;
    setGame(null);
    setIdentityIssue(null);
    setLoadFailure(null);
    setPly(0);
    apiClient
      .get<Game>(`/games/${gameId}`)
      .then(({ data }) => {
        if (requestVersion !== gameRequestVersion.current) return;
        setIdentityIssue(gameIdentityIssue(data));
        setGame((current) => {
          if (current && !acceptsGameSnapshot(current, data)) return current;
          setPly((currentPly) =>
            !current || data.moves.length > current.moves.length
              ? data.moves.length
              : Math.min(currentPly, data.moves.length),
          );
          return data;
        });
      })
      .catch((error: unknown) => {
        if (requestVersion !== gameRequestVersion.current) return;
        const status =
          typeof error === "object" && error !== null && "response" in error
            ? Number(
                (error as { response?: { status?: number } }).response?.status,
              )
            : 0;
        const failure =
          status === 404
            ? "not-found"
            : status === 401 || status === 403
              ? "forbidden"
              : "unavailable";
        setLoadFailure(failure);
        feedback.error(
          failure === "not-found" ? "Partida no encontrada" : "No se pudo abrir la partida",
          failure === "forbidden"
            ? "No tienes acceso a esta partida."
            : failure === "not-found"
              ? "La partida solicitada no existe o ya no está disponible."
              : "No se pudo recuperar la partida. Verifica tu conexión e inténtalo nuevamente.",
        );
      });
  }, [feedback, gameId, loadAttempt]);

  useEffect(() => {
    if (!gameId || !user) return;
    let active = true;
    setRematchRequest(null);
    const loadRematchRequest = async () => {
      const requestVersion = ++rematchRequestVersion.current;
      try {
        const { data } = await apiClient.get<RematchRequest[]>(
          "/game-challenges/mine",
        );
        if (active && requestVersion === rematchRequestVersion.current)
          setRematchRequest(
            data.find(
              (item) =>
                item.rematchOfGameId === gameId &&
                (item.status === "Pending" || item.status === "Accepted"),
            ) ?? null,
          );
      } catch {
        if (active && requestVersion === rematchRequestVersion.current)
          setRematchRequest(null);
      }
    };
    void loadRematchRequest();
    const refreshRematchFromNotification = (event: Event) => {
      const notification = (event as CustomEvent<{ type?: string; targetPath?: string | null }>).detail;
      if (!notification?.type?.startsWith("game.rematch_")) return;
      if (
        notification.type === "game.rematch_accepted" &&
        notification.targetPath?.startsWith("/jugar/partidas/")
      ) {
        navigate(notification.targetPath, { replace: true });
        return;
      }
      void loadRematchRequest();
    };
    const refreshRematchAfterReconnect = () => void loadRematchRequest();
    window.addEventListener(
      "chess:notification-created",
      refreshRematchFromNotification,
    );
    window.addEventListener(
      "chess:notifications-reconnected",
      refreshRematchAfterReconnect,
    );
    const timer = globalThis.setInterval(() => void loadRematchRequest(), 5000);
    return () => {
      active = false;
      globalThis.clearInterval(timer);
      window.removeEventListener(
        "chess:notification-created",
        refreshRematchFromNotification,
      );
      window.removeEventListener(
        "chess:notifications-reconnected",
        refreshRematchAfterReconnect,
      );
    };
  }, [gameId, navigate, user]);

  useEffect(() => {
    if (!accessToken || !gameId || game?.status !== "Active") return;
    setRealtimeStatus("connected");
    const connection = createAuthenticatedHubConnection(
      "/hubs/games",
      () => accessToken,
    );
    const applySnapshot = (updated: Game) => {
      if (updated.id !== activeGameId.current) return;
      const issue = gameIdentityIssue(updated);
      setGame((current) => {
        if (current && !acceptsGameSnapshot(current, updated)) return current;
        if (issue) {
          setIdentityIssue(issue);
          return current;
        }
        setIdentityIssue(null);
        setPly((currentPly) =>
          !current || updated.moves.length > current.moves.length
            ? updated.moves.length
            : Math.min(currentPly, updated.moves.length),
        );
        return updated;
      });
    };
    const recoverSnapshot = () =>
      apiClient
        .get<Game>(`/games/${gameId}`)
        .then(({ data }) => applySnapshot(data))
        .catch(() => undefined);
    connection.on("game.updated", (event: unknown) => {
      const updated = acceptRealtimeEvent<Game>(
        event,
        "game.updated",
        seenRealtimeEvents.current,
      );
      if (!updated) return;
      applySnapshot(updated);
    });
    connection.on("game.chat", (event: unknown) => {
      const message = acceptRealtimeEvent<GameChatMessage>(event, "game.chat", seenRealtimeEvents.current);
      if (!message || message.gameId !== gameId) return;
      setChatMessages(current => current.some(item => item.senderUserId === message.senderUserId && item.sentAtUtc === message.sentAtUtc && item.text === message.text) ? current : [...current, message].slice(-200));
    });
    connection.on("game.access_revoked", () => {
      setRealtimeStatus("revoked");
      feedback.error(
        "Acceso de partida revocado",
        "Tu sesión o permisos cambiaron. Ya no recibirás actualizaciones privadas de esta partida.",
      );
      void connection.stop();
    });
    connection.onreconnecting(() => setRealtimeStatus("reconnecting"));
    connection.onreconnected(() => {
      setRealtimeStatus("connected");
      void connection
        .invoke("JoinGame", gameId)
        .catch(() => setRealtimeStatus("closed"))
        .finally(recoverSnapshot);
    });
    connection.onclose(() =>
      setRealtimeStatus((current) =>
        current === "revoked" ? current : "closed",
      ),
    );
    // SignalR is the immediate path, while this low-frequency authoritative
    // read closes silent transport gaps (for example a long-poll reconnect
    // that remained connected but missed the rival move). It is intentionally
    // monotonic through acceptsGameSnapshot, so it can never rewind the board.
    const reconciliationTimer = globalThis.setInterval(() => {
      if (document.visibilityState === "visible") void recoverSnapshot();
    }, 1500);
    const recoverWhenVisible = () => {
      if (document.visibilityState === "visible") void recoverSnapshot();
    };
    document.addEventListener("visibilitychange", recoverWhenVisible);
    gameConnection.current = connection;
    void connection
      .start()
      .then(() => connection.invoke("JoinGame", gameId))
      .then(async () => {
        setRealtimeStatus("connected");
        // Joining succeeds after the initial HTTP fetch in the normal case. A
        // fresh authoritative read closes the small event gap between them.
        await recoverSnapshot();
      })
      .catch(() => setRealtimeStatus("closed"));
    return () => {
      connection.off("game.updated");
      connection.off("game.chat");
      connection.off("game.access_revoked");
      globalThis.clearInterval(reconciliationTimer);
      document.removeEventListener("visibilitychange", recoverWhenVisible);
      if (gameConnection.current === connection) gameConnection.current = null;
      void connection.stop();
    };
  }, [accessToken, game?.status, gameId, realtimeAttempt]);

  useEffect(() => {
    setClockNowMs(Date.now());
    if (
      game?.status !== "Active" ||
      game.isClockPaused ||
      !game.clockStartedAtUtc
    )
      return;
    const timer = globalThis.setInterval(() => setClockNowMs(Date.now()), 250);
    return () => globalThis.clearInterval(timer);
  }, [
    game?.clockStartedAtUtc,
    game?.expectedPly,
    game?.isClockPaused,
    game?.status,
  ]);

  useEffect(() => {
    if (ply === 0) {
      moveListRef.current?.scrollTo?.({ top: 0, behavior: "smooth" });
      return;
    }
    selectedMoveRef.current?.scrollIntoView?.({
      block: "nearest",
      behavior: "smooth",
    });
  }, [game?.id, game?.moves.length, ply]);

  // ChessBattle.js navigates the durable replay from the document so the
  // controls work even while the board itself is not focused. It deliberately
  // leaves editable controls alone and consumes an arrow even at an endpoint.
  useEffect(() => {
    if (!game) return;
    const lastPly = game.moves.length;
    const onKeyDown = (event: KeyboardEvent) => {
      const hasOpenDialog = Array.from(document.querySelectorAll<HTMLElement>('[role="dialog"], [role="alertdialog"], .xt-modal, .ui-dialog')).some((dialog) => !dialog.hidden && globalThis.getComputedStyle(dialog).display !== "none");
      if (canFlipReplayBoard(event, game.variant, hasOpenDialog)) {
        event.preventDefault();
        event.stopImmediatePropagation();
        setBoardOrientation((orientation) => orientation === "w" ? "b" : "w");
        return;
      }
      const action = replayKeyboardAction(event);
      if (!action) return;
      event.preventDefault();
      setPly((current) => replayPlyAfterKeyboardAction(current, lastPly, action));
    };
    document.addEventListener("keydown", onKeyDown);
    return () => document.removeEventListener("keydown", onKeyDown);
  }, [game?.id, game?.moves.length]);

  const submitAuthoritativeMove = async (
    from: string,
    to: string,
    promotion: string | undefined,
    expectedPly: number,
  ) => {
    if (!game) throw new Error("La partida aún no está disponible.");
    const sourceGameId = game.id;
    const commandId = globalThis.crypto.randomUUID();
    try {
      const { data } = await apiClient.post<Game>(`/games/${game.id}/moves`, {
        commandId,
        expectedPly,
        from,
        to,
        promotion,
      });
      const issue = gameIdentityIssue(data);
      if (issue) {
        setIdentityIssue(issue);
        throw new Error(issue);
      }
      setIdentityIssue(null);
      if (activeGameId.current !== sourceGameId)
        return { fen: data.currentFen, revision: data.expectedPly };
      setGame(data);
      setPly(data.moves.length);
      return { fen: data.currentFen, revision: data.expectedPly };
    } catch (error) {
      // A delayed move can lose the expected-ply race against the rival. Reconcile the
      // authoritative snapshot before the board exposes its recoverable submission error.
      try {
        const { data } = await apiClient.get<Game>(`/games/${sourceGameId}`);
        const issue = gameIdentityIssue(data);
        setIdentityIssue(issue);
        if (issue) throw new Error(issue);
        if (activeGameId.current === sourceGameId) {
          setGame((current) =>
            current && !acceptsGameSnapshot(current, data) ? current : data,
          );
          setPly(data.moves.length);
        }
      } catch {
        /* keep the original move failure visible to the board */
      }
      throw error;
    }
  };

  // This must run before the loading return: React requires the same hook
  // order while the HTTP snapshot changes from null to a live game.
  useEffect(() => {
    if (!game) {
      setPremove(null);
      return;
    }
    const atLivePosition = ply === game.moves.length;
    const allowed = canQueuePremove(game, {
      userId: user?.userId,
      atLivePosition,
      realtimeRevoked: realtimeStatus === "revoked",
    });
    if (!allowed) setPremove(null);
  }, [game, ply, realtimeStatus, user?.userId]);

  // Legacy retries the one local premove as soon as the server snapshot assigns
  // the turn to its owner. The snapshot, including expectedPly, is the source of
  // truth; the local intent is cleared before issuing exactly one move command.
  useEffect(() => {
    if (!game || !premove || realtimeStatus === "revoked" || game.status !== "Active" || game.isClockPaused || ply !== game.moves.length) return;
    const ownerColor = user?.userId === game.whitePlayerId ? "w" : user?.userId === game.blackPlayerId ? "b" : null;
    const ownsCurrentTurn = ownerColor === (game.expectedPly % 2 === 0 ? "w" : "b");
    // While the rival still owns the turn, the intent must remain pending.
    if (!ownsCurrentTurn) return;
    if (!canExecutePremoveAgainstSnapshot(game, user?.userId, premove)) {
      setPremove(null);
      return;
    }

    const dispatchKey = `${game.id}:${game.expectedPly}:${premove.from}:${premove.to}:${premove.promotion ?? ""}`;
    if (premoveExecutionRef.current === dispatchKey) return;
    premoveExecutionRef.current = dispatchKey;
    setPremove(null);
    void submitAuthoritativeMove(premove.from, premove.to, premove.promotion, game.expectedPly).catch(() => undefined);
  }, [game, ply, premove, realtimeStatus, user?.userId]);

  const replayAnalysisTree = useMemo(() => {
    if (!game || hidesMoveNotation(game.variant)) return null;
    const moveSource = [...game.moves]
      .sort((left, right) => left.ply - right.ply)
      .map((move) => move.san)
      .join(" ");
    const sources = [game.pgn.trim(), moveSource].filter((source, index, values) => source && values.indexOf(source) === index);
    for (const source of sources) {
      try { return parseAnalysisMoveTree(source, game.initialFen); }
      catch { /* Some persisted PGNs only describe the final fragment; rebuild from authoritative moves. */ }
    }
    return null;
  }, [game]);

  if (!game)
    return (
      <div className="practice-page legacy-gameviewer-shell">
        <div className="page-container legacy-gameviewer-page legacy-gameviewer-recovery">
          {loadFailure ? (
            <section className="lobby-panel" aria-live="polite">
              <span className="eyebrow">Visor de partida</span>
              <h1>
                {loadFailure === "not-found"
                  ? "Partida no encontrada"
                  : loadFailure === "forbidden"
                    ? "No tienes acceso a esta partida"
                    : "No se pudo cargar la partida"}
              </h1>
              <p>
                {loadFailure === "forbidden"
                  ? "El visor sólo muestra partidas en las que participas."
                  : "Puedes volver al tablero o intentar cargar la partida nuevamente."}
              </p>
              <div className="record-actions">
                <button
                  type="button"
                  className="button button-green"
                  onClick={() => setLoadAttempt((current) => current + 1)}
                >
                  Reintentar
                </button>
                <Link className="button button-ghost" to="/jugar">
                  Volver a jugar
                </Link>
              </div>
            </section>
          ) : (
            <p aria-live="polite">Cargando partida…</p>
          )}
        </div>
      </div>
    );
  const moves = [...game.moves].sort((a, b) => a.ply - b.ply);
  const initialFenFields = game.initialFen.trim().split(/\s+/);
  const initialMoveNumber = Math.max(1, Number(initialFenFields[5]) || 1);
  const firstMoveIsBlack = initialFenFields[1] === "b";
  const displayPly = (movePly: number) =>
    (initialMoveNumber - 1) * 2 + (firstMoveIsBlack ? 1 : 0) + movePly;
  const displayMoveNumber = (movePly: number) => Math.ceil(displayPly(movePly) / 2);
  const isWhiteDisplayMove = (movePly: number) => displayPly(movePly) % 2 === 1;
  const movePairs = moves.reduce<
    {
      number: number;
      white?: Game["moves"][number];
      black?: Game["moves"][number];
    }[]
  >((pairs, move) => {
    const number = displayMoveNumber(move.ply);
    let pair = pairs[pairs.length - 1];
    if (!pair || pair.number !== number) {
      pair = { number };
      pairs.push(pair);
    }
    if (isWhiteDisplayMove(move.ply)) pair.white = move;
    else pair.black = move;
    return pairs;
  }, []);
  const whiteClockMs = displayClockMs(game, "white", clockNowMs);
  const blackClockMs = displayClockMs(game, "black", clockNowMs);
  const fen =
    ply === 0 ? game.initialFen : (moves[ply - 1]?.fenAfter ?? game.currentFen);
  const priorFen =
    ply <= 1 ? game.initialFen : (moves[ply - 2]?.fenAfter ?? game.initialFen);
  const projectedLastMove = ply > 0 ? inferMoveBetweenPositions(priorFen, fen) : null;
  const atLivePosition = ply === moves.length;
  const participantSide = participantColor(game, user?.userId);
  const myColor = participantSide === "w" ? "white" : participantSide === "b" ? "black" : null;
  const opponentAppearance =
    myColor === "white"
      ? game.blackBoardAppearance
      : myColor === "black"
        ? game.whiteBoardAppearance
        : null;
  const opponentBoardPreferences = showOpponentConfiguration && opponentAppearance
    ? {
        ...viewerBoardPreferences,
        boardThemeId: opponentAppearance.boardThemeId ?? null,
        boardBorderThemeId: opponentAppearance.boardBorderThemeId ?? null,
        pieceCollectionId: opponentAppearance.pieceCollectionId ?? null,
        pieceVariantId: opponentAppearance.pieceVariantId ?? null,
        pieceSize: opponentAppearance.pieceSize,
      }
    : undefined;
  const opponentColor: Color | null = myColor === "white" ? "b" : myColor === "black" ? "w" : null;
  const whiteName =
    game.whitePlayer?.displayName ??
    `Jugador ${game.whitePlayerId.slice(0, 8)}`;
  const blackName =
    game.blackPlayer?.displayName ??
    `Jugador ${game.blackPlayerId.slice(0, 8)}`;
  const activePlayerName = game.expectedPly % 2 === 0 ? whiteName : blackName;
  const selectedMove = ply > 0 ? moves[ply - 1] : undefined;
  const selectedMoveIsWhite = selectedMove?.playerId === game.whitePlayerId;
  const selectedMovePlayer = selectedMove
    ? selectedMoveIsWhite
      ? whiteName
      : blackName
    : null;
  const selectedMoveColor = selectedMoveIsWhite ? "Blancas" : "Negras";
  const notationIsHidden = hidesMoveNotation(game.variant);
  const selectedMoveTime = selectedMove?.createdAtUtc
    ? new Intl.DateTimeFormat("es-PE", {
        dateStyle: "medium",
        timeStyle: "short",
      }).format(new Date(selectedMove.createdAtUtc))
    : null;
  const startedAt = game.startedAtUtc ?? game.createdAtUtc;
  const lifecycleDate = (value?: string) =>
    value && !Number.isNaN(Date.parse(value))
      ? new Intl.DateTimeFormat("es-PE", {
          dateStyle: "medium",
          timeStyle: "short",
        }).format(new Date(value))
      : null;
  const startedLabel = lifecycleDate(startedAt);
  const finishedLabel = lifecycleDate(game.finishedAtUtc);
  const lastMoveLabel = lifecycleDate(game.lastMoveAtUtc);
  const terminationLabel: Record<string, string> = {
    Checkmate: "Jaque mate",
    Draw: "Tablas por reglas",
    Stalemate: "Tablas por ahogado",
    InsufficientMaterial: "Tablas por material insuficiente",
    FiftyMoveRule: "Tablas por regla de 50 movimientos",
    ThreefoldRepetition: "Tablas por triple repetición",
    ThreeCheck: "Victoria por tres jaques",
    DrawAgreement: "Tablas acordadas",
    KingOfTheHill: "Rey de la Colina",
    Timeout: "Tiempo agotado",
    Resignation: "Abandono",
    Cancelled: "Partida anulada",
    AdministrativeResolution: "Resolución arbitral",
    AdministrativeForfeit: "Derrota por sanción",
    AdministrativeCancellation: "Anulación arbitral",
    RuleBased: "Resultado por reglas",
  };
  const terminationReason = game.terminationReason
    ? (terminationLabel[game.terminationReason] ?? "Cierre registrado")
    : null;
  const resultSummary =
    game.status === "Cancelled"
      ? "Partida anulada"
      : game.status === "Finished"
        ? game.result === "1/2-1/2"
          ? "Tablas"
          : game.result === "1-0"
            ? `Ganan blancas · ${whiteName}`
            : game.result === "0-1"
              ? `Ganan negras · ${blackName}`
              : "Partida finalizada"
        : null;
  const canMove =
    !identityIssue &&
    realtimeStatus !== "revoked" &&
    game.status === "Active" &&
    !game.isClockPaused &&
    atLivePosition &&
    ((game.expectedPly % 2 === 0 && myColor === "white") ||
      (game.expectedPly % 2 === 1 && myColor === "black"));
  // TAB-PMV-01 only authorizes the future premove gesture. TAB-PMV-02 owns
  // its queue and must not bypass this predicate or the server move endpoint.
  const premoveAllowed = canQueuePremove(game, {
    userId: user?.userId,
    atLivePosition,
    realtimeRevoked: realtimeStatus === "revoked",
  });
  const canOfferDraw =
    game.status === "Active" &&
    Boolean(myColor) &&
    !game.drawOfferByPlayerId &&
    game.expectedPly >= 4;
  const canCancel =
    game.status === "Active" &&
    Boolean(myColor) &&
    game.expectedPly === 0 &&
    !game.tournamentId;
  const canResign =
    game.status === "Active" && Boolean(myColor) && game.expectedPly > 0;
  const canRequestRematch = game.status === "Finished" && !game.tournamentId;
  const boardTitle = game.isClockPaused
    ? "Reloj pausado"
    : canMove
      ? `Tu turno · ${activePlayerName}`
      : game.status === "Active" && atLivePosition
        ? premoveAllowed
          ? `Turno de ${activePlayerName} · premovimiento disponible`
          : `Turno de ${activePlayerName}`
        : "Replay de partida";
  const isLiveGame = game.status === "Active";
  const tournamentUrl = game.tournamentId ? `/torneos/${game.tournamentId}` : null;
  const analysisUrl = buildAnalysisUrl({
    fen: game.initialFen,
    pgn: game.pgn,
    source: game.tournamentId ? "tournament" : "replay",
    returnTo: `/jugar/partidas/${game.id}`,
    ply,
    orientation: boardOrientation,
    title: `${whiteName} vs. ${blackName}`,
  });
  const closeResultForReview = () => {
    setDismissedResultGameId(game.id);
  };
  const openInlineAnalysis = () => {
    closeResultForReview();
    setSidePanelTab("analysis");
  };
  const liveReadiness = !isLiveGame
    ? "Replay disponible"
    : identityIssue
      ? "Partida en vivo pausada · Estado desincronizado"
    : !myColor
      ? "Partida en vivo sin participación"
      : realtimeStatus === "revoked"
        ? "Acceso en tiempo real revocado"
        : realtimeStatus !== "connected"
          ? "Reconectando la partida en vivo"
          : canMove
            ? "Partida en vivo lista · Puedes mover"
            : `Partida en vivo lista · Turno de ${activePlayerName}`;
  const moveIntegrityLabel = identityIssue
    ? `Integridad pendiente · ${identityIssue}`
    : `Posición sincronizada · ply ${game.expectedPly} · ${game.moves.length} jugada${game.moves.length === 1 ? "" : "s"}`;
  const move = submitAuthoritativeMove;
  const sendChatMessage = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const text = chatText.trim();
    if (!text || !game || game.status !== "Active") return;
    if (text.length > 500) { feedback.error("Mensaje demasiado largo", "El chat de partida admite hasta 500 caracteres."); return; }
    const connection = gameConnection.current;
    if (!connection || connection.state !== "Connected") { feedback.error("Chat sin conexión", "Espera la reconexión de la partida antes de enviar el mensaje."); return; }
    setChatSending(true);
    try {
      await connection.invoke("SendChatMessage", game.id, text);
      chatFocusAfterSendRef.current = true;
      setChatText("");
    } catch {
      feedback.error("No se pudo enviar el mensaje", "Sólo los jugadores de una partida activa pueden usar el chat.");
    } finally { setChatSending(false); }
  };
  const requestRematch = async () => {
    if (rematchAction) return;
    const requestVersion = ++rematchRequestVersion.current;
    const sourceGameId = game.id;
    setRematchAction("request");
    try {
      const { data } = await apiClient.post<RematchRequest>(
        `/games/${sourceGameId}/rematch`,
      );
      if (
        activeGameId.current !== sourceGameId ||
        requestVersion !== rematchRequestVersion.current
      )
        return;
      setRematchRequest(data);
      feedback.success(
        "Revancha solicitada",
        "Tu rival debe aceptar para crear la nueva partida con colores invertidos.",
      );
    } catch {
      if (
        activeGameId.current === sourceGameId &&
        requestVersion === rematchRequestVersion.current
      )
        feedback.error(
          "No se pudo solicitar la revancha",
          "La partida debe haber terminado, ambos jugadores deben estar activos y no puede existir otra solicitud pendiente.",
        );
    } finally {
      if (activeGameId.current === sourceGameId) setRematchAction(null);
    }
  };
  const acceptRematch = async () => {
    if (!rematchRequest || rematchAction) return;
    const requestVersion = ++rematchRequestVersion.current;
    const sourceGameId = game.id;
    setRematchAction("accept");
    try {
      const { data } = await apiClient.post<RematchRequest>(
        `/game-challenges/${rematchRequest.id}/accept`,
      );
      if (
        activeGameId.current !== sourceGameId ||
        requestVersion !== rematchRequestVersion.current
      )
        return;
      setRematchRequest(data);
      if (data.gameId)
        navigate(`/jugar/partidas/${data.gameId}`, { replace: true });
    } catch {
      if (
        activeGameId.current === sourceGameId &&
        requestVersion === rematchRequestVersion.current
      )
        feedback.error(
          "No se pudo aceptar la revancha",
          "La solicitud pudo vencer, cambiar o ya haber sido atendida.",
        );
    } finally {
      if (activeGameId.current === sourceGameId) setRematchAction(null);
    }
  };
  const declineRematch = async () => {
    if (!rematchRequest || rematchAction) return;
    const requestVersion = ++rematchRequestVersion.current;
    const sourceGameId = game.id;
    setRematchAction("decline");
    try {
      await apiClient.post(`/game-challenges/${rematchRequest.id}/decline`);
      if (
        activeGameId.current !== sourceGameId ||
        requestVersion !== rematchRequestVersion.current
      )
        return;
      setRematchRequest(null);
      feedback.info("Revancha rechazada", "No se creó una nueva partida.");
    } catch {
      if (
        activeGameId.current === sourceGameId &&
        requestVersion === rematchRequestVersion.current
      )
        feedback.error(
          "No se pudo rechazar la revancha",
          "La solicitud pudo vencer o ya haber sido atendida.",
        );
    } finally {
      if (activeGameId.current === sourceGameId) setRematchAction(null);
    }
  };
  const cancelBeforeFirstMove = async () => {
    if (closingAction) return;
    const sourceGameId = game.id;
    setClosingAction("cancel");
    try {
      const { data } = await apiClient.post<Game>(
        `/games/${sourceGameId}/cancel`,
      );
      if (activeGameId.current !== sourceGameId) return;
      setGame(data);
      setPly(data.moves.length);
      if (data.status === "Cancelled")
        feedback.success(
          "Partida anulada",
          "La partida no tuvo movimientos ni resultado competitivo.",
        );
      else
        feedback.info(
          "La partida ya había vencido",
          "El reloj se agotó antes de poder anularla; se conserva el resultado autoritativo.",
        );
    } catch {
      if (activeGameId.current === sourceGameId)
        feedback.error(
          "No se pudo anular la partida",
          "Solo una partida no iniciada, fuera de torneo y de la que eres participante puede anularse.",
        );
    } finally {
      if (activeGameId.current === sourceGameId) setClosingAction(null);
    }
  };
  const resign = async () => {
    if (closingAction) return;
    const sourceGameId = game.id;
    setClosingAction("resign");
    try {
      const { data } = await apiClient.post<Game>(
        `/games/${sourceGameId}/resign`,
      );
      if (activeGameId.current !== sourceGameId) return;
      setGame(data);
      setPly(data.moves.length);
      feedback.success(
        "Partida abandonada",
        "El resultado quedó registrado y puedes solicitar una revancha.",
      );
    } catch {
      if (activeGameId.current === sourceGameId)
        feedback.error(
          "No se pudo abandonar la partida",
          "La partida debe seguir activa y debes ser participante.",
        );
    } finally {
      if (activeGameId.current === sourceGameId) setClosingAction(null);
    }
  };
  const changeDrawOffer = async (action: "offer" | "accept" | "decline" | "withdraw") => {
    if (drawAction) return;
    const sourceGameId = game.id;
    setDrawAction(action);
    const suffix = action === "offer" ? "draw-offer" : `draw-offer/${action}`;
    try {
      const { data } = await apiClient.post<Game>(
        `/games/${sourceGameId}/${suffix}`,
      );
      if (activeGameId.current !== sourceGameId) return;
      setGame(data);
      setPly(data.moves.length);
      if (action === "offer")
        feedback.info(
          "Tablas ofrecidas",
          "Tu rival puede aceptar o rechazar la propuesta desde esta partida.",
        );
      if (action === "accept")
        feedback.success(
          "Tablas acordadas",
          "El resultado 1/2-1/2 quedó registrado de forma autoritativa.",
        );
      if (action === "decline")
        feedback.info(
          "Tablas rechazadas",
          "La partida continúa con el mismo turno y reloj autoritativos.",
        );
      if (action === "withdraw")
        feedback.info(
          "Oferta de tablas retirada",
          "La partida continúa con el mismo turno y reloj autoritativos.",
        );
    } catch {
      if (activeGameId.current === sourceGameId)
        feedback.error(
          "No se pudo actualizar la propuesta de tablas",
          "La oferta pudo haber cambiado, vencido o la partida ya no está activa.",
        );
    } finally {
      if (activeGameId.current === sourceGameId) setDrawAction(null);
    }
  };
  const downloadPgn = () => {
    if (notationIsHidden) return;
    const result = game.result || "*";
    const movesText = game.pgn.trim() || "*";
    const pgnValue = (value: string) =>
      value.replace(/[\\"]/g, "\\$&").replace(/[\r\n]+/g, " ");
    const pgnDate =
      startedAt && !Number.isNaN(Date.parse(startedAt))
        ? new Date(startedAt).toISOString().slice(0, 10).replaceAll("-", ".")
        : "????.??.??";
    const pgnTermination: Record<string, string> = {
      Checkmate: "normal",
      Draw: "normal",
      DrawAgreement: "normal",
      KingOfTheHill: "normal",
      RuleBased: "normal",
      Timeout: "time forfeit",
      Resignation: "normal",
      Cancelled: "unterminated",
      AdministrativeResolution: "adjudication",
      AdministrativeForfeit: "rules infraction",
      AdministrativeCancellation: "abandoned",
    };
    const termination = game.terminationReason
      ? (pgnTermination[game.terminationReason] ?? "unterminated")
      : "unterminated";
    const content = `[Event "ChessFace"]\n[Site "ChessFace local"]\n[Date "${pgnDate}"]\n[White "${pgnValue(whiteName)}"]\n[Black "${pgnValue(blackName)}"]\n[Variant "${pgnValue(game.variant)}"]\n[TimeControl "${pgnValue(game.timeControl)}"]\n[Termination "${pgnValue(termination)}"]\n[Result "${pgnValue(result)}"]\n\n${movesText.endsWith(result) || movesText === "*" ? movesText : `${movesText} ${result}`}\n`;
    const url = URL.createObjectURL(
      new Blob([content], { type: "application/x-chess-pgn;charset=utf-8" }),
    );
    const anchor = document.createElement("a");
    anchor.href = url;
    anchor.download = `chessface-partida-${game.id.slice(0, 8)}.pgn`;
    anchor.click();
    URL.revokeObjectURL(url);
  };
  const saveForAnalysis = async () => {
    if (notationIsHidden || savingAnalysis) return;
    setSavingAnalysis(true);
    try {
      const { data: study } = await apiClient.post<{ id: string }>("/studies", {
        title: `Partida ${game.id.slice(0, 8)}`,
        description: `Análisis privado de partida ${game.variant} ${game.timeControl}.`,
        visibility: "Private",
        status: "Active",
      });
      await apiClient.post(`/studies/${study.id}/chapters`, {
        name: "Partida completa",
        fen: game.initialFen,
        pgn: game.pgn.trim() || "*",
        orientation: "white",
        sortOrder: 0,
      });
      feedback.success(
        "Partida guardada para análisis",
        "Se creó un estudio privado con su posición inicial y PGN. Puedes abrirlo desde Estudios.",
      );
    } catch {
      feedback.error(
        "No se pudo guardar para análisis",
        "No se modificó la partida. Verifica tu sesión e inténtalo nuevamente.",
      );
    } finally {
      setSavingAnalysis(false);
    }
  };
  return (
    <div className={`practice-page legacy-gameviewer-shell${isLiveGame ? " live-game-shell" : ""}`}>
      <div
        className="page-container legacy-gameviewer-page"
        data-template={isLiveGame ? "Chess:ChessBattle" : "Chess:Views.GameViewer"}
        data-game-mode={isLiveGame ? "live" : "replay"}
        data-game-origin={game.tournamentId ? "tournament" : "standard"}
      >
        <header className="legacy-gameviewer-header">
          <h1>{isLiveGame ? "Partida en vivo" : "Ver partida"}</h1>
          <div className="legacy-gameviewer-header-actions">
            {!isLiveGame && (
              <button
                type="button"
                className="button button-ghost"
                onClick={openInlineAnalysis}
              >
                Analizar
              </button>
            )}
            <Link className="button button-ghost" to={tournamentUrl ?? "/jugar"}>
              {tournamentUrl ? "Volver al torneo" : "Volver"}
            </Link>
          </div>
        </header>
        {!isLiveGame && <div className="workspace-heading compact-heading legacy-gameviewer-summary">
          <span className="eyebrow">{isLiveGame ? "Partida PvP en vivo" : "Partida guardada"}</span>
          <h1>
            {game.status === "Active"
              ? "Partida en curso"
              : "Replay de partida"}
          </h1>
          <p>
            {game.variant} · {game.timeControl} · {game.status}
            {game.result ? ` · ${game.result}` : ""}
            {game.isClockPaused
              ? " · Reloj pausado por arbitraje"
              : canMove
                ? " · Tu turno"
                : game.status === "Active"
                  ? ` · Turno de ${activePlayerName}`
                  : ""}
          </p>
          <p className="live-game-readiness" role="status" data-testid="live-game-readiness">
            {liveReadiness}
          </p>
          <p className={`game-move-integrity${identityIssue ? " has-problem" : ""}`} role="status" data-testid="game-move-integrity">
            {moveIntegrityLabel}
          </p>
          <p className={`game-player-identity${myColor ? " is-participant" : " is-observer"}`} role="status" data-testid="game-player-identity">
            {myColor === "white"
              ? `Juegas con blancas · ${whiteName}`
              : myColor === "black"
                ? `Juegas con negras · ${blackName}`
                : "Vista sin participación: no tienes un color asignado en esta partida."}
          </p>
          <p className="game-lifecycle">
            Origen: {game.origin ?? "Direct"} ·{" "}
            {game.isRated === false ? "No calificada" : "Calificada"}
            {game.tournamentName ? <> · Torneo: {game.tournamentName}</> : null}
            {lastMoveLabel ? (
              <>
                {" "}
                · Última jugada:{" "}
                <time dateTime={game.lastMoveAtUtc}>{lastMoveLabel}</time>
              </>
            ) : null}
          </p>
          {!isLiveGame && <div
            className="game-participants"
            aria-label="Participantes de la partida"
          >
            <span className="game-participant">
              {game.whitePlayer?.avatarUrl && (
                <img src={game.whitePlayer.avatarUrl} alt="" />
              )}
              <strong>Blancas</strong> {whiteName}
            </span>
            <span aria-hidden="true">vs.</span>
            <span className="game-participant">
              {game.blackPlayer?.avatarUrl && (
                <img src={game.blackPlayer.avatarUrl} alt="" />
              )}
              <strong>Negras</strong> {blackName}
            </span>
          </div>}
          {showOpponentConfiguration && opponentAppearance && (
            <p className="game-lifecycle">
              Configuración visual del rival: piezas{" "}
              {Math.round(opponentAppearance.pieceSize * 100)}% · coordenadas{" "}
              {opponentAppearance.boardCoordinates === "None"
                ? "ocultas"
                : opponentAppearance.boardCoordinates === "Inner"
                  ? "internas"
                  : opponentAppearance.boardCoordinates === "Full"
                    ? "completas"
                    : "externas"}
              .
            </p>
          )}
          {startedLabel && (
            <p className="game-lifecycle">
              Iniciada: <time dateTime={startedAt}>{startedLabel}</time>
              {finishedLabel ? (
                <>
                  {" "}
                  · Finalizada:{" "}
                  <time dateTime={game.finishedAtUtc}>{finishedLabel}</time>
                </>
              ) : null}
              {terminationReason ? <> · Final: {terminationReason}</> : null}
            </p>
          )}
          {resultSummary && (
            <section className="lobby-panel game-result-summary" aria-labelledby="game-result-title">
              <h2 id="game-result-title">Resultado de la partida</h2>
              <p><strong>{resultSummary}</strong>{terminationReason ? ` · ${terminationReason}` : ""}</p>
              <p>
                {game.status === "Cancelled"
                  ? "No hubo movimientos competitivos ni modificación de Elo."
                  : game.isRated
                    ? "El resultado y el Elo se liquidaron de forma autoritativa."
                    : "Esta partida no modifica el Elo."}
              </p>
            </section>
          )}
        </div>}
        {isLiveGame && (
          <div className="sr-only" role="status" aria-live="polite" data-testid="live-game-accessibility-status">
            <p data-testid="live-game-readiness">{liveReadiness}</p>
            <p data-testid="game-move-integrity">{moveIntegrityLabel}</p>
            <p data-testid="game-player-identity">
              {myColor === "white"
                ? `Juegas con blancas · ${whiteName}`
                : myColor === "black"
                  ? `Juegas con negras · ${blackName}`
                  : "Vista sin participación: no tienes un color asignado en esta partida."}
            </p>
          </div>
        )}
        {isLiveGame && realtimeStatus !== "connected" && (
          <div className="game-realtime-status live-game-identity-warning" role="status">
            <p>
              {realtimeStatus === "reconnecting"
                ? "Reconectando actualizaciones de partida…"
                : realtimeStatus === "revoked"
                  ? "El acceso en tiempo real fue revocado."
                  : "Actualizaciones en tiempo real no disponibles."}
            </p>
            {realtimeStatus === "closed" && (
              <button
                type="button"
                className="button button-small button-ghost"
                onClick={() => setRealtimeAttempt((current) => current + 1)}
              >
                Reintentar conexión
              </button>
            )}
          </div>
        )}
        {identityIssue && <div className="game-identity-warning live-game-identity-warning" role="alert" data-testid="game-identity-warning">
          <div><strong>Estado de partida desincronizado</strong><p>{identityIssue} El tablero permanece bloqueado hasta recuperar una instantánea válida.</p></div>
          <button type="button" className="button button-small button-ghost" onClick={() => setLoadAttempt((current) => current + 1)}>Recuperar estado</button>
        </div>}
        <div className="legacy-gameviewer-content">
          <section className="legacy-gameviewer-board-section">
            <ClassroomChessBoard
              mode="game"
              fen={fen}
              revision={ply}
              variant={game.variant}
              readOnly={!canMove}
              title={boardTitle}
              whitePlayerName={whiteName}
              whitePlayerDetail={`${myColor === "white" ? "Tú · " : ""}Blancas`}
              whitePlayerClock={playerClockLabel(whiteClockMs)}
              whitePlayerAvatarUrl={game.whitePlayer?.avatarUrl}
              blackPlayerName={blackName}
              blackPlayerDetail={`${myColor === "black" ? "Tú · " : ""}Negras`}
              blackPlayerClock={playerClockLabel(blackClockMs)}
              blackPlayerAvatarUrl={game.blackPlayer?.avatarUrl}
              activePlayerColor={game.status === "Active" && !game.isClockPaused ? (game.expectedPly % 2 === 0 ? "w" : "b") : null}
              playerClockStatus={game.status === "Active" ? game.isClockPaused ? "paused" : "running" : "stopped"}
              lastMove={projectedLastMove}
              playerColor={myColor === "white" ? "w" : myColor === "black" ? "b" : null}
              opponentPreferences={opponentBoardPreferences}
              opponentColor={opponentColor}
              displayOrientation={boardOrientation}
              premoveEnabled={premoveAllowed}
              premove={premove}
              premoveOrigin={premove?.from}
              onPremoveIntent={(from, to, promotion) => setPremove((current) => replacePremoveIntent(current, { from, to, promotion }))}
              onPremoveCancel={(from) => setPremove((current) => current?.from === from ? null : current)}
              onMove={move}
            />
            {premove && <div className="lobby-loading" aria-live="polite">
              <span>Premovimiento preparado: {premove.from} → {premove.to}{premove.promotion ? `=${premove.promotion.toUpperCase()}` : ""}</span>
              <button type="button" className="button button-ghost button-small" onClick={() => setPremove(null)}>Cancelar premovimiento</button>
            </div>}
          </section>
        <aside className="legacy-gameviewer-side-column game-side-tabs" aria-label="Panel de la partida">
        <div className="game-side-tablist" role="tablist" aria-label="Panel de la partida">
          <button type="button" role="tab" aria-selected={sidePanelTab === "moves"} onClick={() => setSidePanelTab("moves")}>Jugadas</button>
          {game.status === "Active" && <button type="button" role="tab" aria-selected={sidePanelTab === "chat"} onClick={() => setSidePanelTab("chat")}>Chat</button>}
          <button type="button" role="tab" aria-selected={sidePanelTab === "info"} onClick={() => setSidePanelTab("info")}>Información</button>
          <button type="button" role="tab" aria-selected={sidePanelTab === "analysis"} onClick={() => setSidePanelTab("analysis")}>Análisis</button>
        </div>
        <div className="game-side-tabpanels">
        {game.status === "Active" && (
          <section className="lobby-panel game-chat-panel game-side-tabpanel" aria-label="Chat de partida" role="tabpanel" hidden={sidePanelTab !== "chat"}>
            <header><h2>Chat de partida</h2><small>Visible sólo durante esta partida. Se elimina al finalizar, como en ChessFace legacy.</small></header>
            <div ref={chatListRef} className="game-chat-messages" aria-live="polite">
              {chatMessages.length === 0 ? <p className="lobby-loading">Aún no hay mensajes.</p> : chatMessages.map((message, index) => (
                <p key={`${message.senderUserId}-${message.sentAtUtc}-${index}`} className={message.senderUserId === user?.userId ? "game-chat-own" : "game-chat-opponent"}><strong>{message.senderName}</strong><span>{message.text}</span></p>
              ))}
            </div>
            <form className="game-chat-form" onSubmit={(event) => void sendChatMessage(event)}>
              <label className="sr-only" htmlFor="game-chat-message">Mensaje</label>
              <div className="game-chat-compose">
              <button type="button" className="game-chat-emoji-button" aria-label={emojiPickerOpen ? "Ocultar emojis" : "Mostrar emojis"} aria-expanded={emojiPickerOpen} onClick={() => setEmojiPickerOpen((current) => !current)}>😊</button>
              {emojiPickerOpen && <div className="game-chat-emoji-picker" role="group" aria-label="Emojis del chat">{gameChatEmojis.map((emoji) => <button key={emoji} type="button" aria-label={`Agregar emoji ${emoji}`} onClick={() => { setChatText((current) => `${current}${emoji}`.slice(0, 500)); setEmojiPickerOpen(false); chatInputRef.current?.focus(); }}>{emoji}</button>)}</div>}
              <input ref={chatInputRef} id="game-chat-message" value={chatText} maxLength={500} disabled={chatSending || realtimeStatus !== "connected"} onChange={(event) => setChatText(event.target.value)} onKeyDown={(event) => {
                // ChessBattle/LMSCourse submit FieldText explicitly on Enter.
                // Do the same instead of relying on browser-specific implicit form submission.
                if (event.key !== "Enter" || event.nativeEvent.isComposing) return;
                event.preventDefault();
                event.currentTarget.form?.requestSubmit();
              }} placeholder="Escribe un mensaje" autoComplete="off" />
              </div>
              <button className="button button-green button-small" type="submit" disabled={!chatText.trim() || chatSending || realtimeStatus !== "connected"}>{chatSending ? "Enviando…" : "Enviar"}</button>
            </form>
          </section>
        )}
        <section className="lobby-panel replay-panel legacy-gameviewer-moves-section game-side-tabpanel" role="tabpanel" hidden={sidePanelTab !== "moves"}>
          <h2 className="legacy-gameviewer-panel-title">Jugadas</h2>
          <div className="legacy-gameviewer-move-history">
          <div className="legacy-gameviewer-primary-actions" aria-label="Acciones de la partida">
            {(canCancel || canResign) && !pendingGameAction && (
              <button type="button" className="button button-ghost" disabled={closingAction !== null} onClick={() => setPendingGameAction(canCancel ? "cancel" : "resign")}>
                {canCancel ? "Anular" : "Abandonar"}
              </button>
            )}
            {canOfferDraw && (
              <button
                type="button"
                className="button button-ghost"
                disabled={drawAction !== null}
                onClick={() => void changeDrawOffer("offer")}
              >
                {drawAction === "offer" ? "Ofreciendo…" : "Tablas"}
              </button>
            )}
            <button
              type="button"
              className="button button-ghost legacy-gameviewer-config-button"
              aria-label="Configurar tablero"
              title="Configurar tablero"
              onClick={() => setBoardSettingsOpen(true)}
            >
              <FontAwesomeIcon icon={faGear} />
            </button>
          </div>
          <div className="replay-controls">
            <button
              type="button"
              className="button button-ghost"
              aria-label="Inicio"
              title="Inicio"
              disabled={ply === 0}
              onClick={() => setPly(0)}
            >
              <FontAwesomeIcon icon={faBackwardStep} />
            </button>
            <button
              type="button"
              className="button button-ghost"
              aria-label="Anterior"
              title="Anterior"
              disabled={ply === 0}
              onClick={() => setPly((value) => value - 1)}
            >
              <FontAwesomeIcon icon={faChevronLeft} />
            </button>
            <span>
              Jugada {ply}/{moves.length}
            </span>
            <button
              type="button"
              className="button button-ghost"
              aria-label="Siguiente"
              title="Siguiente"
              disabled={ply === moves.length}
              onClick={() => setPly((value) => value + 1)}
            >
              <FontAwesomeIcon icon={faChevronRight} />
            </button>
            <button
              type="button"
              className="button button-ghost"
              aria-label="Final"
              title="Final"
              disabled={ply === moves.length}
              onClick={() => setPly(moves.length)}
            >
              <FontAwesomeIcon icon={faForwardStep} />
            </button>
          </div>
          {!atLivePosition && (
            <div className="replay-review-notice" role="status">
              <span>
                Revisando jugada {ply} de {moves.length}. Esta vista sólo cambia tu tablero.
              </span>
              <button
                type="button"
                className="button button-green button-small"
                onClick={() => setPly(moves.length)}
              >
                Volver a posición en vivo
              </button>
            </div>
          )}
          <div
            ref={moveListRef}
            className="replay-moves"
            aria-label="Historial de jugadas"
          >
            {moves.length === 0 ? (
              <p>La partida aún no tiene movimientos.</p>
            ) : (
              movePairs.map((pair) => (
                <div className="replay-move-pair" key={pair.number}>
                  <span>{pair.white ? `${pair.number}.` : `${pair.number}...`}</span>
                  {pair.white && (
                    <button
                      ref={pair.white.ply === ply ? selectedMoveRef : undefined}
                      type="button"
                      className={pair.white.ply === ply ? "active" : ""}
                      aria-label={
                        notationIsHidden
                          ? `${pair.number}. Jugada de blancas oculta`
                          : `${pair.number}. ${pair.white.san}`
                      }
                      aria-current={pair.white.ply === ply ? "step" : undefined}
                      onClick={() => setPly(pair.white!.ply)}
                    >
                      {notationIsHidden ? "•••" : pair.white.san}
                    </button>
                  )}
                  {pair.black && (
                    <button
                      ref={pair.black.ply === ply ? selectedMoveRef : undefined}
                      type="button"
                      className={pair.black.ply === ply ? "active" : ""}
                      aria-label={
                        notationIsHidden
                          ? `${pair.number}. Jugada de negras oculta`
                          : `${pair.number}... ${pair.black.san}`
                      }
                      aria-current={pair.black.ply === ply ? "step" : undefined}
                      onClick={() => setPly(pair.black!.ply)}
                    >
                      {notationIsHidden ? "•••" : pair.black.san}
                    </button>
                  )}
                </div>
              ))
            )}
          </div>
          {selectedMove && (
            <p className="replay-position-caption" aria-live="polite">
              <strong>
                {notationIsHidden
                  ? `Posición seleccionada ${selectedMove.ply}`
                  : `Posición tras ${selectedMove.ply}. ${selectedMove.san}`}
              </strong>{" "}
              · {selectedMoveColor}: {selectedMovePlayer}
              {selectedMoveTime ? (
                <>
                  {" "}
                  ·{" "}
                  <time dateTime={selectedMove.createdAtUtc}>
                    {selectedMoveTime}
                  </time>
                </>
              ) : null}
            </p>
          )}
          </div>
          <div className="legacy-gameviewer-action-stack">
          {game.status === "Active" && game.drawOfferByPlayerId === user?.userId && (
            <section className="legacy-game-action-inline legacy-draw-inline legacy-draw-inline-request" role="status" aria-label="Solicitud de tablas enviada">
              <h3>Tablas</h3>
              <p>Esperando que tu rival responda la propuesta de tablas.</p>
              <div>
                <button type="button" className="button button-ghost" disabled={drawAction !== null} onClick={() => void changeDrawOffer("withdraw")}>
                  {drawAction === "withdraw" ? "Cancelando…" : "Cancelar solicitud"}
                </button>
              </div>
            </section>
          )}
          {game.status === "Active" && game.drawOfferByPlayerId && game.drawOfferByPlayerId !== user?.userId && (
            <section className="legacy-game-action-inline legacy-draw-inline legacy-draw-inline-offer" role="status" aria-label="Oferta de tablas recibida">
              <h3>Tu rival propuso tablas</h3>
              <p>Elige si deseas aceptar el empate o continuar la partida.</p>
              <div>
                <button type="button" className="button button-green" disabled={drawAction !== null} onClick={() => void changeDrawOffer("accept")}>
                  {drawAction === "accept" ? "Aceptando…" : "Aceptar tablas"}
                </button>
                <button type="button" className="button button-ghost" disabled={drawAction !== null} onClick={() => void changeDrawOffer("decline")}>
                  {drawAction === "decline" ? "Rechazando…" : "Rechazar tablas"}
                </button>
              </div>
            </section>
          )}
          {game.status === "Active" && myColor && game.expectedPly < 4 && !game.drawOfferByPlayerId && (
            <p className="game-action-hint">Las tablas se habilitan después de dos jugadas de cada jugador.</p>
          )}
          {pendingGameAction && (
            <section className="legacy-game-action-inline legacy-game-action-danger" role="alert" aria-label={pendingGameAction === "cancel" ? "Confirmar anulación" : "Confirmar abandono"}>
              <h3>{pendingGameAction === "cancel" ? "¿Anular esta partida?" : "¿Abandonar esta partida?"}</h3>
              <p>{pendingGameAction === "cancel" ? "No se registrará un resultado competitivo. Esta acción sólo está disponible antes de la primera jugada y fuera de torneos." : "La partida terminará con abandono y el resultado quedará registrado."}</p>
              <div>
                <button type="button" className="button button-ghost" disabled={closingAction !== null} onClick={() => setPendingGameAction(null)}>Cancelar</button>
                <button type="button" className="button button-green" disabled={closingAction !== null} onClick={() => void (pendingGameAction === "cancel" ? cancelBeforeFirstMove() : resign())}>
                  {closingAction === pendingGameAction ? (pendingGameAction === "cancel" ? "Anulando…" : "Abandonando…") : pendingGameAction === "cancel" ? "Anular partida" : "Abandonar partida"}
                </button>
              </div>
            </section>
          )}
          </div>
        </section>
        <section className="game-side-tabpanel game-information-tab" role="tabpanel" hidden={sidePanelTab !== "info"} aria-label="Información de la partida">
          <header><h2>Información</h2><small>Datos y notación de la partida actual.</small></header>
          <dl className="game-tab-details">
            <div><dt>Variante</dt><dd>{game.variant}</dd></div>
            <div><dt>Modalidad</dt><dd>{game.timeControl}</dd></div>
            <div><dt>Jugadas</dt><dd>{moves.length}</dd></div>
            <div><dt>Estado</dt><dd>{game.status === "Finished" ? "Finalizada" : game.status === "Cancelled" ? "Anulada" : "En curso"}</dd></div>
            <div><dt>Blancas</dt><dd>Jugador: {whiteName}</dd></div>
            <div><dt>Negras</dt><dd>Jugador: {blackName}</dd></div>
          </dl>
          <details className="position-details" open>
            <summary>PGN registrado</summary>
            <textarea readOnly value={notationIsHidden ? "La notación se oculta para esta modalidad." : game.pgn || "Sin movimientos"} />
          </details>
          <div className="game-tab-actions">
            <button type="button" className="button button-ghost" onClick={() => setBoardSettingsOpen(true)}><FontAwesomeIcon icon={faGear} /> Configurar tablero</button>
            <button type="button" className="button button-ghost" onClick={downloadPgn} disabled={notationIsHidden}>Descargar PGN</button>
          </div>
        </section>
        <section className="game-side-tabpanel game-analysis-tab" role="tabpanel" hidden={sidePanelTab !== "analysis"} aria-label="Análisis de la partida">
          {sidePanelTab === "analysis" && <ReplayAnalysisWorkspace
            fen={fen}
            moveCount={moves.length}
            selectedPly={ply}
            tree={replayAnalysisTree}
            summary={notationIsHidden ? "Esta modalidad protege su notación y no permite analizarla." : `Posición ${ply}/${moves.length}. Navega por las jugadas para analizar otro momento de la partida.`}
            unavailableMessage={notationIsHidden ? "Esta modalidad protege su notación y no permite analizarla." : undefined}
            onSelectPly={setPly}
            actions={<>
            <button type="button" className="button button-green" disabled={savingAnalysis || notationIsHidden} onClick={() => void saveForAnalysis()}>
              {savingAnalysis ? "Guardando…" : "Guardar para análisis"}
            </button>
            {!notationIsHidden && <Link className="button button-ghost" to={analysisUrl}>Abrir análisis completo de la partida</Link>}
            </>}
          />}
        </section>
        </div>
        </aside>
        </div>
        {resultSummary && dismissedResultGameId !== game.id && (
          <div className="legacy-result-backdrop" role="presentation">
            <section className="legacy-result-dialog" role="dialog" aria-modal="true" aria-labelledby="game-result-dialog-title">
              <button type="button" className="legacy-result-close" aria-label="Cerrar resultado y revisar la partida" title="Cerrar y revisar la partida" onClick={closeResultForReview}><FontAwesomeIcon icon={faXmark} /></button>
              <div className="legacy-result-cup" aria-hidden="true">♜</div>
              <h2 id="game-result-dialog-title">{resultSummary}</h2>
              <p>{terminationReason ?? "La partida ha finalizado."}</p>
              <p className="legacy-result-rating">{game.status === "Cancelled" ? "No se modificó Elo." : game.isRated ? "Resultado y Elo actualizados." : "Partida no calificada."}</p>
              {game.whiteRatingChange && game.blackRatingChange && <div className="legacy-result-rating-grid" aria-label="Elo de los jugadores">
                {([
                  { color: "Blancas", name: whiteName, change: game.whiteRatingChange },
                  { color: "Negras", name: blackName, change: game.blackRatingChange },
                ] as const).map(({ color, name, change }) => <article key={color}>
                  <strong>{color} · {name}</strong>
                  <span>Elo anterior {change.previousRating}</span>
                  <b className={change.delta > 0 ? "is-positive" : change.delta < 0 ? "is-negative" : "is-neutral"}>
                    {change.delta > 0
                      ? `Elo ganado +${change.delta}`
                      : change.delta < 0
                        ? `Elo perdido ${change.delta}`
                        : "Elo sin cambio 0"}
                  </b>
                  <span>Elo actual <strong>{change.newRating}</strong></span>
                </article>)}
              </div>}
              {tournamentUrl && <p className="legacy-result-tournament-hint">Regresa al torneo para revisar partidas, observar las que siguen en curso o esperar tu próximo emparejamiento.</p>}
              <div className="legacy-result-actions">
                {canRequestRematch && !rematchRequest && (
                  <button type="button" disabled={rematchAction !== null} onClick={() => void requestRematch()}>
                    {rematchAction === "request" ? "Solicitando…" : "Revancha"}
                  </button>
                )}
                {canRequestRematch && rematchRequest?.status === "Pending" && rematchRequest.challengerUserId === user?.userId && (
                  <p className="legacy-result-action-status">Solicitud de revancha enviada. Esperando a tu rival.</p>
                )}
                {canRequestRematch && rematchRequest?.status === "Pending" && rematchRequest.opponentUserId === user?.userId && (
                  <>
                    <button type="button" disabled={rematchAction !== null} onClick={() => void acceptRematch()}>{rematchAction === "accept" ? "Aceptando…" : "Aceptar revancha"}</button>
                    <button type="button" disabled={rematchAction !== null} onClick={() => void declineRematch()}>{rematchAction === "decline" ? "Rechazando…" : "Rechazar"}</button>
                  </>
                )}
                {canRequestRematch && rematchRequest?.status === "Accepted" && rematchRequest.gameId && (
                  <Link to={`/jugar/partidas/${rematchRequest.gameId}`}>Abrir revancha</Link>
                )}
                {tournamentUrl ? (
                  <>
                    <Link to={tournamentUrl} className="legacy-result-tournament-return">Volver al torneo</Link>
                    <button type="button" aria-label="Analizar en esta partida" onClick={openInlineAnalysis}>Analizar</button>
                    <Link to="/jugar" className="legacy-result-exit">Salir a Jugar</Link>
                  </>
                ) : (
                  <>
                    <button type="button" aria-label="Analizar en esta partida" onClick={openInlineAnalysis}>Analizar</button>
                    <Link to="/jugar">Jugar</Link>
                    <Link to="/jugar" className="legacy-result-return">Volver</Link>
                  </>
                )}
              </div>
            </section>
          </div>
        )}
        <GlobalBoardSettingsDialog
          open={boardSettingsOpen}
          onClose={() => setBoardSettingsOpen(false)}
        />
      </div>
    </div>
  );
}

// Compatibility export for finished-game imports and existing focused tests.
// The player route uses LiveGamePage so the live PvP surface is no longer
// described or loaded as a replay-only page.
export const GameReplayPage = LiveGamePage;
