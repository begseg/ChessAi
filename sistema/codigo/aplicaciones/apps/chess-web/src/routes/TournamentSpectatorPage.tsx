import { useEffect, useRef, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { ClassroomChessBoard } from "../features/chess/ClassroomChessBoard";
import { acceptRealtimeEvent } from "../features/realtime/realtimeEvent";
import { apiClient } from "../infrastructure/http/apiClient";
import { createPublicHubConnection } from "../infrastructure/realtime/realtimeClient";
import { useFeedback } from "../components/FeedbackDialog";
import { buildAnalysisUrl } from "../features/chess/analysisNavigation";

type SpectatorGame = {
  id: string;
  whiteName: string;
  blackName: string;
  variant: string;
  timeControl: string;
  status: string;
  initialFen: string;
  currentFen: string;
  pgn: string;
  expectedPly: number;
  revision: number;
  result?: string;
  whiteTimeMs: number;
  blackTimeMs: number;
  moves: { ply: number; san: string; fenAfter: string }[];
  spectatorDelaySeconds: number;
  nextVisibleAtUtc?: string | null;
};

const displayClock = (milliseconds: number) => {
  const totalSeconds = Math.max(0, Math.ceil(milliseconds / 1_000));
  return `${Math.floor(totalSeconds / 60)}:${String(totalSeconds % 60).padStart(2, "0")}`;
};

export function TournamentSpectatorPage() {
  const { tournamentId, gameId } = useParams();
  const feedback = useFeedback();
  const [game, setGame] = useState<SpectatorGame | null>(null);
  const [loadFailed, setLoadFailed] = useState(false);
  const [ply, setPly] = useState(0);
  const [sidePanelTab, setSidePanelTab] = useState<"moves" | "info">("moves");
  const latestRevision = useRef(0);
  const seenRealtimeEvents = useRef(new Set<string>());
  const loadRequestVersion = useRef(0);
  const moveListRef = useRef<HTMLDivElement | null>(null);
  const selectedMoveRef = useRef<HTMLButtonElement | null>(null);

  useEffect(() => {
    if (!tournamentId || !gameId) return;
    let active = true;
    latestRevision.current = 0;
    seenRealtimeEvents.current.clear();
    setGame(null);
    setLoadFailed(false);
    setPly(0);
    const loadGame = () => {
      const requestVersion = ++loadRequestVersion.current;
      const publicPath = `/public/tournaments/${tournamentId}/games/${gameId}`;
      const privatePath = `/tournaments/${tournamentId}/games/${gameId}`;
      return apiClient
        .get<SpectatorGame>(publicPath)
        .catch(() => apiClient.get<SpectatorGame>(privatePath))
        .then(({ data }) => {
          if (
            !active ||
            requestVersion !== loadRequestVersion.current ||
            data.revision < latestRevision.current
          )
            return;
          latestRevision.current = data.revision;
          setGame(data);
          setLoadFailed(false);
          setPly(data.moves.length);
        })
        .catch(() => {
          if (!active || requestVersion !== loadRequestVersion.current) return;
          setLoadFailed(true);
          feedback.error(
            "Partida no disponible",
            "Solo se pueden espectar partidas vinculadas a torneos públicos.",
          );
        });
    };
    void loadGame();

    const connection = createPublicHubConnection("/hubs/tournament-spectators");
    connection.on("tournament.game_changed", (event: unknown) => {
      const updated = acceptRealtimeEvent<{ gameId: string; revision: number }>(
        event,
        "tournament.game_changed",
        seenRealtimeEvents.current,
      );
      if (
        !updated ||
        updated.gameId !== gameId ||
        updated.revision < latestRevision.current
      )
        return;
      void loadGame();
    });
    const join = () =>
      connection
        .invoke("JoinSpectatorGame", tournamentId, gameId)
        .catch(() => undefined);
    void connection
      .start()
      .then(join)
      .catch(() => undefined);
    connection.onreconnected(() => {
      void join().then(loadGame);
    });
    const polling = globalThis.setInterval(() => {
      void loadGame();
    }, 5_000);
    return () => {
      active = false;
      globalThis.clearInterval(polling);
      connection.off("tournament.game_changed");
      void connection.stop();
    };
  }, [feedback, gameId, tournamentId]);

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

  if (!game)
    return (
      <div className="legacy-gameviewer-shell">
        <main className="page-container legacy-gameviewer-page legacy-gameviewer-recovery">
          {loadFailed ? (
            <section className="lobby-panel">
              <h1>Partida pública no disponible</h1>
              <p>
                La partida puede no pertenecer a un torneo público o ya no estar
                autorizada para espectadores.
              </p>
              <Link
                className="button button-green"
                to={tournamentId ? `/torneos/${tournamentId}` : "/torneos"}
              >
                Volver al torneo
              </Link>
            </section>
          ) : (
            <p>Cargando partida pública…</p>
          )}
        </main>
      </div>
    );
  const moves = [...game.moves].sort((left, right) => left.ply - right.ply);
  const fen =
    ply === 0 ? game.initialFen : (moves[ply - 1]?.fenAfter ?? game.currentFen);
  return (
    <div className="legacy-gameviewer-shell spectator-gameviewer">
      <main className="page-container legacy-gameviewer-page">
        <header className="legacy-gameviewer-header">
          <div>
            <span className="eyebrow">Espectador</span>
            <h1>
              {game.whiteName} vs {game.blackName}
            </h1>
          </div>
          <div className="legacy-gameviewer-header-actions">
            <Link className="button button-ghost button-small" to={buildAnalysisUrl({ fen: game.initialFen, pgn: game.pgn, source: 'tournament', returnTo: `/torneos/${tournamentId}/partidas/${game.id}`, ply, title: `${game.whiteName} vs. ${game.blackName}` })}>Analizar</Link>
            <Link className="button button-ghost button-small" to={`/torneos/${tournamentId}`}>Volver al torneo</Link>
          </div>
        </header>
        <section className="legacy-gameviewer-summary">
          <p>
            <strong>
              {game.variant} · {game.timeControl} · {game.status}
              {game.result ? ` · ${game.result}` : ""}
            </strong>
          </p>
          <p>
            {game.spectatorDelaySeconds > 0
              ? `Transmisión con ${game.spectatorDelaySeconds}s de retraso anti-cheat.`
              : "Último estado público."}
          </p>
        </section>
        <div className="legacy-gameviewer-content">
          <section className="legacy-gameviewer-board-section">
            <ClassroomChessBoard
              fen={fen}
              revision={ply}
              variant={game.variant}
              readOnly
              title="MODO ESPECTADOR"
              showSidePanel={false}
              blackPlayerName={game.blackName}
              blackPlayerDetail={`Negras · ${displayClock(game.blackTimeMs)}`}
              whitePlayerName={game.whiteName}
              whitePlayerDetail={`Blancas · ${displayClock(game.whiteTimeMs)}`}
            />
          </section>
          <aside className="legacy-gameviewer-side-column game-side-tabs" aria-label="Panel de la partida observada">
          <div className="game-side-tablist" role="tablist" aria-label="Panel de la partida observada">
            <button type="button" role="tab" aria-selected={sidePanelTab === "moves"} onClick={() => setSidePanelTab("moves")}>Jugadas</button>
            <button type="button" role="tab" aria-selected={sidePanelTab === "info"} onClick={() => setSidePanelTab("info")}>Información</button>
          </div>
          <div className="game-side-tabpanels">
          <section
            className="lobby-panel replay-panel legacy-gameviewer-moves-section game-side-tabpanel"
            aria-label="Jugadas de la partida observada"
            role="tabpanel"
            hidden={sidePanelTab !== "moves"}
          >
            <h2 className="legacy-gameviewer-panel-title">Jugadas</h2>
            <p className="spectator-mode-badge" aria-label="Modo espectador">
              MODO ESPECTADOR <small>Solo lectura</small>
            </p>
            {game.nextVisibleAtUtc && (
              <p className="lobby-loading">
                La siguiente jugada será visible aproximadamente a las{" "}
                {new Date(game.nextVisibleAtUtc).toLocaleTimeString("es-PE", {
                  timeStyle: "medium",
                })}
                .
              </p>
            )}
            <div className="replay-controls">
              <button
                type="button"
                className="button button-ghost"
                disabled={ply === 0}
                onClick={() => setPly(0)}
              >
                Inicio
              </button>
              <button
                type="button"
                className="button button-ghost"
                disabled={ply === 0}
                onClick={() => setPly((value) => value - 1)}
              >
                Anterior
              </button>
              <span>
                Jugada {ply}/{moves.length}
              </span>
              <button
                type="button"
                className="button button-ghost"
                disabled={ply === moves.length}
                onClick={() => setPly((value) => value + 1)}
              >
                Siguiente
              </button>
              <button
                type="button"
                className="button button-ghost"
                disabled={ply === moves.length}
                onClick={() => setPly(moves.length)}
              >
                Final
              </button>
            </div>
            <div ref={moveListRef} className="replay-moves">
              {moves.length === 0 ? (
                <p>La partida aún no tiene movimientos.</p>
              ) : (
                moves.map((move) => (
                  <button
                    ref={move.ply === ply ? selectedMoveRef : undefined}
                    key={move.ply}
                    type="button"
                    className={move.ply === ply ? "active" : ""}
                    aria-current={move.ply === ply ? "step" : undefined}
                    onClick={() => setPly(move.ply)}
                  >
                    <small>{move.ply}.</small> {move.san}
                  </button>
                ))
              )}
            </div>
          </section>
          <section className="game-side-tabpanel game-information-tab" role="tabpanel" hidden={sidePanelTab !== "info"} aria-label="Información de la partida observada">
            <header><h2>Información</h2><small>Partida de torneo en modo espectador.</small></header>
            <dl className="game-tab-details">
              <div><dt>Blancas</dt><dd>{game.whiteName}</dd></div>
              <div><dt>Negras</dt><dd>{game.blackName}</dd></div>
              <div><dt>Variante</dt><dd>{game.variant}</dd></div>
              <div><dt>Modalidad</dt><dd>{game.timeControl}</dd></div>
              <div><dt>Estado</dt><dd>{game.status}</dd></div>
              <div><dt>Resultado</dt><dd>{game.result ?? "Pendiente"}</dd></div>
            </dl>
            <details className="position-details" open>
              <summary>PGN registrado</summary>
              <textarea readOnly value={game.pgn || "Sin movimientos"} />
            </details>
            <p className="replay-position-caption">El tablero, las jugadas y los relojes son de sólo lectura.</p>
            <Link className="button button-green" to={`/torneos/${tournamentId}`}>Volver al torneo</Link>
          </section>
          </div>
          </aside>
        </div>
      </main>
    </div>
  );
}
