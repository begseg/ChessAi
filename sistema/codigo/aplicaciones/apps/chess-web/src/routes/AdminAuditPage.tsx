import { useEffect, useState } from "react";
import { useFeedback } from "../components/FeedbackDialog";
import { apiClient } from "../infrastructure/http/apiClient";
import {
  BackofficePagination,
  useBackofficePagination,
} from "../components/Pagination";
import { BackofficeBulkArchiveButton } from "../components/BackofficeBulkArchiveButton";

type AuditEvent = {
  id: string;
  actorDisplayName: string;
  method: string;
  route: string;
  statusCode: number;
  decision: "Allowed" | "Denied";
  correlationId: string;
  occurredAtUtc: string;
};
type AuditPage = {
  items: AuditEvent[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
};
type RecordingRetentionEvent = {
  id: string;
  classroomRecordingId: string;
  classroomSessionId: string;
  fragmentCount: number;
  totalBytes: number;
  expiredAtUtc: string;
  removedAtUtc: string;
};
type AuditFilters = {
  search: string;
  method: string;
  statusCode: string;
  decision: string;
};

const emptyAuditPage: AuditPage = {
  items: [],
  page: 1,
  pageSize: 25,
  totalCount: 0,
  totalPages: 0,
};
const formatDate = (value: string) => new Date(value).toLocaleString();

export function AdminAuditPage() {
  const feedback = useFeedback();
  const [search, setSearch] = useState("");
  const [method, setMethod] = useState("");
  const [statusCode, setStatusCode] = useState("");
  const [decision, setDecision] = useState("");
  const [page, setPage] = useState<AuditPage>(emptyAuditPage);
  const [retentionEvents, setRetentionEvents] = useState<
    RecordingRetentionEvent[]
  >([]);
  const [loading, setLoading] = useState(false);
  const [auditError, setAuditError] = useState(false);
  const [retentionError, setRetentionError] = useState(false);
  const retentionPagination = useBackofficePagination(retentionEvents);

  const load = async (
    requestedPage = 1,
    filters: AuditFilters = { search, method, statusCode, decision },
  ) => {
    if (loading) return;
    setLoading(true);
    setAuditError(false);
    setRetentionError(false);
    const query = new URLSearchParams({
      page: String(requestedPage),
      pageSize: "25",
    });
    if (filters.search.trim()) query.set("search", filters.search.trim());
    if (filters.method) query.set("method", filters.method);
    if (filters.statusCode.trim())
      query.set("statusCode", filters.statusCode.trim());
    if (filters.decision) query.set("decision", filters.decision);
    const [audit, retention] = await Promise.allSettled([
      apiClient.get<AuditPage>(`/admin/audit/search?${query}`),
      apiClient.get<RecordingRetentionEvent[]>(
        "/admin/audit/recording-retention?take=100",
      ),
    ]);
    if (audit.status === "fulfilled") setPage(audit.value.data);
    else {
      setAuditError(true);
      feedback.error(
        "No se pudo cargar la auditoría",
        "Verifica tus permisos de backoffice o vuelve a intentar la consulta.",
      );
    }
    if (retention.status === "fulfilled")
      setRetentionEvents(retention.value.data);
    else setRetentionError(true);
    setLoading(false);
  };

  useEffect(() => {
    void load();
  }, []);
  const clearFilters = () => {
    setSearch("");
    setMethod("");
    setStatusCode("");
    setDecision("");
  };
  const hasFilters = Boolean(search || method || statusCode || decision);

  return (
    <div className="workspace-page">
      <div className="page-container">
        <div className="workspace-heading">
          <span className="eyebrow">Auditoría</span>
          <h1>Operaciones y decisiones de acceso</h1>
          <p>
            Consulta de solo lectura para cambios administrativos y denegaciones
            relevantes. No contiene contraseñas, cuerpos, consultas, medios ni
            secretos.
          </p>
        </div>
        <section className="record-detail" aria-labelledby="audit-search-title">
          <div className="record-editor-heading">
            <div>
              <span>CONSULTA PROTEGIDA</span>
              <h2 id="audit-search-title">Eventos registrados</h2>
              <p>
                {page.totalCount.toLocaleString()} resultado
                {page.totalCount === 1 ? "" : "s"} para los filtros aplicados.
              </p>
            </div>
            <BackofficeBulkArchiveButton selectedCount={0} />
          </div>
          <form
            className="record-toolbar-actions"
            onSubmit={(event) => {
              event.preventDefault();
              void load(1);
            }}
          >
            <label className="record-search">
              Buscar
              <input
                value={search}
                onChange={(event) => setSearch(event.target.value)}
                placeholder="Usuario, ruta o correlación"
              />
            </label>
            <label className="record-search">
              Método
              <select
                value={method}
                onChange={(event) => setMethod(event.target.value)}
              >
                <option value="">Todos</option>
                <option>GET</option>
                <option>POST</option>
                <option>PUT</option>
                <option>PATCH</option>
                <option>DELETE</option>
              </select>
            </label>
            <label className="record-search">
              Decisión
              <select
                value={decision}
                onChange={(event) => setDecision(event.target.value)}
              >
                <option value="">Todas</option>
                <option value="Allowed">Permitida</option>
                <option value="Denied">Denegada</option>
              </select>
            </label>
            <label className="record-search">
              Estado HTTP
              <input
                value={statusCode}
                inputMode="numeric"
                pattern="[0-9]{3}"
                maxLength={3}
                placeholder="403"
                onChange={(event) =>
                  setStatusCode(event.target.value.replace(/[^0-9]/g, ""))
                }
              />
            </label>
            <button
              className="button button-ghost button-small"
              type="submit"
              disabled={loading}
            >
              {loading ? "Consultando…" : "Buscar"}
            </button>
            {hasFilters && (
              <button
                className="button button-ghost button-small"
                type="button"
                disabled={loading}
                onClick={() => {
                  clearFilters();
                  void load(1, {
                    search: "",
                    method: "",
                    statusCode: "",
                    decision: "",
                  });
                }}
              >
                Limpiar filtros
              </button>
            )}
            <button
              className="button button-ghost button-small"
              type="button"
              disabled={loading}
              onClick={() => void load(page.page)}
            >
              Actualizar
            </button>
          </form>
          {auditError ? (
            <div className="table-empty" role="alert">
              <p>No se pudo consultar los eventos de auditoría.</p>
              <button
                className="button button-small button-green"
                type="button"
                onClick={() => void load(page.page)}
              >
                Reintentar
              </button>
            </div>
          ) : loading ? (
            <p role="status">Consultando eventos de auditoría…</p>
          ) : page.items.length === 0 ? (
            <p>Aún no hay operaciones auditadas con estos filtros.</p>
          ) : (
            <>
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Fecha</th>
                      <th>Usuario</th>
                      <th>Operación</th>
                      <th>Decisión</th>
                      <th>Resultado</th>
                      <th>Correlación</th>
                    </tr>
                  </thead>
                  <tbody>
                    {page.items.map((event) => (
                      <tr key={event.id}>
                        <td>{formatDate(event.occurredAtUtc)}</td>
                        <td>
                          {event.actorDisplayName || "Usuario no disponible"}
                        </td>
                        <td>
                          {event.method} {event.route}
                        </td>
                        <td>
                          <span
                            className={
                              event.decision === "Denied"
                                ? "status-inactive"
                                : "status-active"
                            }
                          >
                            {event.decision === "Denied"
                              ? "Denegada"
                              : "Permitida"}
                          </span>
                        </td>
                        <td>{event.statusCode}</td>
                        <td>
                          <code>{event.correlationId}</code>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
              <BackofficePagination
                page={page.page}
                pageCount={Math.max(page.totalPages, 1)}
                total={page.totalCount}
                pageSize={page.pageSize}
                setPage={(nextPage) => void load(nextPage)}
                label="eventos de auditoría"
              />
            </>
          )}
        </section>
        <section className="record-detail" aria-labelledby="retention-title">
          <div className="record-editor-heading">
            <h2 id="retention-title">Retención automática de capturas</h2>
            <BackofficeBulkArchiveButton selectedCount={0} />
          </div>
          <p>
            Registros técnicos de eliminación por vencimiento; no contienen
            video ni fragmentos y no se pueden modificar desde esta pantalla.
          </p>
          {retentionError ? (
            <div className="table-empty" role="alert">
              <p>No se pudo cargar la evidencia de retención.</p>
              <button
                className="button button-small button-green"
                type="button"
                onClick={() => void load(page.page)}
              >
                Reintentar
              </button>
            </div>
          ) : retentionEvents.length === 0 ? (
            <p>Aún no hay capturas vencidas eliminadas.</p>
          ) : (
            <>
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Eliminada</th>
                      <th>Sesión</th>
                      <th>Fragmentos</th>
                      <th>Tamaño</th>
                      <th>Venció</th>
                    </tr>
                  </thead>
                  <tbody>
                    {retentionPagination.pageItems.map((event) => (
                      <tr key={event.id}>
                        <td>{formatDate(event.removedAtUtc)}</td>
                        <td>
                          <code>{event.classroomSessionId}</code>
                        </td>
                        <td>{event.fragmentCount}</td>
                        <td>{event.totalBytes.toLocaleString()} bytes</td>
                        <td>{formatDate(event.expiredAtUtc)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
              <BackofficePagination
                {...retentionPagination}
                label="retenciones"
              />
            </>
          )}
        </section>
      </div>
    </div>
  );
}
