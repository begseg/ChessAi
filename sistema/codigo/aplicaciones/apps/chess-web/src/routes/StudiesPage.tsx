import { Fragment, useEffect, useState } from "react";
import { createPortal } from "react-dom";
import { Link, useNavigate, useSearchParams } from "react-router-dom";
import { apiClient } from "../infrastructure/http/apiClient";
import { useFeedback } from "../components/FeedbackDialog";
import { useAppSelector } from "../app/hooks";
import { buildAnalysisUrl } from "../features/chess/analysisNavigation";
import "./StudiesPage.css";

type Variation = {
  id: string;
  parentVariationId?: string | null;
  name: string;
  fen: string;
  pgn: string;
  orientation: string;
  sortOrder: number;
};
type Chapter = {
  id: string;
  name: string;
  fen: string;
  pgn: string;
  orientation: string;
  sortOrder: number;
  variations: Variation[];
};
type Study = {
  id: string;
  title: string;
  description: string;
  visibility: string;
  status: string;
  createdAtUtc: string;
  chapters: Chapter[];
};
type PublicStudyPage = {
  items: Study[];
  page: number;
  pageSize: number;
  totalCount: number;
};
type StudyGuest = {
  userId: string;
  displayName: string;
  role: string;
  isActive: boolean;
  createdAtUtc: string;
  revokedAtUtc?: string | null;
};
type StudyShareLink = { id: string; expiresAtUtc: string; createdAtUtc: string; revokedAtUtc?: string | null };
type CreatedStudyShareLink = { id: string; token: string; expiresAtUtc: string };
type Player = { userId: string; displayName: string };

function apiDetail(error: unknown) {
  return typeof error === "object" && error !== null && "response" in error
    ? (error as { response?: { data?: { detail?: string } } }).response?.data?.detail
    : undefined;
}

export function StudiesPage() {
  const feedback = useFeedback();
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const detailStudyId = searchParams.get("estudio");
  const user = useAppSelector((state) => state.auth.user);
  const [studies, setStudies] = useState<Study[]>([]);
  const [publicPage, setPublicPage] = useState(1);
  const [publicTotal, setPublicTotal] = useState(0);
  const [publicSearch, setPublicSearch] = useState("");
  const [publicSearchInput, setPublicSearchInput] = useState("");
  const [mine, setMine] = useState<Study[]>([]);
  const [shared, setShared] = useState<Study[]>([]);
  const [guests, setGuests] = useState<Record<string, StudyGuest[]>>({});
  const [guestUserIds, setGuestUserIds] = useState<Record<string, string>>({});
  const [guestRoles, setGuestRoles] = useState<Record<string, string>>({});
  const [shareLinks, setShareLinks] = useState<Record<string, StudyShareLink[]>>({});
  const [newShareLinks, setNewShareLinks] = useState<Record<string, string>>({});
  const [players, setPlayers] = useState<Player[]>([]);
  const [loading, setLoading] = useState(true);
  const [title, setTitle] = useState("");
  const [description, setDescription] = useState("");
  const [visibility, setVisibility] = useState("Private");
  const [activeTab, setActiveTab] = useState<"private" | "public" | "shared">("private");
  const [studyTabs, setStudyTabs] = useState<Record<string, "info" | "chapters" | "collaborators">>({});
  const [selectedStudyIds, setSelectedStudyIds] = useState<string[]>([]);
  const [collaboratorInviteStudyId, setCollaboratorInviteStudyId] = useState<string | null>(null);
  const [collaboratorSearch, setCollaboratorSearch] = useState("");
  const [sendingInvitation, setSendingInvitation] = useState(false);
  const [invitationStatus, setInvitationStatus] = useState("");
  const [createModalOpen, setCreateModalOpen] = useState(false);
  const [editingStudy, setEditingStudy] = useState<Study | null>(null);
  const [chapterModalStudy, setChapterModalStudy] = useState<Study | null>(null);
  const [chapterPgnFileName, setChapterPgnFileName] = useState("");
  const [chapter, setChapter] = useState({
    studyId: "",
    name: "",
    fen: "",
    pgn: "*",
    orientation: "white",
    sortOrder: 0,
  });
  const [editingChapter, setEditingChapter] = useState<{
    studyId: string;
    chapterId: string;
    name: string;
    fen: string;
    pgn: string;
    orientation: string;
    sortOrder: number;
  } | null>(null);
  const selectedStudyTab = (studyId: string) => studyTabs[studyId] ?? "chapters";
  useEffect(() => {
    const search = collaboratorSearch.trim();
    if (!collaboratorInviteStudyId || search.length < 2) return;
    let current = true;
    const timer = window.setTimeout(() => {
      void apiClient.get<Player[]>(`/game-challenges/players?search=${encodeURIComponent(search)}`)
        .then((response) => { if (current) setPlayers(response.data); })
        .catch(() => { if (current) setPlayers([]); });
    }, 200);
    return () => { current = false; window.clearTimeout(timer); };
  }, [collaboratorInviteStudyId, collaboratorSearch]);
  useEffect(() => {
    if (!collaboratorInviteStudyId) return;
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = "hidden";
    return () => {
      document.body.style.overflow = previousOverflow;
    };
  }, [collaboratorInviteStudyId]);
  const load = async (
    requestedPage = publicPage,
    requestedSearch = publicSearch,
  ) => {
    setLoading(true);
    try {
      const query = new URLSearchParams({
        page: String(requestedPage),
        pageSize: "12",
      });
      if (requestedSearch.trim()) query.set("search", requestedSearch.trim());
      const [publicStudies, ownStudies, sharedStudies, directory] =
        await Promise.all([
          apiClient.get<PublicStudyPage>(
            `/studies/public/discover?${query.toString()}`,
          ),
          user
            ? apiClient.get<Study[]>("/studies/mine")
            : Promise.resolve({ data: [] as Study[] }),
          user
            ? apiClient.get<Study[]>("/studies/shared")
            : Promise.resolve({ data: [] as Study[] }),
          user
            ? apiClient.get<Player[]>("/game-challenges/players")
            : Promise.resolve({ data: [] as Player[] }),
        ]);
      setStudies(publicStudies.data.items);
      setPublicPage(publicStudies.data.page);
      setPublicTotal(publicStudies.data.totalCount);
      setMine(ownStudies.data);
      setShared(sharedStudies.data);
      setPlayers(directory.data);
    } catch {
      feedback.error(
        "No se pudieron cargar los estudios",
        "Inténtalo nuevamente cuando se recupere la conexión.",
      );
    } finally {
      setLoading(false);
    }
  };
  useEffect(() => {
    void load();
  }, [user]);
  const searchPublic = () => {
    setPublicSearch(publicSearchInput);
    void load(1, publicSearchInput);
  };
  const create = async () => {
    try {
      await apiClient.post("/studies", {
        title,
        description,
        visibility,
        status: "Active",
      });
      setTitle("");
      setDescription("");
      setVisibility("Private");
      setCreateModalOpen(false);
      await load();
      feedback.success(
        "Estudio creado",
        "El estudio quedó disponible solo para ti hasta que elijas publicarlo.",
      );
    } catch {
      feedback.error(
        "No se pudo crear el estudio",
        "Revisa el título y vuelve a intentarlo.",
      );
    }
  };
  const updateStudyStatus = async (
    study: Study,
    status: "Active" | "Archived",
  ) => {
    try {
      await apiClient.put(`/studies/${study.id}`, {
        title: study.title,
        description: study.description,
        visibility: study.visibility,
        status,
      });
      await load();
      feedback.success(
        status === "Archived" ? "Estudio archivado" : "Estudio restaurado",
        status === "Archived"
          ? "El estudio dejó de estar disponible para el catálogo público y conserva sus capítulos."
          : "El estudio recuperó su estado activo y su visibilidad configurada.",
      );
    } catch {
      feedback.error(
        "No se pudo actualizar el estudio",
        "Revisa tu sesión e inténtalo nuevamente.",
      );
    }
  };
  const toggleStudySelection = (studyId: string) => setSelectedStudyIds((current) => current.includes(studyId) ? current.filter((id) => id !== studyId) : [...current, studyId]);
  const archiveSelectedStudies = async () => {
    const selected = mine.filter((study) => selectedStudyIds.includes(study.id) && study.status !== "Archived");
    if (selected.length === 0) return;
    try {
      await Promise.all(selected.map((study) => apiClient.put(`/studies/${study.id}`, { title: study.title, description: study.description, visibility: study.visibility, status: "Archived" })));
      setSelectedStudyIds([]);
      await load();
      feedback.success("Estudios archivados", `${selected.length} estudio${selected.length === 1 ? "" : "s"} fue${selected.length === 1 ? "" : "ron"} archivado${selected.length === 1 ? "" : "s"}.`);
    } catch {
      feedback.error("No se pudieron archivar los estudios", "Actualiza la grilla y vuelve a intentarlo.");
    }
  };
  const saveStudy = async () => {
    if (!editingStudy || !editingStudy.title.trim()) return;
    try {
      await apiClient.put(`/studies/${editingStudy.id}`, {
        title: editingStudy.title,
        description: editingStudy.description,
        visibility: editingStudy.visibility,
        status: editingStudy.status,
      });
      setEditingStudy(null);
      await load();
      feedback.success(
        "Estudio actualizado",
        "El título, la descripción, la visibilidad y el estado fueron guardados.",
      );
    } catch {
      feedback.error(
        "No se pudo actualizar el estudio",
        "Revisa el título e inténtalo nuevamente.",
      );
    }
  };
  const addChapter = async () => {
    try {
      await apiClient.post(`/studies/${chapter.studyId}/chapters`, {
        name: chapter.name,
        fen: chapter.fen,
        pgn: chapter.pgn,
        orientation: chapter.orientation,
        sortOrder: chapter.sortOrder,
      });
      setChapter({
        studyId: "",
        name: "",
        fen: "",
        pgn: "*",
        orientation: "white",
        sortOrder: 0,
      });
      setChapterPgnFileName("");
      setChapterModalStudy(null);
      await load();
      feedback.success(
        "Capítulo agregado",
        "El capítulo fue guardado en tu estudio.",
      );
    } catch (error) {
      feedback.error(
        "No se pudo guardar el capítulo",
        apiDetail(error) ?? "Revisa el FEN, el PGN, la orientación y el orden.",
      );
    }
  };
  const openChapterModal = (study: Study) => {
    setChapter({
      studyId: study.id,
      name: "",
      fen: "",
      pgn: "*",
      orientation: "white",
      sortOrder: study.chapters.length,
    });
    setChapterPgnFileName("");
    setChapterModalStudy(study);
  };
  const loadPgnFile = async (file?: File) => {
    if (!file) return;
    try {
      const content = await file.text();
      setChapter((current) => ({ ...current, pgn: content || "*" }));
      setChapterPgnFileName(file.name);
    } catch {
      feedback.error(
        "No se pudo leer el archivo PGN",
        "Selecciona un archivo de texto PGN e inténtalo nuevamente.",
      );
    }
  };
  const updateChapter = async () => {
    if (!editingChapter) return;
    try {
      await apiClient.put(
        `/studies/${editingChapter.studyId}/chapters/${editingChapter.chapterId}`,
        {
          name: editingChapter.name,
          fen: editingChapter.fen,
          pgn: editingChapter.pgn,
          orientation: editingChapter.orientation,
          sortOrder: editingChapter.sortOrder,
        },
      );
      setEditingChapter(null);
      await load();
      feedback.success(
        "Capítulo actualizado",
        "La posición, PGN y orden quedaron actualizados.",
      );
    } catch {
      feedback.error(
        "No se pudo actualizar el capítulo",
        "Revisa FEN, PGN, orientación y orden antes de guardar.",
      );
    }
  };
  const deleteChapter = async (studyId: string, chapterId: string) => {
    try {
      await apiClient.delete(`/studies/${studyId}/chapters/${chapterId}`);
      if (editingChapter?.chapterId === chapterId) setEditingChapter(null);
      await load();
      feedback.success(
        "Capítulo eliminado",
        "El capítulo y sus variantes asociadas fueron retirados del estudio.",
      );
    } catch {
      feedback.error(
        "No se pudo eliminar el capítulo",
        "Revisa tus permisos e inténtalo nuevamente.",
      );
    }
  };
  const loadGuests = async (studyId: string) => {
    try {
      const response = await apiClient.get<StudyGuest[]>(
        `/studies/${studyId}/guests`,
      );
      setGuests((current) => ({ ...current, [studyId]: response.data }));
    } catch {
      feedback.error(
        "No se pudieron cargar los invitados",
        "Solo la persona propietaria puede administrar la colaboración.",
      );
    }
  };
  const grantGuest = async (studyId: string) => {
    const userId = guestUserIds[studyId]?.trim();
    if (!userId || sendingInvitation) return false;
    setSendingInvitation(true);
    setInvitationStatus("Enviando invitación…");
    try {
      const response = await apiClient.post<StudyGuest[]>(
        `/studies/${studyId}/guests`,
        { userId, role: guestRoles[studyId] ?? "Editor" },
      );
      setGuests((current) => ({ ...current, [studyId]: response.data }));
      setGuestUserIds((current) => ({ ...current, [studyId]: "" }));
      setInvitationStatus("Invitación enviada. El colaborador ya figura como activo.");
      feedback.success(
        "Invitado agregado",
        (guestRoles[studyId] ?? "Editor") === "Editor" ? "La persona puede editar capítulos mientras el estudio siga privado y activo." : "La persona puede consultar el estudio, sin modificarlo.",
      );
      return true;
    } catch {
      setInvitationStatus("No se pudo enviar la invitación. Revisa la cuenta seleccionada.");
      feedback.error(
        "No se pudo agregar al invitado",
        "Verifica el identificador de una cuenta activa y que no sea la persona propietaria.",
      );
      return false;
    } finally { setSendingInvitation(false); }
  };
  const loadShareLinks = async (studyId: string) => {
    try { const response = await apiClient.get<StudyShareLink[]>(`/studies/${studyId}/share-links`); setShareLinks(current => ({ ...current, [studyId]: response.data })); }
    catch { feedback.error("No se pudieron cargar los enlaces", "Solo la persona propietaria puede administrar enlaces temporales."); }
  };
  const createShareLink = async (studyId: string) => {
    try {
      const response = await apiClient.post<CreatedStudyShareLink>(`/studies/${studyId}/share-links`, { expiresInHours: 24 });
      setNewShareLinks(current => ({ ...current, [studyId]: `${window.location.origin}/estudios/compartido/${response.data.token}` }));
      await loadShareLinks(studyId);
      feedback.success("Enlace temporal creado", "El enlace es de solo lectura y vence en 24 horas. Compártelo únicamente con la persona autorizada.");
    } catch { feedback.error("No se pudo crear el enlace", "El estudio debe ser privado y estar activo."); }
  };
  const revokeShareLink = async (studyId: string, linkId: string) => {
    try { await apiClient.delete(`/studies/${studyId}/share-links/${linkId}`); await loadShareLinks(studyId); feedback.success("Enlace revocado", "El enlace ya no permite consultar el estudio."); }
    catch { feedback.error("No se pudo revocar el enlace", "Inténtalo nuevamente."); }
  };
  const revokeGuest = async (studyId: string, userId: string) => {
    try {
      await apiClient.delete(`/studies/${studyId}/guests/${userId}`);
      await loadGuests(studyId);
      feedback.success(
        "Acceso revocado",
        "La persona ya no puede consultar ni editar este estudio privado.",
      );
    } catch {
      feedback.error("No se pudo revocar el acceso", "Inténtalo nuevamente.");
    }
  };
  const downloadStudyPgn = (study: Study) => {
    const chapters = [...study.chapters]
      .sort((left, right) => left.sortOrder - right.sortOrder)
      .map((item) => {
        const pgn = item.pgn.trim() === "*" ? "" : item.pgn.trim();
        const safeName = item.name.replaceAll('"', "'");
        const safeFen = item.fen.replaceAll('"', "'");
        return '[Event "' + safeName + '"]\n[Site "ChessFace"]\n[FEN "' + safeFen + '"]\n[SetUp "1"]\n\n' + (pgn || "*");
      })
      .join("\n\n");
    const baseName = study.title.trim().replace(/[^a-z0-9]+/gi, "-").replace(/^-|-$/g, "").toLowerCase() || "estudio";
    const url = URL.createObjectURL(new Blob([chapters], { type: "application/x-chess-pgn;charset=utf-8" }));
    const anchor = document.createElement("a");
    anchor.href = url;
    anchor.download = baseName + ".pgn";
    anchor.click();
    URL.revokeObjectURL(url);
    feedback.success("PGN exportado", "Se descargaron los capítulos del estudio en el orden configurado.");
  };
  const analysisUrl = (item: Chapter) => buildAnalysisUrl({
    fen: item.fen,
    pgn: item.pgn,
    source: 'study',
    returnTo: '/estudios',
    title: item.name,
    orientation: item.orientation === 'black' ? 'b' : 'w',
  });
  return (
    <div className="workspace-page studies-dashboard-page">
      <div className="page-container studies-dashboard-shell">
        <header className="studies-dashboard-header">
          <div className="studies-dashboard-heading"><span className="eyebrow">Estudios</span><h1>Mis Estudios</h1><p>Gestiona tus colecciones privadas de análisis y capítulos.</p></div>
          <div className="studies-dashboard-actions">{user && <button className="button button-green" type="button" onClick={() => setCreateModalOpen(true)}>＋ Nuevo estudio</button>}{user && <Link className="button button-ghost button-small" to={buildAnalysisUrl({ source: 'position', returnTo: '/estudios', title: 'Análisis de posición' })}>Analizar posición</Link>}</div>
        </header>
        <section className="studies-dashboard-filters">
          <div className="studies-visibility-tabs" role="tablist" aria-label="Visibilidad de estudios">
            <button type="button" role="tab" aria-selected={activeTab === "private"} className={activeTab === "private" ? "active" : ""} onClick={() => setActiveTab("private")}>▣ Privados</button>
            <button type="button" role="tab" aria-selected={activeTab === "public"} className={activeTab === "public" ? "active" : ""} onClick={() => setActiveTab("public")}>◎ Públicos</button>
            {user && <button type="button" role="tab" aria-selected={activeTab === "shared"} className={activeTab === "shared" ? "active" : ""} onClick={() => setActiveTab("shared")}>♟ Compartidos conmigo</button>}
          </div>
          {activeTab === "public" && <form className="studies-search-box" onSubmit={(event) => { event.preventDefault(); searchPublic(); }}>
            <label className="studies-search-field">
              <span aria-hidden="true">⌕</span>
              <input aria-label="Buscar estudios" value={publicSearchInput} onChange={(event) => setPublicSearchInput(event.target.value)} placeholder="Buscar estudio por título..." />
            </label>
            <button className="button button-green button-small" type="submit">Buscar</button>
            {publicSearch && <button className="button button-ghost button-small" type="button" onClick={() => { setPublicSearch(""); setPublicSearchInput(""); void load(1, ""); }}>Limpiar</button>}
          </form>}
        </section>
        {user && activeTab === "private" && (
          <section className="record-detail studies-private-panel">
            <div className="studies-panel-heading"><div><span className="eyebrow">Biblioteca personal</span><h2>{detailStudyId ? "Detalle del estudio" : "Mis estudios"}</h2></div>{detailStudyId && <Link className="button button-ghost button-small" to="/estudios">← Volver a la grilla</Link>}</div>
            {createModalOpen && <div className="catalog-form study-create-form is-open" role="dialog" aria-modal="true" aria-label="Crear un nuevo estudio">
              <header><h3>Crear un nuevo estudio</h3><button type="button" aria-label="Cerrar creación de estudio" onClick={() => setCreateModalOpen(false)}>×</button></header>
              <label>
                Título
                <input
                  value={title}
                  onChange={(event) => setTitle(event.target.value)}
                />
              </label>
              <label>
                Descripción
                <textarea
                  value={description}
                  onChange={(event) => setDescription(event.target.value)}
                />
              </label>
              <label>
                Visibilidad
                <select
                  value={visibility}
                  onChange={(event) => setVisibility(event.target.value)}
                >
                  <option>Private</option>
                  <option>Unlisted</option>
                  <option>Public</option>
                </select>
              </label>
              <button
                className="button button-green"
                type="button"
                disabled={!title.trim()}
                onClick={() => void create()}
              >
                Crear estudio
              </button>
              <button className="button button-ghost" type="button" onClick={() => setCreateModalOpen(false)}>Cancelar</button>
            </div>}
            {mine.length === 0 ? <div className="studies-empty"><strong>Aún no tienes estudios privados.</strong><button className="button button-green button-small" type="button" onClick={() => setCreateModalOpen(true)}>Crear el primero</button></div> : <>
              {!detailStudyId && <><div className="study-list-toolbar"><span>{selectedStudyIds.length ? `${selectedStudyIds.length} seleccionado${selectedStudyIds.length === 1 ? "" : "s"}` : "Selecciona uno o más estudios para archivar."}</span><button className="button button-ghost button-small" type="button" disabled={!selectedStudyIds.length} onClick={() => void archiveSelectedStudies()}>Archivar seleccionados</button></div><div className="study-list-grid-wrap"><table className="study-list-grid"><thead><tr><th><input aria-label="Seleccionar todos los estudios" type="checkbox" checked={mine.length > 0 && selectedStudyIds.length === mine.length} onChange={(event) => setSelectedStudyIds(event.target.checked ? mine.map((study) => study.id) : [])} /></th><th>Estudio</th><th>Visibilidad</th><th>Estado</th><th>Capítulos</th><th>Acciones</th></tr></thead><tbody>{mine.map((study) => <tr key={study.id}><td><input aria-label={`Seleccionar ${study.title}`} type="checkbox" checked={selectedStudyIds.includes(study.id)} onChange={() => toggleStudySelection(study.id)} /></td><td><button className="study-row-link" type="button" onClick={() => navigate(`/estudios?estudio=${study.id}`)}><strong>{study.title}</strong><small>{study.description || "Sin descripción."}</small></button></td><td>{study.visibility}</td><td>{study.status}</td><td>{study.chapters.length}</td><td><div className="study-list-actions"><button className="button button-ghost button-small" type="button" onClick={() => navigate(`/estudios?estudio=${study.id}`)}>Ver</button><button className="button button-ghost button-small" type="button" disabled={study.status === "Archived"} onClick={() => void updateStudyStatus(study, "Archived")}>Archivar</button></div></td></tr>)}</tbody></table></div></>}
              {detailStudyId && <div className="studies-grid">{mine.filter((study) => study.id === detailStudyId).map((study) => (
              <article className="study-card" key={study.id}>
                <header className="study-card-header">
                  <div>
                    <span className="study-card-visibility">{study.visibility}</span>
                    <h3>{study.title}</h3>
                    <p>{study.chapters.length} capítulos · {study.status}</p>
                  </div>
                  <button
                    className="button button-green button-small study-add-chapter-action"
                    type="button"
                    onClick={() => openChapterModal(study)}
                  >
                    + Agregar capítulo
                  </button>
                </header>
                <nav className="study-detail-tabs" aria-label={`Secciones de ${study.title}`}>
                  <button className={selectedStudyTab(study.id) === "info" ? "active" : ""} type="button" onClick={() => setStudyTabs((current) => ({ ...current, [study.id]: "info" }))}>Información</button>
                  <button className={selectedStudyTab(study.id) === "chapters" ? "active" : ""} type="button" onClick={() => setStudyTabs((current) => ({ ...current, [study.id]: "chapters" }))}>Capítulos <span>{study.chapters.length}</span></button>
                  <button className={selectedStudyTab(study.id) === "collaborators" ? "active" : ""} type="button" onClick={() => { setStudyTabs((current) => ({ ...current, [study.id]: "collaborators" })); void loadGuests(study.id); }}>Colaboradores</button>
                </nav>
                {selectedStudyTab(study.id) === "info" && <>
                <dl className="study-information-grid">
                  <div><dt>Estado</dt><dd>{study.status}</dd></div>
                  <div><dt>Visibilidad</dt><dd>{study.visibility}</dd></div>
                  <div><dt>Capítulos</dt><dd>{study.chapters.length}</dd></div>
                  <div><dt>Creado</dt><dd>{new Date(study.createdAtUtc).toLocaleDateString("es-PE")}</dd></div>
                  <div className="study-information-wide"><dt>Descripción</dt><dd>{study.description || "Sin descripción."}</dd></div>
                </dl>
                <div className="study-card-actions" aria-label={`Acciones de ${study.title}`}>
                <button
                  className="button button-ghost button-small"
                  type="button"
                  onClick={() =>
                    void updateStudyStatus(
                      study,
                      study.status === "Archived" ? "Active" : "Archived",
                    )
                  }
                >
                  {study.status === "Archived"
                    ? "Restaurar estudio"
                    : "Archivar estudio"}
                </button>
                <button
                  className="button button-ghost button-small"
                  type="button"
                  onClick={() => setEditingStudy(study)}
                >
                  Editar estudio
                </button>
                <button className="button button-ghost button-small" type="button" onClick={() => downloadStudyPgn(study)} disabled={study.chapters.length === 0}>
                  Exportar PGN
                </button>
                <Link className="button button-ghost button-small" to="/estudios/variantes">
                  Editar variantes
                </Link>
                </div>
                {editingStudy?.id === study.id && (
                  <div className="catalog-form">
                    <label>
                      Título
                      <input aria-label={`Título de ${study.title}`} value={editingStudy.title} onChange={event => setEditingStudy(current => current ? { ...current, title: event.target.value } : current)} />
                    </label>
                    <label>
                      Descripción
                      <textarea aria-label={`Descripción de ${study.title}`} value={editingStudy.description} onChange={event => setEditingStudy(current => current ? { ...current, description: event.target.value } : current)} />
                    </label>
                    <label>
                      Visibilidad
                      <select aria-label={`Visibilidad de ${study.title}`} value={editingStudy.visibility} onChange={event => setEditingStudy(current => current ? { ...current, visibility: event.target.value } : current)}>
                        <option>Private</option><option>Unlisted</option><option>Public</option>
                      </select>
                    </label>
                    <button className="button button-green button-small" type="button" disabled={!editingStudy.title.trim()} onClick={() => void saveStudy()}>Guardar estudio</button>
                    <button className="button button-ghost button-small" type="button" onClick={() => setEditingStudy(null)}>Cancelar edición</button>
                  </div>
                )}
                </>}
                {selectedStudyTab(study.id) === "collaborators" && (
                <section className="study-collaborators">
                  <div className="study-section-heading"><h4>Administrar colaboradores</h4><span>{guests[study.id]?.filter((guest) => guest.isActive).length ?? 0} activos</span></div>
                  <div className="study-collaborator-toolbar"><span>Solo los estudios privados y activos permiten invitados.</span><button className="button button-green button-small" type="button" disabled={study.visibility !== "Private" || study.status !== "Active"} onClick={() => { setCollaboratorSearch(""); setInvitationStatus(""); setCollaboratorInviteStudyId(study.id); }}>+ Invitar colaborador</button></div>
                  <div className="study-collaborator-grid-wrap"><table className="study-collaborator-grid"><thead><tr><th>Colaborador</th><th>Permiso</th><th>Estado</th><th>Acciones</th></tr></thead><tbody>{guests[study.id]?.length ? guests[study.id].map((guest) => (
                    <tr key={guest.userId}><td><strong>{guest.displayName}</strong></td><td>{guest.role === "Editor" ? "Editor" : "Lector"}</td><td>{guest.isActive ? "Activo" : "Revocado"}</td><td>{guest.isActive && <button className="button button-ghost button-small" type="button" onClick={() => void revokeGuest(study.id, guest.userId)}>Revocar</button>}</td></tr>
                  )) : <tr><td colSpan={4}>No hay colaboradores invitados.</td></tr>}</tbody></table></div>
                  {collaboratorInviteStudyId === study.id && typeof document !== "undefined" && createPortal(<div className="study-collaborator-modal" role="dialog" aria-modal="true" aria-labelledby={`invite-collaborator-${study.id}`}><div className="study-collaborator-modal-card"><header><div><span className="eyebrow">Colaboradores</span><h3 id={`invite-collaborator-${study.id}`}>Invitar colaborador</h3><p>{study.title}</p></div><button className="study-modal-close" type="button" aria-label="Cerrar invitación" onClick={() => setCollaboratorInviteStudyId(null)}>×</button></header><div className="study-collaborator-modal-fields"><label>Buscar usuario<input autoFocus aria-label={`Buscar usuario para ${study.title}`} value={collaboratorSearch} onChange={(event) => setCollaboratorSearch(event.target.value)} placeholder="Escribe al menos un nombre" /></label><div className="study-user-results" aria-label="Resultados de usuarios">{collaboratorSearch.trim().length < 2 ? <small>Escribe al menos 2 caracteres para buscar.</small> : players.filter((player) => Boolean(player.userId) && player.userId !== user.userId).map((player) => <button key={player.userId} className={guestUserIds[study.id] === player.userId ? "selected" : ""} type="button" onClick={() => setGuestUserIds((current) => ({ ...current, [study.id]: player.userId }))}><strong>{player.displayName}</strong><span>{guestUserIds[study.id] === player.userId ? "Seleccionado" : "Seleccionar"}</span></button>)}</div>{collaboratorSearch.trim().length >= 2 && !players.some((player) => Boolean(player.userId) && player.userId !== user.userId) && <p className="study-search-empty">No hay cuentas activas que coincidan.</p>}<label>Permiso<select aria-label={`Permiso para ${study.title}`} value={guestRoles[study.id] ?? "Editor"} onChange={(event) => setGuestRoles((current) => ({ ...current, [study.id]: event.target.value }))}><option value="Reader">Lector: puede consultar</option><option value="Editor">Editor: puede agregar capítulos</option></select></label>{invitationStatus && <p className="study-invitation-status" role="status">{invitationStatus}</p>}</div><footer><button className="button button-ghost" type="button" disabled={sendingInvitation} onClick={() => setCollaboratorInviteStudyId(null)}>Cancelar</button><button className="button button-green" type="button" disabled={!guestUserIds[study.id]?.trim() || sendingInvitation} onClick={() => void grantGuest(study.id)}>{sendingInvitation ? "Enviando…" : "Enviar invitación"}</button></footer></div></div>, document.body)}
                  <div className="catalog-form">
                    <p>Enlace temporal de solo lectura (24 horas).</p>
                    <button className="button button-green button-small" type="button" disabled={study.visibility !== "Private" || study.status !== "Active"} onClick={() => void createShareLink(study.id)}>Crear enlace temporal</button>
                    <button className="button button-ghost button-small" type="button" onClick={() => void loadShareLinks(study.id)}>Ver enlaces</button>
                    {newShareLinks[study.id] && <label>Enlace nuevo<input readOnly aria-label={`Enlace temporal de ${study.title}`} value={newShareLinks[study.id]} /></label>}
                    {shareLinks[study.id]?.map(link => <div key={link.id}><small>{link.revokedAtUtc ? "revocado" : `vence ${new Date(link.expiresAtUtc).toLocaleString()}`}</small>{!link.revokedAtUtc && <button className="button button-ghost button-small" type="button" onClick={() => void revokeShareLink(study.id, link.id)}>Revocar enlace</button>}</div>)}
                  </div>
                </section>
                )}
                {selectedStudyTab(study.id) === "chapters" && (
                <section className="study-chapters-section" aria-label={`Capítulos de ${study.title}`}>
                  <div className="study-chapters-heading">
                    <h4>Capítulos</h4>
                    <span>{study.chapters.length}</span>
                  </div>
                  {study.chapters.length === 0 ? (
                    <div className="study-chapters-empty">Aún no hay capítulos. Agrega el primero para comenzar el estudio.</div>
                  ) : (
                    <div className="study-chapter-grid-wrap">
                      <table className="study-chapter-grid">
                        <thead><tr><th>Orden</th><th>Capítulo</th><th>Orientación</th><th>Acciones</th></tr></thead>
                        <tbody>
                      {study.chapters.map((item) => (
                  <Fragment key={item.id}>
                  <tr key={item.id}>
                    <td><span className="study-chapter-order">{item.sortOrder}</span></td>
                    <td><strong>{item.name}</strong></td>
                    <td>{item.orientation === "white" ? "Blancas" : "Negras"}</td>
                    <td><div className="study-chapter-card-actions">
                      <Link className="button button-ghost button-small" to={analysisUrl(item)}>Analizar</Link>
                      <button className="button button-ghost button-small" type="button" onClick={() => setEditingChapter({ studyId: study.id, chapterId: item.id, name: item.name, fen: item.fen, pgn: item.pgn, orientation: item.orientation, sortOrder: item.sortOrder })}>Editar</button>
                      <button className="button button-danger button-small" type="button" onClick={() => void deleteChapter(study.id, item.id)}>Eliminar</button>
                    </div></td>
                  </tr>
                    {editingChapter?.chapterId === item.id && (
                      <tr className="study-chapter-edit-row"><td colSpan={4}><div className="catalog-form">
                        <label>
                          Nombre
                          <input
                            value={editingChapter.name}
                            onChange={(event) =>
                              setEditingChapter((current) =>
                                current
                                  ? { ...current, name: event.target.value }
                                  : current,
                              )
                            }
                          />
                        </label>
                        <label>
                          FEN
                          <textarea
                            value={editingChapter.fen}
                            onChange={(event) =>
                              setEditingChapter((current) =>
                                current
                                  ? { ...current, fen: event.target.value }
                                  : current,
                              )
                            }
                          />
                        </label>
                        <label>
                          PGN
                          <textarea
                            value={editingChapter.pgn}
                            onChange={(event) =>
                              setEditingChapter((current) =>
                                current
                                  ? { ...current, pgn: event.target.value }
                                  : current,
                              )
                            }
                          />
                        </label>
                        <label>
                          Orientación
                          <select
                            value={editingChapter.orientation}
                            onChange={(event) =>
                              setEditingChapter((current) =>
                                current
                                  ? {
                                      ...current,
                                      orientation: event.target.value,
                                    }
                                  : current,
                              )
                            }
                          >
                            <option value="white">Blancas</option>
                            <option value="black">Negras</option>
                          </select>
                        </label>
                        <label>
                          Orden
                          <input
                            type="number"
                            min="0"
                            value={editingChapter.sortOrder}
                            onChange={(event) =>
                              setEditingChapter((current) =>
                                current
                                  ? {
                                      ...current,
                                      sortOrder: Number(event.target.value),
                                    }
                                  : current,
                              )
                            }
                          />
                        </label>
                        <button
                          className="button button-green button-small"
                          type="button"
                          disabled={
                            !editingChapter.name.trim() ||
                            !editingChapter.fen.trim()
                          }
                          onClick={() => void updateChapter()}
                        >
                          Guardar cambios
                        </button>
                        <button
                          className="button button-ghost button-small"
                          type="button"
                          onClick={() => setEditingChapter(null)}
                        >
                          Cancelar
                        </button>
                      </div></td></tr>
                    )}
                  </Fragment>
                      ))}
                        </tbody>
                      </table>
                    </div>
                  )}
                </section>
                )}
                {false && <details>
                  <summary>Agregar capítulo</summary>
                  <div className="catalog-form">
                    <label>
                      Nombre
                      <input
                        value={chapter.studyId === study.id ? chapter.name : ""}
                        onChange={(event) =>
                          setChapter((current) => ({
                            ...current,
                            studyId: study.id,
                            name: event.target.value,
                          }))
                        }
                      />
                    </label>
                    <label>
                      FEN
                      <textarea
                        value={chapter.studyId === study.id ? chapter.fen : ""}
                        onChange={(event) =>
                          setChapter((current) => ({
                            ...current,
                            studyId: study.id,
                            fen: event.target.value,
                          }))
                        }
                      />
                    </label>
                    <label>
                      PGN
                      <textarea
                        value={chapter.studyId === study.id ? chapter.pgn : "*"}
                        onChange={(event) =>
                          setChapter((current) => ({
                            ...current,
                            studyId: study.id,
                            pgn: event.target.value,
                          }))
                        }
                      />
                    </label>
                    <label>
                      Orientación
                      <select
                        value={
                          chapter.studyId === study.id
                            ? chapter.orientation
                            : "white"
                        }
                        onChange={(event) =>
                          setChapter((current) => ({
                            ...current,
                            studyId: study.id,
                            orientation: event.target.value,
                          }))
                        }
                      >
                        <option value="white">Blancas</option>
                        <option value="black">Negras</option>
                      </select>
                    </label>
                    <label>
                      Orden
                      <input
                        type="number"
                        min="0"
                        value={
                          chapter.studyId === study.id ? chapter.sortOrder : 0
                        }
                        onChange={(event) =>
                          setChapter((current) => ({
                            ...current,
                            studyId: study.id,
                            sortOrder: Number(event.target.value),
                          }))
                        }
                      />
                    </label>
                    <button
                      className="button button-green button-small"
                      type="button"
                      disabled={
                        chapter.studyId !== study.id ||
                        !chapter.name.trim() ||
                        !chapter.fen.trim()
                      }
                      onClick={() => void addChapter()}
                    >
                      Guardar capítulo
                    </button>
                  </div>
                </details>}
              </article>
            ))}</div>}</>}
          </section>
        )}
        {user && activeTab === "shared" && (
          <section className="record-detail studies-shared-panel">
            <h2>Compartidos conmigo</h2>
            {shared.length === 0 ? <div className="studies-empty"><strong>Todavía no han compartido estudios privados contigo.</strong></div> : <div className="studies-grid">{shared.map((study) => (
              <article className="study-card" key={study.id}>
                <header className="study-card-header">
                  <div>
                    <span className="study-card-visibility">Compartido</span>
                    <h3>{study.title}</h3>
                    <p>{study.description || "Sin descripción."} · {study.chapters.length} capítulos</p>
                  </div>
                  <button className="button button-green button-small study-add-chapter-action" type="button" onClick={() => openChapterModal(study)}>+ Agregar capítulo</button>
                </header>
                <p className="study-shared-note">La visibilidad y los colaboradores permanecen en manos de la persona propietaria.</p>
                <section className="study-chapters-section" aria-label={`Capítulos de ${study.title}`}>
                  <div className="study-chapters-heading"><h4>Capítulos</h4><span>{study.chapters.length}</span></div>
                  {study.chapters.length === 0 ? (
                    <div className="study-chapters-empty">Este estudio todavía no tiene capítulos.</div>
                  ) : (
                    <div className="study-chapters-grid">
                      {study.chapters.map((item) => (
                        <article key={item.id} className="study-chapter-card">
                          <div className="study-chapter-card-heading"><span className="study-chapter-order">{item.sortOrder}</span><div><h5>{item.name}</h5><p>{item.orientation === "white" ? "Blancas" : "Negras"}</p></div></div>
                          <div className="study-chapter-card-actions"><Link className="button button-ghost button-small" to={analysisUrl(item)}>Analizar</Link></div>
                        </article>
                      ))}
                    </div>
                  )}
                </section>
                {false && <details>
                  <summary>Agregar capítulo compartido</summary>
                  <div className="catalog-form">
                    <label>
                      Nombre
                      <input
                        value={chapter.studyId === study.id ? chapter.name : ""}
                        onChange={(event) =>
                          setChapter((current) => ({
                            ...current,
                            studyId: study.id,
                            name: event.target.value,
                          }))
                        }
                      />
                    </label>
                    <label>
                      FEN
                      <textarea
                        value={chapter.studyId === study.id ? chapter.fen : ""}
                        onChange={(event) =>
                          setChapter((current) => ({
                            ...current,
                            studyId: study.id,
                            fen: event.target.value,
                          }))
                        }
                      />
                    </label>
                    <label>
                      PGN
                      <textarea
                        value={chapter.studyId === study.id ? chapter.pgn : "*"}
                        onChange={(event) =>
                          setChapter((current) => ({
                            ...current,
                            studyId: study.id,
                            pgn: event.target.value,
                          }))
                        }
                      />
                    </label>
                    <label>
                      Orientación
                      <select
                        value={
                          chapter.studyId === study.id
                            ? chapter.orientation
                            : "white"
                        }
                        onChange={(event) =>
                          setChapter((current) => ({
                            ...current,
                            studyId: study.id,
                            orientation: event.target.value,
                          }))
                        }
                      >
                        <option value="white">Blancas</option>
                        <option value="black">Negras</option>
                      </select>
                    </label>
                    <label>
                      Orden
                      <input
                        type="number"
                        min="0"
                        value={
                          chapter.studyId === study.id ? chapter.sortOrder : 0
                        }
                        onChange={(event) =>
                          setChapter((current) => ({
                            ...current,
                            studyId: study.id,
                            sortOrder: Number(event.target.value),
                          }))
                        }
                      />
                    </label>
                    <button
                      className="button button-green button-small"
                      type="button"
                      disabled={
                        chapter.studyId !== study.id ||
                        !chapter.name.trim() ||
                        !chapter.fen.trim()
                      }
                      onClick={() => void addChapter()}
                    >
                      Guardar capítulo compartido
                    </button>
                  </div>
                </details>}
              </article>
            ))}</div>}
          </section>
        )}
        {chapterModalStudy && (
          <div
            className="study-chapter-modal"
            role="dialog"
            aria-modal="true"
            aria-labelledby="chapter-modal-title"
          >
            <form
              className="study-chapter-modal-card"
              onSubmit={(event) => {
                event.preventDefault();
                void addChapter();
              }}
            >
              <header>
                <div>
                  <span className="eyebrow">Nuevo contenido</span>
                  <h2 id="chapter-modal-title">Agregar capítulo</h2>
                  <p>{chapterModalStudy.title}</p>
                </div>
                <button
                  className="study-modal-close"
                  type="button"
                  aria-label="Cerrar creación de capítulo"
                  onClick={() => setChapterModalStudy(null)}
                >
                  ×
                </button>
              </header>
              <div className="study-chapter-modal-fields">
                <label>
                  Nombre del capítulo
                  <input
                    autoFocus
                    value={chapter.name}
                    onChange={(event) =>
                      setChapter((current) => ({ ...current, name: event.target.value }))
                    }
                    placeholder="Ej. Defensa Siciliana: línea principal"
                  />
                </label>
                <label>
                  Posición inicial (FEN)
                  <textarea
                    value={chapter.fen}
                    onChange={(event) =>
                      setChapter((current) => ({ ...current, fen: event.target.value }))
                    }
                    placeholder="Pega la posición FEN inicial"
                  />
                </label>
                <label>
                  Partida o secuencia (PGN)
                  <span className="study-pgn-upload">
                    <input
                      type="file"
                      accept=".pgn,.txt,application/x-chess-pgn,text/plain"
                      onChange={(event) => void loadPgnFile(event.target.files?.[0])}
                    />
                    <small>{chapterPgnFileName || "Cargar archivo .pgn (opcional)"}</small>
                  </span>
                  <textarea
                    value={chapter.pgn}
                    onChange={(event) =>
                      setChapter((current) => ({ ...current, pgn: event.target.value }))
                    }
                    placeholder="Pega el PGN o deja * para empezar"
                  />
                </label>
                <div className="study-chapter-modal-options">
                  <label>
                    Orientación
                    <select
                      value={chapter.orientation}
                      onChange={(event) =>
                        setChapter((current) => ({ ...current, orientation: event.target.value }))
                      }
                    >
                      <option value="white">Blancas</option>
                      <option value="black">Negras</option>
                    </select>
                  </label>
                  <label>
                    Orden
                    <input
                      type="number"
                      min="0"
                      value={chapter.sortOrder}
                      onChange={(event) =>
                        setChapter((current) => ({ ...current, sortOrder: Number(event.target.value) }))
                      }
                    />
                  </label>
                </div>
              </div>
              <footer>
                <button className="button button-ghost" type="button" onClick={() => setChapterModalStudy(null)}>
                  Cancelar
                </button>
                <button className="button button-green" type="submit" disabled={!chapter.name.trim() || !chapter.fen.trim()}>
                  Guardar capítulo
                </button>
              </footer>
            </form>
          </div>
        )}
        {activeTab === "public" && (loading ? (
          <p>Cargando estudios…</p>
        ) : (
          <section className="record-detail studies-public-panel">
            <div className="studies-panel-heading">
              <div><span className="eyebrow">Biblioteca pública</span><h2>Estudios publicados</h2></div>
              {studies.length > 0 && <span className="studies-result-count">{publicTotal} estudio{publicTotal === 1 ? "" : "s"}</span>}
            </div>
            {studies.length === 0 ? (
              <div className="empty-state academy-empty">
                <span className="studies-empty-icon" aria-hidden="true">♙</span>
                <h3>
                  {publicSearch
                    ? "No encontramos estudios con esa búsqueda"
                    : "Aún no hay estudios públicos"}
                </h3>
                <p>
                  {user
                    ? "Crea un estudio propio o continúa entrenando."
                    : "Inicia sesión para crear tu propio estudio."}
                </p>
                <Link
                  className="button button-green"
                  to={user ? "/entrenar" : "/login"}
                >
                  {user ? "Resolver puzzles" : "Iniciar sesión"}
                </Link>
              </div>
            ) : (
              <div className="studies-grid">
                {studies.map((study) => (
                  <article className="study-card" key={study.id}>
                    <span className="tag green">
                      {study.chapters.length} capítulos
                    </span>
                    <h3>{study.title}</h3>
                    <p>{study.description || "Sin descripción."}</p>
                    <details>
                      <summary>Ver capítulos</summary>
                      <ol>
                        {study.chapters.map((chapter) => (
                          <li key={chapter.id}>
                            <strong>{chapter.name}</strong> · orientación:{" "}
                            {chapter.orientation}
                            {user && <Link className="button button-ghost button-small" to={analysisUrl(chapter)}>Analizar capítulo</Link>}
                            <details>
                              <summary>Posición y PGN</summary>
                              <p>
                                <code>{chapter.fen}</code>
                              </p>
                              <textarea
                                readOnly
                                aria-label={`PGN de ${chapter.name}`}
                                value={chapter.pgn}
                              />
                            </details>
                          </li>
                        ))}
                      </ol>
                    </details>
                  </article>
                ))}
                <nav
                  aria-label="Paginación de estudios"
                  className="catalog-actions"
                >
                  <span>
                    {publicTotal} estudio{publicTotal === 1 ? "" : "s"} · página{" "}
                    {publicPage}
                  </span>
                  <button
                    className="button button-ghost button-small"
                    type="button"
                    disabled={publicPage <= 1}
                    onClick={() => void load(publicPage - 1)}
                  >
                    Anterior
                  </button>
                  <button
                    className="button button-ghost button-small"
                    type="button"
                    disabled={publicPage * 12 >= publicTotal}
                    onClick={() => void load(publicPage + 1)}
                  >
                    Siguiente
                  </button>
                </nav>
              </div>
            )}
          </section>
        ))}
      </div>
    </div>
  );
}
