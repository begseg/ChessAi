import { useEffect, useMemo, useState, type FormEvent } from "react";
import { apiClient } from "../infrastructure/http/apiClient";
import { useFeedback } from "../components/FeedbackDialog";
import { AdminRecordDetailPage } from "../components/AdminRecordDetailPage";
import { BackofficeBulkArchiveButton } from "../components/BackofficeBulkArchiveButton";
import {
  BackofficeDataGrid,
  type BackofficeGridColumn,
} from "../components/BackofficeDataGrid";
import { RecordMediaPreview } from "../components/RecordMediaPreview";
import { managedImageUploadError } from "../features/media/managedImageUpload";

type Status = "Active" | "Inactive";
type Theme = {
  id: string;
  code: string;
  name: string;
  description: string;
  backgroundImagePath: string | null;
  lightSquareColor: string;
  darkSquareColor: string;
  sortOrder: number;
  status: Status;
};
type Collection = {
  id: string;
  code: string;
  name: string;
  description: string;
  sortOrder: number;
  status: Status;
};
type Variant = {
  id: string;
  pieceCollectionId: string;
  code: string;
  name: string;
  description: string;
  cssFilter: string;
  sortOrder: number;
  status: Status;
};
type Piece = "Pawn" | "Knight" | "Bishop" | "Rook" | "Queen" | "King";
type Asset = {
  id: string;
  pieceVariantId: string;
  color: "White" | "Black";
  piece: Piece;
  imagePath: string;
};
type Border = {
  id: string;
  code: string;
  name: string;
  imagePath: string | null;
  sortOrder: number;
  status: Status;
};
type Catalog = {
  boardThemes: Theme[];
  pieceCollections: Collection[];
  pieceVariants: Variant[];
  pieceAssets: Asset[];
  boardBorders: Border[];
};
type Section = "themes" | "collections" | "borders";
type Kind = "theme" | "collection" | "variant" | "asset" | "border";
type Entry =
  | ({ kind: "theme" } & Theme)
  | ({ kind: "collection" } & Collection)
  | ({ kind: "variant" } & Variant)
  | ({ kind: "asset" } & Asset)
  | ({ kind: "border" } & Border);
type Draft = Record<string, string | number | null>;

const sectionTitle: Record<Section, string> = {
  themes: "Tableros",
  collections: "Colecciones",
  borders: "Bordes",
};
const kindLabel: Record<Kind, string> = {
  theme: "tablero",
  collection: "colección",
  variant: "variante",
  asset: "pieza",
  border: "borde",
};
const endpoint: Record<Kind, string> = {
  theme: "board-themes",
  collection: "piece-collections",
  variant: "piece-variants",
  asset: "piece-assets",
  border: "board-borders",
};
const pieceLabel: Record<Piece, string> = {
  Pawn: "Peón",
  Knight: "Caballo",
  Bishop: "Alfil",
  Rook: "Torre",
  Queen: "Dama",
  King: "Rey",
};
const pieceOrder: Piece[] = ["Pawn", "Knight", "Bishop", "Rook", "Queen", "King"];

function validCatalog(value: unknown): value is Catalog {
  const item = value as Partial<Catalog> | null;
  return (
    !!item &&
    Array.isArray(item.boardThemes) &&
    Array.isArray(item.pieceCollections) &&
    Array.isArray(item.pieceVariants) &&
    Array.isArray(item.pieceAssets) &&
    Array.isArray(item.boardBorders)
  );
}
const newDraft = (kind: Kind, parentId = ""): Draft =>
  kind === "theme"
    ? {
        code: "",
        name: "",
        description: "",
        backgroundImagePath: null,
        lightSquareColor: "#f0d9b5",
        darkSquareColor: "#b58863",
        sortOrder: 0,
        status: "Active",
      }
    : kind === "collection"
      ? { code: "", name: "", description: "", sortOrder: 0, status: "Active" }
      : kind === "variant"
        ? {
            pieceCollectionId: parentId,
            code: "",
            name: "",
            description: "",
            cssFilter: "",
            sortOrder: 0,
            status: "Active",
          }
        : kind === "asset"
          ? {
              pieceVariantId: parentId,
              color: "White",
              piece: "Pawn",
              imagePath: "",
            }
          : {
              code: "",
              name: "",
              imagePath: null,
              sortOrder: 0,
              status: "Active",
            };
const draftFrom = (entry: Entry): Draft => {
  const { id: _id, kind: _kind, ...values } = entry;
  return values;
};

export function AdminBoardAppearancePage({
  initialSection = "themes",
}: { initialSection?: Section } = {}) {
  const feedback = useFeedback();
  const [catalog, setCatalog] = useState<Catalog | null>(null);
  const [section, setSection] = useState<Section>(initialSection);
  const [screen, setScreen] = useState<"list" | "detail" | "editor">("list");
  const [selected, setSelected] = useState<Entry | null>(null);
  const [editing, setEditing] = useState<Entry | null>(null);
  const [draft, setDraft] = useState<Draft>(() => newDraft("theme"));
  const [filter, setFilter] = useState("");
  const [selectedIds, setSelectedIds] = useState<string[]>([]);
  const [childSelectedIds, setChildSelectedIds] = useState<string[]>([]);
  const [archiving, setArchiving] = useState(false);
  const load = async () => {
    try {
      const response = await apiClient.get<unknown>("/appearance/admin");
      if (!validCatalog(response.data))
        throw new Error("appearance.contract_invalid");
      setCatalog(response.data);
    } catch {
      feedback.error(
        "No se pudo cargar el catálogo",
        "Verifica el host local y el permiso de administrador.",
      );
    }
  };
  useEffect(() => {
    void load();
  }, []);
  useEffect(() => {
    setSection(initialSection);
    setScreen("list");
    setSelected(null);
    setEditing(null);
    setFilter("");
  }, [initialSection]);
  const rootRows = useMemo<Entry[]>(
    () =>
      !catalog
        ? []
        : section === "themes"
          ? catalog.boardThemes.map((item) => ({
              ...item,
              kind: "theme" as const,
            }))
          : section === "collections"
            ? catalog.pieceCollections.map((item) => ({
                ...item,
                kind: "collection" as const,
              }))
            : catalog.boardBorders.map((item) => ({
                ...item,
                kind: "border" as const,
              })),
    [catalog, section],
  );
  const rows = useMemo(
    () =>
      rootRows.filter((row) =>
        `${displayCode(row)} ${displayName(row)} ${displayDescription(row)}`
          .toLocaleLowerCase()
          .includes(filter.toLocaleLowerCase()),
      ),
    [filter, rootRows],
  );
  const variants = useMemo<Entry[]>(
    () =>
      selected?.kind === "collection" && catalog
        ? catalog.pieceVariants
            .filter((item) => item.pieceCollectionId === selected.id)
            .map((item) => ({ ...item, kind: "variant" as const }))
        : [],
    [catalog, selected],
  );
  const assets = useMemo<Entry[]>(
    () =>
      selected?.kind === "variant" && catalog
        ? catalog.pieceAssets
            .filter((item) => item.pieceVariantId === selected.id)
            .map((item) => ({ ...item, kind: "asset" as const }))
        : [],
    [catalog, selected],
  );
  const childRows =
    selected?.kind === "collection"
      ? variants
      : selected?.kind === "variant"
        ? assets
        : [];
  const selectSection = (next: Section) => {
    setSection(next);
    setScreen("list");
    setSelected(null);
    setEditing(null);
    setSelectedIds([]);
    setFilter("");
  };
  const openDetail = (entry: Entry) => {
    setSelected(entry);
    setEditing(null);
    setChildSelectedIds([]);
    setScreen("detail");
  };
  const openNew = (kind: Kind, parentId = "") => {
    setDraft(newDraft(kind, parentId));
    setEditing(null);
    setScreen("editor");
  };
  const openEdit = (entry: Entry) => {
    setSelected(entry);
    setEditing(entry);
    setDraft(draftFrom(entry));
    setScreen("editor");
  };
  const set = (key: string, value: string | number | null) =>
    setDraft((current) => ({ ...current, [key]: value }));
  const uploadMedia = async (
    file: File | undefined,
    key: "imagePath" | "backgroundImagePath",
  ) => {
    const issue = managedImageUploadError(file, 5 * 1024 * 1024);
    if (issue) {
      feedback.error("Imagen no válida", issue);
      return;
    }
    if (!file) return;
    try {
      const data = new FormData();
      data.append("file", file);
      const response = await apiClient.post<{ path?: unknown }>(
        "/appearance/media",
        data,
        { headers: { "Content-Type": "multipart/form-data" } },
      );
      if (typeof response.data?.path !== "string")
        throw new Error("appearance.media_contract_invalid");
      set(key, response.data.path);
      feedback.success(
        "Imagen cargada",
        "Guarda el registro para asociar la imagen al catálogo.",
      );
    } catch {
      feedback.error(
        "No se pudo cargar la imagen",
        "Selecciona un PNG, JPEG o WebP de hasta 5 MB.",
      );
    }
  };
  const save = async (event: FormEvent) => {
    event.preventDefault();
    const kind =
      editing?.kind ??
      (section === "themes"
        ? "theme"
        : section === "collections"
          ? "collection"
          : "border");
    try {
      if (editing)
        await apiClient.put(
          `/appearance/${endpoint[kind]}/${editing.id}`,
          draft,
        );
      else await apiClient.post(`/appearance/${endpoint[kind]}`, draft);
      await load();
      feedback.success(
        editing ? "Registro actualizado" : "Registro creado",
        `El ${kindLabel[kind]} quedó guardado en el catálogo.`,
      );
      setScreen(selected && editing ? "detail" : "list");
    } catch {
      feedback.error(
        "No se pudo guardar",
        "Revisa los campos obligatorios, la relación padre y los códigos duplicados.",
      );
    }
  };
  const archiveEntries = async (
    entries: Entry[],
    clear: (value: string[]) => void,
  ) => {
    const eligible = entries.filter(
      (entry) => "status" in entry && entry.status === "Active",
    );
    if (
      !eligible.length ||
      archiving ||
      !(await feedback.confirm(
        "¿Archivar registros seleccionados?",
        `${eligible.length} registro(s) quedarán inactivos.`,
        { confirmLabel: "Archivar", cancelLabel: "Conservar" },
      ))
    )
      return;
    setArchiving(true);
    try {
      const results = await Promise.allSettled(
        eligible.map(async (entry) => {
          await apiClient.put(
            `/appearance/${endpoint[entry.kind]}/${entry.id}`,
            { ...draftFrom(entry), status: "Inactive" },
          );
          return entry.id;
        }),
      );
      const completed = results.flatMap((result) =>
        result.status === "fulfilled" ? [result.value] : [],
      );
      clear([]);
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
          `${completed.length} registro(s) quedaron inactivos.`,
        );
    } finally {
      setArchiving(false);
    }
  };
  const columns: BackofficeGridColumn<Entry>[] = [
    {
      id: "image",
      title: "Imagen",
      render: (row) => (
        <RecordMediaPreview
          value={imageOf(row)}
          alt={`Imagen de ${displayName(row)}`}
          fallback={displayName(row).slice(0, 1).toUpperCase()}
        />
      ),
    },
    {
      id: "record",
      title: "Registro",
      render: (row) => (
        <span className="record-primary">
          <strong>{displayName(row)}</strong>
          <small>{displayDescription(row) || "Sin descripción"}</small>
        </span>
      ),
      sortValue: (row) => displayName(row),
    },
    {
      id: "code",
      title: "Código",
      render: (row) => <code>{displayCode(row)}</code>,
      sortValue: (row) => displayCode(row),
    },
    {
      id: "configuration",
      title: "Configuración",
      render: (row) => (catalog ? configurationOf(row, catalog) : "—"),
    },
    {
      id: "status",
      title: "Estado",
      render: (row) => (
        <span
          className={
            displayStatus(row) === "Active"
              ? "status-active"
              : "status-inactive"
          }
        >
          {displayStatus(row) === "Active" ? "Activo" : "Inactivo"}
        </span>
      ),
      sortValue: (row) => displayStatus(row) ?? "",
    },
  ];
  if (!catalog)
    return (
      <div className="admin-page">
        <h1>Tableros y piezas</h1>
        <p>Cargando catálogo visual…</p>
      </div>
    );
  if (screen === "detail" && selected)
    return (
      <AppearanceDetail
        entry={selected}
        catalog={catalog}
        children={childRows}
        childTotal={childRows.length}
        childSelectedIds={childSelectedIds}
        onChildSelection={setChildSelectedIds}
        archiving={archiving}
        onArchiveChildren={() =>
          void archiveEntries(
            childRows.filter((child) => childSelectedIds.includes(child.id)),
            setChildSelectedIds,
          )
        }
        onBack={() => {
          setScreen("list");
          setSelected(null);
        }}
        onEdit={() => openEdit(selected)}
        onOpenChild={openDetail}
        onNewChild={() =>
          openNew(
            selected.kind === "collection" ? "variant" : "asset",
            selected.id,
          )
        }
      />
    );
  if (screen === "editor") {
    const kind =
      editing?.kind ??
      (section === "themes"
        ? "theme"
        : section === "collections"
          ? "collection"
          : "border");
    return (
      <div className="admin-page record-editor-page">
        <section className="admin-panel record-editor">
          <div className="record-editor-heading">
            <div>
              <span>{editing ? "Edición" : "Nuevo registro"}</span>
              <h1>
                {editing
                  ? `Editar ${kindLabel[kind]}`
                  : `Nuevo ${kindLabel[kind]}`}
              </h1>
              <p>
                {kind === "variant" || kind === "asset"
                  ? "El padre se conserva visible y no se mezcla con su grilla."
                  : "Completa los campos de este registro antes de configurarlo como padre."}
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
          <AppearanceForm
            kind={kind}
            draft={draft}
            catalog={catalog}
            lockParent={Boolean(editing)}
            onSet={set}
            onUpload={uploadMedia}
            onSubmit={save}
          />
        </section>
      </div>
    );
  }
  return (
    <div className="admin-page">
      <div className="admin-page-heading">
        <span>Catálogos</span>
        <h1>Tableros y piezas</h1>
        <p>
          Gestiona Tableros, Colecciones → Variantes → recursos visuales y
          Bordes en recorridos separados.
        </p>
      </div>
      <div className="module-tabs" role="tablist">
        <button
          type="button"
          className={section === "themes" ? "active" : ""}
          onClick={() => selectSection("themes")}
        >
          Tableros
        </button>
        <button
          type="button"
          className={section === "collections" ? "active" : ""}
          onClick={() => selectSection("collections")}
        >
          Colecciones
        </button>
        <button
          type="button"
          className={section === "borders" ? "active" : ""}
          onClick={() => selectSection("borders")}
        >
          Bordes
        </button>
      </div>
      <section className="admin-panel record-toolbar">
        <div>
          <h2>Registro de {sectionTitle[section].toLowerCase()}</h2>
          <p>
            {rows.length} visible{rows.length === 1 ? "" : "s"}
          </p>
        </div>
        <div className="record-toolbar-actions">
          <BackofficeBulkArchiveButton
            selectedCount={selectedIds.length}
            eligibleCount={
              rootRows.filter(
                (row) =>
                  selectedIds.includes(row.id) &&
                  displayStatus(row) === "Active",
              ).length
            }
            busy={archiving}
            onArchive={() =>
              void archiveEntries(
                rootRows.filter((row) => selectedIds.includes(row.id)),
                setSelectedIds,
              )
            }
          />
          <label className="record-search">
            Buscar
            <input
              value={filter}
              onChange={(event) => setFilter(event.target.value)}
              placeholder="Código, nombre o detalle"
            />
          </label>
          <button
            type="button"
            className="button button-green"
            onClick={() =>
              openNew(
                section === "themes"
                  ? "theme"
                  : section === "collections"
                    ? "collection"
                    : "border",
              )
            }
          >
            Nuevo{" "}
            {section === "themes"
              ? "tablero"
              : section === "collections"
                ? "colección"
                : "borde"}
          </button>
        </div>
      </section>
      <section className="admin-panel record-grid-panel">
        <BackofficeDataGrid
          rows={rows}
          columns={columns}
          rowKey={(row) => row.id}
          rowLabel={displayName}
          label={sectionTitle[section].toLowerCase()}
          emptyMessage="No hay registros para mostrar. Crea el primero con el botón superior."
          initialSort={{ columnId: "record" }}
          onRowActivate={openDetail}
          selectedKeys={selectedIds}
          onSelectedKeysChange={setSelectedIds}
          isRowSelectable={(row) => displayStatus(row) === "Active"}
        />
      </section>
    </div>
  );
}

function AppearanceDetail({
  entry,
  catalog,
  children,
  childTotal,
  childSelectedIds,
  onChildSelection,
  archiving,
  onArchiveChildren,
  onBack,
  onEdit,
  onOpenChild,
  onNewChild,
}: {
  entry: Entry;
  catalog: Catalog;
  children: Entry[];
  childTotal: number;
  childSelectedIds: string[];
  onChildSelection: (ids: string[]) => void;
  archiving: boolean;
  onArchiveChildren: () => void;
  onBack: () => void;
  onEdit: () => void;
  onOpenChild: (entry: Entry) => void;
  onNewChild: () => void;
}) {
  const isCollection = entry.kind === "collection";
  const isVariant = entry.kind === "variant";
  const parent =
    entry.kind === "variant"
      ? catalog.pieceCollections.find(
          (item) => item.id === entry.pieceCollectionId,
        )
      : entry.kind === "asset"
        ? catalog.pieceVariants.find((item) => item.id === entry.pieceVariantId)
        : undefined;
  const childColumns: BackofficeGridColumn<Entry>[] = [
    {
      id: "image",
      title: "Imagen",
      render: (child) => (
        <RecordMediaPreview
          value={imageOf(child)}
          alt={`Imagen de ${displayName(child)}`}
          fallback={displayName(child).slice(0, 1)}
        />
      ),
    },
    {
      id: "record",
      title: "Registro",
      render: (child) => (
        <span>
          <strong>{displayName(child)}</strong>
          <small>
            {"description" in child
              ? child.description || "Sin descripción"
              : "Recurso de pieza"}
          </small>
        </span>
      ),
      sortValue: displayName,
    },
    {
      id: "code",
      title: "Código",
      render: (child) => <code>{"code" in child ? child.code : "—"}</code>,
      sortValue: displayCode,
    },
    {
      id: "status",
      title: "Estado",
      render: (child) =>
        "status" in child
          ? child.status === "Active"
            ? "Activo"
            : "Inactivo"
          : "Configurada",
      sortValue: (child) => displayStatus(child) ?? "",
    },
  ];
  return (
    <AdminRecordDetailPage
      eyebrow={`Detalle de ${kindLabel[entry.kind]}`}
      title={
        entry.kind === "asset"
          ? `${pieceLabel[entry.piece]} · ${entry.color === "White" ? "Blancas" : "Negras"}`
          : entry.name
      }
      subtitle={`${"code" in entry ? entry.code : "Recurso visual"} · ${"status" in entry ? (entry.status === "Active" ? "Activo" : "Inactivo") : "Configurado"}`}
      onBack={onBack}
      actions={
        <button type="button" className="button button-green" onClick={onEdit}>
          Editar registro
        </button>
      }
    >
      <section className="admin-panel">
        <dl className="record-detail-grid">
          <div>
            <dt>Imagen</dt>
            <dd>
              <RecordMediaPreview
                value={imageOf(entry)}
                alt={`Imagen de ${entry.kind === "asset" ? pieceLabel[entry.piece] : entry.name}`}
                fallback={(entry.kind === "asset"
                  ? pieceLabel[entry.piece]
                  : entry.name
                ).slice(0, 1)}
                variant="detail"
              />
            </dd>
          </div>
          {"code" in entry && (
            <div>
              <dt>Código</dt>
              <dd>{entry.code}</dd>
            </div>
          )}
          {"status" in entry && (
            <div>
              <dt>Estado</dt>
              <dd>
                <span
                  className={
                    entry.status === "Active"
                      ? "status-active"
                      : "status-inactive"
                  }
                >
                  {entry.status === "Active" ? "Activo" : "Inactivo"}
                </span>
              </dd>
            </div>
          )}
          {"sortOrder" in entry && (
            <div>
              <dt>Orden</dt>
              <dd>{entry.sortOrder}</dd>
            </div>
          )}
          {parent && (
            <div>
              <dt>{entry.kind === "variant" ? "Colección" : "Variante"}</dt>
              <dd>{parent.name}</dd>
            </div>
          )}
          {entry.kind === "theme" && (
            <>
              <div>
                <dt>Color claro</dt>
                <dd>{entry.lightSquareColor}</dd>
              </div>
              <div>
                <dt>Color oscuro</dt>
                <dd>{entry.darkSquareColor}</dd>
              </div>
            </>
          )}
          {entry.kind === "asset" && (
            <>
              <div>
                <dt>Pieza</dt>
                <dd>{pieceLabel[entry.piece]}</dd>
              </div>
              <div>
                <dt>Color</dt>
                <dd>{entry.color === "White" ? "Blancas" : "Negras"}</dd>
              </div>
            </>
          )}
          {entry.kind === "variant" && (
            <div className="record-detail-wide">
              <dt>Filtro visual</dt>
              <dd>{entry.cssFilter || "Sin filtro"}</dd>
            </div>
          )}
          {"description" in entry && (
            <div className="record-detail-wide">
              <dt>Descripción</dt>
              <dd>{entry.description || "Sin descripción"}</dd>
            </div>
          )}
        </dl>
      </section>
      {(isCollection || isVariant) && (
        <section className="admin-panel record-detail-children">
          <div className="record-editor-heading">
            <div>
              <span>Registros relacionados</span>
              <h2>
                {isCollection ? "Variantes de piezas" : "Imágenes de piezas"}
              </h2>
              <p>
                {childTotal} registro{childTotal === 1 ? "" : "s"} hijo
                {childTotal === 1 ? "" : "s"}.
              </p>
            </div>
            <div className="record-toolbar-actions">
              <BackofficeBulkArchiveButton
                selectedCount={childSelectedIds.length}
                eligibleCount={
                  children.filter(
                    (child) =>
                      childSelectedIds.includes(child.id) &&
                      displayStatus(child) === "Active",
                  ).length
                }
                busy={archiving}
                onArchive={onArchiveChildren}
              />
              <button
                type="button"
                className="button button-small button-green"
                onClick={onNewChild}
              >
                Nuevo {isCollection ? "variante" : "recurso de pieza"}
              </button>
            </div>
          </div>
          <BackofficeDataGrid
            rows={children}
            columns={childColumns}
            rowKey={(child) => child.id}
            rowLabel={displayName}
            label={isCollection ? "variantes de piezas" : "imágenes de piezas"}
            emptyMessage="Aún no hay registros hijos configurados."
            initialSort={{ columnId: "record" }}
            onRowActivate={onOpenChild}
            selectedKeys={childSelectedIds}
            onSelectedKeysChange={onChildSelection}
            isRowSelectable={(child) => displayStatus(child) === "Active"}
          />
        </section>
      )}
      {isCollection && (
        <CollectionPieceAssets collectionId={entry.id} catalog={catalog} />
      )}
    </AdminRecordDetailPage>
  );
}

function CollectionPieceAssets({
  collectionId,
  catalog,
}: {
  collectionId: string;
  catalog: Catalog;
}) {
  const variants = catalog.pieceVariants.filter(
    (item) => item.pieceCollectionId === collectionId,
  );
  const variantOrder = new Map(
    variants.map((variant) => [variant.id, variant.sortOrder]),
  );
  // Legacy models collection pieces and color variants as two independent
  // child relations (TABColeccion→TABPieza and TABColeccion→TABVariante).
  // ChessAI stores renderable assets below each variant, so aggregating every
  // asset here duplicates each base piece by variant and board color. Keep one
  // representative per canonical piece; the complete resources remain in the
  // selected variant detail immediately above.
  const pieces = Array.from(
    catalog.pieceAssets
    .map((asset) => ({
      asset,
      variant: variants.find((item) => item.id === asset.pieceVariantId),
    }))
    .filter(
      (item): item is { asset: Asset; variant: Variant } => !!item.variant,
    )
    .sort(
      (left, right) =>
        (variantOrder.get(left.variant.id) ?? 0) -
          (variantOrder.get(right.variant.id) ?? 0) ||
        (left.asset.color === "White" ? -1 : 1) -
          (right.asset.color === "White" ? -1 : 1),
    )
    .reduce((byPiece, item) => {
      if (!byPiece.has(item.asset.piece))
        byPiece.set(item.asset.piece, item.asset);
      return byPiece;
    }, new Map<Piece, Asset>()),
  )
    .sort(
      ([left], [right]) => pieceOrder.indexOf(left) - pieceOrder.indexOf(right),
    )
    .map(([, asset]) => asset);
  return (
    <section className="admin-panel record-detail-children">
      <div className="record-editor-heading">
        <div>
          <span>Catálogo de la colección</span>
          <h2>Piezas</h2>
          <p>
            {pieces.length} pieza{pieces.length === 1 ? "" : "s"} propia
            {pieces.length === 1 ? "" : "s"} de la colección. Los colores se
            administran como variantes separadas, igual que en legacy.
          </p>
        </div>
        <BackofficeBulkArchiveButton selectedCount={0} />
      </div>
      {pieces.length === 0 ? (
        <p className="table-empty">
          No hay piezas asociadas. Ingresa a una variante para configurar sus
          recursos visuales.
        </p>
      ) : (
        <div className="record-grid-scroll">
          <table className="record-grid">
            <thead>
              <tr>
                <th>Imagen</th>
                <th>Pieza</th>
              </tr>
            </thead>
            <tbody>
              {pieces.map((asset) => (
                <tr key={asset.id}>
                  <td>
                    <RecordMediaPreview
                      value={asset.imagePath}
                      alt={`Imagen de ${pieceLabel[asset.piece]}`}
                      fallback={pieceLabel[asset.piece][0]}
                    />
                  </td>
                  <td>{pieceLabel[asset.piece]}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  );
}

function AppearanceForm({
  kind,
  draft,
  catalog,
  lockParent,
  onSet,
  onUpload,
  onSubmit,
}: {
  kind: Kind;
  draft: Draft;
  catalog: Catalog;
  lockParent: boolean;
  onSet: (key: string, value: string | number | null) => void;
  onUpload: (
    file: File | undefined,
    key: "imagePath" | "backgroundImagePath",
  ) => void;
  onSubmit: (event: FormEvent) => void;
}) {
  const imageKey = kind === "theme" ? "backgroundImagePath" : "imagePath";
  const collectionOptions = catalog.pieceCollections.filter(
    (item) => item.status === "Active" || item.id === draft.pieceCollectionId,
  );
  const variantOptions = catalog.pieceVariants
    .filter(
      (item) => item.status === "Active" || item.id === draft.pieceVariantId,
    )
    .filter((item) =>
      catalog.pieceCollections.some(
        (collection) =>
          collection.id === item.pieceCollectionId &&
          (collection.status === "Active" || item.id === draft.pieceVariantId),
      ),
    );
  return (
    <form className="catalog-form" onSubmit={onSubmit}>
      {(kind === "variant" || kind === "asset") && (
        <label>
          {kind === "variant" ? "Colección padre" : "Variante padre"}
          <select
            required
            disabled={lockParent}
            value={String(
              draft[
                kind === "variant" ? "pieceCollectionId" : "pieceVariantId"
              ] ?? "",
            )}
            onChange={(event) =>
              onSet(
                kind === "variant" ? "pieceCollectionId" : "pieceVariantId",
                event.target.value,
              )
            }
          >
            {kind === "variant" ? (
              <>
                <option value="">Selecciona una colección</option>
                {collectionOptions.map((item) => (
                  <option key={item.id} value={item.id}>
                    {item.name}
                  </option>
                ))}
              </>
            ) : (
              <>
                <option value="">Selecciona una variante</option>
                {variantOptions.map((item) => (
                  <option key={item.id} value={item.id}>
                    {item.name}
                  </option>
                ))}
              </>
            )}
          </select>
          {lockParent && (
            <small>La relación padre no cambia durante la edición.</small>
          )}
        </label>
      )}
      {kind !== "asset" && (
        <>
          <Text
            label="Código"
            value={String(draft.code ?? "")}
            onSet={(value) => onSet("code", value)}
          />
          <Text
            label="Nombre"
            value={String(draft.name ?? "")}
            onSet={(value) => onSet("name", value)}
          />
        </>
      )}
      {(kind === "theme" || kind === "collection" || kind === "variant") && (
        <Text
          label="Descripción"
          value={String(draft.description ?? "")}
          onSet={(value) => onSet("description", value)}
          required={false}
        />
      )}{" "}
      {kind === "variant" && (
        <Text
          label="Filtro CSS de piezas"
          value={String(draft.cssFilter ?? "")}
          onSet={(value) => onSet("cssFilter", value)}
          required={false}
        />
      )}
      {kind === "theme" && (
        <>
          <Text
            label="Color claro"
            value={String(draft.lightSquareColor ?? "")}
            onSet={(value) => onSet("lightSquareColor", value)}
          />
          <Text
            label="Color oscuro"
            value={String(draft.darkSquareColor ?? "")}
            onSet={(value) => onSet("darkSquareColor", value)}
          />
        </>
      )}
      {kind === "asset" && (
        <>
          <label>
            Color
            <select
              disabled={lockParent}
              value={String(draft.color)}
              onChange={(event) => onSet("color", event.target.value)}
            >
              <option value="White">Blancas</option>
              <option value="Black">Negras</option>
            </select>
          </label>
          <label>
            Pieza
            <select
              disabled={lockParent}
              value={String(draft.piece)}
              onChange={(event) => onSet("piece", event.target.value)}
            >
              {Object.entries(pieceLabel).map(([value, label]) => (
                <option key={value} value={value}>
                  {label}
                </option>
              ))}
            </select>
          </label>
        </>
      )}
      <fieldset className="record-media-field">
        <legend>
          {kind === "theme"
            ? "Imagen de fondo"
            : kind === "asset"
              ? "Imagen de pieza"
              : "Imagen de borde"}
        </legend>
        {draft[imageKey] ? (
          <RecordMediaPreview
            value={String(draft[imageKey])}
            alt="Vista previa de imagen"
            fallback="?"
            variant="detail"
          />
        ) : (
          <small>Sin imagen asociada.</small>
        )}
        <label>
          Seleccionar PNG, JPEG o WebP (máx. 5 MB)
          <input
            accept="image/png,image/jpeg,image/webp"
            type="file"
            onChange={(event) => onUpload(event.target.files?.[0], imageKey)}
          />
        </label>
        {draft[imageKey] && (
          <button
            type="button"
            className="button button-small button-ghost"
            onClick={() => onSet(imageKey, kind === "asset" ? "" : null)}
          >
            Quitar imagen
          </button>
        )}
      </fieldset>
      {kind !== "asset" && (
        <>
          <NumberField
            label="Orden"
            value={Number(draft.sortOrder ?? 0)}
            onSet={(value) => onSet("sortOrder", value)}
          />
          <label>
            Estado
            <select
              value={String(draft.status ?? "Active")}
              onChange={(event) => onSet("status", event.target.value)}
            >
              <option value="Active">Activo</option>
              <option value="Inactive">Inactivo</option>
            </select>
          </label>
        </>
      )}
      <div className="record-editor-actions">
        <button className="button button-green" type="submit">
          Guardar {kindLabel[kind]}
        </button>
      </div>
    </form>
  );
}
function Text({
  label,
  value,
  onSet,
  required = true,
}: {
  label: string;
  value: string;
  onSet: (value: string) => void;
  required?: boolean;
}) {
  return (
    <label>
      {label}
      <input
        required={required}
        value={value}
        onChange={(event) => onSet(event.target.value)}
      />
    </label>
  );
}
function NumberField({
  label,
  value,
  onSet,
}: {
  label: string;
  value: number;
  onSet: (value: number) => void;
}) {
  return (
    <label>
      {label}
      <input
        type="number"
        min="0"
        value={value}
        onChange={(event) => onSet(Number(event.target.value))}
      />
    </label>
  );
}
function imageOf(entry: Entry): string | null {
  return entry.kind === "theme"
    ? entry.backgroundImagePath
    : entry.kind === "border" || entry.kind === "asset"
      ? entry.imagePath
      : null;
}
function displayName(entry: Entry): string {
  return entry.kind === "asset"
    ? `${pieceLabel[entry.piece]} · ${entry.color === "White" ? "Blancas" : "Negras"}`
    : entry.name;
}
function displayCode(entry: Entry): string {
  return entry.kind === "asset" ? "—" : entry.code;
}
function displayStatus(entry: Entry): Status | undefined {
  return "status" in entry ? entry.status : undefined;
}
function displayDescription(entry: Entry): string {
  return "description" in entry ? entry.description : "";
}
function configurationOf(entry: Entry, catalog: Catalog): string {
  if (entry.kind === "theme")
    return `${entry.lightSquareColor} · ${entry.darkSquareColor} · orden ${entry.sortOrder}`;
  if (entry.kind === "collection")
    return `${catalog.pieceVariants.filter((item) => item.pieceCollectionId === entry.id).length} variantes · orden ${entry.sortOrder}`;
  if (entry.kind === "asset") {
    const variant = catalog.pieceVariants.find(
      (item) => item.id === entry.pieceVariantId,
    );
    const collection = variant
      ? catalog.pieceCollections.find(
          (item) => item.id === variant.pieceCollectionId,
        )
      : undefined;
    return `${collection?.name ?? "Colección no disponible"} · ${variant?.name ?? "Variante no disponible"}`;
  }
  return `Orden ${entry.sortOrder}`;
}

const canonicalPieces = Object.entries(pieceLabel).map(([code, name]) => ({
  code: code as Piece,
  name,
}));

/**
 * GENPieza in legacy is the canonical chess vocabulary.  In the modern system
 * this is intentionally read-only: the rules engine accepts exactly these six
 * identities.  Administrators manage each visual representation beneath a
 * collection and one of its variants, never by inventing a new chess piece.
 */
export function AdminPiecesPage() {
  const feedback = useFeedback();
  const [catalog, setCatalog] = useState<Catalog | null>(null);
  const [filter, setFilter] = useState("");
  useEffect(() => {
    void (async () => {
      try {
        const response = await apiClient.get<unknown>("/appearance/admin");
        if (!validCatalog(response.data))
          throw new Error("appearance.contract_invalid");
        setCatalog(response.data);
      } catch {
        feedback.error(
          "No se pudo cargar el catálogo",
          "Verifica el host local y el permiso de administrador.",
        );
      }
    })();
  }, [feedback]);
  const rows = canonicalPieces.filter((item) =>
    `${item.code} ${item.name}`
      .toLocaleLowerCase("es-PE")
      .includes(filter.toLocaleLowerCase("es-PE")),
  );
  const pieceColumns: BackofficeGridColumn<(typeof canonicalPieces)[number]>[] =
    [
      {
        id: "record",
        title: "Registro",
        render: (row) => <strong>{row.name}</strong>,
        sortValue: (row) => row.name,
      },
      {
        id: "code",
        title: "Código",
        render: (row) => <code>{row.code}</code>,
        sortValue: (row) => row.code,
      },
      {
        id: "status",
        title: "Estado",
        render: () => <span className="status-active">Activo protegido</span>,
      },
    ];
  if (!catalog)
    return (
      <div className="admin-page">
        <h1>Piezas</h1>
        <p>Cargando catálogo canónico…</p>
      </div>
    );
  return (
    <div className="admin-page">
      <div className="admin-page-heading">
        <span>Catálogos</span>
        <h1>Piezas</h1>
        <p>
          Catálogo canónico de las seis piezas permitidas por el motor. Las
          imágenes se administran desde Colecciones → Variantes.
        </p>
      </div>
      <section className="admin-panel record-toolbar">
        <div>
          <h2>Registro de piezas</h2>
          <p>
            {rows.length} visible{rows.length === 1 ? "" : "s"}
          </p>
        </div>
        <div className="record-toolbar-actions">
          <BackofficeBulkArchiveButton selectedCount={0} />
          <label className="record-search">
            Buscar
            <input
              value={filter}
              onChange={(event) => setFilter(event.target.value)}
              placeholder="Código o nombre"
            />
          </label>
        </div>
      </section>
      <section className="admin-panel record-grid-panel">
        <BackofficeDataGrid
          rows={rows}
          columns={pieceColumns}
          rowKey={(row) => row.code}
          rowLabel={(row) => row.name}
          label="piezas"
          emptyMessage="No hay piezas que coincidan con la búsqueda."
          initialSort={{ columnId: "record" }}
          isRowSelectable={() => false}
        />
      </section>
    </div>
  );
}
export const AdminBoardsPage = () => (
  <AdminBoardAppearancePage initialSection="themes" />
);
export const AdminCollectionsPage = () => (
  <AdminBoardAppearancePage initialSection="collections" />
);
export const AdminBordersPage = () => (
  <AdminBoardAppearancePage initialSection="borders" />
);
