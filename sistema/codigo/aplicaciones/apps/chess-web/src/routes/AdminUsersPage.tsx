import { useCallback, useEffect, useState } from "react";
import { apiClient } from "../infrastructure/http/apiClient";
import { useFeedback } from "../components/FeedbackDialog";
import { AdminRecordDetailPage } from "../components/AdminRecordDetailPage";
import { BackofficeBulkArchiveButton } from "../components/BackofficeBulkArchiveButton";
import {
  BackofficeDataGrid,
  type BackofficeGridColumn,
} from "../components/BackofficeDataGrid";
import { useAppSelector } from "../app/hooks";
import { canPerformBackofficeAction } from "../features/auth/backofficeActionAccess";

interface AdminUser {
  id: string;
  email: string;
  displayName: string;
  isActive: boolean;
  roles: string[];
  createdAtUtc: string;
  userName?: string;
  avatarUrl?: string | null;
  isEmailConfirmed?: boolean;
  lastLoginAtUtc?: string | null;
}
interface AdminUserPage {
  items: AdminUser[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}
const roles = [
  { value: "General", label: "General (base)" },
  { value: "Student", label: "Alumno" },
  { value: "Teacher", label: "Docente" },
  { value: "AcademyOwner", label: "Propietario de academia" },
  { value: "OperationsAssistant", label: "Asistente operativo" },
  { value: "Architect", label: "Arquitecto" },
  { value: "Administrator", label: "Administrador" },
];

export function AdminUsersPage() {
  const feedback = useFeedback();
  const currentRoles = useAppSelector((state) => state.auth.user?.roles);
  const canManageUsers = canPerformBackofficeAction(
    currentRoles,
    "UserAdministration",
    "Edit",
  );
  const [result, setResult] = useState<AdminUserPage>({
    items: [],
    page: 1,
    pageSize: 25,
    totalCount: 0,
    totalPages: 0,
  });
  const [search, setSearch] = useState("");
  const [draftSearch, setDraftSearch] = useState("");
  const [role, setRole] = useState("");
  const [active, setActive] = useState("");
  const [sort, setSort] = useState("created_desc");
  const [loading, setLoading] = useState(true);
  const [selected, setSelected] = useState<AdminUser | null>(null);
  const [rolesDraft, setRolesDraft] = useState<string[]>([]);
  const [rolesAcknowledged, setRolesAcknowledged] = useState(false);
  const [deactivationReason, setDeactivationReason] = useState("");
  const [reactivateAtUtc, setReactivateAtUtc] = useState("");
  const [selectedIds, setSelectedIds] = useState<string[]>([]);
  const [archiving, setArchiving] = useState(false);
  const date = (value: string) =>
    new Intl.DateTimeFormat("es-PE", {
      dateStyle: "medium",
      timeStyle: "short",
    }).format(new Date(value));
  const params = (page: number) => {
    const query = new URLSearchParams({
      page: String(page),
      pageSize: String(result.pageSize),
      sort,
    });
    if (search) query.set("search", search);
    if (role) query.set("role", role);
    if (active) query.set("active", active);
    return query;
  };
  const load = useCallback(
    async (page = 1) => {
      setLoading(true);
      try {
        setResult(
          (
            await apiClient.get<AdminUserPage>(
              `/admin/users?${params(page).toString()}`,
            )
          ).data,
        );
      } catch {
        feedback.error(
          "No se pudo cargar",
          "No se pudo consultar el registro de usuarios.",
        );
      } finally {
        setLoading(false);
      }
      // params depends only on controlled filters; it stays local to this protected screen.
      // eslint-disable-next-line react-hooks/exhaustive-deps
    },
    [search, role, active, sort, result.pageSize, feedback],
  );
  useEffect(() => {
    void load(1);
  }, [load]);
  const updateSelected = (updated: AdminUser) => {
    setSelected(updated);
    setResult((current) => ({
      ...current,
      items: current.items.map((user) =>
        user.id === updated.id ? updated : user,
      ),
    }));
  };
  const exportUsers = async () => {
    try {
      const response = await apiClient.get(
        `/admin/users/export?${params(1).toString()}`,
        { responseType: "blob" },
      );
      const url = URL.createObjectURL(response.data as Blob);
      const link = document.createElement("a");
      link.href = url;
      link.download = "usuarios-chessface.csv";
      link.click();
      URL.revokeObjectURL(url);
      feedback.success(
        "Exportación preparada",
        "Se descargó el listado filtrado de usuarios.",
      );
    } catch {
      feedback.error(
        "No se pudo exportar",
        "Inténtalo nuevamente o ajusta los filtros.",
      );
    }
  };
  const archiveSelected = async () => {
    const selectedUsers = result.items.filter(
      (user) => selectedIds.includes(user.id) && user.isActive,
    );
    if (
      !selectedUsers.length ||
      archiving ||
      !(await feedback.confirm(
        "¿Archivar usuarios seleccionados?",
        `${selectedUsers.length} cuenta(s) serán desactivadas y sus sesiones quedarán revocadas.`,
        { confirmLabel: "Archivar", cancelLabel: "Conservar" },
      ))
    )
      return;
    setArchiving(true);
    try {
      const results = await Promise.allSettled(
        selectedUsers.map(async (user) => {
          await apiClient.put(`/admin/users/${user.id}/status`, {
            isActive: false,
            reason: "Archivo masivo desde la grilla administrativa.",
            reactivateAtUtc: null,
          });
          return user.id;
        }),
      );
      const completed = results.flatMap((item) =>
        item.status === "fulfilled" ? [item.value] : [],
      );
      setSelectedIds((current) =>
        current.filter((id) => !completed.includes(id)),
      );
      await load(result.page);
      const failed = results.length - completed.length;
      if (failed)
        feedback.error(
          "Archivo masivo incompleto",
          `${completed.length} cuenta(s) archivadas y ${failed} rechazadas por protección o permisos.`,
        );
      else
        feedback.success(
          "Usuarios archivados",
          `${completed.length} cuenta(s) fueron desactivadas.`,
        );
    } finally {
      setArchiving(false);
    }
  };
  const columns: BackofficeGridColumn<AdminUser>[] = [
    {
      id: "user",
      title: "Usuario",
      render: (user) => (
        <span className="record-primary">
          {user.avatarUrl ? (
            <img className="record-logo" src={user.avatarUrl} alt="" />
          ) : (
            <span className="record-logo record-logo-empty">
              {user.displayName.slice(0, 1).toUpperCase()}
            </span>
          )}
          <span>
            <strong>{user.displayName}</strong>
            <small>
              {user.userName ? `@${user.userName} · ` : ""}
              {user.email}
            </small>
          </span>
        </span>
      ),
      sortValue: (user) => user.displayName,
    },
    {
      id: "roles",
      title: "Roles",
      render: (user) => user.roles.join(", ") || "Sin roles",
    },
    {
      id: "status",
      title: "Estado",
      render: (user) => (
        <span className={user.isActive ? "status-active" : "status-inactive"}>
          {user.isActive ? "Activo" : "Inactivo"}
        </span>
      ),
      sortValue: (user) => (user.isActive ? 0 : 1),
    },
    {
      id: "created",
      title: "Registro",
      render: (user) => date(user.createdAtUtc),
      sortValue: (user) => user.createdAtUtc,
    },
  ];
  if (selected)
    return (
      <AdminRecordDetailPage
        eyebrow="Detalle de usuario"
        title={selected.displayName}
        subtitle={selected.email}
        onBack={() => {
          setSelected(null);
          setRolesDraft([]);
          setRolesAcknowledged(false);
          setDeactivationReason("");
          setReactivateAtUtc("");
        }}
      >
        <section className="admin-panel">
          <dl className="record-detail-grid">
            <div>
              <dt>Usuario</dt>
              <dd>{selected.userName || "No registrado"}</dd>
            </div>
            <div>
              <dt>Estado</dt>
              <dd>{selected.isActive ? "Activo" : "Inactivo"}</dd>
            </div>
            <div>
              <dt>Correo</dt>
              <dd>{selected.email}</dd>
            </div>
            <div>
              <dt>Correo confirmado</dt>
              <dd>{selected.isEmailConfirmed ? "Confirmado" : "Pendiente"}</dd>
            </div>
            <div>
              <dt>Registro</dt>
              <dd>{date(selected.createdAtUtc)}</dd>
            </div>
            <div>
              <dt>Último acceso</dt>
              <dd>
                {selected.lastLoginAtUtc
                  ? date(selected.lastLoginAtUtc)
                  : "Sin acceso registrado"}
              </dd>
            </div>
            <div>
              <dt>Foto de perfil</dt>
              <dd>
                {selected.avatarUrl ? (
                  <img
                    className="record-logo"
                    src={selected.avatarUrl}
                    alt={`Foto de perfil de ${selected.displayName}`}
                  />
                ) : (
                  "No registrada"
                )}
              </dd>
            </div>
            <div className="record-detail-wide">
              <dt>Roles asignados</dt>
              <dd>{selected.roles.join(", ") || "Sin roles asignados"}</dd>
            </div>
          </dl>
        </section>
        {canManageUsers ? (
          <>
            <section className="admin-panel record-detail-children">
              <h2>Cuenta</h2>
              {selected.isActive && (
                <>
                  <label className="record-search">
                    Motivo de suspensión
                    <textarea
                      value={deactivationReason}
                      onChange={(event) =>
                        setDeactivationReason(event.target.value)
                      }
                      minLength={3}
                      maxLength={500}
                      required
                    />
                  </label>
                  <label className="record-search">
                    Reactivar automáticamente (opcional)
                    <input
                      type="datetime-local"
                      value={reactivateAtUtc}
                      onChange={(event) =>
                        setReactivateAtUtc(event.target.value)
                      }
                    />
                  </label>
                </>
              )}
              <button
                type="button"
                className="button button-small button-ghost"
                disabled={
                  selected.isActive && deactivationReason.trim().length < 3
                }
                onClick={() =>
                  void apiClient
                    .put<AdminUser>(
                      `/admin/users/${selected.id}/status`,
                      selected.isActive
                        ? {
                            isActive: false,
                            reason: deactivationReason.trim(),
                            reactivateAtUtc: reactivateAtUtc
                              ? new Date(reactivateAtUtc).toISOString()
                              : null,
                          }
                        : { isActive: true },
                    )
                    .then(({ data }) => {
                      updateSelected(data);
                      setDeactivationReason("");
                      setReactivateAtUtc("");
                      feedback.success(
                        data.isActive
                          ? "Cuenta activada"
                          : "Cuenta desactivada",
                        data.isActive
                          ? "La cuenta puede iniciar sesión nuevamente."
                          : "La causa quedó registrada, se emitió una notificación y sus sesiones fueron revocadas.",
                      );
                    })
                    .catch(() =>
                      feedback.error(
                        "No se pudo actualizar",
                        "Solo un administrador puede cambiar otra cuenta; indica un motivo válido y una vigencia futura.",
                      ),
                    )
                }
              >
                {selected.isActive ? "Desactivar cuenta" : "Activar cuenta"}
              </button>
            </section>
            <section className="admin-panel record-detail-children">
              <h2>Roles</h2>
              <p>
                El cambio revoca sesiones y accesos realtime del usuario. La
                cuenta siempre conservará los roles base Jugador y General, y
                debe permanecer al menos un administrador activo.
              </p>
              {roles.map((item) => (
                <label key={item.value}>
                  <input
                    type="checkbox"
                    disabled={
                      item.value === "Player" || item.value === "General"
                    }
                    checked={(rolesDraft.length
                      ? rolesDraft
                      : selected.roles
                    ).includes(item.value)}
                    onChange={(event) => {
                      setRolesAcknowledged(false);
                      setRolesDraft((current) => {
                        const source = current.length
                          ? current
                          : selected.roles;
                        return event.target.checked
                          ? [...source, item.value]
                          : source.filter((value) => value !== item.value);
                      });
                    }}
                  />{" "}
                  {item.label}
                </label>
              ))}
              <label className="preference-check">
                <input
                  type="checkbox"
                  checked={rolesAcknowledged}
                  onChange={(event) =>
                    setRolesAcknowledged(event.target.checked)
                  }
                />
                <span>
                  Confirmo que revisé el impacto de este cambio de roles.
                </span>
              </label>
              <div className="record-editor-actions">
                <button
                  type="button"
                  className="button button-green button-small"
                  disabled={!rolesAcknowledged}
                  onClick={() =>
                    void apiClient
                      .put<AdminUser>(`/admin/users/${selected.id}/roles`, {
                        roles: rolesDraft.length ? rolesDraft : selected.roles,
                      })
                      .then(({ data }) => {
                        updateSelected(data);
                        setRolesDraft([]);
                        setRolesAcknowledged(false);
                        feedback.success(
                          "Roles actualizados",
                          "La asignación quedó registrada y se revocaron accesos previos.",
                        );
                      })
                      .catch(() =>
                        feedback.error(
                          "No se pudo actualizar",
                          "Solo un administrador puede editar roles ajenos. Debe permanecer al menos un administrador activo.",
                        ),
                      )
                  }
                >
                  Guardar roles
                </button>
              </div>
            </section>
          </>
        ) : (
          <section className="admin-panel record-detail-children">
            <h2>Acceso de consulta</h2>
            <p>
              Tu permiso permite consultar y exportar el directorio. Los cambios
              de cuenta y roles requieren administración de usuarios.
            </p>
          </section>
        )}
      </AdminRecordDetailPage>
    );
  return (
    <div className="admin-page">
      <div className="admin-page-heading">
        <span>Identidad</span>
        <h1>Usuarios</h1>
        <p>
          Consulta las cuentas locales y sus roles mediante filtros procesados
          en el servidor.
        </p>
      </div>
      <section className="admin-panel record-toolbar">
        <div>
          <h2>Registro de usuarios</h2>
          <p>
            {result.totalCount} resultado(s) · página{" "}
            {result.totalPages ? result.page : 0} de {result.totalPages}
          </p>
        </div>
        <div className="record-toolbar-actions">
          <BackofficeBulkArchiveButton
            selectedCount={selectedIds.length}
            eligibleCount={
              result.items.filter(
                (user) => selectedIds.includes(user.id) && user.isActive,
              ).length
            }
            busy={archiving}
            onArchive={
              canManageUsers ? () => void archiveSelected() : undefined
            }
          />
          <label className="record-search">
            Buscar
            <input
              value={draftSearch}
              onChange={(event) => setDraftSearch(event.target.value)}
              onKeyDown={(event) => {
                if (event.key === "Enter") setSearch(draftSearch.trim());
              }}
              placeholder="Nombre o correo"
            />
          </label>
          <button
            type="button"
            className="button button-small button-ghost"
            onClick={() => setSearch(draftSearch.trim())}
          >
            Buscar
          </button>
          <button
            type="button"
            className="button button-small button-ghost"
            onClick={() => void exportUsers()}
          >
            Exportar CSV
          </button>
        </div>
      </section>
      <section className="admin-panel record-toolbar">
        <div className="record-toolbar-actions">
          <label className="record-search">
            Rol
            <select
              aria-label="Filtrar rol"
              value={role}
              onChange={(event) => setRole(event.target.value)}
            >
              <option value="">Todos</option>
              {roles.map((item) => (
                <option key={item.value} value={item.value}>
                  {item.label}
                </option>
              ))}
            </select>
          </label>
          <label className="record-search">
            Estado
            <select
              aria-label="Filtrar estado"
              value={active}
              onChange={(event) => setActive(event.target.value)}
            >
              <option value="">Todos</option>
              <option value="true">Activos</option>
              <option value="false">Inactivos</option>
            </select>
          </label>
          <label className="record-search">
            Orden
            <select
              aria-label="Ordenar usuarios"
              value={sort}
              onChange={(event) => setSort(event.target.value)}
            >
              <option value="created_desc">Más recientes</option>
              <option value="created_asc">Más antiguos</option>
              <option value="name_asc">Nombre A–Z</option>
              <option value="name_desc">Nombre Z–A</option>
            </select>
          </label>
        </div>
      </section>
      <section className="admin-panel record-grid-panel" aria-busy={loading}>
        <BackofficeDataGrid
          rows={result.items}
          columns={columns}
          rowKey={(user) => user.id}
          rowLabel={(user) => user.displayName}
          label="usuarios de esta página"
          emptyMessage="No hay usuarios que coincidan con los filtros."
          pageSize={1000}
          onRowActivate={setSelected}
          selectedKeys={selectedIds}
          onSelectedKeysChange={setSelectedIds}
          isRowSelectable={(user) => canManageUsers && user.isActive}
        />
        {result.totalPages > 1 && (
          <nav
            className="backoffice-pagination"
            aria-label="Paginación de usuarios"
          >
            <button
              className="button button-small button-ghost"
              type="button"
              disabled={result.page <= 1 || loading}
              onClick={() => void load(result.page - 1)}
            >
              Anterior
            </button>
            <strong>
              Página {result.page} de {result.totalPages}
            </strong>
            <button
              className="button button-small button-ghost"
              type="button"
              disabled={result.page >= result.totalPages || loading}
              onClick={() => void load(result.page + 1)}
            >
              Siguiente
            </button>
          </nav>
        )}
      </section>
    </div>
  );
}
