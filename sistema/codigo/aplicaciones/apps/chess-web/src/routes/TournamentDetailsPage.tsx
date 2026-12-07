import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { Link, useNavigate, useParams, useSearchParams } from "react-router-dom";
import { apiClient } from "../infrastructure/http/apiClient";
import { useFeedback } from "../components/FeedbackDialog";
import { useAppSelector } from "../app/hooks";
import { createAuthenticatedHubConnection } from "../infrastructure/realtime/realtimeClient";
import { acceptRealtimeEvent } from "../features/realtime/realtimeEvent";
import "./TournamentDetailsPage.css";

type Pairing = {
  id: string;
  whiteName: string;
  blackName?: string;
  gameId?: string;
  result?: string;
  whiteScore: number;
  blackScore: number;
  isCompleted: boolean;
};
type Round = { number: number; status: string; pairings: Pairing[] };
type Standing = {
  rank: number;
  userId: string;
  displayName: string;
  score: number;
  buchholz: number;
  wins: number;
  draws: number;
  losses: number;
  rating: number;
};
type Tournament = {
  code: string;
  name: string;
  startsAtUtc: string;
  endsAtUtc: string;
  type: string;
  gameMode: string;
  variant: string;
  initialSeconds: number;
  incrementSeconds: number;
  rounds: number;
  minimumRating: number;
  maximumRating: number;
  minimumPlayers: number;
  maximumPlayers: number;
  registeredPlayers: number;
  status: string;
  visibility?: string;
};
type RegistrationStatus = {
  isRegistered: boolean;
  registeredPlayers: number;
  maximumPlayers: number;
  playerRating: number;
  minimumRating: number;
  maximumRating: number;
  canRegister: boolean;
  reasonCode?: string | null;
  completedGames?: number;
  minimumGames?: number;
  canWithdraw?: boolean;
  reasonDetail?: string | null;
  conflictingTournamentCode?: string | null;
};
type LivePlayer = { userId: string; displayName: string; status: "Playing" | "Lobby" | "Registered" | "Withdrawn"; rank: number; score: number; wins: number; draws: number; losses: number; streak: number; rating: number; activeGameId?: string | null };
type LiveGame = { gameId: string; roundNumber: number; whiteName: string; whiteRating: number; blackName: string; blackRating: number; expectedPly: number; revision: number; spectatorPath: string };
type LiveState = { status: string; generatedAtUtc: string; registeredPlayers: number; activeParticipants: number; playersInLobby: number; activeGames: number; completedGames: number; totalMoves: number; players: LivePlayer[]; games: LiveGame[] };
type ChatMessage = { id: string; tournamentId: string; authorUserId: string; authorName: string; authorAvatarUrl?: string | null; text?: string | null; sentAtUtc: string; isDeleted: boolean; canModerate: boolean };
type ChatPage = { items: ChatMessage[]; nextBeforeMessageId?: string | null };
type ChatChange = { tournamentId: string; messageId: string; change: string };
const tournamentChatEmojis = ["♟️", "♞", "♜", "♛", "♚", "🏆", "👏", "👍", "🎉", "🙂", "😄", "🤔", "😮", "🔥", "💪", "✅", "❌", "❤️", "⏱️", "🎯"];

const registrationReason: Record<string, string> = {
  "tournament.already_registered": "Ya estás inscrito en este torneo.",
  "tournament.registration_closed":
    "La inscripción para este torneo ya está cerrada.",
  "tournament.rating_ineligible": "Tu Elo está fuera del rango permitido.",
  "tournament.minimum_games_not_met":
    "Todavía no completas la cantidad mínima de partidas.",
  "tournament.full": "El torneo ya alcanzó su cupo.",
  "tournament.same_day_conflict":
    "Ya estás inscrito en otro torneo programado para el mismo día.",
};
const statusName = (value: string) =>
  ({
    Scheduled: "Programado",
    Running: "En progreso",
    Finished: "Finalizado",
    Cancelled: "Cancelado",
  })[value] ?? value;
const initials = (name: string) =>
  name
    .trim()
    .split(/\s+/)
    .slice(0, 2)
    .map((word) => word[0])
    .join("")
    .toUpperCase() || "?";

export function TournamentDetailsPage() {
  const { tournamentId } = useParams();
  const feedback = useFeedback();
  const user = useAppSelector((state) => state.auth.user);
  const accessToken = useAppSelector((state) => state.auth.accessToken);
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const invitationCode = searchParams.get("invite");
  const [rounds, setRounds] = useState<Round[]>([]);
  const [standings, setStandings] = useState<Standing[]>([]);
  const [liveState, setLiveState] = useState<LiveState | null>(null);
  const [tournament, setTournament] = useState<Tournament | null>(null);
  const [registration, setRegistration] = useState<RegistrationStatus | null>(
    null,
  );
  const [registrationWorking, setRegistrationWorking] = useState(false);
  const [loadFailed, setLoadFailed] = useState(false);
  const [accessPrefix, setAccessPrefix] = useState("/public/tournaments");
  const [chat, setChat] = useState<ChatMessage[]>([]);
  const [chatCursor, setChatCursor] = useState<string | null>(null);
  const [chatText, setChatText] = useState("");
  const [chatWorking, setChatWorking] = useState(false);
  const [emojiOpen, setEmojiOpen] = useState(false);
  const seenChatEvents = useRef(new Set<string>());
  const openedPlayerGameId = useRef<string | null>(null);
  useEffect(() => {
    if (!tournamentId) return;
    let active = true;
    const load = async () => {
      if (invitationCode && !user) {
        navigate(`/login`, { state: { from: `/torneos/${tournamentId}?invite=${encodeURIComponent(invitationCode)}` } });
        return;
      }
      if (invitationCode && user) {
        await apiClient.post(`/tournaments/${tournamentId}/invitations/redeem`, { code: invitationCode });
      }
      let prefix = "/public/tournaments";
      let detailRequest;
      try {
        detailRequest = await apiClient.get<Tournament>(`${prefix}/${tournamentId}`);
      } catch (error) {
        if (!user) throw error;
        prefix = "/tournaments";
        detailRequest = await apiClient.get<Tournament>(`${prefix}/${tournamentId}`);
      }
      const results = await Promise.allSettled([
        Promise.resolve(detailRequest),
        apiClient.get<Round[]>(`${prefix}/${tournamentId}/rounds`),
        apiClient.get<Standing[]>(`${prefix}/${tournamentId}/standings`),
        apiClient.get<LiveState>(`${prefix}/${tournamentId}/live`),
      ]);
      const [detail, availableRounds, table, live] = results;
      if (!active) return;
      setTournament(detail.status === "fulfilled" ? detail.value.data : null);
      setAccessPrefix(prefix);
      setRounds(
        availableRounds.status === "fulfilled" &&
          Array.isArray(availableRounds.value.data)
          ? availableRounds.value.data
          : [],
      );
      setStandings(
        table.status === "fulfilled" && Array.isArray(table.value.data)
          ? table.value.data
          : [],
      );
      setLiveState(live.status === "fulfilled" ? live.value.data : null);
      if (detail.status === "rejected") {
        setLoadFailed(true);
        feedback.error(
          "No se pudo cargar el torneo",
          user ? "No tienes acceso a este torneo privado o ya no está disponible." : "El torneo no está disponible públicamente.",
        );
      }
    };
    void load().catch(() => {
      if (!active) return;
      setLoadFailed(true);
      feedback.error("Invitación no válida", "El enlace privado venció, fue revocado o ya fue utilizado.");
    });
    return () => {
      active = false;
    };
  }, [feedback, invitationCode, navigate, tournamentId, user]);
  const loadChat = useCallback(async (before?: string | null, append = false) => {
    if (!tournamentId) return;
    const query = before ? `?beforeMessageId=${encodeURIComponent(before)}&limit=50` : "?limit=50";
    const { data } = await apiClient.get<ChatPage>(`${accessPrefix}/${tournamentId}/chat${query}`);
    setChat((current) => append ? [...data.items, ...current.filter((item) => !data.items.some((next) => next.id === item.id))] : data.items);
    setChatCursor(data.nextBeforeMessageId ?? null);
  }, [accessPrefix, tournamentId]);
  useEffect(() => {
    if (!tournament) return;
    void loadChat().catch(() => { setChat([]); setChatCursor(null); });
  }, [loadChat, tournament]);
  useEffect(() => {
    if (!accessToken || !tournamentId || !tournament) return;
    const connection = createAuthenticatedHubConnection(new URL("/hubs/tournament-chat", window.location.origin).toString(), () => accessToken);
    const recover = () => void loadChat().catch(() => undefined);
    connection.on("tournament.chat_changed", (event: unknown) => {
      const change = acceptRealtimeEvent<ChatChange>(event, "tournament.chat_changed", seenChatEvents.current);
      if (change?.tournamentId === tournamentId) recover();
    });
    connection.onreconnected(() => { void connection.invoke("JoinTournamentChat", tournamentId).then(recover).catch(() => undefined); });
    void connection.start().then(() => connection.invoke("JoinTournamentChat", tournamentId)).catch(() => undefined);
    return () => { connection.off("tournament.chat_changed"); void connection.stop(); };
  }, [accessToken, loadChat, tournament, tournamentId]);
  useEffect(() => {
    if (!tournament) return;
    const timer = window.setInterval(() => void loadChat().catch(() => undefined), 15_000);
    return () => window.clearInterval(timer);
  }, [loadChat, tournament]);
  useEffect(() => {
    if (!tournamentId || !tournament) return;
    let active = true;
    const refresh = async () => {
      try {
        const { data } = await apiClient.get<LiveState>(`/public/tournaments/${tournamentId}/live`);
        if (active) setLiveState(data);
      } catch {
        if (!user) return;
        try {
          const { data } = await apiClient.get<LiveState>(`/tournaments/${tournamentId}/live`);
          if (active) setLiveState(data);
        } catch { /* retain the last complete snapshot during recovery */ }
      }
    };
    const timer = window.setInterval(() => void refresh(), 5_000);
    return () => { active = false; window.clearInterval(timer); };
  }, [tournament, tournamentId, user]);
  useEffect(() => {
    if (!tournamentId || !user) {
      setRegistration(null);
      return;
    }
    let active = true;
    apiClient
      .get<RegistrationStatus>(`/tournaments/${tournamentId}/registrations/me`)
      .then(({ data }) => {
        if (active) setRegistration(data);
      })
      .catch(() => {
        if (active) setRegistration(null);
      });
    return () => {
      active = false;
    };
  }, [tournamentId, user]);
  useEffect(() => {
    if (
      !tournamentId ||
      !user?.userId ||
      !registration?.isRegistered ||
      liveState?.status !== "Running" ||
      tournament?.type.toLocaleLowerCase() !== "swiss"
    ) return;

    let active = true;
    const heartbeat = async () => {
      try {
        const { data } = await apiClient.post<LiveState>(
          `/tournaments/${tournamentId}/lobby/heartbeat`,
        );
        if (active && data?.players) setLiveState(data);
      } catch {
        // The public live-state poll remains the recovery path during a brief reconnect.
      }
    };

    void heartbeat();
    const timer = window.setInterval(() => void heartbeat(), 3_000);
    return () => {
      active = false;
      window.clearInterval(timer);
    };
  }, [liveState?.status, registration?.isRegistered, tournament?.type, tournamentId, user?.userId]);
  useEffect(() => {
    if (!user?.userId || !liveState) return;

    const player = liveState.players.find(
      (candidate) =>
        candidate.userId.toLocaleLowerCase() === user.userId.toLocaleLowerCase(),
    );
    const gameId = player?.status === "Playing" ? player.activeGameId : null;
    if (!gameId || openedPlayerGameId.current === gameId) return;

    openedPlayerGameId.current = gameId;
    navigate(`/jugar/partidas/${gameId}`, { replace: true });
  }, [liveState, navigate, user?.userId]);
  const latestRound = rounds.at(-1) ?? null;
  const podium = useMemo(
    () =>
      [...standings]
        .sort((left, right) => left.rank - right.rank)
        .filter((item) => item.rank > 0)
        .slice(0, 3),
    [standings],
  );
  const averageRating = standings.length
    ? Math.round(
        standings.reduce((total, item) => total + item.rating, 0) /
          standings.length,
      )
    : 0;
  const gamesPlayed =
    standings.reduce(
      (total, item) => total + item.wins + item.draws + item.losses,
      0,
    ) / 2;
  const changeRegistration = async (action: "register" | "withdraw") => {
    if (!tournamentId || !tournament) return;
    const confirmed = await feedback.confirm(
      action === "register" ? "¿Confirmar inscripción?" : "¿Salir del torneo?",
      action === "register"
        ? `Reservarás o reactivarás tu inscripción en ${tournament.name}; el servidor validará Elo, partidas mínimas, aforo y conflictos de fecha.`
        : `Tu inscripción en ${tournament.name} quedará inactiva y podrás reactivarla mientras el torneo continúe abierto.`,
      {
        confirmLabel: action === "register" ? "Unirse" : "Salir",
        cancelLabel: "Volver",
      },
    );
    if (!confirmed) return;
    setRegistrationWorking(true);
    try {
      const { data } =
        action === "register"
          ? await apiClient.post<{
              registeredPlayers: number;
              maximumPlayers: number;
            }>(`/tournaments/${tournamentId}/registrations/me`)
          : await apiClient.delete<{
              registeredPlayers: number;
              maximumPlayers: number;
            }>(`/tournaments/${tournamentId}/registrations/me`);
      setTournament((current) =>
        current
          ? { ...current, registeredPlayers: data.registeredPlayers }
          : current,
      );
      setRegistration((current) =>
        current
          ? {
              ...current,
              isRegistered: action === "register",
              registeredPlayers: data.registeredPlayers,
              maximumPlayers: data.maximumPlayers,
              canRegister: action !== "register",
              canWithdraw: action === "register",
              reasonCode:
                action === "register" ? "tournament.already_registered" : null,
              reasonDetail:
                action === "register"
                  ? "Ya estás inscrito en este torneo."
                  : null,
            }
          : current,
      );
      feedback.success(
        action === "register"
          ? "Inscripción confirmada"
          : "Inscripción retirada",
        action === "register"
          ? `Tu cupo está reservado. Participantes: ${data.registeredPlayers}/${data.maximumPlayers}.`
          : `Tu cupo fue liberado. Participantes: ${data.registeredPlayers}/${data.maximumPlayers}.`,
      );
    } catch (error) {
      const detail =
        typeof error === "object" && error !== null && "response" in error
          ? (error as { response?: { data?: { detail?: string } } }).response
              ?.data?.detail
          : undefined;
      feedback.error(
        action === "register"
          ? "No se pudo unir al torneo"
          : "No se pudo salir del torneo",
        detail ?? "Actualiza la información del torneo e inténtalo nuevamente.",
      );
    } finally {
      setRegistrationWorking(false);
    }
  };
  const sendChat = async () => {
    const text = chatText.trim();
    if (!text || !tournamentId || !user || finished) return;
    setChatWorking(true);
    try {
      const { data } = await apiClient.post<ChatMessage>(`/tournaments/${tournamentId}/chat`, { commandId: crypto.randomUUID(), text });
      setChat((current) => current.some((item) => item.id === data.id) ? current : [...current, data]);
      setChatText(""); setEmojiOpen(false);
    } catch (error) {
      const detail = typeof error === "object" && error !== null && "response" in error ? (error as { response?: { data?: { detail?: string } } }).response?.data?.detail : undefined;
      feedback.error("No se pudo enviar", detail ?? "No tienes permiso para escribir o el chat ya está cerrado.");
    } finally { setChatWorking(false); }
  };
  const deleteChat = async (messageId: string) => {
    if (!tournamentId) return;
    await apiClient.delete(`/tournaments/${tournamentId}/chat/${messageId}`);
    await loadChat();
  };
  if (loadFailed)
    return (
      <main className="xt-tournament-info-page">
        <section className="xt-tournament-state">
          <span className="xt-tournament-eyebrow">Torneo</span>
          <h1>Torneo no disponible</h1>
          <p>El torneo fue retirado o no está publicado.</p>
          <Link className="btn-regresar-torneos" to="/torneos">
            ← Volver a torneos
          </Link>
        </section>
      </main>
    );
  if (!tournament)
    return (
      <main className="xt-tournament-info-page">
        <section className="xt-tournament-state">
          <span className="xt-tournament-eyebrow">Detalle del torneo</span>
          <h1>Cargando torneo...</h1>
        </section>
      </main>
    );
  const finished =
    tournament.status === "Finished" || tournament.status === "Cancelled";
  const canJoin = registration?.canRegister && !finished;
  return (
    <main className="xt-tournament-info-page">
      <section className="xt-tournament-info-hero">
        <div>
          <span className="xt-tournament-eyebrow">Detalle del torneo{tournament.visibility === "Private" ? " privado" : ""}</span>
          <h1>{tournament.name}</h1>
          <p>
            Consulta el ritmo, el estado, el podio y los jugadores inscritos
            antes de entrar a competir.
          </p>
        </div>
        <div className="xt-tournament-hero-card">
          <span>Estado actual</span>
          <strong>{statusName(tournament.status)}</strong>
          <small>
            {Math.floor(tournament.initialSeconds / 60)} +{" "}
            {tournament.incrementSeconds} / {tournament.rounds} rondas
          </small>
        </div>
      </section>
      <div className="xt-info-tournament">
        <aside>
          <section className="info-box tournament-data">
            <span>
              {Math.floor(tournament.initialSeconds / 60)} +{" "}
              {tournament.incrementSeconds} • {tournament.gameMode} •{" "}
              {Math.max(
                0,
                Math.round(
                  (Date.parse(tournament.endsAtUtc) -
                    Date.parse(tournament.startsAtUtc)) /
                    60000,
                ),
              )}{" "}
              min
            </span>
            <span>
              {tournament.variant} • {tournament.type} • {tournament.rounds}{" "}
              rondas
            </span>
            <span>
              {new Date(tournament.startsAtUtc).toLocaleString("es-PE", {
                dateStyle: "medium",
                timeStyle: "short",
              })}
            </span>
          </section>
          <section className="info-box tournament-eligibility">
            <h2>Elegibilidad</h2>
            <p>
              Elo permitido:{" "}
              <strong>
                {tournament.minimumRating}–{tournament.maximumRating}
              </strong>
            </p>
            <p>
              Cupos:{" "}
              <strong>
                {tournament.registeredPlayers}/{tournament.maximumPlayers}
              </strong>
            </p>
            {registration && (registration.minimumGames ?? 0) > 0 ? (
              <p>
                Partidas finalizadas:{" "}
                <strong>
                  {registration.completedGames ?? 0}/
                  {registration.minimumGames ?? 0}
                </strong>
              </p>
            ) : null}
            {!user ? (
              <button
                className="btn-accion"
                type="button"
                onClick={() =>
                  navigate("/login", {
                    state: { from: `/torneos/${tournamentId}` },
                  })
                }
              >
                Iniciar sesión para unirse
              </button>
            ) : registration ? (
              <>
                <p>
                  Tu Elo: <strong>{registration.playerRating}</strong>
                </p>
                {registration.isRegistered ? (
                  <button
                    className="btn-salir-torneo-info"
                    type="button"
                    disabled={
                      registrationWorking ||
                      finished ||
                      registration.canWithdraw === false
                    }
                    onClick={() => void changeRegistration("withdraw")}
                  >
                    <span>✕</span>
                    <span>
                      {registrationWorking
                        ? "Procesando..."
                        : finished
                          ? "Finalizado"
                          : "Salir"}
                    </span>
                  </button>
                ) : canJoin ? (
                  <button
                    className="btn-accion"
                    type="button"
                    disabled={registrationWorking}
                    onClick={() => void changeRegistration("register")}
                  >
                    {registrationWorking ? "Uniendo..." : "Unirse"}
                  </button>
                ) : (
                  <p className="tournament-notice">
                    {registration.reasonDetail ??
                      registrationReason[registration.reasonCode ?? ""] ??
                      "La inscripción no está disponible."}
                  </p>
                )}
              </>
            ) : (
              <p className="tournament-notice">Validando inscripción...</p>
            )}
          </section>
        </aside>
        <section>
          <div className="info-box xt-torneo-bullet">
            <div className="xt-info-title-actions">
              <Link className="btn-regresar-torneos" to="/torneos">
                ← Volver
              </Link>
              <h2 className="xt-titulo">{tournament.name}</h2>
            </div>
            <h2 className="xt-titulo-conteo">
              {tournament.registeredPlayers} jugadores inscritos
            </h2>
            <div
              className={"xt-podio " + (podium.length ? "" : "xt-podio-empty")}
            >
              {podium.length === 0 ? (
                <div className="xt-podio-status">
                  No hay resultados disponibles
                </div>
              ) : (
                <>
                  {[2, 1, 3].map((position) => {
                    const player = podium.find(
                      (item) => item.rank === position,
                    );
                    if (!player)
                      return (
                        <div
                          className={
                            "xt-jugador xt-" +
                            (position === 1
                              ? "primero"
                              : position === 2
                                ? "segundo"
                                : "tercero")
                          }
                          key={position}
                        >
                          <span className="xt-icono">
                            {position === 1
                              ? "🥇"
                              : position === 2
                                ? "🥈"
                                : "🥉"}
                          </span>
                          <span className="xt-nombre">Pendiente</span>
                        </div>
                      );
                    const games = player.wins + player.draws + player.losses;
                    return (
                      <article
                        className={
                          "xt-jugador xt-" +
                          (position === 1
                            ? "primero"
                            : position === 2
                              ? "segundo"
                              : "tercero")
                        }
                        key={player.userId}
                      >
                        <span className="xt-icono">
                          {position === 1 ? "🥇" : position === 2 ? "🥈" : "🥉"}
                        </span>
                        <span className="xt-nombre" title={player.displayName}>
                          {player.displayName}
                        </span>
                        <span className="xt-dato">
                          Puntaje: <strong>{player.score.toFixed(2)}</strong>
                        </span>
                        <span className="xt-dato">
                          Partidas jugadas: <strong>{games}</strong>
                        </span>
                        <span className="xt-dato">
                          Partidas ganadas: <strong>{player.wins}</strong>
                        </span>
                        <span className="xt-dato">
                          Victoria %:{" "}
                          <strong>
                            {games
                              ? Math.round((player.wins / games) * 100)
                              : 0}
                            %
                          </strong>
                        </span>
                      </article>
                    );
                  })}
                </>
              )}
            </div>
          </div>
          <section className="info-box players-box">
            <div className="table-box">
              <table className="tabla-eventos">
                <thead>
                  <tr>
                    <th>Jugador</th>
                    <th>Puntaje</th>
                    <th>Puesto</th>
                    <th>Estado</th>
                  </tr>
                </thead>
                <tbody>
                  {(liveState?.players ?? standings).length === 0 ? (
                    <tr>
                      <td colSpan={4} className="tournament-empty">
                        Aún no hay jugadores clasificados.
                      </td>
                    </tr>
                  ) : (
                    (liveState?.players ?? standings).map((player) => (
                      <tr key={player.userId}>
                        <td className="xt-user" data-label="Jugador">
                          <span
                            className="xt-img-profile-item"
                            aria-hidden="true"
                          >
                            {initials(player.displayName)}
                          </span>
                          <span>{player.displayName}</span>
                        </td>
                        <td data-label="Puntaje">{player.score.toFixed(2)}</td>
                        <td data-label="Puesto">{player.rank || "—"}</td>
                        <td data-label="Estado">
                          <span className={`xt-estado-torjugador xt-live-${("status" in player ? player.status : "Registered").toLowerCase()}`}>
                            {"status" in player ? ({ Playing: "Jugando", Lobby: "En lobby", Registered: "Inscrito", Withdrawn: "Retirado" }[player.status]) : "Inscrito"}
                          </span>
                        </td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>
          </section>
          {liveState && (
            <section className="info-box tournament-live" aria-live="polite">
              <div className="tournament-live-heading">
                <div>
                  <span className="xt-tournament-eyebrow">Estado en vivo</span>
                  <h2>{liveState.activeGames ? `${liveState.activeGames} partida(s) en curso` : "Sin partidas activas"}</h2>
                </div>
                <small>Actualizado {new Date(liveState.generatedAtUtc).toLocaleTimeString("es-PE", { hour: "2-digit", minute: "2-digit", second: "2-digit" })}</small>
              </div>
              <div className="tournament-live-summary">
                <span><strong>{liveState.activeParticipants}</strong> participantes</span>
                <span><strong>{liveState.playersInLobby}</strong> en lobby</span>
                <span><strong>{liveState.completedGames}</strong> finalizadas</span>
                <span><strong>{liveState.totalMoves}</strong> movimientos</span>
              </div>
              <div className="tournament-live-games">
                {liveState.games.map((game) => (
                  <article key={game.gameId}>
                    <span>Ronda {game.roundNumber}</span>
                    <div><strong>{game.whiteName}</strong><small>Elo {game.whiteRating}</small></div>
                    <b>vs</b>
                    <div><strong>{game.blackName}</strong><small>Elo {game.blackRating}</small></div>
                    <small>{game.expectedPly} jugadas · rev. {game.revision}</small>
                    <Link to={game.spectatorPath}>Visualizar</Link>
                  </article>
                ))}
                {liveState.games.length === 0 && <p className="tournament-empty">Las partidas finalizadas permanecen disponibles en el historial de rondas.</p>}
              </div>
            </section>
          )}
          {latestRound && (
            <section className="info-box tournament-rounds">
              <h2>
                Ronda {latestRound.number} · {latestRound.status}
              </h2>
              {latestRound.pairings.map((pairing) => (
                <div className="tournament-pairing" key={pairing.id}>
                  <span>
                    {pairing.whiteName}{" "}
                    {pairing.blackName ? `vs ${pairing.blackName}` : "(bye)"}
                  </span>
                  <strong>
                    {pairing.isCompleted
                      ? (pairing.result ??
                        `${pairing.whiteScore} - ${pairing.blackScore}`)
                      : "En curso"}
                  </strong>
                  {pairing.gameId && (
                    <Link
                      to={`/torneos/${tournamentId}/partidas/${pairing.gameId}`}
                    >
                      Espectar
                    </Link>
                  )}
                </div>
              ))}
            </section>
          )}
        </section>
        <aside>
          <section className="info-box">
            <div className="xt-resultado">
              <span>Torneo {statusName(tournament.status)}</span>
              <div className="xt-resultado-data">
                <div className="xt-resultado-data-item">
                  <span>Puntuación promedio</span>
                  <span>{averageRating || "—"}</span>
                </div>
                <div className="xt-resultado-data-item">
                  <span>Partidas jugadas</span>
                  <span>{gamesPlayed || "—"}</span>
                </div>
                <div className="xt-resultado-data-item">
                  <span>Clasificados</span>
                  <span>{standings.length}</span>
                </div>
              </div>
            </div>
          </section>
          <section className="info-box tournament-chat" aria-label="Chat del torneo">
            <div className="tournament-chat-heading">
              <div><span className="xt-tournament-eyebrow">Chat del torneo</span><h2>Conversación</h2></div>
              <span>{chat.length}</span>
            </div>
            {chatCursor && <button className="tournament-chat-older" type="button" onClick={() => void loadChat(chatCursor, true)}>Cargar anteriores</button>}
            <div className="tournament-chat-messages" aria-live="polite">
              {chat.length === 0 && <p className="tournament-chat-empty">Aún no hay mensajes.</p>}
              {chat.map((message) => <article className="tournament-chat-message" key={message.id}>
                <div className="tournament-chat-author"><span>{initials(message.authorName)}</span><strong title={message.authorName}>{message.authorName}</strong>{message.canModerate && !message.isDeleted && <button type="button" aria-label={`Eliminar mensaje de ${message.authorName}`} onClick={() => void deleteChat(message.id)}>×</button>}</div>
                <p>{message.isDeleted ? <em>Mensaje eliminado por moderación.</em> : message.text}</p>
              </article>)}
            </div>
            {finished ? <p className="tournament-chat-closed">El chat permanece visible y está cerrado para nuevos mensajes.</p>
              : !user ? <button className="btn-accion tournament-chat-login" type="button" onClick={() => navigate("/login", { state: { from: `/torneos/${tournamentId}` } })}>Inicia sesión para participar</button>
              : <div className="tournament-chat-compose">
                  {emojiOpen && <div className="tournament-chat-emojis">{tournamentChatEmojis.map((emoji) => <button type="button" key={emoji} onClick={() => setChatText((value) => `${value}${emoji}`)}>{emoji}</button>)}</div>}
                  <textarea value={chatText} maxLength={500} placeholder="Escribe un mensaje..." aria-label="Mensaje para el chat del torneo" onChange={(event) => setChatText(event.target.value)} onKeyDown={(event) => { if (event.key === "Enter" && !event.shiftKey) { event.preventDefault(); void sendChat(); } }} />
                  <div><button className="tournament-chat-emoji" type="button" aria-label="Elegir emoji" onClick={() => setEmojiOpen((value) => !value)}>☺</button><small>{chatText.length}/500</small><button className="btn-accion" type="button" disabled={chatWorking || !chatText.trim()} onClick={() => void sendChat()}>{chatWorking ? "Enviando..." : "Enviar"}</button></div>
                </div>}
          </section>
        </aside>
      </div>
    </main>
  );
}
