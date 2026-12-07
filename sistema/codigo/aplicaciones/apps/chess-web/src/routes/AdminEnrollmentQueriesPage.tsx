import { useEffect, useMemo, useState } from "react";
import { AdminRecordDetailPage } from "../components/AdminRecordDetailPage";
import { BackofficeBulkArchiveButton } from "../components/BackofficeBulkArchiveButton";
import {
  BackofficeDataGrid,
  type BackofficeGridColumn,
} from "../components/BackofficeDataGrid";
import { useFeedback } from "../components/FeedbackDialog";
import { apiClient } from "../infrastructure/http/apiClient";

type Enrollment = {
  id: string;
  academyName: string;
  offeringName: string;
  studentName: string;
  studentEmail: string;
  status: string;
  amount: number;
  availableSessions: number;
  createdAtUtc: string;
  paymentStatus?: string | null;
  paymentReference?: string | null;
  subscriptionStatus?: string | null;
};

export function AdminEnrollmentQueriesPage() {
  const feedback = useFeedback();
  const [items, setItems] = useState<Enrollment[]>([]);
  const [filter, setFilter] = useState("");
  const [status, setStatus] = useState("");
  const [selected, setSelected] = useState<Enrollment | null>(null);
  useEffect(() => {
    void apiClient
      .get<Enrollment[]>("/admin/enrollment-queries")
      .then((response) => setItems(response.data))
      .catch(() =>
        feedback.error(
          "No se pudieron cargar las inscripciones",
          "Verifica que tu cuenta tenga acceso de consulta administrativa.",
        ),
      );
  }, [feedback]);
  const visible = useMemo(
    () =>
      items.filter(
        (item) =>
          (status === "" || item.status === status) &&
          `${item.studentName} ${item.studentEmail} ${item.academyName} ${item.offeringName}`
            .toLocaleLowerCase("es-PE")
            .includes(filter.trim().toLocaleLowerCase("es-PE")),
      ),
    [filter, items, status],
  );
  const columns: BackofficeGridColumn<Enrollment>[] = [
    {
      id: "student",
      title: "Alumno",
      sortValue: (item) => item.studentName,
      render: (item) => (
        <>
          <strong>{item.studentName}</strong>
          <small>{item.studentEmail}</small>
        </>
      ),
    },
    {
      id: "offering",
      title: "Curso ofertado",
      sortValue: (item) => `${item.academyName} ${item.offeringName}`,
      render: (item) => (
        <>
          {item.academyName}
          <small>{item.offeringName}</small>
        </>
      ),
    },
    {
      id: "status",
      title: "Estado",
      sortValue: (item) => item.status,
      render: (item) => item.status,
    },
    {
      id: "amount",
      title: "Monto",
      sortValue: (item) => item.amount,
      render: (item) => <>S/ {item.amount.toFixed(2)}</>,
    },
    {
      id: "sessions",
      title: "Sesiones",
      sortValue: (item) => item.availableSessions,
      render: (item) => item.availableSessions,
    },
    {
      id: "payment",
      title: "Cobranza",
      sortValue: (item) => item.paymentStatus,
      render: (item) => (
        <>
          {item.paymentStatus ?? "—"}
          <small>{item.paymentReference || "Sin referencia"}</small>
        </>
      ),
    },
    {
      id: "subscription",
      title: "Suscripción",
      sortValue: (item) => item.subscriptionStatus,
      render: (item) => item.subscriptionStatus ?? "—",
    },
  ];
  if (selected)
    return (
      <AdminRecordDetailPage
        eyebrow="Consulta de inscripción"
        title={selected.studentName}
        subtitle={`${selected.academyName} · ${selected.offeringName}`}
        onBack={() => setSelected(null)}
      >
        <section className="admin-panel">
          <dl className="record-detail-grid">
            <div>
              <dt>Alumno</dt>
              <dd>
                {selected.studentName}
                <small>{selected.studentEmail}</small>
              </dd>
            </div>
            <div>
              <dt>Estado</dt>
              <dd>{selected.status}</dd>
            </div>
            <div>
              <dt>Academia</dt>
              <dd>{selected.academyName}</dd>
            </div>
            <div>
              <dt>Curso ofertado</dt>
              <dd>{selected.offeringName}</dd>
            </div>
            <div>
              <dt>Concepto de cobranza</dt>
              <dd>Cobranza de {selected.offeringName}</dd>
            </div>
            <div>
              <dt>Monto</dt>
              <dd>S/ {selected.amount.toFixed(2)}</dd>
            </div>
            <div>
              <dt>Sesiones disponibles</dt>
              <dd>{selected.availableSessions}</dd>
            </div>
            <div>
              <dt>Estado de cobranza</dt>
              <dd>{selected.paymentStatus ?? "Sin cobranza registrada"}</dd>
            </div>
            <div>
              <dt>Referencia</dt>
              <dd>
                {selected.paymentReference || "Sin referencia registrada"}
              </dd>
            </div>
            <div>
              <dt>Estado de suscripción</dt>
              <dd>
                {selected.subscriptionStatus ?? "Sin suscripción registrada"}
              </dd>
            </div>
            <div>
              <dt>Registrada</dt>
              <dd>{new Date(selected.createdAtUtc).toLocaleString("es-PE")}</dd>
            </div>
          </dl>
        </section>
        <section className="admin-panel record-detail-children">
          <h2>Cobranzas</h2>
          <p>
            Las cobranzas se revisan desde Consultas → Cobranzas. Esta consulta
            no permite modificar la matrícula ni el pago.
          </p>
        </section>
      </AdminRecordDetailPage>
    );
  return (
    <section className="admin-page">
      <div className="admin-page-heading">
        <span>Consultas</span>
        <h1>Inscripciones</h1>
        <p>
          Consulta de solo lectura de alumnos, ofertas, estado, sesiones y
          cobranzas asociadas.
        </p>
      </div>
      <section className="admin-panel record-toolbar">
        <div>
          <h2>Filtros</h2>
          <p>Los campos siguen la grilla legacy de inscripciones.</p>
        </div>
        <div className="record-toolbar-actions">
          <BackofficeBulkArchiveButton selectedCount={0} />
          <label className="record-search">
            Buscar
            <input
              value={filter}
              onChange={(event) => setFilter(event.target.value)}
              placeholder="Alumno, academia o curso ofertado"
            />
          </label>
          <label>
            Estado
            <select
              value={status}
              onChange={(event) => setStatus(event.target.value)}
            >
              <option value="">Todos</option>
              <option value="Pending">Pendiente</option>
              <option value="Active">Activa</option>
              <option value="Suspended">Suspendida</option>
              <option value="Completed">Completada</option>
              <option value="Cancelled">Cancelada</option>
            </select>
          </label>
        </div>
      </section>
      <section className="admin-panel record-grid-panel">
        <BackofficeDataGrid
          rows={visible}
          columns={columns}
          rowKey={(item) => item.id}
          label="inscripciones"
          emptyMessage="No hay inscripciones que coincidan con el filtro."
          initialSort={{ columnId: "student" }}
          onRowActivate={setSelected}
        />
      </section>
    </section>
  );
}
