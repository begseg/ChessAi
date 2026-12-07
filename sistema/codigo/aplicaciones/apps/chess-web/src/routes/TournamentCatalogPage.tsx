import { useEffect, useMemo, useState } from "react";
import { useNavigate } from "react-router-dom";
import { useAppSelector } from "../app/hooks";
import { useFeedback } from "../components/FeedbackDialog";
import { apiClient } from "../infrastructure/http/apiClient";
import "./TournamentCatalogPage.css";

type Tournament = {
  id: string;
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
  isRegistered?: boolean;
  accessKind?: string | null;
};

const variantName = (value: string) =>
  ({
    standard: "Estándar",
    kingofthehill: "Rey de la colina",
    threecheck: "Tres jaques",
    chess960: "Ajedrez 960",
    blind: "Ajedrez ciego",
    ghost: "Ajedrez fantasma",
    handicap: "Handicap",
  })[value.toLowerCase()] ?? value;
const statusName = (value: string) =>
  ({
    Scheduled: "Programado",
    Running: "En progreso",
    Finished: "Finalizado",
    Cancelled: "Cancelado",
  })[value] ?? value;
const statusClass = (value: string) =>
  value === "Running"
    ? "estado-progreso"
    : value === "Scheduled"
      ? "estado-pendiente"
      : "estado-finalizado";
const pace = (item: Tournament) =>
  Math.floor(item.initialSeconds / 60) + " + " + item.incrementSeconds;
const dateOf = (value: string) =>
  new Date(value).toLocaleDateString("es-PE", {
    day: "2-digit",
    month: "2-digit",
    year: "numeric",
  });
const timeOf = (value: string) =>
  new Date(value).toLocaleTimeString("es-PE", {
    hour: "2-digit",
    minute: "2-digit",
    hour12: false,
  });

export function TournamentCatalogPage() {
  const user = useAppSelector((state) => state.auth.user);
  const feedback = useFeedback();
  const navigate = useNavigate();
  const [items, setItems] = useState<Tournament[]>([]);
  const [registered, setRegistered] = useState<string[]>([]);
  const [loading, setLoading] = useState(true);
  const [working, setWorking] = useState<string | null>(null);
  const [search, setSearch] = useState("");
  const [gameMode, setGameMode] = useState("");
  const [type, setType] = useState("");
  const [status, setStatus] = useState("");
  const [scope, setScope] = useState<"all" | "mine" | "history">("all");

  useEffect(() => {
    let mounted = true;
    Promise.all([
      apiClient.get<Tournament[]>("/public/tournaments"),
      user
        ? apiClient.get<Tournament[]>("/tournaments/mine")
        : Promise.resolve({ data: [] as Tournament[] }),
    ])
      .then(([publicResponse, mineResponse]) => {
        if (!mounted) return;
        const publicItems = Array.isArray(publicResponse.data)
          ? publicResponse.data
          : [];
        const mine = Array.isArray(mineResponse.data) ? mineResponse.data : [];
        const merged = new Map(publicItems.map((item) => [item.id, item]));
        mine.forEach((item) =>
          merged.set(item.id, { ...merged.get(item.id), ...item }),
        );
        setItems([...merged.values()]);
        setRegistered(
          mine.filter((item) => item.isRegistered).map((item) => item.id),
        );
      })
      .catch(() => {
        if (mounted)
          feedback.error(
            "No se pudieron cargar los torneos",
            "Intenta actualizar el listado en unos momentos.",
          );
      })
      .finally(() => {
        if (mounted) setLoading(false);
      });
    return () => {
      mounted = false;
    };
  }, [feedback, user]);

  const gameModes = useMemo(
    () => [...new Set(items.map((item) => item.gameMode))].sort(),
    [items],
  );
  const types = useMemo(
    () => [...new Set(items.map((item) => item.type))].sort(),
    [items],
  );
  const filtered = useMemo(
    () =>
      items
        .filter((item) => {
          const normalized = search.trim().toLocaleLowerCase("es-PE");
          const matchesScope =
            scope === "all"
              ? item.status !== "Finished"
              : scope === "mine"
                ? Boolean(item.accessKind || item.isRegistered)
                : item.status === "Finished";
          return (
            matchesScope &&
            (!normalized ||
              item.name.toLocaleLowerCase("es-PE").includes(normalized) ||
              item.code.toLocaleLowerCase("es-PE").includes(normalized)) &&
            (!gameMode || item.gameMode === gameMode) &&
            (!type || item.type === type) &&
            (!status || item.status === status)
          );
        })
        .sort(
          (left, right) =>
            Date.parse(right.startsAtUtc) - Date.parse(left.startsAtUtc),
        ),
    [gameMode, items, scope, search, status, type],
  );
  const available = items.filter(
    (item) => item.status !== "Finished" && item.status !== "Cancelled",
  ).length;
  const clear = () => {
    setSearch("");
    setGameMode("");
    setStatus("");
    setType("");
  };
  const changeRegistration = async (
    event: React.MouseEvent<HTMLButtonElement>,
    item: Tournament,
  ) => {
    event.stopPropagation();
    if (!user) {
      navigate("/login", { state: { from: "/torneos" } });
      return;
    }
    setWorking(item.id);
    const enrolled = registered.includes(item.id);
    try {
      const response = enrolled
        ? await apiClient.delete<{ registeredPlayers: number }>(
            "/tournaments/" + item.id + "/registrations/me",
          )
        : await apiClient.post<{ registeredPlayers: number }>(
            "/tournaments/" + item.id + "/registrations/me",
          );
      setRegistered((current) =>
        enrolled
          ? current.filter((id) => id !== item.id)
          : [...current, item.id],
      );
      setItems((current) =>
        current.map((candidate) =>
          candidate.id === item.id
            ? {
                ...candidate,
                registeredPlayers: response.data.registeredPlayers,
              }
            : candidate,
        ),
      );
      feedback.success(
        enrolled ? "Inscripción retirada" : "Inscripción confirmada",
        enrolled ? "Tu cupo fue liberado." : "Tu cupo está reservado.",
      );
    } catch (error) {
      const detail =
        typeof error === "object" && error !== null && "response" in error
          ? (error as { response?: { data?: { detail?: string } } }).response
              ?.data?.detail
          : undefined;
      feedback.error(
        enrolled ? "No se pudo salir del torneo" : "No se pudo unir al torneo",
        detail ?? "El estado del torneo pudo haber cambiado.",
      );
    } finally {
      setWorking(null);
    }
  };

  return (
    <main className="xt-tournament-page">
      <section className="xt-tournament-hero">
        <div>
          <span className="xt-tournament-eyebrow">Torneos ChessFace</span>
          <h1>Encuentra tu próximo reto</h1>
          <p>
            Explora torneos activos, revisa cupos y entra a la competencia que
            mejor encaje con tu ritmo de juego.
          </p>
        </div>
        <div className="xt-tournament-hero-card">
          <span>Ranking competitivo</span>
          <strong>Juega, sube y aprende</strong>
          <small>Blitz, rápido, clásico y arenas especiales</small>
        </div>
      </section>
      <section
        className="xt-tournament-summary"
        aria-label="Resumen de torneos"
      >
        <button
          type="button"
          className={scope === "all" ? "active" : ""}
          onClick={() => setScope("all")}
        >
          <span aria-hidden="true">♕</span>
          <div>
            <small>Disponibles</small>
            <strong>{available}</strong>
          </div>
        </button>
        <button
          type="button"
          className={scope === "mine" ? "active" : ""}
          onClick={() =>
            user
              ? setScope("mine")
              : navigate("/login", { state: { from: "/torneos" } })
          }
        >
          <span aria-hidden="true">♛</span>
          <div>
            <small>Mis torneos</small>
            <strong>
              {user
                ? items.filter((item) => item.accessKind || item.isRegistered)
                    .length
                : 0}
            </strong>
          </div>
        </button>
        <button
          type="button"
          className={scope === "history" ? "active" : ""}
          onClick={() => setScope("history")}
        >
          <span aria-hidden="true">⚑</span>
          <div>
            <small>Histórico</small>
            <strong>
              {items.filter((item) => item.status === "Finished").length}
            </strong>
          </div>
        </button>
      </section>
      <section
        className="xt-tournament-panel"
        id="buscador-y-tabla"
        aria-labelledby="tournaments-title"
      >
        <header className="xt-tournament-panel-head">
          <div>
            <span className="xt-tournament-eyebrow">Listado</span>
            <h2 id="tournaments-title">
              {scope === "mine"
                ? "Mis torneos"
                : scope === "history"
                  ? "Histórico de torneos"
                  : "Torneos disponibles"}
            </h2>
          </div>
        </header>
        <div className="filtros" role="search">
          <input
            id="buscador"
            aria-label="Buscar torneo"
            className="filtro-buscador"
            value={search}
            onChange={(event) => setSearch(event.target.value)}
            placeholder="Buscar por código o nombre..."
          />
          <select
            aria-label="Modalidad de torneo"
            className="filtro-select"
            value={gameMode}
            onChange={(event) => setGameMode(event.target.value)}
          >
            <option value="">Todas las modalidades</option>
            {gameModes.map((value) => (
              <option key={value} value={value}>
                {value}
              </option>
            ))}
          </select>
          <select
            aria-label="Estado de torneo"
            className="filtro-select"
            value={status}
            onChange={(event) => setStatus(event.target.value)}
          >
            <option value="">Todos los estados</option>
            {["Scheduled", "Running", "Finished", "Cancelled"].map((value) => (
              <option key={value} value={value}>
                {statusName(value)}
              </option>
            ))}
          </select>
          <select
            aria-label="Tipo de torneo"
            className="filtro-select"
            value={type}
            onChange={(event) => setType(event.target.value)}
          >
            <option value="">Todos los tipos</option>
            {types.map((value) => (
              <option key={value} value={value}>
                {value}
              </option>
            ))}
          </select>
          <button
            id="btnLimpiar"
            className="btn-limpiar"
            type="button"
            onClick={clear}
          >
            Limpiar
          </button>
        </div>
        {loading ? (
          <div className="tabla-loading" role="status">
            Cargando torneos...
          </div>
        ) : filtered.length === 0 ? (
          <div className="sin-resultados" role="status">
            No se encontraron torneos con los filtros seleccionados.
          </div>
        ) : (
          <table className="tabla-eventos">
            <thead>
              <tr>
                <th>Código</th>
                <th>Nombre</th>
                <th>Fecha</th>
                <th>Hora</th>
                <th>Variante</th>
                <th>Modalidad</th>
                <th>Ritmo</th>
                <th>Tipo</th>
                <th>Estado</th>
                <th>Jugadores</th>
                <th>
                  <span className="visually-hidden">Acción</span>
                </th>
              </tr>
            </thead>
            <tbody>
              {filtered.map((item) => {
                const enrolled = registered.includes(item.id);
                const finished =
                  item.status === "Finished" || item.status === "Cancelled";
                const full =
                  item.maximumPlayers > 0 &&
                  item.registeredPlayers >= item.maximumPlayers;
                return (
                  <tr
                    className="xt-list-tournaments-items"
                    key={item.id}
                    onClick={() => navigate(`/torneos/${item.id}`)}
                  >
                    <td data-label="Código">{item.code}</td>
                    <td data-label="Nombre" className="xt-torneo-nombre">
                      {item.name}
                      {item.visibility === "Private" && <span className="badge-privado">Privado</span>}
                    </td>
                    <td data-label="Fecha">{dateOf(item.startsAtUtc)}</td>
                    <td data-label="Hora">{timeOf(item.startsAtUtc)}</td>
                    <td data-label="Variante">{variantName(item.variant)}</td>
                    <td data-label="Modalidad">{item.gameMode}</td>
                    <td data-label="Ritmo">{pace(item)}</td>
                    <td data-label="Tipo">{item.type}</td>
                    <td data-label="Estado">
                      <span
                        className={"badge-estado " + statusClass(item.status)}
                      >
                        {statusName(item.status)}
                      </span>
                    </td>
                    <td data-label="Jugadores" className="text-center">
                      {item.maximumPlayers > 0
                        ? `${item.registeredPlayers} / ${item.maximumPlayers}`
                        : item.registeredPlayers}
                    </td>
                    <td data-label="Acción" className="text-center">
                      {enrolled ? (
                        <div className="xt-torneo-actions">
                          <span className="badge-inscrito">Inscrito</span>
                          {!finished && (
                            <button
                              className="btn-salir-torneo-list"
                              type="button"
                              title="Salir del torneo"
                              aria-label="Salir del torneo"
                              disabled={working === item.id}
                              onClick={(event) =>
                                void changeRegistration(event, item)
                              }
                            >
                              ×
                            </button>
                          )}
                        </div>
                      ) : finished ? (
                        <span className="badge-finalizado">Ver resultados</span>
                      ) : (
                        <button
                          className="btn-accion btn-unirse"
                          type="button"
                          disabled={working === item.id || full}
                          title={full ? "Cupo completo" : undefined}
                          onClick={(event) =>
                            void changeRegistration(event, item)
                          }
                        >
                          {working === item.id
                            ? "Uniendo..."
                            : full
                              ? "Cupo completo"
                              : "Unirse"}
                        </button>
                      )}
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        )}
      </section>
    </main>
  );
}
