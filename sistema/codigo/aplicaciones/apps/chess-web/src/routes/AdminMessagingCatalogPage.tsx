import { useEffect, useMemo, useState, type FormEvent } from "react";
import { AdminRecordDetailPage } from "../components/AdminRecordDetailPage";
import { BackofficeBulkArchiveButton } from "../components/BackofficeBulkArchiveButton";
import {
  BackofficeDataGrid,
  type BackofficeGridColumn,
} from "../components/BackofficeDataGrid";
import { RecordMediaPreview } from "../components/RecordMediaPreview";
import { useFeedback } from "../components/FeedbackDialog";
import { managedImageUploadError } from "../features/media/managedImageUpload";
import { apiClient } from "../infrastructure/http/apiClient";

type Kind = "announcements" | "broadcasts";
type Status = "Draft" | "Active" | "Archived";
type Item = {
  id: string;
  title: string;
  description: string;
  shortDescription?: string;
  linkUrl?: string;
  imagePath?: string | null;
  startsAtUtc: string;
  endsAtUtc?: string | null;
  status: Status;
};
const labels: Record<Kind, { single: string; plural: string }> = {
  announcements: { single: "anuncio", plural: "Anuncios" },
  broadcasts: { single: "transmisión", plural: "Transmisiones" },
};
const local = (value?: string | null) =>
  value ? new Date(value).toISOString().slice(0, 16) : "";
const iso = (value: string) => new Date(value).toISOString();

export function AdminMessagingCatalogPage({
  initialKind,
}: {
  initialKind: Kind;
}) {
  const feedback = useFeedback();
  const [kind, setKind] = useState<Kind>(initialKind);
  const [items, setItems] = useState<Item[]>([]);
  const [screen, setScreen] = useState<"list" | "detail" | "editor">("list");
  const [selected, setSelected] = useState<Item | null>(null);
  const [editing, setEditing] = useState<Item | null>(null);
  const [filter, setFilter] = useState("");
  const [draft, setDraft] = useState<Record<string, string>>({});
  const [selectedIds, setSelectedIds] = useState<string[]>([]);
  const [archiving, setArchiving] = useState(false);
  const reset = () =>
    setDraft({
      title: "",
      shortDescription: "",
      description: "",
      linkUrl: "",
      startsAtUtc: local(new Date().toISOString()),
      endsAtUtc: local(new Date(Date.now() + 86400000).toISOString()),
      status: "Draft",
    });
  const load = async (next = kind) => {
    try {
      setItems((await apiClient.get<Item[]>(`/admin/messages/${next}`)).data);
    } catch {
      feedback.error(
        "No se pudo cargar",
        "No se pudo consultar el catálogo de mensajes.",
      );
    }
  };
  useEffect(() => {
    setKind(initialKind);
    setScreen("list");
    setSelected(null);
    setEditing(null);
    setFilter("");
    void load(initialKind);
  }, [initialKind]);
  const rows = useMemo(
    () =>
      items.filter((x) =>
        `${x.title} ${x.description} ${x.linkUrl ?? ""}`
          .toLocaleLowerCase("es-PE")
          .includes(filter.toLocaleLowerCase("es-PE")),
      ),
    [items, filter],
  );
  const chooseKind = (next: Kind) => {
    setKind(next);
    setScreen("list");
    setSelected(null);
    setEditing(null);
    setSelectedIds([]);
    setFilter("");
    void load(next);
  };
  const openDetail = async (item: Item) => {
    try {
      setSelected(
        (await apiClient.get<Item>(`/admin/messages/${kind}/${item.id}`)).data,
      );
      setScreen("detail");
    } catch {
      feedback.error(
        "No se pudo abrir",
        "No se pudo recuperar el detalle del registro.",
      );
    }
  };
  const openNew = () => {
    setEditing(null);
    setSelected(null);
    reset();
    setScreen("editor");
  };
  const openEdit = (item: Item) => {
    setEditing(item);
    setDraft({
      title: item.title,
      shortDescription: item.shortDescription ?? "",
      description: item.description,
      linkUrl: item.linkUrl ?? "",
      startsAtUtc: local(item.startsAtUtc),
      endsAtUtc: local(item.endsAtUtc),
      status: item.status,
    });
    setScreen("editor");
  };
  const save = async (event: FormEvent) => {
    event.preventDefault();
    try {
      const payload =
        kind === "announcements"
          ? {
              title: draft.title,
              shortDescription: draft.shortDescription,
              description: draft.description,
              startsAtUtc: iso(draft.startsAtUtc),
              endsAtUtc: iso(draft.endsAtUtc),
              status: draft.status,
            }
          : {
              title: draft.title,
              description: draft.description,
              linkUrl: draft.linkUrl,
              startsAtUtc: iso(draft.startsAtUtc),
              endsAtUtc: draft.endsAtUtc ? iso(draft.endsAtUtc) : null,
              status: draft.status,
            };
      const result = editing
        ? await apiClient.put<Item>(
            `/admin/messages/${kind}/${editing.id}`,
            payload,
          )
        : await apiClient.post<Item>(`/admin/messages/${kind}`, payload);
      setSelected(result.data);
      await load();
      setScreen(editing ? "detail" : "list");
      feedback.success(
        editing ? "Registro actualizado" : "Registro creado",
        `La ${labels[kind].single} quedó guardada.`,
      );
    } catch {
      feedback.error(
        "No se pudo guardar",
        "Revisa los campos obligatorios, la vigencia, el vínculo y el estado.",
      );
    }
  };
  const upload = async (file?: File) => {
    if (!selected) return;
    const issue = managedImageUploadError(file, 5 * 1024 * 1024);
    if (issue) {
      feedback.error("Imagen no válida", issue);
      return;
    }
    if (!file) return;
    try {
      const body = new FormData();
      body.append("file", file);
      setSelected(
        (
          await apiClient.post<Item>(
            `/admin/messages/${kind}/${selected.id}/image`,
            body,
            { headers: { "Content-Type": "multipart/form-data" } },
          )
        ).data,
      );
      await load();
      feedback.success(
        "Imagen actualizada",
        "La imagen quedó guardada localmente.",
      );
    } catch {
      feedback.error(
        "No se pudo cargar",
        "Selecciona un PNG, JPEG o WebP válido de hasta 5 MB.",
      );
    }
  };
  const archiveSelected = async () => {
    const selectedItems = items.filter(
      (item) => selectedIds.includes(item.id) && item.status !== "Archived",
    );
    if (
      !selectedItems.length ||
      archiving ||
      !(await feedback.confirm(
        `¿Archivar ${labels[kind].plural.toLowerCase()} seleccionadas?`,
        `${selectedItems.length} registro(s) dejarán de publicarse.`,
        { confirmLabel: "Archivar", cancelLabel: "Conservar" },
      ))
    )
      return;
    setArchiving(true);
    try {
      const results = await Promise.allSettled(
        selectedItems.map(async (item) => {
          const payload =
            kind === "announcements"
              ? {
                  title: item.title,
                  shortDescription: item.shortDescription ?? "",
                  description: item.description,
                  startsAtUtc: item.startsAtUtc,
                  endsAtUtc: item.endsAtUtc,
                  status: "Archived",
                }
              : {
                  title: item.title,
                  description: item.description,
                  linkUrl: item.linkUrl ?? "",
                  startsAtUtc: item.startsAtUtc,
                  endsAtUtc: item.endsAtUtc ?? null,
                  status: "Archived",
                };
          await apiClient.put(`/admin/messages/${kind}/${item.id}`, payload);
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
          `${completed.length} registro(s) archivados y ${failed} rechazados.`,
        );
      else
        feedback.success(
          "Registros archivados",
          `${completed.length} registro(s) fueron archivados.`,
        );
    } finally {
      setArchiving(false);
    }
  };
  const columns: BackofficeGridColumn<Item>[] = [
    {
      id: "image",
      title: "Imagen",
      render: (item) => (
        <RecordMediaPreview
          value={item.imagePath}
          alt={`Imagen de ${item.title}`}
          fallback={item.title.slice(0, 1)}
        />
      ),
    },
    {
      id: "title",
      title: "Título",
      render: (item) => (
        <span className="record-primary">
          <strong>{item.title}</strong>
          <small>{item.description || "Sin descripción"}</small>
        </span>
      ),
      sortValue: (item) => item.title,
    },
    {
      id: "summary",
      title: kind === "broadcasts" ? "Vínculo" : "Descripción corta",
      render: (item) =>
        kind === "broadcasts" ? item.linkUrl : item.shortDescription,
    },
    {
      id: "period",
      title: "Vigencia",
      render: (item) => (
        <>
          {new Date(item.startsAtUtc).toLocaleDateString("es-PE")}
          {item.endsAtUtc
            ? ` · ${new Date(item.endsAtUtc).toLocaleDateString("es-PE")}`
            : ""}
        </>
      ),
      sortValue: (item) => item.startsAtUtc,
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
          {item.status}
        </span>
      ),
      sortValue: (item) => item.status,
    },
  ];
  if (screen === "editor")
    return (
      <div className="admin-page record-editor-page">
        <section className="admin-panel record-editor">
          <div className="record-editor-heading">
            <div>
              <span>{editing ? "Edición" : "Nuevo registro"}</span>
              <h1>
                {editing
                  ? `Editar ${labels[kind].single}`
                  : `Nueva ${labels[kind].single}`}
              </h1>
              <p>
                La imagen se administra una vez que el registro exista; la
                publicación se controla con estado y vigencia.
              </p>
            </div>
            <button
              className="button button-small button-ghost"
              type="button"
              onClick={() => setScreen(selected ? "detail" : "list")}
            >
              Cancelar
            </button>
          </div>
          <MessageForm
            kind={kind}
            draft={draft}
            setDraft={setDraft}
            save={save}
          />
        </section>
      </div>
    );
  if (screen === "detail" && selected)
    return (
      <AdminRecordDetailPage
        eyebrow="Catálogos · Configuración de mensajes"
        title={selected.title}
        subtitle={`${selected.status} · inicia ${new Date(selected.startsAtUtc).toLocaleString("es-PE")}`}
        onBack={() => {
          setScreen("list");
          setSelected(null);
        }}
        actions={
          <button
            type="button"
            className="button button-green"
            onClick={() => openEdit(selected)}
          >
            Editar {labels[kind].single}
          </button>
        }
      >
        <section className="admin-panel">
          <dl className="record-detail-grid">
            <div>
              <dt>Imagen</dt>
              <dd>
                <RecordMediaPreview
                  value={selected.imagePath}
                  alt={`Imagen de ${selected.title}`}
                  fallback={selected.title.slice(0, 1)}
                  variant="detail"
                />
                <label className="record-media-upload">
                  Actualizar PNG, JPEG o WebP
                  <input
                    aria-label="Actualizar imagen"
                    type="file"
                    accept="image/png,image/jpeg,image/webp"
                    onChange={(e) => void upload(e.target.files?.[0])}
                  />
                </label>
              </dd>
            </div>
            <div>
              <dt>Estado</dt>
              <dd>
                <span
                  className={
                    selected.status === "Active"
                      ? "status-active"
                      : "status-inactive"
                  }
                >
                  {selected.status}
                </span>
              </dd>
            </div>
            <div>
              <dt>Inicio</dt>
              <dd>{new Date(selected.startsAtUtc).toLocaleString("es-PE")}</dd>
            </div>
            <div>
              <dt>Fin</dt>
              <dd>
                {selected.endsAtUtc
                  ? new Date(selected.endsAtUtc).toLocaleString("es-PE")
                  : "Sin fecha de fin"}
              </dd>
            </div>
            {kind === "announcements" && (
              <div className="record-detail-wide">
                <dt>Descripción corta</dt>
                <dd>{selected.shortDescription}</dd>
              </div>
            )}
            {kind === "broadcasts" && (
              <div className="record-detail-wide">
                <dt>Vínculo</dt>
                <dd>
                  <a href={selected.linkUrl} target="_blank" rel="noreferrer">
                    {selected.linkUrl}
                  </a>
                </dd>
              </div>
            )}
            <div className="record-detail-wide">
              <dt>Descripción</dt>
              <dd>{selected.description || "Sin descripción"}</dd>
            </div>
          </dl>
        </section>
      </AdminRecordDetailPage>
    );
  return (
    <div className="admin-page">
      <div className="admin-page-heading">
        <span>Catálogos · Configuración de mensajes</span>
        <h1>{labels[kind].plural}</h1>
        <p>
          Gestiona los anuncios y transmisiones legados con estado, vigencia,
          imagen y publicación segura.
        </p>
      </div>
      <div className="module-tabs">
        <button
          type="button"
          className={kind === "announcements" ? "active" : ""}
          onClick={() => chooseKind("announcements")}
        >
          Anuncios
        </button>
        <button
          type="button"
          className={kind === "broadcasts" ? "active" : ""}
          onClick={() => chooseKind("broadcasts")}
        >
          Transmisiones
        </button>
      </div>
      <section className="admin-panel record-toolbar">
        <div>
          <h2>Registro de {labels[kind].plural.toLowerCase()}</h2>
          <p>{rows.length} registro(s).</p>
        </div>
        <div className="record-toolbar-actions">
          <BackofficeBulkArchiveButton
            selectedCount={selectedIds.length}
            eligibleCount={
              items.filter(
                (item) =>
                  selectedIds.includes(item.id) && item.status !== "Archived",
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
              placeholder="Título, descripción o vínculo"
            />
          </label>
          <button
            className="button button-green"
            type="button"
            onClick={openNew}
          >
            Nueva {labels[kind].single}
          </button>
        </div>
      </section>
      <section className="admin-panel record-grid-panel">
        <BackofficeDataGrid
          rows={rows}
          columns={columns}
          rowKey={(item) => item.id}
          rowLabel={(item) => item.title}
          label={labels[kind].plural.toLowerCase()}
          emptyMessage="No hay registros para mostrar."
          initialSort={{ columnId: "title" }}
          onRowActivate={(item) => void openDetail(item)}
          selectedKeys={selectedIds}
          onSelectedKeysChange={setSelectedIds}
          isRowSelectable={(item) => item.status !== "Archived"}
        />
      </section>
    </div>
  );
}
function MessageForm({
  kind,
  draft,
  setDraft,
  save,
}: {
  kind: Kind;
  draft: Record<string, string>;
  setDraft: (value: Record<string, string>) => void;
  save: (event: FormEvent) => void;
}) {
  const set = (key: string, value: string) =>
    setDraft({ ...draft, [key]: value });
  return (
    <form className="catalog-form" onSubmit={save}>
      <label>
        Título
        <input
          required
          maxLength={200}
          value={draft.title ?? ""}
          onChange={(e) => set("title", e.target.value)}
        />
      </label>
      {kind === "announcements" && (
        <label>
          Descripción corta
          <input
            required
            maxLength={500}
            value={draft.shortDescription ?? ""}
            onChange={(e) => set("shortDescription", e.target.value)}
          />
        </label>
      )}
      <label>
        Descripción
        <textarea
          required={kind === "announcements"}
          maxLength={4000}
          value={draft.description ?? ""}
          onChange={(e) => set("description", e.target.value)}
        />
      </label>
      {kind === "broadcasts" && (
        <label>
          Vínculo
          <input
            required
            type="url"
            value={draft.linkUrl ?? ""}
            onChange={(e) => set("linkUrl", e.target.value)}
          />
        </label>
      )}
      <label>
        Fecha de inicio
        <input
          required
          type="datetime-local"
          value={draft.startsAtUtc ?? ""}
          onChange={(e) => set("startsAtUtc", e.target.value)}
        />
      </label>
      <label>
        Fecha de fin {kind === "broadcasts" ? "(opcional)" : ""}
        <input
          required={kind === "announcements"}
          type="datetime-local"
          value={draft.endsAtUtc ?? ""}
          onChange={(e) => set("endsAtUtc", e.target.value)}
        />
      </label>
      <label>
        Estado
        <select
          value={draft.status ?? "Draft"}
          onChange={(e) => set("status", e.target.value)}
        >
          <option value="Draft">Borrador</option>
          <option value="Active">Activo</option>
          <option value="Archived">Archivado</option>
        </select>
      </label>
      <div className="record-editor-actions">
        <button className="button button-green" type="submit">
          Guardar {labels[kind].single}
        </button>
      </div>
    </form>
  );
}
