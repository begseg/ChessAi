import { useEffect, useMemo, useState } from "react";
import { Link } from "react-router-dom";
import { useFeedback } from "../components/FeedbackDialog";
import { useAppSelector } from "../app/hooks";
import { apiClient } from "../infrastructure/http/apiClient";
import { paymentProofUrl } from "../features/payments/paymentProofUrl";
import { downloadPaymentReviewCsv } from "../features/payments/paymentReviewReport";
import { downloadSubscriptionCsv } from "../features/payments/subscriptionReport";
import { BackofficeBulkArchiveButton } from "../components/BackofficeBulkArchiveButton";
import {
  BackofficeDataGrid,
  type BackofficeGridColumn,
} from "../components/BackofficeDataGrid";
import { AdminRecordDetailPage } from "../components/AdminRecordDetailPage";

type Payment = {
  id: string;
  academyName: string;
  enrollmentId: string;
  studentName: string;
  studentEmail: string;
  offeringName: string;
  amount: number;
  reference: string;
  proofUrl?: string;
  hasManagedProof?: boolean;
  status: string;
  reviewNote: string;
  submittedAtUtc: string;
  reviewedAtUtc?: string;
  reviewedByName?: string;
  availableSessions?: number;
};
type Subscription = {
  id: string;
  academyName: string;
  enrollmentId: string;
  studentName: string;
  studentEmail: string;
  offeringName: string;
  amount: number;
  frequency: number;
  frequencyUnit: string;
  status: string;
  createdAtUtc: string;
  updatedAtUtc?: string;
  cancelledAtUtc?: string;
  cancellationNote?: string;
  cancelledByName?: string;
  canCancelLocally?: boolean;
};
const statusLabel = (value: string) =>
  ({
    Submitted: "En revisión",
    Approved: "Aprobado",
    Rejected: "Observado",
    PendingProvider: "Pendiente de proveedor",
    PendingAuthorization: "Pendiente de autorización",
    Active: "Activa",
    Paused: "Pausada",
    Cancelled: "Cancelada",
    Expired: "Vencida",
  })[value] ?? value;

export function AdminPaymentsPage({
  readOnly = false,
}: {
  readOnly?: boolean;
}) {
  const feedback = useFeedback();
  const isAdministrator = useAppSelector(
    (state) =>
      state.auth.user?.roles.some(
        (role) => role === "Administrator" || role === "Architect",
      ) ?? false,
  );
  const [items, setItems] = useState<Payment[]>([]);
  const [subscriptions, setSubscriptions] = useState<Subscription[]>([]);
  const [selected, setSelected] = useState<Payment | null>(null);
  const [selectedSubscription, setSelectedSubscription] =
    useState<Subscription | null>(null);
  const [note, setNote] = useState("");
  const [subscriptionCancellationNote, setSubscriptionCancellationNote] =
    useState("");
  const [workingAction, setWorkingAction] = useState<
    "review" | "cancel-subscription" | null
  >(null);
  const [filter, setFilter] = useState("");
  const [statusFilter, setStatusFilter] = useState("");
  const load = async () => {
    const [payments, recurring] = await Promise.all([
      apiClient.get<Payment[]>("/admin/payments"),
      apiClient.get<Subscription[]>("/admin/payments/subscriptions"),
    ]);
    setItems(payments.data);
    setSubscriptions(recurring.data);
  };
  useEffect(() => {
    void load().catch(() =>
      feedback.error(
        "No se pudieron cargar las cobranzas",
        isAdministrator
          ? "Verifica tu acceso administrativo."
          : "Verifica que tengas acceso a la academia.",
      ),
    );
  }, [feedback, isAdministrator]);
  const matches = (value: string, status: string) =>
    (statusFilter === "" || status === statusFilter) &&
    value
      .toLocaleLowerCase("es-PE")
      .includes(filter.trim().toLocaleLowerCase("es-PE"));
  const visiblePayments = useMemo(
    () =>
      items.filter((item) =>
        matches(
          `${item.studentName} ${item.studentEmail} ${item.academyName} ${item.offeringName} ${item.reference} ${item.status}`,
          item.status,
        ),
      ),
    [filter, items, statusFilter],
  );
  const visibleSubscriptions = useMemo(
    () =>
      subscriptions.filter((item) =>
        matches(
          `${item.studentName} ${item.studentEmail} ${item.academyName} ${item.offeringName} ${item.status}`,
          item.status,
        ),
      ),
    [filter, statusFilter, subscriptions],
  );
  const paymentColumns: BackofficeGridColumn<Payment>[] = [
    {
      id: "student",
      title: "Alumno",
      render: (item) => (
        <span className="record-primary">
          <strong>{item.studentName}</strong>
          <small>{item.studentEmail}</small>
        </span>
      ),
      sortValue: (item) => item.studentName,
    },
    {
      id: "concept",
      title: "Concepto",
      render: (item) => (
        <span className="record-primary">
          <strong>{item.academyName}</strong>
          <small>Cobranza de {item.offeringName}</small>
        </span>
      ),
      sortValue: (item) => `${item.academyName} ${item.offeringName}`,
    },
    {
      id: "amount",
      title: "Monto",
      render: (item) => `S/ ${item.amount.toFixed(2)}`,
      sortValue: (item) => item.amount,
    },
    {
      id: "sessions",
      title: "Sesiones",
      render: (item) => item.availableSessions ?? 0,
      sortValue: (item) => item.availableSessions ?? 0,
    },
    {
      id: "reference",
      title: "Referencia",
      render: (item) => item.reference,
      sortValue: (item) => item.reference,
    },
    {
      id: "submitted",
      title: "Enviado",
      render: (item) =>
        new Date(item.submittedAtUtc).toLocaleDateString("es-PE"),
      sortValue: (item) => item.submittedAtUtc,
    },
    {
      id: "status",
      title: "Estado",
      render: (item) => statusLabel(item.status),
      sortValue: (item) => item.status,
    },
  ];
  const subscriptionColumns: BackofficeGridColumn<Subscription>[] = [
    {
      id: "student",
      title: "Alumno",
      render: (item) => (
        <span className="record-primary">
          <strong>{item.studentName}</strong>
          <small>{item.studentEmail}</small>
        </span>
      ),
      sortValue: (item) => item.studentName,
    },
    {
      id: "offering",
      title: "Oferta",
      render: (item) => (
        <span className="record-primary">
          <strong>{item.academyName}</strong>
          <small>{item.offeringName}</small>
        </span>
      ),
      sortValue: (item) => `${item.academyName} ${item.offeringName}`,
    },
    {
      id: "amount",
      title: "Monto",
      render: (item) => `S/ ${item.amount.toFixed(2)}`,
      sortValue: (item) => item.amount,
    },
    {
      id: "frequency",
      title: "Periodicidad",
      render: (item) =>
        `Cada ${item.frequency} ${item.frequencyUnit === "Months" ? "mes(es)" : "día(s)"}`,
    },
    {
      id: "status",
      title: "Estado",
      render: (item) => item.status,
      sortValue: (item) => item.status,
    },
  ];
  const review = async (approve: boolean) => {
    if (!selected) return;
    if (!approve && note.trim().length === 0) {
      feedback.error(
        "Indica la observación",
        "Explica al alumno qué debe corregir antes de observar su pago.",
      );
      return;
    }
    const confirmed = await feedback.confirm(
      approve ? "¿Aprobar este pago?" : "¿Observar este pago?",
      approve
        ? "La matrícula se activará y el alumno recibirá una notificación."
        : "La matrícula continuará pendiente y el alumno podrá corregir su referencia.",
      {
        confirmLabel: approve ? "Aprobar y activar" : "Observar pago",
        cancelLabel: "Volver",
      },
    );
    if (!confirmed) return;
    setWorkingAction("review");
    try {
      const updated = (
        await apiClient.put<Payment>(`/admin/payments/${selected.id}/review`, {
          approve,
          note: note || null,
        })
      ).data;
      setSelected(updated);
      setNote("");
      await load();
      feedback.success(
        approve ? "Pago aprobado" : "Pago observado",
        approve
          ? "La matrícula fue activada y se notificó al alumno."
          : "El alumno puede reenviar su referencia de pago.",
      );
    } catch {
      feedback.error(
        "No se pudo revisar el pago",
        isAdministrator
          ? "Verifica que el cobro siga pendiente y vuelve a intentarlo."
          : "Solo se revisan pagos pendientes de una academia de tu propiedad.",
      );
    } finally {
      setWorkingAction(null);
    }
  };
  const openManagedProof = async (payment: Payment) => {
    try {
      const response = await apiClient.get<Blob>(
        `/admin/payments/${payment.id}/proof`,
        { responseType: "blob" },
      );
      const url = URL.createObjectURL(response.data);
      window.open(url, "_blank", "noopener,noreferrer");
      window.setTimeout(() => URL.revokeObjectURL(url), 60_000);
    } catch {
      feedback.error(
        "No se pudo abrir el comprobante",
        "Verifica que el archivo siga disponible y que tengas acceso a esta academia.",
      );
    }
  };
  const cancelSubscription = async () => {
    if (!selectedSubscription) return;
    if (subscriptionCancellationNote.trim().length < 3) {
      feedback.error(
        "Indica el motivo de cancelación",
        "Registra un motivo de al menos tres caracteres antes de cancelar la intención local.",
      );
      return;
    }
    if (workingAction) return;
    const confirmed = await feedback.confirm(
      "¿Cancelar suscripción local?",
      "Se cancelará la intención local y se liberará el cupo; no se ejecutará un cobro externo.",
      { confirmLabel: "Cancelar suscripción", cancelLabel: "Volver" },
    );
    if (!confirmed) return;
    setWorkingAction("cancel-subscription");
    try {
      const updated = (
        await apiClient.put<Subscription>(
          `/admin/payments/subscriptions/${selectedSubscription.id}/cancel`,
          { note: subscriptionCancellationNote },
        )
      ).data;
      setSelectedSubscription(updated);
      setSubscriptionCancellationNote("");
      await load();
      feedback.success(
        "Suscripción local cancelada",
        "La matrícula pendiente fue cancelada y el cupo quedó disponible. No se realizó ningún cobro.",
      );
    } catch {
      feedback.error(
        "No se pudo cancelar la suscripción",
        "Solo se puede cancelar una intención local antes de registrar un proveedor y mientras la matrícula esté pendiente.",
      );
    } finally {
      setWorkingAction(null);
    }
  };
  if (selected)
    return (
      <AdminRecordDetailPage
        eyebrow="Detalle de cobranza"
        title={selected.studentName}
        subtitle={`${selected.offeringName} · S/ ${selected.amount.toFixed(2)}`}
        onBack={() => {
          setSelected(null);
          setNote("");
        }}
      >
        <section className="admin-panel">
          <dl className="record-detail-grid">
            <div>
              <dt>Academia</dt>
              <dd>{selected.academyName}</dd>
            </div>
            <div>
              <dt>Estado</dt>
              <dd>{statusLabel(selected.status)}</dd>
            </div>
            <div>
              <dt>Concepto</dt>
              <dd>Cobranza de {selected.offeringName}</dd>
            </div>
            <div>
              <dt>Monto</dt>
              <dd>S/ {selected.amount.toFixed(2)}</dd>
            </div>
            <div>
              <dt>Referencia</dt>
              <dd>{selected.reference}</dd>
            </div>
            <div>
              <dt>Sesiones disponibles</dt>
              <dd>{selected.availableSessions ?? 0}</dd>
            </div>
            <div>
              <dt>Enviado</dt>
              <dd>
                {new Date(selected.submittedAtUtc).toLocaleString("es-PE")}
              </dd>
            </div>
            {selected.reviewedAtUtc && (
              <>
                <div>
                  <dt>Revisado</dt>
                  <dd>
                    {new Date(selected.reviewedAtUtc).toLocaleString("es-PE")}
                  </dd>
                </div>
                <div>
                  <dt>Revisor</dt>
                  <dd>
                    {selected.reviewedByName ||
                      "Registro histórico sin nombre de revisor"}
                  </dd>
                </div>
              </>
            )}
            <div className="record-detail-wide">
              <dt>Comprobante</dt>
              <dd>
                {selected.hasManagedProof ? (
                  <button
                    type="button"
                    className="button button-small button-ghost"
                    onClick={() => void openManagedProof(selected)}
                  >
                    Abrir comprobante privado
                  </button>
                ) : paymentProofUrl(selected.proofUrl) ? (
                  <a
                    href={paymentProofUrl(selected.proofUrl)!}
                    target="_blank"
                    rel="noreferrer"
                  >
                    Abrir comprobante externo
                  </a>
                ) : (
                  "No se adjuntó comprobante."
                )}
              </dd>
            </div>
            {selected.reviewNote && (
              <div className="record-detail-wide">
                <dt>Observación</dt>
                <dd>{selected.reviewNote}</dd>
              </div>
            )}
          </dl>
        </section>
        {!readOnly && selected.status === "Submitted" && (
          <section className="admin-panel record-detail-children">
            <h2>Revisión de pago</h2>
            <div className="admin-form">
              <label>
                Nota de revisión
                <textarea
                  disabled={workingAction !== null}
                  value={note}
                  maxLength={1000}
                  onChange={(event) => setNote(event.target.value)}
                  placeholder="Opcional al aprobar; obligatoria al observar."
                />
              </label>
              <div className="record-drawer-actions">
                <button
                  type="button"
                  disabled={workingAction !== null}
                  className="button button-ghost"
                  onClick={() => void review(false)}
                >
                  {workingAction === "review" ? "Procesando…" : "Observar pago"}
                </button>
                <button
                  type="button"
                  disabled={workingAction !== null}
                  className="button button-green"
                  onClick={() => void review(true)}
                >
                  {workingAction === "review"
                    ? "Procesando…"
                    : "Aprobar y activar"}
                </button>
              </div>
            </div>
          </section>
        )}
      </AdminRecordDetailPage>
    );
  if (selectedSubscription)
    return (
      <AdminRecordDetailPage
        eyebrow="Detalle de suscripción"
        title={selectedSubscription.studentName}
        subtitle={`${selectedSubscription.offeringName} · S/ ${selectedSubscription.amount.toFixed(2)}`}
        onBack={() => {
          setSelectedSubscription(null);
          setSubscriptionCancellationNote("");
        }}
      >
        <section className="admin-panel">
          <dl className="record-detail-grid">
            <div>
              <dt>Academia</dt>
              <dd>{selectedSubscription.academyName}</dd>
            </div>
            <div>
              <dt>Estado</dt>
              <dd>{selectedSubscription.status}</dd>
            </div>
            <div>
              <dt>Periodicidad</dt>
              <dd>
                Cada {selectedSubscription.frequency}{" "}
                {selectedSubscription.frequencyUnit === "Months"
                  ? "mes(es)"
                  : "día(s)"}
              </dd>
            </div>
            <div>
              <dt>Creada</dt>
              <dd>
                {new Date(selectedSubscription.createdAtUtc).toLocaleString(
                  "es-PE",
                )}
              </dd>
            </div>
            {selectedSubscription.cancelledAtUtc && (
              <>
                <div>
                  <dt>Cancelada</dt>
                  <dd>
                    {new Date(
                      selectedSubscription.cancelledAtUtc,
                    ).toLocaleString("es-PE")}
                  </dd>
                </div>
                <div>
                  <dt>Cancelada por</dt>
                  <dd>
                    {selectedSubscription.cancelledByName ||
                      "Alumno o registro histórico"}
                  </dd>
                </div>
              </>
            )}
            {selectedSubscription.cancellationNote && (
              <div className="record-detail-wide">
                <dt>Motivo</dt>
                <dd>{selectedSubscription.cancellationNote}</dd>
              </div>
            )}
            <div className="record-detail-wide">
              <dt>Operación pendiente</dt>
              <dd>
                El proveedor de pagos, sus webhooks firmados y las reglas de
                renovación deben aprobarse antes de activar o cobrar esta
                suscripción.
              </dd>
            </div>
          </dl>
        </section>
        {!readOnly && selectedSubscription.canCancelLocally && (
          <section className="admin-panel record-detail-children">
            <h2>Cancelar intención local</h2>
            <p>
              Solo cancela la suscripción antes de registrarla con un proveedor;
              también cancela la matrícula pendiente y no realiza cobros.
            </p>
            <div className="admin-form">
              <label>
                Motivo
                <textarea
                  disabled={workingAction !== null}
                  value={subscriptionCancellationNote}
                  maxLength={1000}
                  onChange={(event) =>
                    setSubscriptionCancellationNote(event.target.value)
                  }
                  placeholder="Motivo de cancelación"
                />
              </label>
              <div className="record-drawer-actions">
                <button
                  type="button"
                  disabled={workingAction !== null}
                  className="button button-ghost"
                  onClick={() => void cancelSubscription()}
                >
                  {workingAction === "cancel-subscription"
                    ? "Cancelando…"
                    : "Cancelar suscripción local"}
                </button>
              </div>
            </div>
          </section>
        )}
      </AdminRecordDetailPage>
    );
  return (
    <div className="admin-page">
      <div className="admin-page-heading">
        <span>{readOnly ? "Consultas" : "Operaciones"}</span>
        <h1>Cobranzas</h1>
        <p>
          {readOnly
            ? "Consulta de solo lectura de pagos manuales y suscripciones."
            : isAdministrator
              ? "Revisa pagos manuales y suscripciones de todas las academias."
              : "Revisa pagos manuales y suscripciones de las ofertas de tus academias."}
        </p>
        {isAdministrator && (
          <Link
            className="button button-ghost button-small"
            to="/admin/consultas/cobranzas/sandbox"
          >
            Sandbox local de pagos
          </Link>
        )}
      </div>
      <section className="admin-panel record-toolbar">
        <div>
          <h2>Filtros de operación</h2>
          <p>
            Los filtros se aplican solo a los registros ya autorizados para tu
            cuenta.
          </p>
        </div>
        <label className="record-search">
          Buscar
          <input
            value={filter}
            onChange={(event) => setFilter(event.target.value)}
            placeholder="Alumno, academia, oferta o referencia"
          />
        </label>
        <label>
          Estado
          <select
            aria-label="Filtrar por estado"
            value={statusFilter}
            onChange={(event) => setStatusFilter(event.target.value)}
          >
            <option value="">Todos</option>
            <option value="Submitted">Submitted</option>
            <option value="Approved">Approved</option>
            <option value="Rejected">Rejected</option>
            <option value="PendingProvider">PendingProvider</option>
            <option value="PendingAuthorization">PendingAuthorization</option>
            <option value="Active">Active</option>
            <option value="Paused">Paused</option>
            <option value="Cancelled">Cancelled</option>
            <option value="Expired">Expired</option>
          </select>
        </label>
      </section>
      <section className="admin-panel record-grid-panel">
        <div className="record-toolbar-actions">
          <h2>Pagos manuales</h2>
          <BackofficeBulkArchiveButton selectedCount={0} />
          {visiblePayments.length > 0 && (
            <button
              type="button"
              className="button button-ghost button-small"
              onClick={() => downloadPaymentReviewCsv(visiblePayments)}
            >
              Exportar CSV
            </button>
          )}
        </div>
        <BackofficeDataGrid
          rows={visiblePayments}
          columns={paymentColumns}
          rowKey={(item) => item.id}
          rowLabel={(item) => item.studentName}
          label="pagos manuales"
          emptyMessage="No hay cobranzas manuales que coincidan con el filtro."
          initialSort={{ columnId: "submitted", direction: "descending" }}
          onRowActivate={(item) => {
            setSelectedSubscription(null);
            setSelected(item);
            setNote("");
          }}
        />
      </section>
      <section className="admin-panel record-grid-panel">
        <div className="record-toolbar-actions">
          <h2>Suscripciones</h2>
          <BackofficeBulkArchiveButton selectedCount={0} />
          {visibleSubscriptions.length > 0 && (
            <button
              type="button"
              className="button button-ghost button-small"
              onClick={() => downloadSubscriptionCsv(visibleSubscriptions)}
            >
              Exportar CSV
            </button>
          )}
        </div>
        <p>
          Las suscripciones se muestran para seguimiento. No se activan ni
          cobran hasta que exista un proveedor aprobado.
        </p>
        <BackofficeDataGrid
          rows={visibleSubscriptions}
          columns={subscriptionColumns}
          rowKey={(item) => item.id}
          rowLabel={(item) => item.studentName}
          label="suscripciones"
          emptyMessage="No hay suscripciones que coincidan con el filtro."
          initialSort={{ columnId: "student" }}
          onRowActivate={(item) => {
            setSelected(null);
            setSelectedSubscription(item);
            setSubscriptionCancellationNote("");
          }}
        />
      </section>
    </div>
  );
}
