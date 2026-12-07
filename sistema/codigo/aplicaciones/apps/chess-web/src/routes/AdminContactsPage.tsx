import { useEffect, useMemo, useState, type FormEvent } from "react";
import { AdminRecordDetailPage } from "../components/AdminRecordDetailPage";
import { BackofficeBulkArchiveButton } from "../components/BackofficeBulkArchiveButton";
import {
  BackofficeDataGrid,
  type BackofficeGridColumn,
} from "../components/BackofficeDataGrid";
import { useFeedback } from "../components/FeedbackDialog";
import { apiClient } from "../infrastructure/http/apiClient";

type Contact = {
  id: string;
  firstName: string;
  lastName: string;
  mobilePhone: string;
  email?: string | null;
  isActive: boolean;
  isPreferred: boolean;
  createdAtUtc: string;
  updatedAtUtc: string;
};
type Form = {
  firstName: string;
  lastName: string;
  mobilePhone: string;
  email: string;
  isActive: boolean;
  isPreferred: boolean;
};
const empty: Form = {
  firstName: "",
  lastName: "",
  mobilePhone: "",
  email: "",
  isActive: true,
  isPreferred: false,
};

export function AdminContactsPage() {
  const feedback = useFeedback();
  const [items, setItems] = useState<Contact[]>([]);
  const [screen, setScreen] = useState<"list" | "detail" | "editor">("list");
  const [selected, setSelected] = useState<Contact | null>(null);
  const [editing, setEditing] = useState<Contact | null>(null);
  const [form, setForm] = useState<Form>(empty);
  const [filter, setFilter] = useState("");
  const [selectedIds, setSelectedIds] = useState<string[]>([]);
  const [archiving, setArchiving] = useState(false);
  const load = async () => {
    try {
      setItems((await apiClient.get<Contact[]>("/admin/contacts")).data);
    } catch {
      feedback.error(
        "No se pudo cargar",
        "No se pudo consultar el catálogo administrativo de contactos.",
      );
    }
  };
  useEffect(() => {
    void load();
  }, []);
  const rows = useMemo(
    () =>
      items.filter((x) =>
        `${x.firstName} ${x.lastName} ${x.mobilePhone} ${x.email ?? ""}`
          .toLocaleLowerCase("es-PE")
          .includes(filter.toLocaleLowerCase("es-PE")),
      ),
    [items, filter],
  );
  const detail = async (item: Contact) => {
    try {
      setSelected(
        (await apiClient.get<Contact>(`/admin/contacts/${item.id}`)).data,
      );
      setScreen("detail");
    } catch {
      feedback.error("No se pudo abrir", "No se pudo recuperar el contacto.");
    }
  };
  const edit = (item: Contact) => {
    setEditing(item);
    setForm({
      firstName: item.firstName,
      lastName: item.lastName,
      mobilePhone: item.mobilePhone,
      email: item.email ?? "",
      isActive: item.isActive,
      isPreferred: item.isPreferred,
    });
    setScreen("editor");
  };
  const save = async (event: FormEvent) => {
    event.preventDefault();
    try {
      const result = editing
        ? await apiClient.put<Contact>(`/admin/contacts/${editing.id}`, form)
        : await apiClient.post<Contact>("/admin/contacts", form);
      setSelected(result.data);
      await load();
      setScreen(editing ? "detail" : "list");
      feedback.success(
        editing ? "Contacto actualizado" : "Contacto creado",
        `${result.data.firstName} ${result.data.lastName} quedó registrado.`,
      );
    } catch {
      feedback.error(
        "No se pudo guardar",
        "Verifica nombres, celular numérico, correo y estado.",
      );
    }
  };
  const archiveSelected = async () => {
    const selectedItems = items.filter(
      (item) => selectedIds.includes(item.id) && item.isActive,
    );
    if (
      !selectedItems.length ||
      archiving ||
      !(await feedback.confirm(
        "¿Archivar contactos seleccionados?",
        `${selectedItems.length} contacto(s) quedarán inactivos.`,
        { confirmLabel: "Archivar", cancelLabel: "Conservar" },
      ))
    )
      return;
    setArchiving(true);
    try {
      const results = await Promise.allSettled(
        selectedItems.map(async (item) => {
          await apiClient.put(`/admin/contacts/${item.id}`, {
            firstName: item.firstName,
            lastName: item.lastName,
            mobilePhone: item.mobilePhone,
            email: item.email ?? "",
            isActive: false,
            isPreferred: false,
          });
          return item.id;
        }),
      );
      const completed = results.flatMap((result) =>
        result.status === "fulfilled" ? [result.value] : [],
      );
      setSelectedIds((current) =>
        current.filter((id) => !completed.includes(id)),
      );
      await load();
      const failed = results.length - completed.length;
      if (failed)
        feedback.error(
          "Archivo masivo incompleto",
          `${completed.length} contacto(s) archivados y ${failed} rechazados.`,
        );
      else
        feedback.success(
          "Contactos archivados",
          `${completed.length} contacto(s) quedaron inactivos.`,
        );
    } finally {
      setArchiving(false);
    }
  };
  const columns: BackofficeGridColumn<Contact>[] = [
    {
      id: "name",
      title: "Nombre",
      render: (item) => <strong>{item.firstName}</strong>,
      sortValue: (item) => item.firstName,
    },
    {
      id: "lastName",
      title: "Apellidos",
      render: (item) => item.lastName,
      sortValue: (item) => item.lastName,
    },
    { id: "mobile", title: "Celular", render: (item) => item.mobilePhone },
    { id: "email", title: "Correo", render: (item) => item.email || "—" },
    {
      id: "status",
      title: "Situación",
      render: (item) => (
        <span className={item.isActive ? "status-active" : "status-inactive"}>
          {item.isActive ? "Activo" : "Inactivo"}
        </span>
      ),
      sortValue: (item) => (item.isActive ? 0 : 1),
    },
    {
      id: "preferred",
      title: "Academias",
      render: (item) =>
        item.isPreferred ? (
          <span className="status-active">Preferido</span>
        ) : (
          "—"
        ),
    },
  ];
  if (screen === "editor")
    return (
      <div className="admin-page record-editor-page">
        <section className="admin-panel record-editor">
          <div className="record-editor-heading">
            <div>
              <span>{editing ? "Edición" : "Nuevo registro"}</span>
              <h1>{editing ? "Editar contacto" : "Nuevo contacto"}</h1>
              <p>
                ADMContacto es el catálogo global de ChessFace. El contacto
                activo preferido se consulta en las academias, como en legacy.
              </p>
            </div>
            <button
              type="button"
              className="button button-small button-ghost"
              onClick={() => setScreen(selected ? "detail" : "list")}
            >
              Cancelar
            </button>
          </div>
          <form className="catalog-form" onSubmit={save}>
            <label>
              Nombre
              <input
                required
                maxLength={120}
                value={form.firstName}
                onChange={(e) =>
                  setForm({ ...form, firstName: e.target.value })
                }
              />
            </label>
            <label>
              Apellidos
              <input
                required
                maxLength={120}
                value={form.lastName}
                onChange={(e) => setForm({ ...form, lastName: e.target.value })}
              />
            </label>
            <label>
              Celular
              <input
                required
                inputMode="numeric"
                pattern="[0-9]+"
                maxLength={50}
                value={form.mobilePhone}
                onChange={(e) =>
                  setForm({
                    ...form,
                    mobilePhone: e.target.value.replace(/\D/g, ""),
                  })
                }
              />
            </label>
            <label>
              Correo
              <input
                type="email"
                maxLength={254}
                value={form.email}
                onChange={(e) => setForm({ ...form, email: e.target.value })}
              />
            </label>
            <label>
              Situación
              <select
                value={form.isActive ? "true" : "false"}
                onChange={(e) =>
                  setForm({
                    ...form,
                    isActive: e.target.value === "true",
                    isPreferred:
                      e.target.value === "true" ? form.isPreferred : false,
                  })
                }
              >
                <option value="true">Activo</option>
                <option value="false">Inactivo</option>
              </select>
            </label>
            <label className="record-check">
              <input
                type="checkbox"
                checked={form.isPreferred}
                disabled={!form.isActive}
                onChange={(e) =>
                  setForm({ ...form, isPreferred: e.target.checked })
                }
              />
              Contacto preferido para academias
            </label>
            <p className="form-help">
              Sólo puede existir un contacto activo preferido. Al sustituirlo no
              se copian datos personales en las academias.
            </p>
            <div className="record-editor-actions">
              <button className="button button-green" type="submit">
                Guardar contacto
              </button>
            </div>
          </form>
        </section>
      </div>
    );
  if (screen === "detail" && selected)
    return (
      <AdminRecordDetailPage
        eyebrow="Catálogos · Administración"
        title={`${selected.firstName} ${selected.lastName}`}
        subtitle={selected.isActive ? "Activo" : "Inactivo"}
        onBack={() => {
          setScreen("list");
          setSelected(null);
        }}
        actions={
          <button
            className="button button-green"
            type="button"
            onClick={() => edit(selected)}
          >
            Editar contacto
          </button>
        }
      >
        <section className="admin-panel">
          <dl className="record-detail-grid">
            <div>
              <dt>Nombre</dt>
              <dd>{selected.firstName}</dd>
            </div>
            <div>
              <dt>Apellidos</dt>
              <dd>{selected.lastName}</dd>
            </div>
            <div>
              <dt>Celular</dt>
              <dd>{selected.mobilePhone}</dd>
            </div>
            <div>
              <dt>Correo</dt>
              <dd>{selected.email || "No registrado"}</dd>
            </div>
            <div>
              <dt>Situación</dt>
              <dd>
                <span
                  className={
                    selected.isActive ? "status-active" : "status-inactive"
                  }
                >
                  {selected.isActive ? "Activo" : "Inactivo"}
                </span>
              </dd>
            </div>
            <div>
              <dt>Academias</dt>
              <dd>
                {selected.isPreferred ? (
                  <span className="status-active">Contacto preferido</span>
                ) : (
                  "No se muestra"
                )}
              </dd>
            </div>
            <div>
              <dt>Registro</dt>
              <dd>{new Date(selected.createdAtUtc).toLocaleString("es-PE")}</dd>
            </div>
          </dl>
        </section>
      </AdminRecordDetailPage>
    );
  return (
    <div className="admin-page">
      <div className="admin-page-heading">
        <span>Catálogos · Administración</span>
        <h1>Contactos</h1>
        <p>
          Gestiona el catálogo global ADMContacto y la información que las
          academias consultan por lectura.
        </p>
      </div>
      <section className="admin-panel record-toolbar">
        <div>
          <h2>Registro de contactos</h2>
          <p>{rows.length} registro(s).</p>
        </div>
        <div className="record-toolbar-actions">
          <BackofficeBulkArchiveButton
            selectedCount={selectedIds.length}
            eligibleCount={
              items.filter(
                (item) => selectedIds.includes(item.id) && item.isActive,
              ).length
            }
            busy={archiving}
            onArchive={() => void archiveSelected()}
          />
          <label className="record-search">
            Buscar
            <input
              value={filter}
              onChange={(e) => setFilter(e.target.value)}
              placeholder="Nombre, celular o correo"
            />
          </label>
          <button
            type="button"
            className="button button-green"
            onClick={() => {
              setSelected(null);
              setEditing(null);
              setForm(empty);
              setScreen("editor");
            }}
          >
            Nuevo contacto
          </button>
        </div>
      </section>
      <section className="admin-panel record-grid-panel">
        <BackofficeDataGrid
          rows={rows}
          columns={columns}
          rowKey={(item) => item.id}
          rowLabel={(item) => `${item.firstName} ${item.lastName}`}
          label="contactos"
          emptyMessage="No hay contactos para mostrar."
          initialSort={{ columnId: "name" }}
          onRowActivate={(item) => void detail(item)}
          selectedKeys={selectedIds}
          onSelectedKeysChange={setSelectedIds}
          isRowSelectable={(item) => item.isActive}
        />
      </section>
    </div>
  );
}
