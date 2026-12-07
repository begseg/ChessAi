import { useCallback, useEffect, useState } from "react";
import { apiClient } from "../infrastructure/http/apiClient";
import { useFeedback } from "../components/FeedbackDialog";
import { BackofficeBulkArchiveButton } from "../components/BackofficeBulkArchiveButton";
import {
  BackofficeDataGrid,
  type BackofficeGridColumn,
} from "../components/BackofficeDataGrid";

type Game = {
  id: string;
  whitePlayerId: string;
  blackPlayerId: string;
  whitePlayerName: string;
  blackPlayerName: string;
  variant: string;
  timeControl: string;
  status: string;
  isClockPaused: boolean;
  clockPausedAtUtc: string | null;
  expectedPly: number;
  whiteTimeMs: number;
  blackTimeMs: number;
  result: string | null;
  createdAtUtc: string;
  startedAtUtc: string | null;
  finishedAtUtc: string | null;
  isTournamentGame: boolean;
  tournamentName: string | null;
  origin?: string;
  terminationReason?: string | null;
};
type Action = {
  id: string;
  action: string;
  reason: string;
  result: string | null;
  administratorName: string;
  createdAtUtc: string;
};
type Detail = {
  game: Game;
  initialFen: string;
  currentFen: string;
  pgn: string;
  moves: { ply: number; san: string; createdAtUtc: string }[];
  actions: Action[];
};
const date = (value: string | null) =>
  value ? new Date(value).toLocaleString("es-PE") : "—";
const clock = (milliseconds: number) =>
  `${Math.max(0, Math.floor(milliseconds / 60000))
    .toString()
    .padStart(2, "0")}:${Math.max(0, Math.floor(milliseconds / 1000) % 60)
    .toString()
    .padStart(2, "0")}`;

export function AdminGamesPage() {
  const feedback = useFeedback();
  const [items, setItems] = useState<Game[]>([]),
    [filter, setFilter] = useState(""),
    [status, setStatus] = useState("Active"),
    [selected, setSelected] = useState<Detail | null>(null);
  const load = useCallback(
    async () =>
      setItems(
        (
          await apiClient.get<{ items: Game[] }>("/admin/games", {
            params: {
              status: status === "all" ? undefined : status,
              search: filter || undefined,
              pageSize: 100,
            },
          })
        ).data.items,
      ),
    [filter, status],
  );
  useEffect(() => {
    void load().catch(() =>
      feedback.error(
        "No se pudieron cargar las partidas",
        "Verifica tu sesión administrativa e inténtalo nuevamente.",
      ),
    );
  }, [feedback, load]);
  const open = async (id: string) => {
    try {
      setSelected((await apiClient.get<Detail>(`/admin/games/${id}`)).data);
    } catch {
      feedback.error(
        "No se pudo abrir la partida",
        "La partida ya no está disponible.",
      );
    }
  };
  const columns: BackofficeGridColumn<Game>[] = [
    {
      id: "game",
      title: "Partida",
      render: (item) => (
        <span className="record-primary">
          <strong>
            {item.whitePlayerName} vs. {item.blackPlayerName}
          </strong>
          <small>
            {item.expectedPly} plies · {item.result ?? "sin resultado"}
          </small>
        </span>
      ),
      sortValue: (item) => `${item.whitePlayerName} ${item.blackPlayerName}`,
    },
    {
      id: "pace",
      title: "Ritmo",
      render: (item) => (
        <>
          {item.timeControl} · {item.variant}
        </>
      ),
      sortValue: (item) => item.timeControl,
    },
    {
      id: "status",
      title: "Estado",
      render: (item) => (
        <span
          className={
            item.status === "Active" ? "status-active" : "status-inactive"
          }
        >
          {item.isClockPaused ? "Pausada" : item.status}
        </span>
      ),
      sortValue: (item) => item.status,
    },
    {
      id: "clocks",
      title: "Relojes",
      render: (item) => (
        <>
          {clock(item.whiteTimeMs)} / {clock(item.blackTimeMs)}
        </>
      ),
    },
    {
      id: "origin",
      title: "Origen",
      render: (item) =>
        item.isTournamentGame
          ? (item.tournamentName ?? "Torneo")
          : item.origin || "Partida directa",
      sortValue: (item) => item.origin ?? "",
    },
    {
      id: "start",
      title: "Inicio",
      render: (item) => date(item.startedAtUtc ?? item.createdAtUtc),
      sortValue: (item) => item.startedAtUtc ?? item.createdAtUtc,
    },
  ];
  return (
    <section className="admin-page">
      <div className="admin-page-heading">
        <span>Consultas de juego</span>
        <h1>Partidas</h1>
        <p>
          Consulta partida, relojes, PGN, FEN, movimientos y trazabilidad sin
          alterar el resultado ni el tablero.
        </p>
      </div>
      <section className="admin-panel record-toolbar">
        <div>
          <h2>Historial de partidas</h2>
          <p>
            {items.filter((item) => item.status === "Active").length} activas ·{" "}
            {items.filter((item) => item.isClockPaused).length} pausadas
          </p>
        </div>
        <div className="catalog-actions">
          <BackofficeBulkArchiveButton selectedCount={0} />
          <label className="record-search">
            Buscar
            <input
              value={filter}
              onChange={(event) => setFilter(event.target.value)}
              placeholder="Jugadores, ritmo o variante"
            />
          </label>
          <label>
            Estado
            <select
              value={status}
              onChange={(event) => setStatus(event.target.value)}
            >
              <option value="Active">Activas</option>
              <option value="Finished">Finalizadas</option>
              <option value="Cancelled">Anuladas</option>
              <option value="all">Todas</option>
            </select>
          </label>
          <button
            type="button"
            className="button button-small button-ghost"
            onClick={() => void load()}
          >
            Actualizar
          </button>
        </div>
      </section>
      <section className="admin-panel record-grid-panel">
        <BackofficeDataGrid
          rows={items}
          columns={columns}
          rowKey={(item) => item.id}
          rowLabel={(item) =>
            `${item.whitePlayerName} contra ${item.blackPlayerName}`
          }
          label="partidas"
          emptyMessage="No hay partidas para el filtro seleccionado."
          initialSort={{ columnId: "start", direction: "descending" }}
          onRowActivate={(item) => void open(item.id)}
        />
      </section>
      {selected && (
        <section className="admin-panel record-detail">
          <div className="meeting-heading">
            <div>
              <span>Consulta de solo lectura</span>
              <h2>
                {selected.game.whitePlayerName} vs.{" "}
                {selected.game.blackPlayerName}
              </h2>
              <p>
                {selected.game.status} ·{" "}
                {selected.game.isClockPaused
                  ? `pausada desde ${date(selected.game.clockPausedAtUtc)}`
                  : "reloj operativo"}{" "}
                ·{" "}
                {selected.game.isTournamentGame
                  ? `torneo: ${selected.game.tournamentName}`
                  : selected.game.origin || "partida directa"}
              </p>
            </div>
            <button
              type="button"
              className="button button-small button-ghost"
              onClick={() => setSelected(null)}
            >
              Cerrar detalle
            </button>
          </div>
          <dl>
            <dt>Ritmo / variante</dt>
            <dd>
              {selected.game.timeControl} · {selected.game.variant}
            </dd>
            <dt>Origen</dt>
            <dd>{selected.game.origin || "Direct"}</dd>
            <dt>Inicio</dt>
            <dd>
              {date(selected.game.startedAtUtc ?? selected.game.createdAtUtc)}
            </dd>
            <dt>Fin</dt>
            <dd>{date(selected.game.finishedAtUtc)}</dd>
            <dt>Relojes</dt>
            <dd>
              Blancas {clock(selected.game.whiteTimeMs)} · Negras{" "}
              {clock(selected.game.blackTimeMs)}
            </dd>
            <dt>Resultado</dt>
            <dd>{selected.game.result ?? "Pendiente"}</dd>
            <dt>Motivo de fin</dt>
            <dd>{selected.game.terminationReason ?? "No finalizada"}</dd>
            <dt>FEN inicial</dt>
            <dd>
              <code>{selected.initialFen}</code>
            </dd>
            <dt>FEN actual</dt>
            <dd>
              <code>{selected.currentFen}</code>
            </dd>
            <dt>PGN</dt>
            <dd>
              <textarea readOnly value={selected.pgn || "Sin movimientos"} />
            </dd>
          </dl>
          <h3>Movimientos registrados</h3>
          <p>
            {selected.moves.length
              ? selected.moves
                  .map((move) => `${move.ply}. ${move.san}`)
                  .join(" ")
              : "Aún no se registran movimientos."}
          </p>
          <h3>Historial de arbitraje</h3>
          {selected.actions.length ? (
            <div className="record-grid-scroll">
              <table className="record-grid">
                <thead>
                  <tr>
                    <th>Fecha</th>
                    <th>Acción</th>
                    <th>Resultado</th>
                    <th>Administrador</th>
                    <th>Motivo</th>
                  </tr>
                </thead>
                <tbody>
                  {selected.actions.map((item) => (
                    <tr key={item.id}>
                      <td>{date(item.createdAtUtc)}</td>
                      <td>{item.action}</td>
                      <td>{item.result ?? "—"}</td>
                      <td>{item.administratorName}</td>
                      <td>{item.reason}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          ) : (
            <p>Sin decisiones administrativas.</p>
          )}
        </section>
      )}
    </section>
  );
}
