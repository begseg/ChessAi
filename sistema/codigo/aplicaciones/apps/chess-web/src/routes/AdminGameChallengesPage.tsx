import { useCallback, useEffect, useMemo, useState } from "react";
import { apiClient } from "../infrastructure/http/apiClient";
import { useFeedback } from "../components/FeedbackDialog";
import { BackofficeBulkArchiveButton } from "../components/BackofficeBulkArchiveButton";
import {
  BackofficeDataGrid,
  type BackofficeGridColumn,
} from "../components/BackofficeDataGrid";

type Challenge = {
  id: string;
  challengerName: string;
  opponentName: string;
  timeControl: string;
  variant: string;
  status: string;
  gameId: string | null;
  rematchOfGameId: string | null;
  createdAtUtc: string;
  expiresAtUtc: string;
  respondedAtUtc: string | null;
  administrativeCancellationReason: string | null;
  administrativelyCancelledByName: string | null;
  initialFen?: string | null;
};
const date = (value: string | null) =>
  value ? new Date(value).toLocaleString("es-PE") : "—";

export function AdminGameChallengesPage() {
  const feedback = useFeedback();
  const [items, setItems] = useState<Challenge[]>([]),
    [search, setSearch] = useState(""),
    [status, setStatus] = useState("all"),
    [variant, setVariant] = useState("all"),
    [day, setDay] = useState(""),
    [selected, setSelected] = useState<Challenge | null>(null);
  const load = useCallback(
    async () =>
      setItems(
        (await apiClient.get<Challenge[]>("/admin/game-challenges")).data,
      ),
    [],
  );
  useEffect(() => {
    void load().catch(() =>
      feedback.error(
        "No se pudieron cargar los desafíos",
        "Revisa tu sesión administrativa e inténtalo nuevamente.",
      ),
    );
  }, [feedback, load]);
  const variants = useMemo(
    () => [...new Set(items.map((item) => item.variant))].sort(),
    [items],
  );
  const rows = useMemo(
    () =>
      items.filter(
        (item) =>
          `${item.challengerName} ${item.opponentName} ${item.timeControl} ${item.variant} ${item.status}`
            .toLocaleLowerCase()
            .includes(search.toLocaleLowerCase()) &&
          (status === "all" || item.status === status) &&
          (variant === "all" || item.variant === variant) &&
          (!day || item.createdAtUtc.slice(0, 10) === day),
      ),
    [day, items, search, status, variant],
  );
  const columns: BackofficeGridColumn<Challenge>[] = [
    {
      id: "challenger",
      title: "Retador",
      render: (item) => <strong>{item.challengerName}</strong>,
      sortValue: (item) => item.challengerName,
    },
    {
      id: "opponent",
      title: "Rival",
      render: (item) => item.opponentName,
      sortValue: (item) => item.opponentName,
    },
    {
      id: "game",
      title: "Ritmo / variante",
      render: (item) => (
        <>
          {item.timeControl} · {item.variant}
        </>
      ),
    },
    {
      id: "status",
      title: "Estado",
      render: (item) => (
        <span
          className={
            item.status === "Pending" ? "status-active" : "status-inactive"
          }
        >
          {item.status}
        </span>
      ),
      sortValue: (item) => item.status,
    },
    {
      id: "created",
      title: "Creado / vence",
      render: (item) => (
        <small>
          {date(item.createdAtUtc)}
          <br />
          Vence: {date(item.expiresAtUtc)}
        </small>
      ),
      sortValue: (item) => item.createdAtUtc,
    },
  ];
  return (
    <section className="admin-page">
      <div className="admin-page-heading">
        <span>Consultas de juego</span>
        <h1>Desafíos</h1>
        <p>
          Consulta el historial sin alterar decisiones de jugadores. Crear,
          aceptar, rechazar y cancelar pertenecen al FrontOffice.
        </p>
      </div>
      <section className="admin-panel record-toolbar">
        <div>
          <h2>Historial de desafíos</h2>
          <p>
            {rows.length} visibles ·{" "}
            {items.filter((item) => item.status === "Pending").length}{" "}
            pendientes
          </p>
        </div>
        <div className="catalog-actions">
          <BackofficeBulkArchiveButton selectedCount={0} />
          <label className="record-search">
            Buscar
            <input
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              placeholder="Jugador, ritmo, variante o estado"
            />
          </label>
          <label>
            Estado
            <select value={status} onChange={(e) => setStatus(e.target.value)}>
              <option value="all">Todos</option>
              <option value="Pending">Pendiente</option>
              <option value="Accepted">Aceptado</option>
              <option value="Declined">Rechazado</option>
              <option value="Cancelled">Cancelado</option>
              <option value="Expired">Vencido</option>
            </select>
          </label>
          <label>
            Variante
            <select
              value={variant}
              onChange={(e) => setVariant(e.target.value)}
            >
              <option value="all">Todas</option>
              {variants.map((value) => (
                <option key={value}>{value}</option>
              ))}
            </select>
          </label>
          <label>
            Fecha
            <input
              aria-label="Fecha de creación"
              type="date"
              value={day}
              onChange={(e) => setDay(e.target.value)}
            />
          </label>
        </div>
      </section>
      <section className="admin-panel record-grid-panel">
        <BackofficeDataGrid
          rows={rows}
          columns={columns}
          rowKey={(item) => item.id}
          rowLabel={(item) =>
            `${item.challengerName} contra ${item.opponentName}`
          }
          label="desafíos"
          emptyMessage="No hay desafíos que coincidan con los filtros."
          initialSort={{ columnId: "created", direction: "descending" }}
          onRowActivate={setSelected}
        />
      </section>
      {selected && (
        <section className="admin-panel record-detail">
          <div className="meeting-heading">
            <div>
              <span>Consulta de solo lectura</span>
              <h2>Detalle del desafío</h2>
              <p>
                {selected.challengerName} vs. {selected.opponentName}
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
            <dt>Estado</dt>
            <dd>{selected.status}</dd>
            <dt>Ritmo / variante</dt>
            <dd>
              {selected.timeControl} · {selected.variant}
            </dd>
            <dt>Creado</dt>
            <dd>{date(selected.createdAtUtc)}</dd>
            <dt>Vencimiento</dt>
            <dd>{date(selected.expiresAtUtc)}</dd>
            <dt>Respuesta</dt>
            <dd>{date(selected.respondedAtUtc)}</dd>
            <dt>Partida asociada</dt>
            <dd>{selected.gameId ?? "—"}</dd>
            <dt>Revancha de</dt>
            <dd>{selected.rematchOfGameId ?? "—"}</dd>
            {selected.initialFen && (
              <>
                <dt>FEN inicial</dt>
                <dd className="record-detail-code">{selected.initialFen}</dd>
              </>
            )}
            {selected.administrativeCancellationReason && (
              <>
                <dt>Motivo administrativo histórico</dt>
                <dd>{selected.administrativeCancellationReason}</dd>
              </>
            )}
          </dl>
        </section>
      )}
    </section>
  );
}
