import { useEffect, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { useFeedback } from "../components/FeedbackDialog";
import { apiClient } from "../infrastructure/http/apiClient";
import {
  BackofficePagination,
  useBackofficePagination,
} from "../components/Pagination";

type Tournament = {
  id: string;
  module: string;
  code: string;
  name: string;
  status: string;
  summary: string;
  details?: Record<string, string>;
};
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
type Round = {
  id: string;
  number: number;
  status: string;
  pairings: Pairing[];
};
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
type Participant = {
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
type Overview = {
  type: string;
  status: string;
  visibility: string;
  minimumPlayers: number;
  registeredPlayers: number;
  activeParticipants: number;
  configuredRounds: number;
  completedRounds: number;
  totalPairings: number;
  completedPairings: number;
  canStart: boolean;
  canGenerateNextRound: boolean;
  blockingReason: string | null;
  rounds: Round[];
};
type ArenaStatus = {
  tournamentId: string;
  status: string;
  startsAtUtc: string;
  endsAtUtc: string;
  activeLobbyPlayers: number;
  activeGames: number;
};
type PairingCommand = {
  round: Round;
  outcome: string;
  createdNewRound: boolean;
};
type TournamentInvitation = { id: string; tournamentId: string; code?: string | null; linkPath: string; expiresAtUtc: string; redeemedByUserId?: string | null; redeemedAtUtc?: string | null; isRevoked: boolean };

export function AdminTournamentOperationsPage() {
  const feedback = useFeedback();
  const [searchParams] = useSearchParams();
  const [tournaments, setTournaments] = useState<Tournament[]>([]);
  const [selectedId, setSelectedId] = useState("");
  const [round, setRound] = useState<Round | null>(null);
  const [standings, setStandings] = useState<Standing[]>([]);
  const [participants, setParticipants] = useState<Participant[]>([]);
  const [overview, setOverview] = useState<Overview | null>(null);
  const [arenaStatus, setArenaStatus] = useState<ArenaStatus | null>(null);
  const [working, setWorking] = useState(false);
  const [invitations, setInvitations] = useState<TournamentInvitation[]>([]);
  const [createdInvitation, setCreatedInvitation] = useState<TournamentInvitation | null>(null);
  const [selectedParticipantId, setSelectedParticipantId] = useState(
    searchParams.get("participantId") ?? "",
  );

  const loadTournament = async (id: string) => {
    if (!id) return;
    const [
      roundResult,
      standingsResult,
      participantsResult,
      overviewResult,
      arenaResult,
      invitationsResult,
    ] = await Promise.allSettled([
      apiClient.get<Round>(`/admin/tournaments/${id}/rounds/current`),
      apiClient.get<Standing[]>(`/admin/tournaments/${id}/standings`),
      apiClient.get<Participant[]>(`/admin/tournaments/${id}/participants`),
      apiClient.get<Overview>(`/admin/tournaments/${id}/overview`),
      apiClient.get<ArenaStatus>(`/admin/tournaments/${id}/arena/status`),
      apiClient.get<TournamentInvitation[]>(`/admin/tournaments/${id}/invitations`),
    ]);
    setRound(
      roundResult.status === "fulfilled" ? roundResult.value.data : null,
    );
    setStandings(
      standingsResult.status === "fulfilled" ? standingsResult.value.data : [],
    );
    setParticipants(
      participantsResult.status === "fulfilled"
        ? participantsResult.value.data
        : [],
    );
    setOverview(
      overviewResult.status === "fulfilled" ? overviewResult.value.data : null,
    );
    setArenaStatus(
      arenaResult.status === "fulfilled" ? arenaResult.value.data : null,
    );
    setInvitations(invitationsResult.status === "fulfilled" ? invitationsResult.value.data : []);
    setCreatedInvitation(null);
  };

  const publishTournament = async () => {
    if (!selectedId) return;
    setWorking(true);
    try {
      await apiClient.post(`/admin/tournaments/${selectedId}/publish`);
      setTournaments((current) => current.map((item) => item.id === selectedId ? { ...item, status: "Scheduled" } : item));
      await loadTournament(selectedId);
      feedback.success("Torneo publicado", overview?.visibility === "Private" ? "El torneo privado ya admite invitados autorizados." : "El torneo ya aparece en el catálogo público.");
    } catch (error) {
      const detail = typeof error === "object" && error !== null && "response" in error ? (error as { response?: { data?: { detail?: string } } }).response?.data?.detail : undefined;
      feedback.error("No se pudo publicar", detail ?? "Verifica el estado y la configuración del torneo.");
    } finally { setWorking(false); }
  };

  const createInvitation = async () => {
    if (!selectedId) return;
    setWorking(true);
    try {
      const { data } = await apiClient.post<TournamentInvitation>(`/admin/tournaments/${selectedId}/invitations`, { expiresInHours: 72 });
      setCreatedInvitation(data);
      setInvitations((current) => [data, ...current]);
      feedback.success("Invitación creada", "El código se muestra una sola vez. Copia el enlace antes de cerrar esta pantalla.");
    } catch (error) {
      const detail = typeof error === "object" && error !== null && "response" in error ? (error as { response?: { data?: { detail?: string } } }).response?.data?.detail : undefined;
      feedback.error("No se pudo crear la invitación", detail ?? "Sólo los torneos privados admiten invitaciones.");
    } finally { setWorking(false); }
  };

  const revokeInvitation = async (invitationId: string) => {
    await apiClient.delete(`/admin/tournaments/${selectedId}/invitations/${invitationId}`);
    setInvitations((current) => current.map((item) => item.id === invitationId ? { ...item, isRevoked: true } : item));
  };

  useEffect(() => {
    apiClient
      .get<Tournament[]>("/admin/modules")
      .then(({ data }) => {
        const items = data.filter((item) => item.module === "Tournament");
        setTournaments(items);
        setSelectedId(
          (current) =>
            current ||
            (items.some((item) => item.id === searchParams.get("tournamentId"))
              ? searchParams.get("tournamentId")!
              : items[0]?.id || ""),
        );
      })
      .catch(() =>
        feedback.error(
          "No se pudieron cargar los torneos",
          "Intenta actualizar el backoffice.",
        ),
      );
  }, [feedback]);

  useEffect(() => {
    void loadTournament(selectedId);
  }, [selectedId]);

  const cancelTournament = async () => {
    if (!selectedId) return;
    const confirmed = await feedback.confirm(
      "¿Cancelar torneo?",
      "Se cerrarán las inscripciones. El historial administrativo se conservará y no se eliminarán registros.",
      { confirmLabel: "Cancelar torneo", cancelLabel: "Conservar torneo" },
    );
    if (!confirmed) return;
    setWorking(true);
    try {
      await apiClient.post(`/admin/tournaments/${selectedId}/cancel`);
      setTournaments((current) =>
        current.map((item) =>
          item.id === selectedId ? { ...item, status: "Cancelled" } : item,
        ),
      );
      setRound(null);
      setStandings([]);
      setParticipants([]);
      feedback.success(
        "Torneo cancelado",
        "Se cerraron las inscripciones y se conservó el historial administrativo.",
      );
    } catch (error) {
      const detail =
        typeof error === "object" && error !== null && "response" in error
          ? (error as { response?: { data?: { detail?: string } } }).response
              ?.data?.detail
          : undefined;
      feedback.error(
        "No se pudo cancelar el torneo",
        detail ?? "Solo se pueden cancelar torneos antes de generar rondas.",
      );
    } finally {
      setWorking(false);
    }
  };

  const operate = async (action: "start" | "next" | "finishArena") => {
    if (!selectedId) return;
    const actionTitle =
      action === "start"
        ? selected?.details?.Tipo === "Arena"
          ? "¿Iniciar Arena?"
          : "¿Iniciar torneo?"
        : action === "finishArena"
          ? "¿Finalizar Arena?"
          : "¿Generar siguiente ronda?";
    const confirmed = await feedback.confirm(
      actionTitle,
      action === "next"
        ? "Se crearán emparejamientos de forma autoritativa con los participantes elegibles."
        : action === "finishArena"
          ? "El Arena se cerrará y conservará su clasificación."
          : "El torneo cambiará a estado activo y ya no admitirá nuevas inscripciones.",
      {
        confirmLabel:
          action === "next"
            ? "Generar ronda"
            : action === "finishArena"
              ? "Finalizar Arena"
              : "Iniciar",
        cancelLabel: "Volver",
      },
    );
    if (!confirmed) return;
    setWorking(true);
    try {
      const arena = selected?.details?.Tipo === "Arena";
      const path =
        action === "finishArena"
          ? `/admin/tournaments/${selectedId}/arena/finish`
          : action === "start" && arena
            ? `/admin/tournaments/${selectedId}/arena/start`
            : `/admin/tournaments/${selectedId}/pair`;
      const { data } = await apiClient.post<Round | PairingCommand>(path);
      const roundData =
        !arena && "round" in data ? data.round : (data as Round);
      if (!arena) setRound(roundData);
      setTournaments((current) =>
        current.map((item) =>
          item.id === selectedId
            ? {
                ...item,
                status:
                  action === "finishArena"
                    ? "Finished"
                    : action === "start"
                      ? "Running"
                      : item.status,
              }
            : item,
        ),
      );
      await loadTournament(selectedId);
      const recovered =
        !arena && "createdNewRound" in data && !data.createdNewRound;
      feedback.success(
        action === "finishArena"
          ? "Arena finalizada"
          : recovered
            ? "Ronda activa recuperada"
            : action === "start"
              ? "Torneo iniciado"
              : "Nueva ronda creada",
        arena && action !== "finishArena"
          ? "El Arena está activo. Los jugadores inscritos pueden entrar al lobby para emparejarse."
          : action === "finishArena"
            ? "El torneo quedó cerrado y conserva su clasificación."
            : `La ronda ${roundData.number} tiene ${roundData.pairings.length} emparejamientos. La operación es idempotente y no duplica la ronda activa.`,
      );
    } catch (error) {
      const detail =
        typeof error === "object" && error !== null && "response" in error
          ? (error as { response?: { data?: { detail?: string } } }).response
              ?.data?.detail
          : undefined;
      feedback.error(
        "No se pudo operar el torneo",
        detail ?? "Verifica participantes, ritmo y estado de la ronda actual.",
      );
    } finally {
      setWorking(false);
    }
  };

  const selected = tournaments.find((item) => item.id === selectedId);
  const selectedParticipant =
    participants.find((item) => item.userId === selectedParticipantId) ?? null;
  const isArena = selected?.details?.Tipo === "Arena";
  const canCancel =
    selected?.status === "Draft" || selected?.status === "Scheduled";
  const pairingPagination = useBackofficePagination(round?.pairings ?? []);
  const participantPagination = useBackofficePagination(participants);
  const standingPagination = useBackofficePagination(standings);
  return (
    <section className="admin-page">
      <div className="admin-page-heading">
        <span>Competencia</span>
        <h1>Operación de torneos</h1>
        <p>
          Opera Suizo por rondas y Arena mediante su lobby continuo, sin mezclar
          ambos flujos.
        </p>
      </div>
      <div className="record-toolbar">
        <div>
          <h2>Operación</h2>
          <p>
            {isArena
              ? "Arena usa lobby con heartbeat y partidas continuas; no genera rondas suizas."
              : "La configuración de fechas, ritmo y cupos se administra en el catálogo."}
          </p>
        </div>
        <div className="record-toolbar-actions">
          <Link
            className="button button-ghost button-small"
            to="/admin/torneos"
          >
            Ver registros de torneos
          </Link>
          {selected?.status === "Draft" && <button className="button button-green button-small" disabled={working} type="button" onClick={() => void publishTournament()}>Publicar</button>}
          {canCancel && (
            <button
              className="button button-ghost button-small"
              disabled={working}
              type="button"
              onClick={() => void cancelTournament()}
            >
              Cancelar torneo
            </button>
          )}
          {isArena && selected?.status === "Running" ? (
            <button
              className="button button-green button-small"
              disabled={working}
              type="button"
              onClick={() => void operate("finishArena")}
            >
              {working ? "Procesando…" : "Finalizar Arena"}
            </button>
          ) : (
            <button
              className="button button-green button-small"
              disabled={
                !selectedId ||
                working ||
                !selected ||
                selected.status === "Cancelled" ||
                selected.status === "Finished"
              }
              type="button"
              onClick={() => void operate(round ? "next" : "start")}
            >
              {working
                ? "Procesando…"
                : isArena
                  ? "Iniciar Arena"
                  : "Emparejar"}
            </button>
          )}
        </div>
      </div>
      <section className="admin-panel">
        <label>
          Selecciona torneo
          <select
            value={selectedId}
            onChange={(event) => setSelectedId(event.target.value)}
          >
            <option value="">Selecciona</option>
            {tournaments.map((item) => (
              <option key={item.id} value={item.id}>
                {item.code} - {item.name} ({item.status})
              </option>
            ))}
          </select>
        </label>
      </section>
      {overview && (
        <section className="admin-panel record-detail">
          <h2>Preflight operativo</h2>
          <dl>
            <dt>Tipo / visibilidad</dt>
            <dd>
              {overview.type} · {overview.visibility}
            </dd>
            <dt>Participantes</dt>
            <dd>
              {overview.activeParticipants} activos de{" "}
              {overview.registeredPlayers} registrados · mínimo{" "}
              {overview.minimumPlayers}
            </dd>
            <dt>Rondas</dt>
            <dd>
              {overview.completedRounds} de {overview.configuredRounds}{" "}
              completadas
            </dd>
            <dt>Emparejamientos</dt>
            <dd>
              {overview.completedPairings} de {overview.totalPairings} resueltos
            </dd>
            <dt>Estado</dt>
            <dd>{overview.status}</dd>
            {overview.type === "Swiss" && <><dt>Puntuación suiza</dt><dd>Victoria 2 · tablas 1 · derrota 0 · bye 2</dd></>}
          </dl>
          {overview.blockingReason && (
            <p className="status-copy">{overview.blockingReason}</p>
          )}
        </section>
      )}
      {overview?.visibility === "Private" && (
        <section className="admin-panel record-detail">
          <div className="meeting-heading"><div><h2>Acceso privado</h2><p>Las invitaciones son de un solo uso. Al canjearse, la autorización queda vinculada al usuario y el torneo aparece en “Mis torneos”.</p></div><button className="button button-green button-small" disabled={working} type="button" onClick={() => void createInvitation()}>Nueva invitación</button></div>
          {createdInvitation?.code && <div className="status-copy"><strong>Enlace autorizado (se muestra una sola vez)</strong><br /><code>{`${window.location.origin}${createdInvitation.linkPath}`}</code><button className="button button-ghost button-small" type="button" onClick={() => void navigator.clipboard.writeText(`${window.location.origin}${createdInvitation.linkPath}`)}>Copiar enlace</button></div>}
          <table><thead><tr><th>Vence</th><th>Estado</th><th>Canjeada</th><th>Acción</th></tr></thead><tbody>{invitations.length === 0 ? <tr><td colSpan={4}>No existen invitaciones.</td></tr> : invitations.map((item) => <tr key={item.id}><td>{new Date(item.expiresAtUtc).toLocaleString("es-PE")}</td><td>{item.isRevoked ? "Revocada" : item.redeemedByUserId ? "Canjeada" : "Disponible"}</td><td>{item.redeemedAtUtc ? new Date(item.redeemedAtUtc).toLocaleString("es-PE") : "—"}</td><td><button className="button button-ghost button-small" disabled={item.isRevoked} type="button" onClick={() => void revokeInvitation(item.id)}>Revocar</button></td></tr>)}</tbody></table>
        </section>
      )}
      {isArena && arenaStatus && (
        <section className="admin-panel record-detail">
          <div className="meeting-heading">
            <div>
              <h2>Consola Arena en vivo</h2>
              <p>
                El lobby renueva presencia cada 30 segundos y evita emparejar
                rivales ya enfrentados cuando existe alternativa.
              </p>
            </div>
            <button
              className="button button-small button-ghost"
              type="button"
              disabled={working}
              onClick={() => void loadTournament(selectedId)}
            >
              Actualizar estado
            </button>
          </div>
          <dl>
            <dt>Estado</dt>
            <dd>{arenaStatus.status}</dd>
            <dt>Lobby activo</dt>
            <dd>
              {arenaStatus.activeLobbyPlayers} jugador(es) esperando rival
            </dd>
            <dt>Partidas activas</dt>
            <dd>{arenaStatus.activeGames}</dd>
            <dt>Finaliza</dt>
            <dd>{new Date(arenaStatus.endsAtUtc).toLocaleString("es-PE")}</dd>
            <dt>Puntuación</dt>
            <dd>Victoria 2 · tablas 1 · derrota 0</dd>
          </dl>
        </section>
      )}
      {round && (
        <section className="admin-panel">
          <h2>
            Ronda {round.number} - {round.status}
          </h2>
          <div className="tournament-list">
            {pairingPagination.pageItems.map((pairing) => (
              <article key={pairing.id} className="tournament-card">
                <div>
                  <span className="tournament-code">
                    {pairing.isCompleted ? pairing.result : "En curso"}
                  </span>
                  <h3>
                    {pairing.whiteName}{" "}
                    {pairing.blackName ? `vs ${pairing.blackName}` : "(bye)"}
                  </h3>
                  <p>
                    {pairing.whiteScore} - {pairing.blackScore}
                  </p>
                </div>
                {pairing.gameId && (
                  <Link
                    className="button button-ghost button-small"
                    to={`/jugar/partidas/${pairing.gameId}`}
                  >
                    Abrir partida
                  </Link>
                )}
              </article>
            ))}
          </div>
          <BackofficePagination
            {...pairingPagination}
            label="emparejamientos"
          />
        </section>
      )}
      {overview && overview.rounds.length > 0 && (
        <section className="admin-panel table-panel">
          <h2>Historial de rondas</h2>
          <table>
            <thead>
              <tr>
                <th>Ronda</th>
                <th>Estado</th>
                <th>Emparejamientos</th>
                <th>Completados</th>
              </tr>
            </thead>
            <tbody>
              {overview.rounds.map((item) => (
                <tr key={item.id}>
                  <td>{item.number}</td>
                  <td>{item.status}</td>
                  <td>{item.pairings.length}</td>
                  <td>
                    {
                      item.pairings.filter((pairing) => pairing.isCompleted)
                        .length
                    }
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </section>
      )}
      <section className="admin-panel table-panel">
        <h2>Jugadores inscritos</h2>
        <p>
          Consulta administrativa de todas las inscripciones. Incluye retirados;
          la clasificación sólo considera participantes activos.
        </p>
        <table>
          <thead>
            <tr>
              <th>Jugador</th>
              <th>Estado</th>
              <th>Puesto</th>
              <th>Puntos</th>
              <th>V-T-D</th>
              <th>Racha</th>
              <th>Elo</th>
              {isArena && <th>Disponibilidad Arena</th>}
              <th>Acciones</th>
            </tr>
          </thead>
          <tbody>
            {participants.length === 0 ? (
              <tr>
                <td colSpan={isArena ? 9 : 8}>
                  Aún no hay jugadores inscritos.
                </td>
              </tr>
            ) : (
              participantPagination.pageItems.map((item) => (
                <tr key={item.userId}>
                  <td>
                    <span className="tournament-player-cell">
                      {item.avatarUrl ? (
                        <img src={item.avatarUrl} alt="" aria-hidden="true" />
                      ) : (
                        <span
                          className="tournament-player-initial"
                          aria-hidden="true"
                        >
                          {item.displayName.slice(0, 1).toUpperCase()}
                        </span>
                      )}
                      <strong>{item.displayName}</strong>
                    </span>
                  </td>
                  <td>{item.status === "Active" ? "Activo" : "Retirado"}</td>
                  <td>{item.rank > 0 ? item.rank : "—"}</td>
                  <td>{item.score}</td>
                  <td>
                    {item.wins}-{item.draws}-{item.losses}
                  </td>
                  <td>{item.streak > 0 ? `🔥 ${item.streak}` : "—"}</td>
                  <td>{item.rating}</td>
                  {isArena && (
                    <td>
                      {item.hasActiveArenaGame
                        ? "En partida"
                        : item.isInArenaLobby
                          ? "En lobby"
                          : "Fuera de lobby"}
                    </td>
                  )}
                  <td>
                    <button
                      type="button"
                      className="button button-small button-ghost"
                      onClick={() => setSelectedParticipantId(item.userId)}
                    >
                      Ver detalle
                    </button>
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
        <BackofficePagination
          {...participantPagination}
          label="jugadores inscritos"
        />
      </section>
      <section className="admin-panel table-panel">
        <h2>Clasificación</h2>
        <p>Desempate local: Buchholz; luego victorias, Elo y nombre.</p>
        <table>
          <thead>
            <tr>
              <th>#</th>
              <th>Jugador</th>
              <th>Puntos</th>
              <th>Buchholz</th>
              <th>W-D-L</th>
              <th>Elo</th>
            </tr>
          </thead>
          <tbody>
            {standings.length === 0 ? (
              <tr>
                <td colSpan={6}>Aún no hay participantes activos.</td>
              </tr>
            ) : (
              standingPagination.pageItems.map((item) => (
                <tr key={item.userId}>
                  <td>{item.rank}</td>
                  <td>
                    <strong>{item.displayName}</strong>
                  </td>
                  <td>{item.score}</td>
                  <td>{item.buchholz}</td>
                  <td>
                    {item.wins}-{item.draws}-{item.losses}
                  </td>
                  <td>{item.rating}</td>
                </tr>
              ))
            )}
          </tbody>
        </table>
        <BackofficePagination {...standingPagination} label="clasificación" />
      </section>
      {selectedParticipant && (
        <div className="feedback-backdrop" role="presentation">
          <section
            className="feedback-dialog"
            role="dialog"
            aria-modal="true"
            aria-labelledby="operation-participant-title"
          >
            <h2 id="operation-participant-title">
              {selectedParticipant.displayName}
            </h2>
            <dl className="record-detail-grid">
              <div>
                <dt>Estado</dt>
                <dd>
                  {selectedParticipant.status === "Active"
                    ? "Activo"
                    : "Retirado"}
                </dd>
              </div>
              <div>
                <dt>Puesto / puntos</dt>
                <dd>
                  {selectedParticipant.rank || "—"} /{" "}
                  {selectedParticipant.score}
                </dd>
              </div>
              <div>
                <dt>V-T-D</dt>
                <dd>
                  {selectedParticipant.wins}-{selectedParticipant.draws}-
                  {selectedParticipant.losses}
                </dd>
              </div>
              <div>
                <dt>Racha / Elo</dt>
                <dd>
                  {selectedParticipant.streak} / {selectedParticipant.rating}
                </dd>
              </div>
              <div>
                <dt>Disponibilidad</dt>
                <dd>
                  {selectedParticipant.hasActiveArenaGame
                    ? "En partida"
                    : selectedParticipant.isInArenaLobby
                      ? "En lobby"
                      : "Fuera de lobby"}
                </dd>
              </div>
            </dl>
            <div className="record-drawer-actions">
              <button
                type="button"
                className="button button-green"
                onClick={() => setSelectedParticipantId("")}
              >
                Cerrar
              </button>
            </div>
          </section>
        </div>
      )}
    </section>
  );
}
