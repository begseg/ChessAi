import { useEffect, useMemo, useState, type FormEvent } from "react";
import { AdminRecordDetailPage } from "../components/AdminRecordDetailPage";
import { BackofficeBulkArchiveButton } from "../components/BackofficeBulkArchiveButton";
import {
  BackofficeDataGrid,
  type BackofficeGridColumn,
} from "../components/BackofficeDataGrid";
import { useFeedback } from "../components/FeedbackDialog";
import { RecordMediaPreview } from "../components/RecordMediaPreview";
import { managedImageUploadError } from "../features/media/managedImageUpload";
import { apiClient } from "../infrastructure/http/apiClient";

type Country = {
  id: string;
  code: string;
  name: string;
  flagImagePath?: string | null;
  isActive: boolean;
  academyUsageCount: number;
};
type Draft = { code: string; name: string; isActive: boolean };
const blank: Draft = { code: "", name: "", isActive: true };

export function AdminCountriesPage() {
  const feedback = useFeedback();
  const [countries, setCountries] = useState<Country[]>([]);
  const [screen, setScreen] = useState<"list" | "detail" | "editor">("list");
  const [selected, setSelected] = useState<Country | null>(null);
  const [editing, setEditing] = useState<Country | null>(null);
  const [draft, setDraft] = useState<Draft>(blank);
  const [filter, setFilter] = useState("");
  const [loading, setLoading] = useState(true);
  const [selectedIds, setSelectedIds] = useState<string[]>([]);
  const [archiving, setArchiving] = useState(false);

  const load = async () => {
    setLoading(true);
    try {
      setCountries((await apiClient.get<Country[]>("/admin/countries")).data);
    } catch {
      feedback.error(
        "No se pudo cargar",
        "No se pudo consultar el catálogo local de países.",
      );
    } finally {
      setLoading(false);
    }
  };
  useEffect(() => {
    void load();
  }, []);
  const rows = useMemo(
    () =>
      countries.filter((item) =>
        `${item.code} ${item.name}`
          .toLocaleLowerCase("es-PE")
          .includes(filter.trim().toLocaleLowerCase("es-PE")),
      ),
    [countries, filter],
  );
  const openDetail = async (country: Country) => {
    try {
      setSelected(
        (await apiClient.get<Country>(`/admin/countries/${country.id}`)).data,
      );
      setEditing(null);
      setScreen("detail");
    } catch {
      feedback.error(
        "No se pudo abrir",
        "No se pudo consultar el detalle del país.",
      );
    }
  };
  const openNew = () => {
    setSelected(null);
    setEditing(null);
    setDraft(blank);
    setScreen("editor");
  };
  const openEdit = (country: Country) => {
    setEditing(country);
    setDraft({
      code: country.code,
      name: country.name,
      isActive: country.isActive,
    });
    setScreen("editor");
  };
  const save = async (event: FormEvent) => {
    event.preventDefault();
    try {
      const result = editing
        ? await apiClient.put<Country>(`/admin/countries/${editing.id}`, draft)
        : await apiClient.post<Country>("/admin/countries", draft);
      setSelected(result.data);
      await load();
      setScreen(editing ? "detail" : "list");
      feedback.success(
        editing ? "País actualizado" : "País creado",
        `${result.data.name} quedó ${result.data.isActive ? "activo" : "inactivo"} en el catálogo local.`,
      );
    } catch {
      feedback.error(
        "No se pudo guardar",
        "Verifica el código único, el nombre y el estado del país.",
      );
    }
  };
  const uploadFlag = async (file?: File) => {
    if (!selected) return;
    const issue = managedImageUploadError(file, 5 * 1024 * 1024);
    if (issue) {
      feedback.error("Imagen no válida", issue);
      return;
    }
    if (!file) return;
    try {
      const data = new FormData();
      data.append("file", file);
      const result = await apiClient.post<Country>(
        `/admin/countries/${selected.id}/flag`,
        data,
        { headers: { "Content-Type": "multipart/form-data" } },
      );
      setSelected(result.data);
      await load();
      feedback.success(
        "Bandera actualizada",
        "La bandera quedó almacenada en la carpeta administrada local.",
      );
    } catch {
      feedback.error(
        "No se pudo cargar",
        "Selecciona un PNG, JPEG o WebP válido de hasta 5 MB.",
      );
    }
  };
  const removeFlag = async () => {
    if (!selected?.flagImagePath) return;
    try {
      const result = await apiClient.delete<Country>(
        `/admin/countries/${selected.id}/flag`,
      );
      setSelected(result.data);
      await load();
      feedback.success(
        "Bandera retirada",
        "La imagen administrada fue retirada del registro.",
      );
    } catch {
      feedback.error("No se pudo retirar", "La bandera no pudo eliminarse.");
    }
  };
  const archiveSelected = async () => {
    const selectedCountries = countries.filter(
      (item) => selectedIds.includes(item.id) && item.isActive,
    );
    if (
      !selectedCountries.length ||
      archiving ||
      !(await feedback.confirm(
        "¿Archivar países seleccionados?",
        `${selectedCountries.length} país(es) dejarán de estar disponibles para nuevas academias.`,
        { confirmLabel: "Archivar", cancelLabel: "Conservar" },
      ))
    )
      return;
    setArchiving(true);
    try {
      const results = await Promise.allSettled(
        selectedCountries.map(async (country) => {
          await apiClient.put(`/admin/countries/${country.id}`, {
            code: country.code,
            name: country.name,
            isActive: false,
          });
          return country.id;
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
          `${completed.length} país(es) archivados y ${failed} rechazados.`,
        );
      else
        feedback.success(
          "Países archivados",
          `${completed.length} país(es) quedaron inactivos.`,
        );
    } finally {
      setArchiving(false);
    }
  };
  const columns: BackofficeGridColumn<Country>[] = [
    {
      id: "flag",
      title: "Bandera",
      render: (country) => (
        <RecordMediaPreview
          value={country.flagImagePath}
          alt={`Bandera de ${country.name}`}
          fallback={country.code.slice(0, 2)}
        />
      ),
    },
    {
      id: "name",
      title: "Nombre",
      render: (country) => (
        <span className="record-primary">
          <strong>{country.name}</strong>
          <small>
            {country.flagImagePath
              ? "Bandera administrada"
              : "Sin bandera asociada"}
          </small>
        </span>
      ),
      sortValue: (country) => country.name,
    },
    {
      id: "code",
      title: "Código",
      render: (country) => <code>{country.code}</code>,
      sortValue: (country) => country.code,
    },
    {
      id: "academies",
      title: "Academias",
      render: (country) => country.academyUsageCount,
      sortValue: (country) => country.academyUsageCount,
    },
    {
      id: "status",
      title: "Estado",
      render: (country) => (
        <span
          className={country.isActive ? "status-active" : "status-inactive"}
        >
          {country.isActive ? "Activo" : "Inactivo"}
        </span>
      ),
      sortValue: (country) => (country.isActive ? 0 : 1),
    },
  ];

  if (screen === "editor")
    return (
      <div className="admin-page record-editor-page">
        <section className="admin-panel record-editor">
          <div className="record-editor-heading">
            <div>
              <span>{editing ? "Edición" : "Nuevo registro"}</span>
              <h1>{editing ? "Editar país" : "Nuevo país"}</h1>
              <p>
                El código se asigna una sola vez, igual que en el catálogo
                legacy. La bandera se administra después de guardar el registro.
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
              Código
              <input
                required
                maxLength={30}
                disabled={!!editing}
                value={draft.code}
                onChange={(event) =>
                  setDraft((current) => ({
                    ...current,
                    code: event.target.value.toUpperCase(),
                  }))
                }
              />
            </label>
            <label>
              Nombre
              <input
                required
                maxLength={150}
                value={draft.name}
                onChange={(event) =>
                  setDraft((current) => ({
                    ...current,
                    name: event.target.value,
                  }))
                }
              />
            </label>
            <label>
              Estado
              <select
                value={draft.isActive ? "true" : "false"}
                onChange={(event) =>
                  setDraft((current) => ({
                    ...current,
                    isActive: event.target.value === "true",
                  }))
                }
              >
                <option value="true">Activo</option>
                <option value="false">Inactivo</option>
              </select>
            </label>
            <div className="record-editor-actions">
              <button className="button button-green" type="submit">
                Guardar país
              </button>
            </div>
          </form>
        </section>
      </div>
    );

  if (screen === "detail" && selected)
    return (
      <AdminRecordDetailPage
        eyebrow="Catálogos · Datos"
        title={selected.name}
        subtitle={`${selected.code} · ${selected.isActive ? "Activo" : "Inactivo"}`}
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
            Editar país
          </button>
        }
      >
        <section className="admin-panel">
          <dl className="record-detail-grid">
            <div>
              <dt>Bandera</dt>
              <dd>
                <RecordMediaPreview
                  value={selected.flagImagePath}
                  alt={`Bandera de ${selected.name}`}
                  fallback={selected.code.slice(0, 2)}
                  variant="detail"
                />
                <label className="record-media-upload">
                  Actualizar PNG, JPEG o WebP
                  <input
                    aria-label="Actualizar bandera"
                    accept="image/png,image/jpeg,image/webp"
                    type="file"
                    onChange={(event) =>
                      void uploadFlag(event.target.files?.[0])
                    }
                  />
                </label>
                {selected.flagImagePath && (
                  <button
                    type="button"
                    className="button button-small button-ghost"
                    onClick={() => void removeFlag()}
                  >
                    Retirar bandera
                  </button>
                )}
              </dd>
            </div>
            <div>
              <dt>Código</dt>
              <dd>
                <code>{selected.code}</code>
              </dd>
            </div>
            <div>
              <dt>Estado</dt>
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
              <dt>Academias relacionadas</dt>
              <dd>{selected.academyUsageCount}</dd>
            </div>
          </dl>
        </section>
        <section className="admin-panel record-detail-children">
          <h2>Registros relacionados</h2>
          <p>
            El país está relacionado con {selected.academyUsageCount}{" "}
            academia(s). Se conserva el historial: para retirarlo de las
            opciones públicas, cambia su estado a inactivo.
          </p>
        </section>
      </AdminRecordDetailPage>
    );

  return (
    <div className="admin-page">
      <div className="admin-page-heading">
        <span>Catálogos · Datos</span>
        <h1>Países</h1>
        <p>
          Administra el catálogo local de países, sus banderas y el estado
          disponible para academias.
        </p>
      </div>
      <section className="admin-panel record-toolbar">
        <div>
          <h2>Registro de países</h2>
          <p>
            {rows.length} registro{rows.length === 1 ? "" : "s"} visible
            {rows.length === 1 ? "" : "s"}.
          </p>
        </div>
        <div className="record-toolbar-actions">
          <BackofficeBulkArchiveButton
            selectedCount={selectedIds.length}
            eligibleCount={
              countries.filter(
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
              onChange={(event) => setFilter(event.target.value)}
              placeholder="Código o nombre"
            />
          </label>
          <button
            type="button"
            className="button button-green"
            onClick={openNew}
          >
            Nuevo país
          </button>
        </div>
      </section>
      <section className="admin-panel record-grid-panel" aria-busy={loading}>
        <BackofficeDataGrid
          rows={rows}
          columns={columns}
          rowKey={(country) => country.id}
          rowLabel={(country) => country.name}
          label="países"
          emptyMessage="No hay países que coincidan. Crea el primero con el botón superior."
          initialSort={{ columnId: "name" }}
          onRowActivate={(country) => void openDetail(country)}
          selectedKeys={selectedIds}
          onSelectedKeysChange={setSelectedIds}
          isRowSelectable={(country) => country.isActive}
        />
      </section>
    </div>
  );
}
