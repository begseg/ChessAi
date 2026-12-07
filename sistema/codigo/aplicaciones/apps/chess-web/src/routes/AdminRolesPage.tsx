import { useEffect, useState } from "react";
import { AdminRecordDetailPage } from "../components/AdminRecordDetailPage";
import { BackofficeBulkArchiveButton } from "../components/BackofficeBulkArchiveButton";
import {
  BackofficeDataGrid,
  type BackofficeGridColumn,
} from "../components/BackofficeDataGrid";
import { useFeedback } from "../components/FeedbackDialog";
import { apiClient } from "../infrastructure/http/apiClient";

type AdminUser = {
  id: string;
  email: string;
  displayName: string;
  isActive: boolean;
  roles: string[];
  createdAtUtc: string;
};
type Role = {
  code: string;
  name: string;
  description: string;
  isBaseRole: boolean;
  memberCount: number;
};
type RoleDetail = Role & { members: AdminUser[]; accesses: string[] };
type UserPage = { items: AdminUser[] };

export function AdminRolesPage() {
  const feedback = useFeedback();
  const [roles, setRoles] = useState<Role[]>([]);
  const [selected, setSelected] = useState<RoleDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [memberSearch, setMemberSearch] = useState("");
  const [candidates, setCandidates] = useState<AdminUser[]>([]);
  const [selectedRoleIds, setSelectedRoleIds] = useState<string[]>([]);
  const [selectedMemberIds, setSelectedMemberIds] = useState<string[]>([]);
  const [archivingMembers, setArchivingMembers] = useState(false);

  const loadRoles = async () => {
    setLoading(true);
    try {
      setRoles((await apiClient.get<Role[]>("/admin/security/roles")).data);
    } catch {
      feedback.error(
        "No se pudo cargar",
        "No se pudo consultar el catálogo de roles.",
      );
    } finally {
      setLoading(false);
    }
  };
  const loadDetail = async (role: Role) => {
    try {
      setSelected(
        (
          await apiClient.get<RoleDetail>(
            `/admin/security/roles/${encodeURIComponent(role.code)}`,
          )
        ).data,
      );
    } catch {
      feedback.error(
        "No se pudo abrir",
        "No se pudo consultar el detalle del rol.",
      );
    }
  };
  useEffect(() => {
    void loadRoles();
  }, []);

  const refreshSelected = async () => {
    if (!selected) return;
    await loadDetail(selected);
    await loadRoles();
  };
  const searchCandidates = async () => {
    const search = memberSearch.trim();
    if (!search) {
      setCandidates([]);
      return;
    }
    try {
      setCandidates(
        (
          await apiClient.get<UserPage>(
            `/admin/users?search=${encodeURIComponent(search)}&page=1&pageSize=10&sort=name_asc`,
          )
        ).data.items,
      );
    } catch {
      feedback.error(
        "No se pudo buscar",
        "No se pudo consultar usuarios para este rol.",
      );
    }
  };
  const setMembership = async (user: AdminUser, isMember: boolean) => {
    if (!selected) return;
    try {
      await apiClient.put(
        `/admin/security/roles/${encodeURIComponent(selected.code)}/members/${user.id}`,
        { isMember },
      );
      feedback.success(
        isMember ? "Usuario agregado" : "Usuario retirado",
        `${user.displayName} fue ${isMember ? "asignado al" : "retirado del"} rol ${selected.name}.`,
      );
      setCandidates([]);
      setMemberSearch("");
      await refreshSelected();
    } catch {
      feedback.error(
        "No se pudo actualizar",
        "No se pueden cambiar roles propios ni retirar los roles base; debe permanecer un administrador activo.",
      );
    }
  };
  const archiveMembers = async () => {
    if (!selected || selected.isBaseRole) return;
    const members = selected.members.filter((user) =>
      selectedMemberIds.includes(user.id),
    );
    if (
      !members.length ||
      archivingMembers ||
      !(await feedback.confirm(
        "¿Retirar usuarios seleccionados?",
        `${members.length} usuario(s) perderán este rol.`,
        { confirmLabel: "Archivar", cancelLabel: "Conservar" },
      ))
    )
      return;
    setArchivingMembers(true);
    try {
      const results = await Promise.allSettled(
        members.map(async (user) => {
          await apiClient.put(
            `/admin/security/roles/${encodeURIComponent(selected.code)}/members/${user.id}`,
            { isMember: false },
          );
          return user.id;
        }),
      );
      const completed = results.flatMap((result) =>
        result.status === "fulfilled" ? [result.value] : [],
      );
      setSelectedMemberIds((current) =>
        current.filter((id) => !completed.includes(id)),
      );
      await refreshSelected();
      const failed = results.length - completed.length;
      if (failed)
        feedback.error(
          "Archivo masivo incompleto",
          `${completed.length} asignaciones retiradas y ${failed} protegidas.`,
        );
      else
        feedback.success(
          "Asignaciones archivadas",
          `${completed.length} usuario(s) fueron retirados del rol.`,
        );
    } finally {
      setArchivingMembers(false);
    }
  };
  const roleColumns: BackofficeGridColumn<Role>[] = [
    {
      id: "role",
      title: "Rol",
      render: (role) => (
        <span>
          <strong>{role.name}</strong>
          <small>
            <code>{role.code}</code>
          </small>
        </span>
      ),
      sortValue: (role) => role.name,
    },
    {
      id: "description",
      title: "Descripción",
      render: (role) => role.description,
    },
    {
      id: "members",
      title: "Usuarios",
      render: (role) => role.memberCount,
      sortValue: (role) => role.memberCount,
    },
    {
      id: "type",
      title: "Tipo",
      render: (role) => (role.isBaseRole ? "Base protegido" : "Sistema"),
    },
  ];
  const memberColumns: BackofficeGridColumn<AdminUser>[] = [
    {
      id: "user",
      title: "Usuario",
      render: (user) => user.displayName,
      sortValue: (user) => user.displayName,
    },
    {
      id: "email",
      title: "Correo",
      render: (user) => user.email,
      sortValue: (user) => user.email,
    },
    {
      id: "status",
      title: "Estado",
      render: (user) => (user.isActive ? "Activo" : "Inactivo"),
      sortValue: (user) => (user.isActive ? 0 : 1),
    },
  ];

  if (selected)
    return (
      <AdminRecordDetailPage
        eyebrow="Seguridad"
        title={selected.name}
        subtitle={selected.description}
        onBack={() => {
          setSelected(null);
          setCandidates([]);
          setMemberSearch("");
        }}
      >
        <section className="admin-panel">
          <dl className="record-detail-grid">
            <div>
              <dt>Código</dt>
              <dd>
                <code>{selected.code}</code>
              </dd>
            </div>
            <div>
              <dt>Tipo</dt>
              <dd>
                {selected.isBaseRole
                  ? "Rol base protegido"
                  : "Rol de seguridad del sistema"}
              </dd>
            </div>
            <div className="record-detail-wide">
              <dt>Accesos efectivos</dt>
              <dd>
                {selected.accesses.length ? (
                  <ul className="record-child-list">
                    {selected.accesses.map((access) => (
                      <li key={access}>{access}</li>
                    ))}
                  </ul>
                ) : (
                  "Sin accesos BackOffice asignados"
                )}
              </dd>
            </div>
          </dl>
        </section>
        <section className="admin-panel record-detail-children">
          <div className="record-editor-heading">
            <div>
              <h2>Usuarios del rol</h2>
              <p>
                {selected.members.length} usuario(s) asignado(s). La asignación
                revoca sesiones y conexiones privadas del usuario afectado.
              </p>
            </div>
            <BackofficeBulkArchiveButton
              selectedCount={selectedMemberIds.length}
              eligibleCount={selected.isBaseRole ? 0 : selectedMemberIds.length}
              busy={archivingMembers}
              onArchive={
                selected.isBaseRole ? undefined : () => void archiveMembers()
              }
            />
          </div>
          <div className="record-toolbar-actions">
            <label className="record-search">
              Buscar usuario
              <input
                value={memberSearch}
                onChange={(event) => setMemberSearch(event.target.value)}
                onKeyDown={(event) => {
                  if (event.key === "Enter") void searchCandidates();
                }}
                placeholder="Nombre o correo"
              />
            </label>
            <button
              className="button button-small button-ghost"
              type="button"
              onClick={() => void searchCandidates()}
            >
              Buscar
            </button>
          </div>
          {candidates.length > 0 && (
            <ul className="record-child-list">
              {candidates.map((user) => (
                <li key={user.id}>
                  <span>
                    <strong>{user.displayName}</strong>{" "}
                    <small>{user.email}</small>
                  </span>
                  <button
                    type="button"
                    className="button button-small button-green"
                    disabled={user.roles.includes(selected.code)}
                    onClick={() => void setMembership(user, true)}
                  >
                    {user.roles.includes(selected.code)
                      ? "Ya asignado"
                      : "Asignar"}
                  </button>
                </li>
              ))}
            </ul>
          )}
          <BackofficeDataGrid
            rows={selected.members}
            columns={memberColumns}
            rowKey={(user) => user.id}
            rowLabel={(user) => user.displayName}
            label={`usuarios del rol ${selected.name}`}
            emptyMessage="Aún no hay usuarios asignados a este rol."
            selectedKeys={selectedMemberIds}
            onSelectedKeysChange={setSelectedMemberIds}
            isRowSelectable={() => !selected.isBaseRole}
          />
        </section>
        <section className="admin-panel record-detail-children">
          <h2>Configuración del rol</h2>
          <p>
            El código, nombre y descripción son parte del catálogo de seguridad
            y las políticas del servidor; no se editan en ejecución. La
            administración granular de permisos y visibilidad de menú continúa
            en Accesos.
          </p>
        </section>
      </AdminRecordDetailPage>
    );

  return (
    <div className="admin-page">
      <div className="admin-page-heading">
        <span>Seguridad</span>
        <h1>Roles</h1>
        <p>
          Administra las asignaciones de roles de seguridad y revisa los accesos
          efectivos de cada perfil.
        </p>
      </div>
      <section className="admin-panel record-toolbar">
        <div>
          <h2>Catálogo de roles</h2>
          <p>
            Los códigos de rol son protegidos porque los utiliza la autorización
            del servidor.
          </p>
        </div>
        <BackofficeBulkArchiveButton selectedCount={selectedRoleIds.length} />
      </section>
      <section className="admin-panel record-grid-panel" aria-busy={loading}>
        <BackofficeDataGrid
          rows={roles}
          columns={roleColumns}
          rowKey={(role) => role.code}
          rowLabel={(role) => role.name}
          label="roles"
          emptyMessage="No hay roles configurados."
          onRowActivate={(role) => void loadDetail(role)}
          selectedKeys={selectedRoleIds}
          onSelectedKeysChange={setSelectedRoleIds}
          isRowSelectable={() => false}
        />
      </section>
    </div>
  );
}
