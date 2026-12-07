import { useEffect, useMemo, useState, type FormEvent } from "react";
import { isAxiosError } from "axios";
import { useNavigate, useParams } from "react-router-dom";
import {
  apiClient,
  requestErrorDetail,
} from "../infrastructure/http/apiClient";
import { useFeedback } from "../components/FeedbackDialog";
import { managedAcademyMediaPath } from "../features/media/managedAcademyMedia";
import { academyWebsiteUrl } from "../features/academy/academyWebsiteUrl";
import { managedImageUploadError } from "../features/media/managedImageUpload";
import {
  BackofficePagination,
  useBackofficePagination,
} from "../components/Pagination";
import {
  BackofficeDataGrid,
  type BackofficeGridColumn,
} from "../components/BackofficeDataGrid";
import { BackofficeBulkArchiveButton } from "../components/BackofficeBulkArchiveButton";
import { AdminRecordDetailPage } from "../components/AdminRecordDetailPage";
import { useAppSelector } from "../app/hooks";
import { canPerformBackofficeAction } from "../features/auth/backofficeActionAccess";
import { COURSE_ACTIVITY_TYPES } from "../features/classroom/courseActivityTypes";

type Country = {
  id: string;
  code: string;
  name: string;
  flagImagePath?: string;
};
type Academy = {
  id: string;
  code: string;
  name: string;
  description: string;
  countryId?: string;
  websiteUrl?: string;
  mobilePhone: string;
  contactEmail: string;
  contactPhone: string;
  logoPath?: string;
  bannerPath?: string;
  isActive: boolean;
  owner?: { id: string; displayName: string; userName: string } | null;
};
type AcademyDetail = Academy & {
  createdAtUtc: string;
  revision: number;
  primaryContact?: {
    firstName: string;
    lastName: string;
    mobilePhone: string;
    email: string;
  };
  systemContact?: {
    name: string;
    mobilePhone: string;
    email?: string | null;
  } | null;
  paymentProfile: {
    accountHolder: string;
    accountNumber: string;
    interbankCode: string;
    binanceWallet: string;
  };
};
type Course = {
  id: string;
  code: string;
  name: string;
  description: string;
  isActive: boolean;
};
type AcademyStudentEnrollment = {
  id: string;
  academyId: string;
  courseId: string;
  courseCode: string;
  courseName: string;
  offeringId: string;
  offeringName: string;
  studentUserId: string;
  studentName: string;
  studentEmail: string;
  status: string;
  amount: number;
  availableSessions: number;
  createdAtUtc: string;
};
type AcademyTeacher = {
  id: string;
  displayName: string;
  email: string;
  assignedAtUtc: string;
  isOwner: boolean;
};
type AcademyTeacherCandidate = Pick<
  AcademyTeacher,
  "id" | "displayName" | "email"
>;
type AcademyPayment = {
  id: string;
  enrollmentId: string;
  studentName: string;
  offeringName: string;
  amount: number;
  reference: string;
  status: string;
  reviewNote: string;
  submittedAtUtc: string;
  reviewedAtUtc?: string;
  reviewedByName?: string;
  hasManagedProof?: boolean;
};
type AcademyTournament = {
  id: string;
  academyId: string;
  code: string;
  name: string;
  type: string;
  gameMode: string;
  variant: string;
  initialFen?: string;
  initialSeconds: number;
  incrementSeconds: number;
  rounds: number;
  minimumRating: number;
  maximumRating: number;
  minimumPlayers: number;
  maximumPlayers: number;
  status: string;
  visibility: string;
  startsAtUtc: string;
  endsAtUtc: string;
  registeredPlayers: number;
  roundCount: number;
  gameCount: number;
  minimumGames: number;
  minimumStreak: number;
  streakIncrement: number;
  maximumStreak: number;
};
type AcademyTournamentConfiguration = {
  variants: Array<{ code: string; name: string; allowsCustomFen: boolean }>;
  modes: Array<{
    id: string;
    code: string;
    name: string;
    timeControls: Array<{
      id: string;
      label: string;
      initialMinutes: number;
      incrementSeconds: number;
    }>;
  }>;
};
type AcademyTournamentDetail = {
  tournament: AcademyTournament;
  standings: Array<{
    rank: number;
    displayName: string;
    score: number;
    wins: number;
    draws: number;
    losses: number;
  }>;
  rounds: Array<{
    id: string;
    number: number;
    status: string;
    pairings: Array<{
      id: string;
      whiteName: string;
      blackName?: string;
      gameId?: string;
      result?: string;
    }>;
  }>;
};
type AcademyWorkspaceTab =
  "informacion" | "docentes" | "cursos" | "alumnos" | "torneos";
type AcademyForm = {
  name: string;
  description: string;
  countryId: string;
  websiteUrl: string;
  mobilePhone: string;
  contactEmail: string;
  contactPhone: string;
  contactFirstName: string;
  contactLastName: string;
  contactMobilePhone: string;
  contactPersonEmail: string;
  accountHolder: string;
  accountNumber: string;
  interbankCode: string;
  binanceWallet: string;
};

const emptyForm: AcademyForm = {
  name: "",
  description: "",
  countryId: "",
  websiteUrl: "",
  mobilePhone: "",
  contactEmail: "",
  contactPhone: "",
  contactFirstName: "",
  contactLastName: "",
  contactMobilePhone: "",
  contactPersonEmail: "",
  accountHolder: "",
  accountNumber: "",
  interbankCode: "",
  binanceWallet: "",
};
const formFromDetail = (academy: AcademyDetail): AcademyForm => ({
  name: academy.name,
  description: academy.description,
  countryId: academy.countryId ?? "",
  websiteUrl: academy.websiteUrl ?? "",
  mobilePhone: academy.mobilePhone,
  contactEmail: academy.contactEmail,
  contactPhone: academy.contactPhone,
  contactFirstName: academy.primaryContact?.firstName ?? "",
  contactLastName: academy.primaryContact?.lastName ?? "",
  contactMobilePhone: academy.primaryContact?.mobilePhone ?? "",
  contactPersonEmail: academy.primaryContact?.email ?? "",
  accountHolder: academy.paymentProfile.accountHolder,
  accountNumber: academy.paymentProfile.accountNumber,
  interbankCode: academy.paymentProfile.interbankCode,
  binanceWallet: academy.paymentProfile.binanceWallet,
});
const workspaceTabs: ReadonlyArray<{ id: AcademyWorkspaceTab; label: string }> =
  [
    { id: "informacion", label: "Información general" },
    { id: "docentes", label: "Docentes" },
    { id: "cursos", label: "Cursos" },
    { id: "alumnos", label: "Alumnos" },
    { id: "torneos", label: "Torneos" },
  ];
const workspaceTab = (value?: string): AcademyWorkspaceTab =>
  workspaceTabs.some((tab) => tab.id === value)
    ? (value as AcademyWorkspaceTab)
    : "informacion";
const hasTournamentDetail = (value: AcademyTournamentDetail | null) =>
  Boolean(value);

export function AdminAcademiesPage() {
  const navigate = useNavigate();
  const { academyId: routeAcademyId, tab: routeTab } = useParams<{
    academyId?: string;
    tab?: string;
  }>();
  const activeTab = workspaceTab(routeTab);
  const roles = useAppSelector((state) => state.auth.user?.roles);
  const canCreate = canPerformBackofficeAction(roles, "Academy", "Create");
  const canEdit = canPerformBackofficeAction(roles, "Academy", "Edit");
  const canPublish =
    canPerformBackofficeAction(roles, "Academy", "Publish") ||
    canPerformBackofficeAction(roles, "Academy", "Withdraw");
  const canReviewPayments = canPerformBackofficeAction(
    roles,
    "Payment",
    "Review",
  );
  const canManageTournaments = canPerformBackofficeAction(
    roles,
    "Tournament",
    "Create",
  );
  const feedback = useFeedback();
  const [items, setItems] = useState<Academy[]>([]);
  const [countries, setCountries] = useState<Country[]>([]);
  const [form, setForm] = useState<AcademyForm>(emptyForm);
  const [logo, setLogo] = useState<File | null>(null);
  const [banner, setBanner] = useState<File | null>(null);
  const [editorOpen, setEditorOpen] = useState(false);
  const [editing, setEditing] = useState<AcademyDetail | null>(null);
  const [selected, setSelected] = useState<AcademyDetail | null>(null);
  const [selectedCourses, setSelectedCourses] = useState<Course[]>([]);
  const [selectedAcademyIds, setSelectedAcademyIds] = useState<string[]>([]);
  const [bulkPublicationBusy, setBulkPublicationBusy] = useState(false);
  const [filter, setFilter] = useState("");
  const load = async () =>
    setItems((await apiClient.get<Academy[]>("/admin/academies")).data);
  useEffect(() => {
    void Promise.all([
      load(),
      apiClient
        .get<Country[]>("/admin/reference/countries")
        .then((response) => setCountries(response.data)),
    ]).catch(() =>
      feedback.error(
        "No se pudo cargar",
        "No se pudieron cargar los registros de academia.",
      ),
    );
  }, [feedback]);
  useEffect(() => {
    if (!routeAcademyId || selected?.id === routeAcademyId) return;
    void (async () => {
      try {
        const detail = (
          await apiClient.get<AcademyDetail>(
            `/admin/academies/${routeAcademyId}`,
          )
        ).data;
        let courses: Course[] = [];
        try {
          courses = (
            await apiClient.get<Course[]>(
              `/admin/academies/${routeAcademyId}/courses`,
            )
          ).data;
        } catch {
          /* La pestaña general sigue disponible si el hijo no carga. */
        }
        setSelectedCourses(courses);
        setSelected(detail);
      } catch {
        feedback.error(
          "No se pudo abrir la academia",
          "La academia solicitada ya no está disponible o no tienes acceso.",
        );
        navigate("/admin/academias", { replace: true });
      }
    })();
  }, [routeAcademyId, selected?.id, feedback, navigate]);
  const visibleItems = useMemo(
    () =>
      items.filter((item) =>
        `${item.code} ${item.name} ${item.description}`
          .toLocaleLowerCase()
          .includes(filter.toLocaleLowerCase()),
      ),
    [items, filter],
  );
  const coursesPagination = useBackofficePagination(selectedCourses);
  const set = (name: keyof AcademyForm, value: string) =>
    setForm((current) => ({ ...current, [name]: value }));
  const closeEditor = () => {
    setEditorOpen(false);
    setEditing(null);
    setForm(emptyForm);
    setLogo(null);
    setBanner(null);
  };
  const openNew = () => {
    setSelected(null);
    setEditing(null);
    setForm(emptyForm);
    setLogo(null);
    setBanner(null);
    setEditorOpen(true);
  };
  const openWorkspace = async (
    academy: Academy,
    tab: AcademyWorkspaceTab = "informacion",
    updateUrl = true,
  ) => {
    try {
      closeEditor();
      const detail = (
        await apiClient.get<AcademyDetail>(`/admin/academies/${academy.id}`)
      ).data;
      let courses: Course[] = [];
      try {
        courses = (
          await apiClient.get<Course[]>(
            `/admin/academies/${academy.id}/courses`,
          )
        ).data;
      } catch {
        /* El perfil sigue siendo visible aunque el catálogo hijo no esté disponible. */
      }
      setSelectedCourses(courses);
      setSelected(detail);
      if (updateUrl) navigate(`/admin/academias/${academy.id}/${tab}`);
    } catch {
      feedback.error(
        "No se pudo abrir el detalle",
        "La academia ya no está disponible o no tienes acceso.",
      );
    }
  };
  const openDetail = (academy: Academy) => openWorkspace(academy);
  const openEdit = async (academy: Academy) => {
    try {
      const detail = (
        await apiClient.get<AcademyDetail>(`/admin/academies/${academy.id}`)
      ).data;
      setSelected(detail);
      setEditing(detail);
      setForm(formFromDetail(detail));
      setLogo(null);
      setBanner(null);
      setEditorOpen(true);
    } catch {
      feedback.error(
        "No se pudo abrir la edición",
        "La academia ya no está disponible o no tienes acceso.",
      );
    }
  };
  const submit = async (event: FormEvent) => {
    event.preventDefault();
    if (form.name.trim().length < 2) {
      feedback.error(
        "Completa los campos obligatorios",
        "Ingresa el nombre de la academia con al menos 2 caracteres. Los demás campos se indican como opcionales en el formulario.",
      );
      return;
    }
    const imageError =
      managedImageUploadError(logo, 5 * 1024 * 1024) ??
      managedImageUploadError(banner, 5 * 1024 * 1024);
    if (imageError) {
      feedback.error("Imagen no válida", imageError);
      return;
    }
    const request = {
      ...form,
      countryId: form.countryId || null,
      ...(editing ? { expectedRevision: editing.revision } : {}),
    };
    try {
      const academy = editing
        ? (
            await apiClient.put<Academy>(
              `/admin/academies/${editing.id}`,
              request,
            )
          ).data
        : (await apiClient.post<Academy>("/admin/academies", request)).data;
      if (logo || banner) {
        const media = new FormData();
        if (logo) media.append("logo", logo);
        if (banner) media.append("banner", banner);
        await apiClient.post(`/admin/academies/${academy.id}/media`, media, {
          headers: { "Content-Type": "multipart/form-data" },
        });
      }
      await load();
      feedback.success(
        editing ? "Academia actualizada" : "Academia creada",
        editing
          ? `Los cambios de ${academy.code} fueron guardados.`
          : `La academia ${academy.code} fue creada con su perfil.`,
      );
      closeEditor();
    } catch (error) {
      if (editing && isAxiosError(error) && error.response?.status === 409) {
        feedback.error(
          "La academia cambió en otra sesión",
          "Se recargó la versión más reciente. Revisa los cambios antes de volver a guardar.",
        );
        await openEdit(editing);
        return;
      }
      feedback.error(
        editing
          ? "No se pudo actualizar la academia"
          : "No se pudo crear la academia",
        requestErrorDetail(error) ??
          "Revisa los campos obligatorios, el país seleccionado y los formatos ingresados.",
      );
    }
  };
  const removeMedia = async (kind: "logo" | "banner") => {
    if (!editing) return;
    try {
      const updated = (
        await apiClient.delete<AcademyDetail>(
          `/admin/academies/${editing.id}/media/${kind}`,
        )
      ).data;
      setEditing(updated);
      setSelected(updated);
      await load();
      feedback.success(
        kind === "logo" ? "Logo eliminado" : "Portada eliminada",
        "El archivo gestionado fue retirado del perfil de la academia.",
      );
    } catch {
      feedback.error(
        "No se pudo eliminar la imagen",
        "Actualiza el registro e inténtalo nuevamente.",
      );
    }
  };
  const updatePublication = async () => {
    if (!selected) return;
    try {
      const updated = (
        await apiClient.put<AcademyDetail>(
          `/admin/academies/${selected.id}/publication`,
          { isActive: !selected.isActive, expectedRevision: selected.revision },
        )
      ).data;
      setSelected(updated);
      if (editing?.id === updated.id) setEditing(updated);
      await load();
      feedback.success(
        updated.isActive ? "Academia publicada" : "Academia retirada",
        updated.isActive
          ? "La academia vuelve a estar disponible para sus ofertas públicas vigentes."
          : "El perfil y sus datos permanecen; sólo deja de aparecer en el catálogo público.",
      );
    } catch (error) {
      if (isAxiosError(error) && error.response?.status === 409) {
        feedback.error(
          "La academia cambió en otra sesión",
          "Recarga el detalle y vuelve a intentar el cambio de publicación.",
        );
        await openDetail(selected);
        return;
      }
      feedback.error(
        "No se pudo cambiar la publicación",
        "Actualiza el detalle y vuelve a intentarlo.",
      );
    }
  };
  const withdrawSelectedAcademies = async () => {
    const selectedAcademies = items.filter(
      (item) => selectedAcademyIds.includes(item.id) && item.isActive,
    );
    if (
      bulkPublicationBusy ||
      selectedAcademies.length === 0 ||
      !(await feedback.confirm(
        "¿Retirar academias seleccionadas?",
        `${selectedAcademies.length} academia(s) dejarán de aparecer en el catálogo público. Los perfiles y sus relaciones se conservarán.`,
        { confirmLabel: "Archivar", cancelLabel: "Conservar" },
      ))
    )
      return;
    setBulkPublicationBusy(true);
    try {
      const results = await Promise.allSettled(
        selectedAcademies.map(async (academy) => {
          const detail = (
            await apiClient.get<AcademyDetail>(`/admin/academies/${academy.id}`)
          ).data;
          await apiClient.put(`/admin/academies/${academy.id}/publication`, {
            isActive: false,
            expectedRevision: detail.revision,
          });
          return academy.id;
        }),
      );
      const completedIds = results.flatMap((result) =>
        result.status === "fulfilled" ? [result.value] : [],
      );
      setSelectedAcademyIds((current) =>
        current.filter((id) => !completedIds.includes(id)),
      );
      await load();
      const failed = results.length - completedIds.length;
      if (failed > 0)
        feedback.error(
          "Archivo masivo incompleto",
          `${completedIds.length} academia(s) retiradas y ${failed} rechazadas por cambios concurrentes o permisos.`,
        );
      else
        feedback.success(
          "Academias archivadas",
          `${completedIds.length} academia(s) fueron retiradas del catálogo público.`,
        );
    } catch {
      feedback.error(
        "No se pudo actualizar el listado",
        "Las operaciones terminadas se conservaron, pero no se pudo recargar la grilla.",
      );
    } finally {
      setBulkPublicationBusy(false);
    }
  };
  const countryName = (countryId?: string) =>
    countries.find((country) => country.id === countryId)?.name ??
    "Sin país asignado";
  const academyColumns: BackofficeGridColumn<Academy>[] = [
    {
      id: "academy",
      title: "Academia",
      sortValue: (item) => item.name,
      render: (item) => {
        const logoPath = managedAcademyMediaPath(
          item.id,
          "logo",
          item.logoPath,
        );
        return (
          <div className="record-primary">
            {logoPath ? (
              <img className="record-logo" src={logoPath} alt="" />
            ) : (
              <span className="record-logo record-logo-empty">A</span>
            )}
            <span>
              <strong>{item.name}</strong>
              <small>{item.description || "Sin descripción"}</small>
            </span>
          </div>
        );
      },
    },
    {
      id: "code",
      title: "Código",
      sortValue: (item) => item.code,
      render: (item) => <code>{item.code}</code>,
    },
    {
      id: "status",
      title: "Estado",
      sortValue: (item) => (item.isActive ? "Publicada" : "Retirada"),
      render: (item) => (item.isActive ? "Publicada" : "Retirada"),
    },
    {
      id: "country",
      title: "País",
      sortValue: (item) => countryName(item.countryId),
      render: (item) => countryName(item.countryId),
    },
    {
      id: "owner",
      title: "Propietario",
      sortValue: (item) => item.owner?.displayName ?? "",
      render: (item) => (
        <span>
          {item.owner?.displayName || "Sin propietario asignado"}
          {item.owner?.userName && <small>{item.owner.userName}</small>}
        </span>
      ),
    },
  ];
  const selectedWebsiteUrl = selected
    ? academyWebsiteUrl(selected.websiteUrl)
    : undefined;
  if (selected && !editorOpen)
    return (
      <AcademyWorkspace
        academy={selected}
        courses={selectedCourses}
        tab={activeTab}
        countryName={countryName}
        websiteUrl={selectedWebsiteUrl}
        canEdit={canEdit}
        canPublish={canPublish}
        canReviewPayments={canReviewPayments}
        canManageTournaments={canManageTournaments}
        onTab={(tab) => navigate(`/admin/academias/${selected.id}/${tab}`)}
        onBack={() => {
          setSelected(null);
          setSelectedCourses([]);
          navigate("/admin/academias");
        }}
        onEdit={() => void openEdit(selected)}
        onTogglePublication={() => void updatePublication()}
      />
    );
  if (selected && !editorOpen)
    return (
      <AdminRecordDetailPage
        eyebrow="Detalle de academia"
        title={selected.name}
        subtitle={`${selected.code} · Creada ${new Intl.DateTimeFormat("es-PE", { dateStyle: "medium" }).format(new Date(selected.createdAtUtc))}`}
        onBack={() => {
          setSelected(null);
          setSelectedCourses([]);
        }}
        actions={
          <>
            {canPublish && (
              <button
                type="button"
                className="button button-ghost"
                onClick={() => void updatePublication()}
              >
                {selected.isActive
                  ? "Retirar del catálogo"
                  : "Publicar academia"}
              </button>
            )}
            {canEdit && (
              <button
                type="button"
                className="button button-green"
                onClick={() => void openEdit(selected)}
              >
                Editar academia
              </button>
            )}
          </>
        }
      >
        <section className="admin-panel">
          <dl className="record-detail-grid">
            <div>
              <dt>Estado público</dt>
              <dd>
                {selected.isActive ? "Publicada" : "Retirada del catálogo"}
              </dd>
            </div>
            <div>
              <dt>País</dt>
              <dd>{countryName(selected.countryId)}</dd>
            </div>
            <div>
              <dt>Celular institucional</dt>
              <dd>{selected.mobilePhone || "No registrado"}</dd>
            </div>
            <div>
              <dt>Correo institucional</dt>
              <dd>{selected.contactEmail || "No registrado"}</dd>
            </div>
            <div>
              <dt>Teléfono institucional</dt>
              <dd>{selected.contactPhone || "No registrado"}</dd>
            </div>
            <div>
              <dt>Contacto principal</dt>
              <dd>
                {[
                  selected.primaryContact?.firstName,
                  selected.primaryContact?.lastName,
                ]
                  .filter(Boolean)
                  .join(" ") || "No registrado"}
              </dd>
            </div>
            <div>
              <dt>Correo del contacto</dt>
              <dd>{selected.primaryContact?.email || "No registrado"}</dd>
            </div>
            <div>
              <dt>Celular del contacto</dt>
              <dd>{selected.primaryContact?.mobilePhone || "No registrado"}</dd>
            </div>
            <div>
              <dt>Contacto ChessFace</dt>
              <dd>{selected.systemContact?.name || "No registrado"}</dd>
            </div>
            <div>
              <dt>Celular ChessFace</dt>
              <dd>{selected.systemContact?.mobilePhone || "No registrado"}</dd>
            </div>
            <div>
              <dt>Correo ChessFace</dt>
              <dd>{selected.systemContact?.email || "No registrado"}</dd>
            </div>
            <div>
              <dt>Sitio web</dt>
              <dd>
                {selectedWebsiteUrl ? (
                  <a href={selectedWebsiteUrl} target="_blank" rel="noreferrer">
                    {selectedWebsiteUrl}
                  </a>
                ) : (
                  "No registrado"
                )}
              </dd>
            </div>
            <div>
              <dt>Logo</dt>
              <dd>
                {managedAcademyMediaPath(
                  selected.id,
                  "logo",
                  selected.logoPath,
                ) ? (
                  <img
                    className="record-detail-image"
                    src={managedAcademyMediaPath(
                      selected.id,
                      "logo",
                      selected.logoPath,
                    )}
                    alt={`Logo de ${selected.name}`}
                  />
                ) : (
                  "No registrado"
                )}
              </dd>
            </div>
            <div>
              <dt>Portada</dt>
              <dd>
                {managedAcademyMediaPath(
                  selected.id,
                  "banner",
                  selected.bannerPath,
                ) ? (
                  <img
                    className="record-detail-banner"
                    src={managedAcademyMediaPath(
                      selected.id,
                      "banner",
                      selected.bannerPath,
                    )}
                    alt={`Portada de ${selected.name}`}
                  />
                ) : (
                  "No registrada"
                )}
              </dd>
            </div>
            <div>
              <dt>Titular de cuenta</dt>
              <dd>
                {selected.paymentProfile.accountHolder || "No registrado"}
              </dd>
            </div>
            <div>
              <dt>Número de cuenta</dt>
              <dd>
                {selected.paymentProfile.accountNumber || "No registrado"}
              </dd>
            </div>
            <div>
              <dt>Código interbancario</dt>
              <dd>
                {selected.paymentProfile.interbankCode || "No registrado"}
              </dd>
            </div>
            <div>
              <dt>Wallet Binance</dt>
              <dd>
                {selected.paymentProfile.binanceWallet || "No registrado"}
              </dd>
            </div>
            <div className="record-detail-wide">
              <dt>Descripción</dt>
              <dd>{selected.description || "Sin descripción"}</dd>
            </div>
          </dl>
        </section>
        <section className="admin-panel record-detail-children">
          <div className="record-editor-heading">
            <div>
              <span>Registros relacionados</span>
              <h2>Cursos de la academia</h2>
              <p>
                {selectedCourses.length} curso
                {selectedCourses.length === 1 ? "" : "s"} configurado
                {selectedCourses.length === 1 ? "" : "s"}.
              </p>
            </div>
          </div>
          {selectedCourses.length === 0 ? (
            <p className="table-empty">
              Aún no hay cursos configurados para esta academia.
            </p>
          ) : (
            <>
              <div className="record-grid-scroll">
                <table className="record-grid">
                  <thead>
                    <tr>
                      <th>Curso</th>
                      <th>Código</th>
                      <th>Descripción</th>
                    </tr>
                  </thead>
                  <tbody>
                    {coursesPagination.pageItems.map((course) => (
                      <tr key={course.id}>
                        <td>
                          <strong>{course.name}</strong>
                        </td>
                        <td>
                          <code>{course.code}</code>
                        </td>
                        <td>{course.description || "Sin descripción"}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
              <BackofficePagination
                {...coursesPagination}
                label="cursos de la academia"
              />
            </>
          )}
        </section>
      </AdminRecordDetailPage>
    );
  return (
    <div
      className={
        editorOpen && selected ? "admin-page record-editor-page" : "admin-page"
      }
    >
      <div className="admin-page-heading">
        <span>Operaciones</span>
        <h1>Academias</h1>
        <p>
          Administra los perfiles institucionales antes de crear cursos,
          ofertas, alumnos, inscripciones, torneos y aulas.
        </p>
      </div>
      <section className="admin-panel record-toolbar">
        <div>
          <h2>Registro de academias</h2>
          <p>
            {items.length}{" "}
            {items.length === 1
              ? "academia configurada"
              : "academias configuradas"}
            {selectedAcademyIds.length > 0
              ? ` · ${selectedAcademyIds.length} seleccionadas`
              : ""}
          </p>
        </div>
        <div className="record-toolbar-actions">
          <BackofficeBulkArchiveButton
            selectedCount={selectedAcademyIds.length}
            eligibleCount={
              items.filter(
                (item) => selectedAcademyIds.includes(item.id) && item.isActive,
              ).length
            }
            busy={bulkPublicationBusy}
            onArchive={
              canPublish ? () => void withdrawSelectedAcademies() : undefined
            }
          />
          <label className="record-search">
            Buscar
            <input
              value={filter}
              onChange={(event) => setFilter(event.target.value)}
              placeholder="Código, nombre o descripción"
            />
          </label>
          {canCreate && (
            <button
              type="button"
              className="button button-green"
              onClick={openNew}
            >
              Nueva academia
            </button>
          )}
        </div>
      </section>
      <section className="admin-panel record-grid-panel">
        <BackofficeDataGrid
          rows={visibleItems}
          columns={academyColumns}
          rowKey={(item) => item.id}
          rowLabel={(item) => item.name}
          label="academias"
          emptyMessage="No hay academias que coincidan con la búsqueda."
          initialSort={{ columnId: "academy" }}
          onRowActivate={(item) => void openDetail(item)}
          selectedKeys={selectedAcademyIds}
          onSelectedKeysChange={setSelectedAcademyIds}
          isRowSelectable={(item) => canPublish && item.isActive}
        />
      </section>
      {selected && !editorOpen && (
        <aside className="record-drawer" aria-label="Detalle de academia">
          <div className="record-drawer-heading">
            <div>
              <span>Detalle completo de academia</span>
              <h2>{selected.name}</h2>
              <p>
                {selected.code} · Creada{" "}
                {new Intl.DateTimeFormat("es-PE", {
                  dateStyle: "medium",
                }).format(new Date(selected.createdAtUtc))}
              </p>
            </div>
            <button
              type="button"
              className="button button-small button-ghost"
              onClick={() => setSelected(null)}
            >
              Cerrar
            </button>
          </div>
          <dl className="record-detail-grid">
            <div>
              <dt>País</dt>
              <dd>{countryName(selected.countryId)}</dd>
            </div>
            <div>
              <dt>Celular institucional</dt>
              <dd>{selected.mobilePhone || "No registrado"}</dd>
            </div>
            <div>
              <dt>Correo institucional</dt>
              <dd>{selected.contactEmail || "No registrado"}</dd>
            </div>
            <div>
              <dt>Teléfono institucional</dt>
              <dd>{selected.contactPhone || "No registrado"}</dd>
            </div>
            <div>
              <dt>Contacto principal</dt>
              <dd>
                {[
                  selected.primaryContact?.firstName,
                  selected.primaryContact?.lastName,
                ]
                  .filter(Boolean)
                  .join(" ") || "No registrado"}
              </dd>
            </div>
            <div>
              <dt>Correo del contacto</dt>
              <dd>{selected.primaryContact?.email || "No registrado"}</dd>
            </div>
            <div>
              <dt>Celular del contacto</dt>
              <dd>{selected.primaryContact?.mobilePhone || "No registrado"}</dd>
            </div>
            <div>
              <dt>Sitio web</dt>
              <dd>
                {selectedWebsiteUrl ? (
                  <a href={selectedWebsiteUrl} target="_blank" rel="noreferrer">
                    {selectedWebsiteUrl}
                  </a>
                ) : (
                  "No registrado"
                )}
              </dd>
            </div>
            <div>
              <dt>Logo</dt>
              <dd>
                {managedAcademyMediaPath(
                  selected.id,
                  "logo",
                  selected.logoPath,
                ) ? (
                  <img
                    className="record-detail-image"
                    src={managedAcademyMediaPath(
                      selected.id,
                      "logo",
                      selected.logoPath,
                    )}
                    alt={`Logo de ${selected.name}`}
                  />
                ) : (
                  "No registrado"
                )}
              </dd>
            </div>
            <div>
              <dt>Portada</dt>
              <dd>
                {managedAcademyMediaPath(
                  selected.id,
                  "banner",
                  selected.bannerPath,
                ) ? (
                  <img
                    className="record-detail-banner"
                    src={managedAcademyMediaPath(
                      selected.id,
                      "banner",
                      selected.bannerPath,
                    )}
                    alt={`Portada de ${selected.name}`}
                  />
                ) : (
                  "No registrada"
                )}
              </dd>
            </div>
            <div>
              <dt>Titular de cuenta</dt>
              <dd>
                {selected.paymentProfile.accountHolder || "No registrado"}
              </dd>
            </div>
            <div>
              <dt>Número de cuenta</dt>
              <dd>
                {selected.paymentProfile.accountNumber || "No registrado"}
              </dd>
            </div>
            <div>
              <dt>Código interbancario</dt>
              <dd>
                {selected.paymentProfile.interbankCode || "No registrado"}
              </dd>
            </div>
            <div>
              <dt>Wallet Binance</dt>
              <dd>
                {selected.paymentProfile.binanceWallet || "No registrado"}
              </dd>
            </div>
            <div className="record-detail-wide">
              <dt>Descripción</dt>
              <dd>{selected.description || "Sin descripción"}</dd>
            </div>
          </dl>
          <div className="record-drawer-actions">
            <button
              type="button"
              className="button button-green"
              onClick={() => void openEdit(selected)}
            >
              Editar academia
            </button>
          </div>
        </aside>
      )}
      {editorOpen && (
        <section className="admin-panel record-editor">
          <div className="record-editor-heading">
            <div>
              <span>{editing ? "Edición" : "Nuevo registro"}</span>
              <h2>{editing ? `Editar ${editing.name}` : "Nueva academia"}</h2>
              <p>
                El código de seis dígitos se genera en el servidor, como en
                Chess de referencia.
              </p>
            </div>
            <button
              type="button"
              className="button button-small button-ghost"
              onClick={closeEditor}
            >
              Cancelar
            </button>
          </div>
          <form className="academy-form" onSubmit={submit}>
            <fieldset>
              <legend>Control del registro</legend>
              <label>
                Código
                <input
                  readOnly
                  value={editing?.code ?? "Se genera al guardar"}
                />
              </label>
              <label>
                Fecha de creación
                <input
                  readOnly
                  value={
                    editing
                      ? new Intl.DateTimeFormat("es-PE", {
                          dateStyle: "medium",
                          timeStyle: "short",
                        }).format(new Date(editing.createdAtUtc))
                      : "Se genera al guardar"
                  }
                />
              </label>
              {editing && (
                <label>
                  Revisión
                  <input readOnly value={String(editing.revision)} />
                </label>
              )}
              <label>
                Propietario
                <input
                  readOnly
                  value={
                    editing?.owner
                      ? `${editing.owner.displayName} (${editing.owner.userName})`
                      : "Se asigna al crear"
                  }
                />
              </label>
            </fieldset>
            <fieldset>
              <legend>Información general</legend>
              <label>
                Nombre
                <input
                  required
                  value={form.name}
                  onChange={(event) => set("name", event.target.value)}
                />
              </label>
              <label>
                País
                <select
                  value={form.countryId}
                  onChange={(event) => set("countryId", event.target.value)}
                >
                  <option value="">Sin país asignado</option>
                  {countries.map((country) => (
                    <option key={country.id} value={country.id}>
                      {country.name}
                    </option>
                  ))}
                </select>
              </label>
              <label className="academy-wide">
                Descripción
                <textarea
                  value={form.description}
                  onChange={(event) => set("description", event.target.value)}
                />
              </label>
              <label>
                Enlace web
                <input
                  type="url"
                  placeholder="https://..."
                  value={form.websiteUrl}
                  onChange={(event) => set("websiteUrl", event.target.value)}
                />
              </label>
              <label>
                Celular institucional
                <input
                  inputMode="numeric"
                  pattern="[0-9]*"
                  value={form.mobilePhone}
                  onChange={(event) => set("mobilePhone", event.target.value)}
                />
              </label>
            </fieldset>
            <fieldset>
              <legend>Imagen institucional</legend>
              {editing && (
                <div className="academy-media-current">
                  <span>Archivos actuales</span>
                  {managedAcademyMediaPath(
                    editing.id,
                    "logo",
                    editing.logoPath,
                  ) ? (
                    <>
                      <img
                        src={managedAcademyMediaPath(
                          editing.id,
                          "logo",
                          editing.logoPath,
                        )}
                        alt={`Logo actual de ${editing.name}`}
                      />
                      <button
                        type="button"
                        className="button button-small button-ghost"
                        onClick={() => void removeMedia("logo")}
                      >
                        Eliminar logo
                      </button>
                    </>
                  ) : (
                    <small>Sin logo cargado</small>
                  )}
                  {managedAcademyMediaPath(
                    editing.id,
                    "banner",
                    editing.bannerPath,
                  ) ? (
                    <>
                      <img
                        className="academy-media-current-banner"
                        src={managedAcademyMediaPath(
                          editing.id,
                          "banner",
                          editing.bannerPath,
                        )}
                        alt={`Portada actual de ${editing.name}`}
                      />
                      <button
                        type="button"
                        className="button button-small button-ghost"
                        onClick={() => void removeMedia("banner")}
                      >
                        Eliminar portada
                      </button>
                    </>
                  ) : (
                    <small>Sin portada cargada</small>
                  )}
                </div>
              )}
              <label>
                Logo (PNG, JPG o WebP; máx. 5 MB)
                <input
                  accept="image/png,image/jpeg,image/webp"
                  type="file"
                  onChange={(event) => setLogo(event.target.files?.[0] ?? null)}
                />
              </label>
              <label>
                Foto de portada (PNG, JPG o WebP; máx. 5 MB)
                <input
                  accept="image/png,image/jpeg,image/webp"
                  type="file"
                  onChange={(event) =>
                    setBanner(event.target.files?.[0] ?? null)
                  }
                />
              </label>
            </fieldset>
            <fieldset>
              <legend>Contacto de la academia</legend>
              <label>
                Nombres
                <input
                  value={form.contactFirstName}
                  onChange={(event) =>
                    set("contactFirstName", event.target.value)
                  }
                />
              </label>
              <label>
                Apellidos
                <input
                  value={form.contactLastName}
                  onChange={(event) =>
                    set("contactLastName", event.target.value)
                  }
                />
              </label>
              <label>
                Correo de contacto
                <input
                  type="email"
                  value={form.contactPersonEmail}
                  onChange={(event) =>
                    set("contactPersonEmail", event.target.value)
                  }
                />
              </label>
              <label>
                Celular de contacto
                <input
                  value={form.contactMobilePhone}
                  onChange={(event) =>
                    set("contactMobilePhone", event.target.value)
                  }
                />
              </label>
            </fieldset>
            <fieldset>
              <legend>Datos visibles de contacto</legend>
              <label>
                Correo institucional
                <input
                  type="email"
                  value={form.contactEmail}
                  onChange={(event) => set("contactEmail", event.target.value)}
                />
              </label>
              <label>
                Teléfono institucional
                <input
                  value={form.contactPhone}
                  onChange={(event) => set("contactPhone", event.target.value)}
                />
              </label>
            </fieldset>
            <fieldset>
              <legend>Información de cuenta</legend>
              <label>
                Titular de la cuenta
                <input
                  value={form.accountHolder}
                  onChange={(event) => set("accountHolder", event.target.value)}
                />
              </label>
              <label>
                Número de cuenta
                <input
                  inputMode="numeric"
                  pattern="[0-9]*"
                  value={form.accountNumber}
                  onChange={(event) => set("accountNumber", event.target.value)}
                />
              </label>
              <label>
                Código interbancario (CCI)
                <input
                  inputMode="numeric"
                  pattern="[0-9]*"
                  value={form.interbankCode}
                  onChange={(event) => set("interbankCode", event.target.value)}
                />
              </label>
              <label>
                Wallet Binance
                <input
                  maxLength={50}
                  value={form.binanceWallet}
                  onChange={(event) => set("binanceWallet", event.target.value)}
                />
              </label>
            </fieldset>
            {editing && (
              <fieldset>
                <legend>Información ChessFace (sólo consulta)</legend>
                <label>
                  Nombres de contacto
                  <input
                    readOnly
                    value={editing.systemContact?.name ?? "No registrado"}
                  />
                </label>
                <label>
                  Celular de contacto
                  <input
                    readOnly
                    value={
                      editing.systemContact?.mobilePhone ?? "No registrado"
                    }
                  />
                </label>
                <label>
                  Correo de contacto
                  <input
                    readOnly
                    value={editing.systemContact?.email ?? "No registrado"}
                  />
                </label>
              </fieldset>
            )}
            <div className="record-editor-actions">
              <button
                type="button"
                className="button button-ghost"
                onClick={closeEditor}
              >
                Cancelar
              </button>
              <button className="button button-green">
                {editing ? "Guardar cambios" : "Crear academia"}
              </button>
            </div>
          </form>
        </section>
      )}
    </div>
  );
}

function AcademyWorkspace({
  academy,
  courses,
  tab,
  countryName,
  websiteUrl,
  canEdit,
  canPublish,
  canReviewPayments,
  canManageTournaments,
  onTab,
  onBack,
  onEdit,
  onTogglePublication,
}: {
  academy: AcademyDetail;
  courses: Course[];
  tab: AcademyWorkspaceTab;
  countryName: (countryId?: string) => string;
  websiteUrl?: string;
  canEdit: boolean;
  canPublish: boolean;
  canReviewPayments: boolean;
  canManageTournaments: boolean;
  onTab: (tab: AcademyWorkspaceTab) => void;
  onBack: () => void;
  onEdit: () => void;
  onTogglePublication: () => void;
}) {
  return (
    <AdminRecordDetailPage
      eyebrow="Detalle de academia"
      title={academy.name}
      subtitle={`${academy.code} · Creada ${new Intl.DateTimeFormat("es-PE", { dateStyle: "medium" }).format(new Date(academy.createdAtUtc))}`}
      onBack={onBack}
      actions={
        <>
          {canPublish && (
            <button
              type="button"
              className="button button-ghost"
              onClick={onTogglePublication}
            >
              {academy.isActive ? "Retirar del catálogo" : "Publicar academia"}
            </button>
          )}
          {canEdit && (
            <button
              type="button"
              className="button button-green"
              onClick={onEdit}
            >
              Editar academia
            </button>
          )}
        </>
      }
    >
      <nav
        className="module-tabs academy-workspace-tabs"
        role="tablist"
        aria-label="Secciones de la academia"
      >
        {workspaceTabs.map((item) => (
          <button
            key={item.id}
            type="button"
            role="tab"
            aria-selected={tab === item.id}
            className={tab === item.id ? "active" : ""}
            onClick={() => onTab(item.id)}
          >
            {item.label}
          </button>
        ))}
      </nav>
      {tab === "informacion" && (
        <section
          className="academy-detail-sections"
          role="tabpanel"
          aria-label="Información de la academia"
        >
          <section
            className="admin-panel academy-detail-section"
            aria-labelledby="academy-general-information"
          >
            <h3 id="academy-general-information">Información general</h3>
            <dl className="record-detail-grid">
              <div>
                <dt>Código</dt>
                <dd>{academy.code}</dd>
              </div>
              <div>
                <dt>Nombre</dt>
                <dd>{academy.name}</dd>
              </div>
              <div>
                <dt>Propietario</dt>
                <dd>
                  {academy.owner
                    ? `${academy.owner.displayName} (${academy.owner.userName})`
                    : "No registrado"}
                </dd>
              </div>
              <div>
                <dt>Estado público</dt>
                <dd>
                  {academy.isActive ? "Publicada" : "Retirada del catálogo"}
                </dd>
              </div>
              <div>
                <dt>País</dt>
                <dd>{countryName(academy.countryId)}</dd>
              </div>
              <div>
                <dt>Fecha de inscripción</dt>
                <dd>
                  {new Intl.DateTimeFormat("es-PE", {
                    dateStyle: "medium",
                  }).format(new Date(academy.createdAtUtc))}
                </dd>
              </div>
              <div>
                <dt>Celular institucional</dt>
                <dd>{academy.mobilePhone || "No registrado"}</dd>
              </div>
              <div>
                <dt>Correo institucional</dt>
                <dd>{academy.contactEmail || "No registrado"}</dd>
              </div>
              <div>
                <dt>Teléfono institucional</dt>
                <dd>{academy.contactPhone || "No registrado"}</dd>
              </div>
              <div>
                <dt>Contacto principal</dt>
                <dd>
                  {[
                    academy.primaryContact?.firstName,
                    academy.primaryContact?.lastName,
                  ]
                    .filter(Boolean)
                    .join(" ") || "No registrado"}
                </dd>
              </div>
              <div>
                <dt>Celular de contacto</dt>
                <dd>
                  {academy.primaryContact?.mobilePhone || "No registrado"}
                </dd>
              </div>
              <div>
                <dt>Correo de contacto</dt>
                <dd>{academy.primaryContact?.email || "No registrado"}</dd>
              </div>
              <div>
                <dt>Sitio web</dt>
                <dd>
                  {websiteUrl ? (
                    <a href={websiteUrl} target="_blank" rel="noreferrer">
                      {websiteUrl}
                    </a>
                  ) : (
                    "No registrado"
                  )}
                </dd>
              </div>
              <div>
                <dt>Logo</dt>
                <dd>
                  {managedAcademyMediaPath(
                    academy.id,
                    "logo",
                    academy.logoPath,
                  ) ? (
                    <img
                      className="record-detail-image"
                      src={managedAcademyMediaPath(
                        academy.id,
                        "logo",
                        academy.logoPath,
                      )}
                      alt={`Logo de ${academy.name}`}
                    />
                  ) : (
                    "No registrado"
                  )}
                </dd>
              </div>
              <div className="record-detail-wide">
                <dt>Portada</dt>
                <dd>
                  {managedAcademyMediaPath(
                    academy.id,
                    "banner",
                    academy.bannerPath,
                  ) ? (
                    <img
                      className="record-detail-banner"
                      src={managedAcademyMediaPath(
                        academy.id,
                        "banner",
                        academy.bannerPath,
                      )}
                      alt={`Portada de ${academy.name}`}
                    />
                  ) : (
                    "No registrada"
                  )}
                </dd>
              </div>
              <div className="record-detail-wide">
                <dt>Descripción</dt>
                <dd>{academy.description || "Sin descripción"}</dd>
              </div>
            </dl>
          </section>

          <section
            className="admin-panel academy-detail-section"
            aria-labelledby="academy-payment-information"
          >
            <h3 id="academy-payment-information">
              Información de cuenta bancaria
            </h3>
            <dl className="record-detail-grid">
              <div>
                <dt>Titular de la cuenta</dt>
                <dd>
                  {academy.paymentProfile.accountHolder || "No registrado"}
                </dd>
              </div>
              <div>
                <dt>Número de cuenta</dt>
                <dd>
                  {academy.paymentProfile.accountNumber || "No registrado"}
                </dd>
              </div>
              <div>
                <dt>Código interbancario (CCI)</dt>
                <dd>
                  {academy.paymentProfile.interbankCode || "No registrado"}
                </dd>
              </div>
              <div>
                <dt>Wallet Binance</dt>
                <dd>
                  {academy.paymentProfile.binanceWallet || "No registrado"}
                </dd>
              </div>
            </dl>
          </section>

          <section
            className="admin-panel academy-detail-section"
            aria-labelledby="academy-chessface-information"
          >
            <h3 id="academy-chessface-information">Información ChessFace</h3>
            <p className="academy-detail-readonly">
              Datos de sólo consulta obtenidos del contacto administrativo de
              ChessFace.
            </p>
            <dl className="record-detail-grid">
              <div>
                <dt>Nombres de contacto</dt>
                <dd>{academy.systemContact?.name || "No registrado"}</dd>
              </div>
              <div>
                <dt>Celular de contacto</dt>
                <dd>{academy.systemContact?.mobilePhone || "No registrado"}</dd>
              </div>
              <div>
                <dt>Correo de contacto</dt>
                <dd>{academy.systemContact?.email || "No registrado"}</dd>
              </div>
            </dl>
          </section>
        </section>
      )}
      {tab === "cursos" && (
        <AcademyCoursesTab
          academy={academy}
          initialCourses={courses}
          canEdit={canEdit}
        />
      )}
      {tab === "docentes" && (
        <AcademyTeachersTab academy={academy} canEdit={canEdit} />
      )}
      {tab === "alumnos" && (
        <AcademyStudentsTab
          academy={academy}
          canEdit={canEdit}
          canReviewPayments={canReviewPayments}
        />
      )}
      {tab === "torneos" && (
        <AcademyTournamentsTab
          academy={academy}
          canManage={canManageTournaments}
        />
      )}
    </AdminRecordDetailPage>
  );
}

function AcademyTeachersTab({
  academy,
  canEdit,
}: {
  academy: AcademyDetail;
  canEdit: boolean;
}) {
  const feedback = useFeedback();
  const [teachers, setTeachers] = useState<AcademyTeacher[]>([]);
  const [candidates, setCandidates] = useState<AcademyTeacherCandidate[]>([]);
  const [search, setSearch] = useState("");
  const [loading, setLoading] = useState(true);
  const [busyUserId, setBusyUserId] = useState<string | null>(null);

  const load = async () => {
    const response = await apiClient.get<AcademyTeacher[]>(
      `/admin/academies/${academy.id}/teachers`,
    );
    setTeachers(response.data);
  };
  useEffect(() => {
    setLoading(true);
    void load()
      .catch(() =>
        feedback.error(
          "No se pudieron cargar los docentes",
          "Vuelve a intentarlo.",
        ),
      )
      .finally(() => setLoading(false));
  }, [academy.id, feedback]);

  const findCandidates = async (event: FormEvent) => {
    event.preventDefault();
    if (search.trim().length < 2) {
      feedback.validation(
        "Completa la búsqueda",
        "Escribe al menos dos caracteres del nombre o correo del usuario.",
      );
      return;
    }
    try {
      const response = await apiClient.get<AcademyTeacherCandidate[]>(
        `/admin/academies/${academy.id}/teacher-candidates`,
        { params: { search: search.trim() } },
      );
      setCandidates(response.data);
    } catch {
      feedback.error(
        "No se pudo buscar",
        "No fue posible consultar los usuarios registrados.",
      );
    }
  };
  const addTeacher = async (candidate: AcademyTeacherCandidate) => {
    setBusyUserId(candidate.id);
    try {
      await apiClient.post(`/admin/academies/${academy.id}/teachers`, {
        userId: candidate.id,
      });
      await load();
      setCandidates((current) =>
        current.filter((item) => item.id !== candidate.id),
      );
      feedback.success(
        "Docente agregado",
        `${candidate.displayName} ya pertenece al equipo docente de ${academy.name}.`,
      );
    } catch (error) {
      feedback.error(
        "No se pudo agregar",
        requestErrorDetail(error) ?? "Verifica que el usuario continúe activo.",
      );
    } finally {
      setBusyUserId(null);
    }
  };
  const removeTeacher = async (teacher: AcademyTeacher) => {
    if (
      teacher.isOwner ||
      !(await feedback.confirm(
        "¿Retirar docente?",
        `${teacher.displayName} dejará de poder ser asignado a grupos de esta academia.`,
        { confirmLabel: "Retirar", cancelLabel: "Conservar" },
      ))
    )
      return;
    setBusyUserId(teacher.id);
    try {
      await apiClient.delete(
        `/admin/academies/${academy.id}/teachers/${teacher.id}`,
      );
      await load();
      feedback.success(
        "Docente retirado",
        `${teacher.displayName} ya no forma parte del equipo docente.`,
      );
    } catch (error) {
      feedback.error(
        "No se pudo retirar",
        requestErrorDetail(error) ??
          "Reasigna primero los grupos que todavía tiene a cargo.",
      );
    } finally {
      setBusyUserId(null);
    }
  };

  return (
    <section
      className="academy-teachers-panel"
      role="tabpanel"
      aria-label="Docentes de la academia"
    >
      <div className="admin-section-heading">
        <div>
          <span>Equipo académico</span>
          <h2>Docentes de la academia</h2>
          <p>
            El propietario administra docentes registrados únicamente para esta
            academia.
          </p>
        </div>
        <strong>{teachers.length} docente(s)</strong>
      </div>
      {canEdit && (
        <form
          className="academy-teacher-admin-search"
          onSubmit={findCandidates}
        >
          <label>
            Buscar usuario registrado
            <input
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              placeholder="Nombre o correo"
            />
          </label>
          <button className="button button-green" type="submit">
            Buscar
          </button>
        </form>
      )}
      {candidates.length > 0 && (
        <div
          className="academy-teacher-admin-results"
          aria-label="Usuarios encontrados"
        >
          {candidates.map((candidate) => (
            <article key={candidate.id}>
              <div>
                <strong>{candidate.displayName}</strong>
                <span>{candidate.email}</span>
              </div>
              <button
                className="button button-small button-green"
                type="button"
                disabled={busyUserId === candidate.id}
                onClick={() => void addTeacher(candidate)}
              >
                Agregar como docente
              </button>
            </article>
          ))}
        </div>
      )}
      {loading ? (
        <p>Cargando docentes…</p>
      ) : (
        <div className="academy-teacher-admin-list">
          {teachers.map((teacher) => (
            <article key={teacher.id}>
              <div>
                <strong>{teacher.displayName}</strong>
                <span>{teacher.email}</span>
                <small>
                  {teacher.isOwner
                    ? "Propietario · docente permanente"
                    : `Docente desde ${new Intl.DateTimeFormat("es-PE", { dateStyle: "medium" }).format(new Date(teacher.assignedAtUtc))}`}
                </small>
              </div>
              {canEdit && !teacher.isOwner && (
                <button
                  className="button button-small button-danger"
                  type="button"
                  disabled={busyUserId === teacher.id}
                  onClick={() => void removeTeacher(teacher)}
                >
                  Retirar
                </button>
              )}
            </article>
          ))}
        </div>
      )}
    </section>
  );
}

function AcademyTournamentsTab({
  academy,
  canManage,
}: {
  academy: AcademyDetail;
  canManage: boolean;
}) {
  const feedback = useFeedback();
  const [items, setItems] = useState<AcademyTournament[]>([]);
  const [detail, setDetail] = useState<AcademyTournamentDetail | null>(null);
  const [open, setOpen] = useState(false);
  const [saving, setSaving] = useState(false);
  const [configuration, setConfiguration] =
    useState<AcademyTournamentConfiguration | null>(null);
  const [configurationLoading, setConfigurationLoading] = useState(false);
  const [form, setForm] = useState({
    code: "",
    name: "",
    type: "Arena",
    gameMode: "Standard",
    variant: "standard",
    initialFen: "",
    initialSeconds: "600",
    incrementSeconds: "0",
    rounds: "3",
    minimumRating: "0",
    maximumRating: "4000",
    minimumPlayers: "2",
    maximumPlayers: "32",
    minimumGames: "3",
    minimumStreak: "1",
    streakIncrement: "0.5",
    maximumStreak: "5",
    visibility: "Public",
    startsAtUtc: "",
    endsAtUtc: "",
  });
  const load = async () =>
    setItems(
      (
        await apiClient.get<AcademyTournament[]>(
          `/admin/academies/${academy.id}/tournaments`,
        )
      ).data,
    );
  useEffect(() => {
    void load().catch(() =>
      feedback.error(
        "No se pudieron cargar los torneos",
        "Actualiza la academia para volver a consultar sus torneos.",
      ),
    );
  }, [academy.id]);
  const set = (key: keyof typeof form, value: string) =>
    setForm((current) => ({ ...current, [key]: value }));
  const loadConfiguration = async () => {
    if (configuration || configurationLoading) return;
    setConfigurationLoading(true);
    try {
      const { data } = await apiClient.get<AcademyTournamentConfiguration>(
        `/admin/academies/${academy.id}/tournaments/configuration`,
      );
      setConfiguration(data);
      const firstMode = data.modes[0];
      const firstControl = firstMode?.timeControls[0];
      const firstVariant =
        data.variants.find((item) => item.code === "standard") ?? data.variants[0];
      setForm((current) => ({
        ...current,
        gameMode: firstMode?.code ?? current.gameMode,
        variant: firstVariant?.code ?? current.variant,
        initialSeconds: firstControl
          ? String(firstControl.initialMinutes * 60)
          : current.initialSeconds,
        incrementSeconds: firstControl
          ? String(firstControl.incrementSeconds)
          : current.incrementSeconds,
      }));
    } catch {
      feedback.error(
        "No se pudo cargar la configuración de juego",
        "Actualiza la pantalla para volver a consultar modalidades, ritmos y variantes activas.",
      );
    } finally {
      setConfigurationLoading(false);
    }
  };
  const selectMode = (code: string) => {
    const mode = configuration?.modes.find((item) => item.code === code);
    const control = mode?.timeControls[0];
    setForm((current) => ({
      ...current,
      gameMode: code,
      initialSeconds: control
        ? String(control.initialMinutes * 60)
        : current.initialSeconds,
      incrementSeconds: control
        ? String(control.incrementSeconds)
        : current.incrementSeconds,
    }));
  };
  const selectTimeControl = (id: string) => {
    const control = configuration?.modes
      .find((item) => item.code === form.gameMode)
      ?.timeControls.find((item) => item.id === id);
    if (!control) return;
    setForm((current) => ({
      ...current,
      initialSeconds: String(control.initialMinutes * 60),
      incrementSeconds: String(control.incrementSeconds),
    }));
  };
  const showDetail = async (tournament: AcademyTournament) => {
    try {
      setDetail(
        (
          await apiClient.get<AcademyTournamentDetail>(
            `/admin/academies/${academy.id}/tournaments/${tournament.id}`,
          )
        ).data,
      );
    } catch {
      feedback.error(
        "No se pudo abrir el torneo",
        "El torneo ya no está disponible para esta academia.",
      );
    }
  };
  if (hasTournamentDetail(detail))
    return (
      <AcademyTournamentDetailPanel
        academyId={academy.id}
        detail={detail!}
        canManage={canManage}
        onBack={() => setDetail(null)}
        onChanged={() => void showDetail(detail!.tournament)}
      />
    );
  const submit = async (event: FormEvent) => {
    event.preventDefault();
    if (
      !form.name.trim() ||
      !form.startsAtUtc ||
      !form.endsAtUtc
    ) {
      feedback.error(
        "Completa la programación",
        "Nombre y fechas de inicio y fin son obligatorios.",
      );
      return;
    }
    const activeMode = configuration?.modes.find(
      (mode) => mode.code === form.gameMode,
    );
    const activeControl = activeMode?.timeControls.find(
      (control) =>
        control.initialMinutes * 60 === Number(form.initialSeconds) &&
        control.incrementSeconds === Number(form.incrementSeconds),
    );
    const activeVariant = configuration?.variants.find(
      (variant) => variant.code === form.variant,
    );
    if (!activeMode || !activeControl || !activeVariant) {
      feedback.error(
        "Completa la configuración de juego",
        "Selecciona una modalidad, un ritmo y una variante activos.",
      );
      return;
    }
    setSaving(true);
    try {
      await apiClient.post(`/admin/academies/${academy.id}/tournaments`, {
        ...form,
        code: null,
        startsAtUtc: new Date(form.startsAtUtc).toISOString(),
        endsAtUtc: new Date(form.endsAtUtc).toISOString(),
        initialFen: form.initialFen || null,
        initialSeconds: Number(form.initialSeconds),
        incrementSeconds: Number(form.incrementSeconds),
        rounds: Number(form.rounds),
        minimumRating: Number(form.minimumRating),
        maximumRating: Number(form.maximumRating),
        minimumPlayers: Number(form.minimumPlayers),
        maximumPlayers: Number(form.maximumPlayers),
        minimumGames: Number(form.minimumGames),
        minimumStreak: Number(form.minimumStreak),
        streakIncrement: Number(form.streakIncrement),
        maximumStreak: Number(form.maximumStreak),
      });
      await load();
      setOpen(false);
      feedback.success(
        "Torneo creado",
        "El torneo quedó asociado a esta academia y listo para recibir inscripciones según su visibilidad.",
      );
    } catch (error) {
      feedback.error(
        "No se pudo crear el torneo",
        requestErrorDetail(error) ??
          "Verifica código único, fechas, cupos, ritmo y calificaciones.",
      );
    } finally {
      setSaving(false);
    }
  };
  if (detail)
    return (
      <section
        className="admin-panel record-detail-children"
        role="tabpanel"
        aria-label="Detalle de torneo"
      >
        <div className="record-editor-heading">
          <div>
            <span>Torneo de {academy.name}</span>
            <h2>{detail.tournament.name}</h2>
            <p>
              {detail.tournament.code} · {detail.tournament.type} ·{" "}
              {detail.tournament.variant} · {detail.tournament.initialSeconds}+
              {detail.tournament.incrementSeconds} · {detail.tournament.status}
            </p>
          </div>
          <button
            className="button button-small button-ghost"
            type="button"
            onClick={() => setDetail(null)}
          >
            Volver a torneos
          </button>
        </div>
        <dl className="record-detail-grid">
          <div>
            <dt>Inicio</dt>
            <dd>
              {new Date(detail.tournament.startsAtUtc).toLocaleString("es-PE")}
            </dd>
          </div>
          <div>
            <dt>Fin</dt>
            <dd>
              {new Date(detail.tournament.endsAtUtc).toLocaleString("es-PE")}
            </dd>
          </div>
          <div>
            <dt>Jugadores</dt>
            <dd>
              {detail.tournament.registeredPlayers}/
              {detail.tournament.maximumPlayers}
            </dd>
          </div>
          <div>
            <dt>Rondas / partidas</dt>
            <dd>
              {detail.tournament.roundCount} / {detail.tournament.gameCount}
            </dd>
          </div>
          <div>
            <dt>Visibilidad</dt>
            <dd>{detail.tournament.visibility}</dd>
          </div>
          <div>
            <dt>Rango Elo</dt>
            <dd>
              {detail.tournament.minimumRating}–
              {detail.tournament.maximumRating}
            </dd>
          </div>
          {detail.tournament.initialFen && (
            <div className="record-detail-wide">
              <dt>FEN inicial</dt>
              <dd>
                <code>{detail.tournament.initialFen}</code>
              </dd>
            </div>
          )}
        </dl>
        <h3>Clasificación</h3>
        {detail.standings.length === 0 ? (
          <p className="table-empty">Aún no hay jugadores inscritos.</p>
        ) : (
          <div className="record-grid-scroll">
            <table className="record-grid">
              <thead>
                <tr>
                  <th>#</th>
                  <th>Jugador</th>
                  <th>Puntos</th>
                  <th>V / T / D</th>
                </tr>
              </thead>
              <tbody>
                {detail.standings.map((item) => (
                  <tr key={`${item.rank}-${item.displayName}`}>
                    <td>{item.rank}</td>
                    <td>{item.displayName}</td>
                    <td>{item.score}</td>
                    <td>
                      {item.wins} / {item.draws} / {item.losses}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
        <h3>Rondas y partidas</h3>
        {detail.rounds.length === 0 ? (
          <p className="table-empty">Aún no hay rondas generadas.</p>
        ) : (
          detail.rounds.map((round) => (
            <section className="record-context-note" key={round.id}>
              <strong>
                Ronda {round.number} · {round.status}
              </strong>
              {round.pairings.length === 0 ? (
                <p>Sin emparejamientos.</p>
              ) : (
                <ul>
                  {round.pairings.map((pairing) => (
                    <li key={pairing.id}>
                      {pairing.whiteName} vs. {pairing.blackName ?? "BYE"} ·{" "}
                      {pairing.result ?? "Pendiente"}
                      {pairing.gameId ? ` · partida ${pairing.gameId}` : ""}
                    </li>
                  ))}
                </ul>
              )}
            </section>
          ))
        )}
      </section>
    );
  return (
    <section
      className="admin-panel record-detail-children"
      role="tabpanel"
      aria-label="Torneos"
    >
      <div className="record-editor-heading">
        <div>
          <span>Registros relacionados</span>
          <h2>Torneos de la academia</h2>
          <p>
            Programa torneos dentro de esta academia y consulta de forma
            contextual sus jugadores, rondas y partidas.
          </p>
        </div>
        <div className="record-toolbar-actions">
          <BackofficeBulkArchiveButton selectedCount={0} />
          {canManage && (
            <button
              className="button button-green"
              type="button"
              onClick={() => {
                if (open) setOpen(false);
                else {
                  setOpen(true);
                  void loadConfiguration();
                }
              }}
            >
              {open ? "Cerrar formulario" : "Nuevo torneo"}
            </button>
          )}
        </div>
      </div>
      {open && (
        <form className="catalog-form academy-tournament-form" onSubmit={submit}>
          <div className="academy-tournament-layout">
            <div className="academy-tournament-column">
              <fieldset className="academy-tournament-section">
                <legend>Datos generales</legend>
                <div className="academy-tournament-fields academy-tournament-fields-two">
                  <label>
                    Código
                    <input value="Se genera al guardar" disabled />
                  </label>
                  <label>
                    Tipo
                    <select
                      value={form.type}
                      onChange={(event) => set("type", event.target.value)}
                    >
                      <option value="Arena">Arena</option>
                      <option value="Swiss">Suizo</option>
                    </select>
                  </label>
                  <label>
                    Visibilidad
                    <select
                      value={form.visibility}
                      onChange={(event) => set("visibility", event.target.value)}
                    >
                      <option value="Public">Público</option>
                      <option value="Private">Privado</option>
                    </select>
                  </label>
                  <label>
                    Nombre *
                    <input
                      value={form.name}
                      maxLength={200}
                      onChange={(event) => set("name", event.target.value)}
                    />
                  </label>
                </div>
              </fieldset>

              <fieldset className="academy-tournament-section">
                <legend>Programación</legend>
                <div className="academy-tournament-fields academy-tournament-fields-two">
                  <label>
                    Inicio *
                    <input
                      type="datetime-local"
                      value={form.startsAtUtc}
                      onChange={(event) => set("startsAtUtc", event.target.value)}
                    />
                  </label>
                  <label>
                    Fin *
                    <input
                      type="datetime-local"
                      value={form.endsAtUtc}
                      onChange={(event) => set("endsAtUtc", event.target.value)}
                    />
                  </label>
                </div>
              </fieldset>

              <fieldset className="academy-tournament-section">
                <legend>Partida</legend>
                <div className="academy-tournament-fields academy-tournament-fields-two">
                  <label>
                    Variante
                    <select
                      value={form.variant}
                      onChange={(event) => set("variant", event.target.value)}
                      disabled={configurationLoading || !configuration}
                    >
                      {!configuration && <option value={form.variant}>Cargando…</option>}
                      {configuration?.variants.map((variant) => (
                        <option key={variant.code} value={variant.code}>
                          {variant.name}
                        </option>
                      ))}
                    </select>
                  </label>
                  {configuration?.variants.find(
                    (variant) => variant.code === form.variant,
                  )?.allowsCustomFen && (
                    <label>
                      Posición inicial FEN (opcional)
                      <input
                        value={form.initialFen}
                        maxLength={500}
                        onChange={(event) => set("initialFen", event.target.value)}
                      />
                    </label>
                  )}
                </div>
              </fieldset>
            </div>

            <div className="academy-tournament-column">
              <fieldset className="academy-tournament-section">
                <legend>Participantes</legend>
                <div className="academy-tournament-fields academy-tournament-fields-two">
                  <label>
                    Elo mínimo
                    <input
                      type="number"
                      min="0"
                      value={form.minimumRating}
                      onChange={(event) => set("minimumRating", event.target.value)}
                    />
                  </label>
                  <label>
                    Elo máximo
                    <input
                      type="number"
                      min="0"
                      value={form.maximumRating}
                      onChange={(event) => set("maximumRating", event.target.value)}
                    />
                  </label>
                  <label>
                    Mínimo de jugadores
                    <input
                      type="number"
                      min="2"
                      value={form.minimumPlayers}
                      onChange={(event) => set("minimumPlayers", event.target.value)}
                    />
                  </label>
                  <label>
                    Máximo de jugadores
                    <input
                      type="number"
                      min="2"
                      value={form.maximumPlayers}
                      onChange={(event) => set("maximumPlayers", event.target.value)}
                    />
                  </label>
                  <label>
                    Mínimo de partidas
                    <input
                      type="number"
                      min="0"
                      value={form.minimumGames}
                      onChange={(event) => set("minimumGames", event.target.value)}
                    />
                  </label>
                </div>
              </fieldset>

              <fieldset className="academy-tournament-section">
                <legend>Reglas</legend>
                <div className="academy-tournament-fields academy-tournament-fields-two">
                  {form.type === "Swiss" && (
                    <label>
                      Rondas
                      <input
                        type="number"
                        min="1"
                        value={form.rounds}
                        onChange={(event) => set("rounds", event.target.value)}
                      />
                    </label>
                  )}
                  {form.type === "Arena" && (
                    <>
                      <label>
                        Mínimo de racha
                        <input
                          type="number"
                          min="1"
                          value={form.minimumStreak}
                          onChange={(event) => set("minimumStreak", event.target.value)}
                        />
                      </label>
                      <label>
                        Incremento de racha
                        <input
                          type="number"
                          min="0"
                          step="0.01"
                          value={form.streakIncrement}
                          onChange={(event) => set("streakIncrement", event.target.value)}
                        />
                      </label>
                      <label>
                        Máximo de racha
                        <input
                          type="number"
                          min="1"
                          value={form.maximumStreak}
                          onChange={(event) => set("maximumStreak", event.target.value)}
                        />
                      </label>
                    </>
                  )}
                </div>
              </fieldset>

              <fieldset className="academy-tournament-section">
                <legend>Modalidad y ritmo</legend>
                <div className="academy-tournament-fields academy-tournament-fields-stack">
                  <label>
                    Modalidad
                    <select
                      value={form.gameMode}
                      onChange={(event) => selectMode(event.target.value)}
                      disabled={configurationLoading || !configuration}
                    >
                      {!configuration && <option value={form.gameMode}>Cargando…</option>}
                      {configuration?.modes.map((mode) => (
                        <option key={mode.id} value={mode.code}>
                          {mode.name}
                        </option>
                      ))}
                    </select>
                  </label>
                  <label>
                    Ritmo
                    <select
                      value={
                        configuration?.modes
                          .find((mode) => mode.code === form.gameMode)
                          ?.timeControls.find(
                            (control) =>
                              control.initialMinutes * 60 === Number(form.initialSeconds) &&
                              control.incrementSeconds === Number(form.incrementSeconds),
                          )?.id ?? ""
                      }
                      onChange={(event) => selectTimeControl(event.target.value)}
                      disabled={configurationLoading || !configuration}
                    >
                      <option value="">Selecciona un ritmo</option>
                      {configuration?.modes
                        .find((mode) => mode.code === form.gameMode)
                        ?.timeControls.map((control) => (
                          <option key={control.id} value={control.id}>
                            {control.label}
                          </option>
                        ))}
                    </select>
                  </label>
                </div>
              </fieldset>
            </div>
          </div>

          <div className="record-editor-actions academy-tournament-actions">
            <button
              className="button button-ghost"
              type="button"
              onClick={() => setOpen(false)}
            >
              Cancelar
            </button>
            <button className="button button-green" disabled={saving}>
              {saving ? "Guardando…" : "Crear torneo"}
            </button>
          </div>
        </form>
      )}
      <div className="record-grid-scroll">
        <table className="record-grid">
          <thead>
            <tr>
              <th>Torneo</th>
              <th>Configuración</th>
              <th>Calendario</th>
              <th>Jugadores</th>
              <th>Estado</th>
            </tr>
          </thead>
          <tbody>
            {items.map((item) => (
              <tr
                key={item.id}
                className="record-grid-clickable"
                tabIndex={0}
                onClick={() => void showDetail(item)}
                onKeyDown={(event) => {
                  if (event.key === "Enter") void showDetail(item);
                }}
              >
                <td>
                  <strong>{item.name}</strong>
                  <small>{item.code}</small>
                </td>
                <td>
                  {item.type} · {item.variant}
                  <small>
                    {item.initialSeconds}+{item.incrementSeconds} ·{" "}
                    {item.rounds} rondas
                  </small>
                </td>
                <td>
                  {new Date(item.startsAtUtc).toLocaleString("es-PE")}
                  <small>
                    hasta {new Date(item.endsAtUtc).toLocaleString("es-PE")}
                  </small>
                </td>
                <td>
                  {item.registeredPlayers}/{item.maximumPlayers}
                  <small>
                    {item.roundCount} rondas · {item.gameCount} partidas
                  </small>
                </td>
                <td>
                  {item.status} · {item.visibility}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {items.length === 0 && (
        <p className="table-empty">
          Aún no hay torneos creados para esta academia.
        </p>
      )}
    </section>
  );
}

function AcademyTournamentDetailPanel({
  academyId,
  detail,
  canManage,
  onBack,
  onChanged,
}: {
  academyId: string;
  detail: AcademyTournamentDetail;
  canManage: boolean;
  onBack: () => void;
  onChanged: () => void;
}) {
  const feedback = useFeedback();
  const [working, setWorking] = useState(false);
  const action = async (path: string, success: string) => {
    try {
      setWorking(true);
      await apiClient.post(
        `/admin/academies/${academyId}/tournaments/${detail.tournament.id}/${path}`,
      );
      feedback.success(
        success,
        "La operación se aplicó en el torneo de esta academia.",
      );
      onChanged();
    } catch (error) {
      feedback.error(
        "No se pudo operar el torneo",
        requestErrorDetail(error) ??
          "Revisa el estado, jugadores y permisos antes de continuar.",
      );
    } finally {
      setWorking(false);
    }
  };
  const canCancel = ["Draft", "Scheduled"].includes(detail.tournament.status);
  return (
    <section
      className="admin-panel record-detail-children"
      role="tabpanel"
      aria-label="Detalle de torneo"
    >
      <div className="record-editor-heading">
        <div>
          <span>Torneo de academia</span>
          <h2>{detail.tournament.name}</h2>
          <p>
            {detail.tournament.code} · {detail.tournament.type} ·{" "}
            {detail.tournament.variant} · {detail.tournament.status}
          </p>
        </div>
        <div className="record-toolbar-actions">
          {canManage &&
            detail.tournament.status === "Scheduled" &&
            (detail.tournament.type === "Arena" ? (
              <button
                type="button"
                className="button button-green button-small"
                disabled={working}
                onClick={() => void action("arena/start", "Arena iniciada")}
              >
                Iniciar Arena
              </button>
            ) : (
              <button
                type="button"
                className="button button-green button-small"
                disabled={working}
                onClick={() => void action("start", "Torneo iniciado")}
              >
                Iniciar torneo
              </button>
            ))}
          {canManage &&
            detail.tournament.status === "Running" &&
            detail.tournament.type === "Swiss" && (
              <button
                type="button"
                className="button button-green button-small"
                disabled={working}
                onClick={() =>
                  void action("rounds/next", "Siguiente ronda generada")
                }
              >
                Siguiente ronda
              </button>
            )}
          {canManage &&
            detail.tournament.status === "Running" &&
            detail.tournament.type === "Arena" && (
              <button
                type="button"
                className="button button-green button-small"
                disabled={working}
                onClick={() => void action("arena/finish", "Arena finalizada")}
              >
                Finalizar Arena
              </button>
            )}
          {canManage && canCancel && (
            <button
              type="button"
              className="button button-danger button-small"
              disabled={working}
              onClick={() => void action("cancel", "Torneo cancelado")}
            >
              Cancelar torneo
            </button>
          )}
          <button
            type="button"
            className="button button-small button-ghost"
            onClick={onBack}
          >
            Volver
          </button>
        </div>
      </div>
      <dl className="record-detail-grid">
        <div>
          <dt>Inicio / fin</dt>
          <dd>
            {new Date(detail.tournament.startsAtUtc).toLocaleString("es-PE")} —{" "}
            {new Date(detail.tournament.endsAtUtc).toLocaleString("es-PE")}
          </dd>
        </div>
        <div>
          <dt>Jugadores</dt>
          <dd>
            {detail.tournament.registeredPlayers}/
            {detail.tournament.maximumPlayers}
          </dd>
        </div>
        <div>
          <dt>Rondas / partidas</dt>
          <dd>
            {detail.tournament.roundCount} / {detail.tournament.gameCount}
          </dd>
        </div>
        <div>
          <dt>Ritmo</dt>
          <dd>
            {detail.tournament.initialSeconds}+
            {detail.tournament.incrementSeconds}
          </dd>
        </div>
        <div>
          <dt>Visibilidad</dt>
          <dd>{detail.tournament.visibility}</dd>
        </div>
        <div>
          <dt>Rango Elo</dt>
          <dd>
            {detail.tournament.minimumRating}–{detail.tournament.maximumRating}
          </dd>
        </div>
      </dl>
      <h3>Jugadores y clasificación</h3>
      {detail.standings.length ? (
        <div className="record-grid-scroll">
          <table className="record-grid">
            <thead>
              <tr>
                <th>#</th>
                <th>Jugador</th>
                <th>Puntos</th>
                <th>V / T / D</th>
              </tr>
            </thead>
            <tbody>
              {detail.standings.map((item) => (
                <tr key={`${item.rank}-${item.displayName}`}>
                  <td>{item.rank}</td>
                  <td>{item.displayName}</td>
                  <td>{item.score}</td>
                  <td>
                    {item.wins} / {item.draws} / {item.losses}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      ) : (
        <p className="table-empty">Aún no hay jugadores inscritos.</p>
      )}
      <h3>Rondas y partidas</h3>
      {detail.rounds.length ? (
        detail.rounds.map((round) => (
          <section key={round.id} className="record-context-note">
            <strong>
              Ronda {round.number} · {round.status}
            </strong>
            <ul>
              {round.pairings.map((pairing) => (
                <li key={pairing.id}>
                  {pairing.whiteName} vs. {pairing.blackName ?? "BYE"} ·{" "}
                  {pairing.result ?? "Pendiente"}
                  {pairing.gameId ? ` · ${pairing.gameId}` : ""}
                </li>
              ))}
            </ul>
          </section>
        ))
      ) : (
        <p className="table-empty">Aún no hay rondas ni partidas.</p>
      )}
    </section>
  );
}

function AcademyStudentsTab({
  academy,
  canEdit,
  canReviewPayments,
}: {
  academy: AcademyDetail;
  canEdit: boolean;
  canReviewPayments: boolean;
}) {
  const feedback = useFeedback();
  const [enrollments, setEnrollments] = useState<AcademyStudentEnrollment[]>(
    [],
  );
  const [courseFilter, setCourseFilter] = useState("");
  const [offeringFilter, setOfferingFilter] = useState("");
  const [statusFilter, setStatusFilter] = useState("");
  const [selectedStudentId, setSelectedStudentId] = useState<string | null>(
    null,
  );
  const [paymentsByEnrollment, setPaymentsByEnrollment] = useState<
    Record<string, AcademyPayment[]>
  >({});
  const [reviewingPayment, setReviewingPayment] =
    useState<AcademyPayment | null>(null);
  const [reviewNote, setReviewNote] = useState("");
  const load = async () =>
    setEnrollments(
      (
        await apiClient.get<AcademyStudentEnrollment[]>(
          `/admin/academies/${academy.id}/students`,
        )
      ).data,
    );
  useEffect(() => {
    void load().catch(() =>
      feedback.error(
        "No se pudieron cargar los alumnos",
        "Actualiza la academia e inténtalo nuevamente.",
      ),
    );
  }, [academy.id]);
  const courses = useMemo(
    () =>
      Array.from(
        new Map(enrollments.map((item) => [item.courseId, item])).values(),
      ),
    [enrollments],
  );
  const offerings = useMemo(
    () =>
      Array.from(
        new Map(
          enrollments
            .filter((item) => !courseFilter || item.courseId === courseFilter)
            .map((item) => [item.offeringId, item]),
        ).values(),
      ),
    [enrollments, courseFilter],
  );
  const filtered = useMemo(
    () =>
      enrollments.filter(
        (item) =>
          (!courseFilter || item.courseId === courseFilter) &&
          (!offeringFilter || item.offeringId === offeringFilter) &&
          (!statusFilter || item.status === statusFilter),
      ),
    [enrollments, courseFilter, offeringFilter, statusFilter],
  );
  const students = useMemo(
    () =>
      Array.from(
        filtered
          .reduce((map, item) => {
            const group = map.get(item.studentUserId) ?? {
              id: item.studentUserId,
              name: item.studentName,
              email: item.studentEmail,
              entries: [] as AcademyStudentEnrollment[],
            };
            group.entries.push(item);
            map.set(item.studentUserId, group);
            return map;
          }, new Map<string, { id: string; name: string; email: string; entries: AcademyStudentEnrollment[] }>())
          .values(),
      ),
    [filtered],
  );
  const selected =
    students.find((item) => item.id === selectedStudentId) ?? null;
  const loadPayments = async (entries: AcademyStudentEnrollment[]) => {
    const rows = await Promise.all(
      entries.map(
        async (entry) =>
          [
            entry.id,
            (
              await apiClient.get<AcademyPayment[]>(
                `/admin/payments/academies/${academy.id}/enrollments/${entry.id}`,
              )
            ).data,
          ] as const,
      ),
    );
    setPaymentsByEnrollment(Object.fromEntries(rows));
  };
  useEffect(() => {
    if (!selected) {
      setPaymentsByEnrollment({});
      setReviewingPayment(null);
      return;
    }
    void loadPayments(selected.entries).catch(() =>
      feedback.error(
        "No se pudieron cargar las cobranzas",
        "Las inscripciones siguen disponibles; actualiza la ficha para volver a consultar sus pagos.",
      ),
    );
  }, [academy.id, selectedStudentId]);
  const changeStatus = async (
    entry: AcademyStudentEnrollment,
    status: string,
  ) => {
    try {
      await apiClient.put(
        `/admin/academies/${academy.id}/offerings/${entry.offeringId}/enrollments/${entry.id}/status`,
        { status },
      );
      await load();
      feedback.success(
        "Inscripción actualizada",
        `El estado de ${entry.studentName} se actualizó a ${status}.`,
      );
    } catch (error) {
      feedback.error(
        "No se pudo actualizar la inscripción",
        requestErrorDetail(error) ??
          "La transición de estado solicitada no está permitida.",
      );
    }
  };
  const reviewPayment = async (approve: boolean) => {
    if (!reviewingPayment) return;
    if (!approve && reviewNote.trim().length === 0) {
      feedback.error(
        "Indica la observación",
        "Explica al alumno qué debe corregir antes de observar el pago.",
      );
      return;
    }
    try {
      await apiClient.put(`/admin/payments/${reviewingPayment.id}/review`, {
        approve,
        note: reviewNote || null,
      });
      await loadPayments(selected?.entries ?? []);
      await load();
      setReviewingPayment(null);
      setReviewNote("");
      feedback.success(
        approve ? "Pago aprobado" : "Pago observado",
        approve
          ? "La matrícula fue activada y se acreditaron sus sesiones."
          : "El alumno puede corregir y reenviar su pago.",
      );
    } catch (error) {
      feedback.error(
        "No se pudo revisar el pago",
        requestErrorDetail(error) ??
          "Verifica que el pago siga pendiente y que tengas permiso de revisión.",
      );
    }
  };
  const openProof = async (payment: AcademyPayment) => {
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
        "El comprobante no está disponible o no tienes permiso sobre esta academia.",
      );
    }
  };
  if (selected)
    return (
      <section
        className="admin-panel record-detail-children"
        role="tabpanel"
        aria-label="Ficha de alumno"
      >
        <div className="record-editor-heading">
          <div>
            <span>Alumno de {academy.name}</span>
            <h2>{selected.name}</h2>
            <p>
              {selected.email || "Sin correo registrado"} ·{" "}
              {selected.entries.length} inscripción
              {selected.entries.length === 1 ? "" : "es"} filtrada
              {selected.entries.length === 1 ? "" : "s"}.
            </p>
          </div>
          <button
            type="button"
            className="button button-small button-ghost"
            onClick={() => setSelectedStudentId(null)}
          >
            Volver a alumnos
          </button>
        </div>
        <dl className="record-detail-grid">
          <div>
            <dt>Nombre visible</dt>
            <dd>{selected.name}</dd>
          </div>
          <div>
            <dt>Correo</dt>
            <dd>{selected.email || "No registrado"}</dd>
          </div>
          <div>
            <dt>Academia</dt>
            <dd>{academy.name}</dd>
          </div>
        </dl>
        <div className="record-grid-scroll">
          <table className="record-grid">
            <thead>
              <tr>
                <th>Curso y oferta</th>
                <th>Estado</th>
                <th>Monto</th>
                <th>Sesiones</th>
                <th>Cobranza</th>
                <th>Inscrito el</th>
                {canEdit && <th>Actualizar estado</th>}
              </tr>
            </thead>
            <tbody>
              {selected.entries.map((entry) => {
                const payments = paymentsByEnrollment[entry.id] ?? [];
                return (
                  <tr key={entry.id}>
                    <td>
                      <strong>{entry.courseName}</strong>
                      <small>
                        {entry.courseCode} · {entry.offeringName}
                      </small>
                    </td>
                    <td>{entry.status}</td>
                    <td>S/ {entry.amount.toFixed(2)}</td>
                    <td>{entry.availableSessions}</td>
                    <td>
                      {payments.length === 0
                        ? entry.amount === 0
                          ? "Acceso gratuito"
                          : "Sin pago registrado"
                        : payments.map((payment) => (
                            <span key={payment.id}>
                              <strong>{payment.status}</strong>
                              <small>
                                {payment.reference || "Sin referencia"}
                              </small>
                              {payment.hasManagedProof && (
                                <button
                                  type="button"
                                  className="button button-small button-ghost"
                                  onClick={() => void openProof(payment)}
                                >
                                  Comprobante
                                </button>
                              )}
                              {canReviewPayments &&
                                payment.status === "Submitted" && (
                                  <button
                                    type="button"
                                    className="button button-small button-outline"
                                    onClick={() => {
                                      setReviewingPayment(payment);
                                      setReviewNote("");
                                    }}
                                  >
                                    Revisar
                                  </button>
                                )}
                            </span>
                          ))}
                    </td>
                    <td>
                      {new Intl.DateTimeFormat("es-PE", {
                        dateStyle: "short",
                      }).format(new Date(entry.createdAtUtc))}
                    </td>
                    {canEdit && (
                      <td>
                        <select
                          aria-label={`Estado de ${entry.courseName} ${entry.offeringName}`}
                          value={entry.status}
                          onChange={(event) =>
                            void changeStatus(entry, event.target.value)
                          }
                        >
                          <option value={entry.status}>{entry.status}</option>
                          {entry.status === "Active" && (
                            <>
                              <option value="Suspended">Suspender</option>
                              <option value="Completed">Completar</option>
                              <option value="Cancelled">Cancelar</option>
                            </>
                          )}
                          {entry.status === "Suspended" && (
                            <>
                              <option value="Active">Reanudar</option>
                              <option value="Cancelled">Cancelar</option>
                            </>
                          )}
                        </select>
                      </td>
                    )}
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
        {reviewingPayment && (
          <section
            className="admin-panel record-detail-children"
            aria-label="Revisión contextual de pago"
          >
            <h2>Revisión de pago · {reviewingPayment.offeringName}</h2>
            <p>
              Referencia: {reviewingPayment.reference || "Sin referencia"} · S/{" "}
              {reviewingPayment.amount.toFixed(2)}
            </p>
            <label>
              Nota de revisión
              <textarea
                value={reviewNote}
                maxLength={1000}
                onChange={(event) => setReviewNote(event.target.value)}
                placeholder="Opcional al aprobar; obligatoria al observar."
              />
            </label>
            <div className="record-editor-actions">
              <button
                type="button"
                className="button button-ghost"
                onClick={() => {
                  setReviewingPayment(null);
                  setReviewNote("");
                }}
              >
                Cancelar
              </button>
              <button
                type="button"
                className="button button-ghost"
                onClick={() => void reviewPayment(false)}
              >
                Observar pago
              </button>
              <button
                type="button"
                className="button button-green"
                onClick={() => void reviewPayment(true)}
              >
                Aprobar y activar
              </button>
            </div>
          </section>
        )}
        <p className="record-context-note">
          La cobranza es hija de la inscripción: el importe pendiente, la
          referencia, comprobante y revisión se muestran sin salir de la
          academia. No se procesa ningún pago externo desde esta pantalla.
        </p>
      </section>
    );
  return (
    <section
      className="admin-panel record-detail-children"
      role="tabpanel"
      aria-label="Alumnos"
    >
      <div className="record-editor-heading">
        <div>
          <span>Registros relacionados</span>
          <h2>Alumnos e inscripciones</h2>
          <p>
            Identidad de usuario agrupada con sus cursos, ofertas, estado y
            sesiones disponibles.
          </p>
        </div>
        <BackofficeBulkArchiveButton selectedCount={0} />
      </div>
      <div className="record-toolbar-actions">
        <label>
          Curso
          <select
            value={courseFilter}
            onChange={(event) => {
              setCourseFilter(event.target.value);
              setOfferingFilter("");
            }}
          >
            <option value="">Todos los cursos</option>
            {courses.map((item) => (
              <option key={item.courseId} value={item.courseId}>
                {item.courseName}
              </option>
            ))}
          </select>
        </label>
        <label>
          Oferta
          <select
            value={offeringFilter}
            onChange={(event) => setOfferingFilter(event.target.value)}
          >
            <option value="">Todas las ofertas</option>
            {offerings.map((item) => (
              <option key={item.offeringId} value={item.offeringId}>
                {item.offeringName}
              </option>
            ))}
          </select>
        </label>
        <label>
          Estado
          <select
            value={statusFilter}
            onChange={(event) => setStatusFilter(event.target.value)}
          >
            <option value="">Todos los estados</option>
            {["Pending", "Active", "Suspended", "Completed", "Cancelled"].map(
              (item) => (
                <option key={item} value={item}>
                  {item}
                </option>
              ),
            )}
          </select>
        </label>
      </div>
      {students.length === 0 ? (
        <p className="table-empty">
          No hay alumnos que coincidan con los filtros seleccionados.
        </p>
      ) : (
        <div className="record-grid-scroll">
          <table className="record-grid">
            <thead>
              <tr>
                <th>Alumno</th>
                <th>Correo</th>
                <th>Cursos y ofertas</th>
                <th>Estados</th>
                <th>Sesiones disponibles</th>
              </tr>
            </thead>
            <tbody>
              {students.map((student) => (
                <tr
                  key={student.id}
                  className="record-grid-clickable"
                  tabIndex={0}
                  onClick={() => setSelectedStudentId(student.id)}
                  onKeyDown={(event) => {
                    if (event.key === "Enter") setSelectedStudentId(student.id);
                  }}
                >
                  <td>
                    <strong>{student.name}</strong>
                  </td>
                  <td>{student.email || "No registrado"}</td>
                  <td>
                    {student.entries.map((entry) => (
                      <small key={entry.id}>
                        {entry.courseName} · {entry.offeringName}
                      </small>
                    ))}
                  </td>
                  <td>
                    {student.entries.map((entry) => (
                      <small key={entry.id}>{entry.status}</small>
                    ))}
                  </td>
                  <td>
                    {student.entries.reduce(
                      (sum, entry) => sum + entry.availableSessions,
                      0,
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  );
}

function AcademyCoursesTab({
  academy,
  initialCourses,
  canEdit,
}: {
  academy: AcademyDetail;
  initialCourses: Course[];
  canEdit: boolean;
}) {
  const feedback = useFeedback();
  const [courses, setCourses] = useState(initialCourses);
  const [selectedCourse, setSelectedCourse] = useState<Course | null>(null);
  const [selectedCourseIds, setSelectedCourseIds] = useState<string[]>([]);
  const [bulkCourseBusy, setBulkCourseBusy] = useState(false);
  const [editingCourse, setEditingCourse] = useState<Course | null>(null);
  const [form, setForm] = useState({ code: "", name: "", description: "" });
  const [saving, setSaving] = useState(false);
  useEffect(() => setCourses(initialCourses), [initialCourses]);
  const reload = async () => {
    const response = await apiClient.get<Course[]>(
      `/admin/academies/${academy.id}/courses`,
    );
    setCourses(response.data);
    setSelectedCourse((current) =>
      current
        ? (response.data.find((item) => item.id === current.id) ?? null)
        : null,
    );
  };
  const openNew = () => {
    setSelectedCourse(null);
    setEditingCourse({
      id: "",
      code: "",
      name: "",
      description: "",
      isActive: true,
    });
    setForm({ code: "", name: "", description: "" });
  };
  const openEdit = (course: Course) => {
    setSelectedCourse(course);
    setEditingCourse(course);
    setForm({
      code: course.code,
      name: course.name,
      description: course.description,
    });
  };
  const closeEditor = () => {
    setEditingCourse(null);
    setForm({ code: "", name: "", description: "" });
  };
  const save = async (event: FormEvent) => {
    event.preventDefault();
    if (!form.name.trim()) {
      feedback.error(
        "Completa los campos obligatorios",
        "El nombre es obligatorio para crear o editar un curso.",
      );
      return;
    }
    setSaving(true);
    try {
      if (editingCourse?.id)
        await apiClient.put(
          `/admin/academies/${academy.id}/courses/${editingCourse.id}`,
          form,
        );
      else await apiClient.post(`/admin/academies/${academy.id}/courses`, form);
      await reload();
      feedback.success(
        editingCourse?.id ? "Curso actualizado" : "Curso creado",
        editingCourse?.id
          ? "Se guardó la información general del curso."
          : "Se creó el curso y su estructura inicial de Tablero.",
      );
      closeEditor();
    } catch (error) {
      feedback.error(
        editingCourse?.id
          ? "No se pudo actualizar el curso"
          : "No se pudo crear el curso",
        requestErrorDetail(error) ??
          "Revisa código, nombre y permisos sobre la academia.",
      );
    } finally {
      setSaving(false);
    }
  };
  const togglePublication = async (course: Course) => {
    try {
      await apiClient.put(
        `/admin/academies/${academy.id}/courses/${course.id}/publication`,
        { isActive: !course.isActive },
      );
      await reload();
      feedback.success(
        course.isActive ? "Curso retirado" : "Curso publicado",
        course.isActive
          ? "El curso deja de estar disponible para nuevas ofertas públicas."
          : "El curso vuelve a estar disponible para sus ofertas públicas vigentes.",
      );
    } catch (error) {
      feedback.error(
        "No se pudo cambiar la publicación",
        requestErrorDetail(error) ??
          "Actualiza el curso e inténtalo nuevamente.",
      );
    }
  };
  const archiveSelectedCourses = async () => {
    const selected = courses.filter(
      (course) => selectedCourseIds.includes(course.id) && course.isActive,
    );
    if (
      selected.length === 0 ||
      bulkCourseBusy ||
      !(await feedback.confirm(
        "¿Archivar cursos seleccionados?",
        `${selected.length} curso(s) dejarán de estar disponibles para nuevas ofertas públicas.`,
        { confirmLabel: "Archivar", cancelLabel: "Conservar" },
      ))
    )
      return;
    setBulkCourseBusy(true);
    try {
      const results = await Promise.allSettled(
        selected.map(async (course) => {
          await apiClient.put(
            `/admin/academies/${academy.id}/courses/${course.id}/publication`,
            { isActive: false },
          );
          return course.id;
        }),
      );
      const completed = results.flatMap((result) =>
        result.status === "fulfilled" ? [result.value] : [],
      );
      setSelectedCourseIds((current) =>
        current.filter((id) => !completed.includes(id)),
      );
      await reload();
      const failed = results.length - completed.length;
      if (failed)
        feedback.error(
          "Archivo masivo incompleto",
          `${completed.length} curso(s) archivados y ${failed} rechazados.`,
        );
      else
        feedback.success(
          "Cursos archivados",
          `${completed.length} curso(s) fueron retirados del catálogo.`,
        );
    } finally {
      setBulkCourseBusy(false);
    }
  };
  const courseColumns: BackofficeGridColumn<Course>[] = [
    {
      id: "course",
      title: "Curso",
      render: (course) => <strong>{course.name}</strong>,
      sortValue: (course) => course.name,
    },
    {
      id: "code",
      title: "Código",
      render: (course) => <code>{course.code}</code>,
      sortValue: (course) => course.code,
    },
    {
      id: "description",
      title: "Descripción",
      render: (course) => course.description || "Sin descripción",
    },
    {
      id: "status",
      title: "Estado",
      render: (course) => (course.isActive ? "Publicado" : "Retirado"),
      sortValue: (course) => (course.isActive ? 0 : 1),
    },
  ];
  if (selectedCourse && !editingCourse)
    return (
      <CourseOperations
        academy={academy}
        course={selectedCourse}
        canEdit={canEdit}
        onBack={() => setSelectedCourse(null)}
        onEdit={() => openEdit(selectedCourse)}
        onTogglePublication={() => void togglePublication(selectedCourse)}
      />
    );
  return (
    <section
      className="admin-panel record-detail-children"
      role="tabpanel"
      aria-label="Cursos"
    >
      <div className="record-editor-heading">
        <div>
          <span>Registros relacionados</span>
          <h2>Cursos de la academia</h2>
          <p>Curso → grupo/oferta → inscripción → aula.</p>
        </div>
        <div className="record-toolbar-actions">
          <BackofficeBulkArchiveButton
            selectedCount={selectedCourseIds.length}
            eligibleCount={
              courses.filter(
                (course) =>
                  selectedCourseIds.includes(course.id) && course.isActive,
              ).length
            }
            busy={bulkCourseBusy}
            onArchive={
              canEdit ? () => void archiveSelectedCourses() : undefined
            }
          />
          {canEdit && (
            <button
              type="button"
              className="button button-green"
              onClick={openNew}
            >
              Nuevo curso
            </button>
          )}
        </div>
      </div>
      {editingCourse && (
        <form className="inline-form academy-course-form" onSubmit={save}>
          <label>
            Código
            <input
              readOnly
              value={editingCourse.id ? form.code : "Se genera al guardar"}
            />
          </label>
          <label>
            Nombre
            <input
              required
              value={form.name}
              onChange={(event) =>
                setForm((current) => ({ ...current, name: event.target.value }))
              }
            />
          </label>
          <label className="academy-wide">
            Descripción
            <textarea
              value={form.description}
              onChange={(event) =>
                setForm((current) => ({
                  ...current,
                  description: event.target.value,
                }))
              }
            />
          </label>
          <div className="record-editor-actions">
            <button
              type="button"
              className="button button-ghost"
              onClick={closeEditor}
            >
              Cancelar
            </button>
            <button className="button button-green" disabled={saving}>
              {saving
                ? "Guardando…"
                : editingCourse.id
                  ? "Guardar curso"
                  : "Crear curso"}
            </button>
          </div>
        </form>
      )}
      <BackofficeDataGrid
        rows={courses}
        columns={courseColumns}
        rowKey={(course) => course.id}
        rowLabel={(course) => course.name}
        label="cursos de la academia"
        emptyMessage="Aún no hay cursos configurados para esta academia."
        initialSort={{ columnId: "course" }}
        onRowActivate={setSelectedCourse}
        selectedKeys={selectedCourseIds}
        onSelectedKeysChange={setSelectedCourseIds}
        isRowSelectable={(course) => canEdit && course.isActive}
      />
    </section>
  );
}

type CourseOffering = {
  id: string;
  academyId: string;
  courseId: string;
  teacherUserId: string;
  name: string;
  description: string;
  startsAtUtc: string;
  endsAtUtc: string;
  amount: number;
  sessionCount: number;
  capacity: number;
  schedule: string;
  status: string;
  isPublic: boolean;
  paymentMode: string;
  paymentFrequency?: number | null;
  paymentFrequencyUnit?: string | null;
  meetingLink?: string | null;
  sessionState: string;
  classroomMode?: "Scheduled" | "Free";
  classroomAvailableFromUtc?: string | null;
};
type OfferingTeacher = { id: string; displayName: string; email: string };
type CourseContent = {
  id: string;
  name: string;
  sortOrder: number;
  categories: {
    id: string;
    name: string;
    activities: {
      id: string;
      name: string;
      activityType: string;
      sheets: { id: string; name: string }[];
    }[];
  }[];
};
const localDateInput = (hours: number) =>
  new Date(Date.now() + hours * 3_600_000).toISOString().slice(0, 16);
const FREE_CLASSROOM_END_UTC = "9999-01-01T00:00:00.000Z";

export function OfferingTeacherPicker({
  teachers,
  value,
  onChange,
}: {
  teachers: OfferingTeacher[];
  value: string;
  onChange: (teacherUserId: string) => void;
}) {
  const [query, setQuery] = useState("");
  const normalizedQuery = query.trim().toLocaleLowerCase("es");
  const filteredTeachers = useMemo(
    () =>
      normalizedQuery
        ? teachers.filter((teacher) =>
            `${teacher.displayName} ${teacher.email}`
              .toLocaleLowerCase("es")
              .includes(normalizedQuery),
          )
        : [],
    [normalizedQuery, teachers],
  );
  const selectedTeacher = teachers.find((teacher) => teacher.id === value);

  return (
    <fieldset className="academy-teacher-picker academy-wide">
      <legend>Docente *</legend>
      <label className="academy-teacher-search">
        Buscar por nombre o correo
        <input
          type="search"
          value={query}
          placeholder="Escribe para filtrar docentes…"
          onChange={(event) => setQuery(event.target.value)}
        />
      </label>
      {selectedTeacher && (
        <p className="academy-teacher-selected" aria-live="polite">
          <span>Docente seleccionado</span>
          <strong>{selectedTeacher.displayName}</strong>
          <small>{selectedTeacher.email}</small>
        </p>
      )}
      {normalizedQuery ? (
        <div
          className="academy-teacher-list"
          role="listbox"
          aria-label="Coincidencias de docentes"
        >
          {filteredTeachers.map((teacher) => (
            <button
              key={teacher.id}
              type="button"
              role="option"
              aria-selected={teacher.id === value}
              className="academy-teacher-option"
              onClick={() => {
                onChange(teacher.id);
                setQuery("");
              }}
            >
              <strong>{teacher.displayName}</strong>
              <span>{teacher.email}</span>
            </button>
          ))}
          {filteredTeachers.length === 0 && (
            <p className="academy-teacher-empty">
              No se encontraron coincidencias.
            </p>
          )}
        </div>
      ) : (
        <p className="academy-teacher-hint">
          Escribe una parte del nombre o correo para mostrar coincidencias.
        </p>
      )}
      {!value && (
        <p className="academy-teacher-required" role="status">
          Selecciona un docente de la lista para guardar.
        </p>
      )}
    </fieldset>
  );
}

function CourseOperations({
  academy,
  course,
  canEdit,
  onBack,
  onEdit,
  onTogglePublication,
}: {
  academy: AcademyDetail;
  course: Course;
  canEdit: boolean;
  onBack: () => void;
  onEdit: () => void;
  onTogglePublication: () => void;
}) {
  const feedback = useFeedback();
  const [tab, setTab] = useState<"informacion" | "ofertas" | "contenido">(
    "ofertas",
  );
  const [offerings, setOfferings] = useState<CourseOffering[]>([]);
  const [offeringTeachers, setOfferingTeachers] = useState<OfferingTeacher[]>(
    [],
  );
  const [editingOffering, setEditingOffering] = useState<CourseOffering | null>(
    null,
  );
  const [isCreatingOffering, setIsCreatingOffering] = useState(false);
  const [selectedOfferingId, setSelectedOfferingId] = useState<string | null>(
    null,
  );
  const [selectedOfferingIds, setSelectedOfferingIds] = useState<string[]>([]);
  const [bulkOfferingBusy, setBulkOfferingBusy] = useState(false);
  const [content, setContent] = useState<CourseContent[]>([]);
  const [moduleId, setModuleId] = useState("");
  const [categoryId, setCategoryId] = useState("");
  const [activityId, setActivityId] = useState("");
  const initialOfferForm = () => ({
    teacherUserId: "",
    name: "",
    description: "",
    startsAtUtc: localDateInput(24),
    endsAtUtc: localDateInput(26),
    amount: "0",
    sessionCount: "1",
    capacity: "1",
    schedule: "",
    paymentMode: "OneTime",
    paymentFrequency: "1",
    paymentFrequencyUnit: "Months",
    meetingLink: "",
    classroomMode: "Scheduled" as "Scheduled" | "Free",
  });
  const [offerForm, setOfferForm] = useState(initialOfferForm);
  const [nameForm, setNameForm] = useState({
    name: "",
    description: "",
    sortOrder: "1",
    activityType: "board",
    estimatedMinutes: "0",
    score: "0",
    text1: "",
    boardPgn: "",
    boardPgnFileName: "",
  });
  const loadOffers = async () =>
    setOfferings(
      (
        await apiClient.get<CourseOffering[]>(
          `/admin/academies/${academy.id}/courses/${course.id}/offerings`,
        )
      ).data,
    );
  const loadOfferingTeachers = async () =>
    setOfferingTeachers(
      (
        await apiClient.get<OfferingTeacher[]>(
          `/admin/academies/${academy.id}/offering-teachers`,
        )
      ).data,
    );
  const loadContent = async () =>
    setContent(
      (
        await apiClient.get<CourseContent[]>(
          `/admin/academies/${academy.id}/courses/${course.id}/content`,
        )
      ).data,
    );
  useEffect(() => {
    if (tab === "ofertas") {
      void Promise.all([loadOffers(), loadOfferingTeachers()]).catch(() =>
        feedback.error(
          "No se pudieron cargar las ofertas",
          "Actualiza el curso e inténtalo nuevamente.",
        ),
      );
    }
    if (tab === "contenido")
      void loadContent().catch(() =>
        feedback.error(
          "No se pudo cargar el contenido",
          "Actualiza el curso e inténtalo nuevamente.",
        ),
      );
  }, [tab]);
  const post = async (path: string, body: unknown, title: string) => {
    try {
      await apiClient.post(path, body);
      await loadContent();
      setNameForm({
        name: "",
        description: "",
        sortOrder: "1",
        activityType: "board",
        estimatedMinutes: "0",
        score: "0",
        text1: "",
        boardPgn: "",
        boardPgnFileName: "",
      });
      feedback.success(
        title,
        "El contenido quedó subordinado al registro padre seleccionado.",
      );
    } catch (error) {
      feedback.error(
        `No se pudo ${title.toLowerCase()}`,
        requestErrorDetail(error) ?? "Revisa los campos y el registro padre.",
      );
    }
  };
  const saveOffer = async (event: FormEvent) => {
    event.preventDefault();
    if (!offerForm.teacherUserId) {
      feedback.error(
        "Selecciona un docente",
        "Busca por nombre o correo y elige un registro de la lista.",
      );
      return;
    }
    const startsAtUtc = new Date(offerForm.startsAtUtc).toISOString();
    const endsAtUtc =
      offerForm.classroomMode === "Free"
        ? FREE_CLASSROOM_END_UTC
        : new Date(offerForm.endsAtUtc).toISOString();
    const payload = {
      teacherUserId: offerForm.teacherUserId || null,
      name: offerForm.name,
      description: offerForm.description,
      startsAtUtc,
      endsAtUtc,
      amount: Number(offerForm.amount),
      sessionCount: Number(offerForm.sessionCount),
      capacity: Number(offerForm.capacity),
      schedule: offerForm.schedule,
      paymentMode: offerForm.paymentMode,
      paymentFrequency:
        offerForm.paymentMode === "Subscription"
          ? Number(offerForm.paymentFrequency)
          : null,
      paymentFrequencyUnit:
        offerForm.paymentMode === "Subscription"
          ? offerForm.paymentFrequencyUnit
          : null,
      meetingLink: offerForm.meetingLink || null,
      classroomMode: offerForm.classroomMode,
      classroomAvailableFromUtc:
        offerForm.classroomMode === "Free"
          ? startsAtUtc
          : null,
    };
    try {
      let savedOffering: CourseOffering | null = editingOffering;
      if (editingOffering) {
        const teacherChanged = editingOffering.teacherUserId !== offerForm.teacherUserId;
        const termsChanged =
          editingOffering.name !== offerForm.name ||
          editingOffering.description !== offerForm.description ||
          editingOffering.startsAtUtc.slice(0, 16) !== offerForm.startsAtUtc ||
          new Date(editingOffering.endsAtUtc).getTime() !== new Date(endsAtUtc).getTime() ||
          editingOffering.amount !== Number(offerForm.amount) ||
          editingOffering.sessionCount !== Number(offerForm.sessionCount) ||
          editingOffering.capacity !== Number(offerForm.capacity) ||
          editingOffering.schedule !== offerForm.schedule ||
          editingOffering.paymentMode !== offerForm.paymentMode ||
          (editingOffering.paymentFrequency ?? 1) !== Number(offerForm.paymentFrequency) ||
          (editingOffering.paymentFrequencyUnit ?? "Months") !== offerForm.paymentFrequencyUnit ||
          (editingOffering.meetingLink ?? "") !== offerForm.meetingLink;
        if (termsChanged) {
          await apiClient.put(
            `/admin/academies/${academy.id}/offerings/${editingOffering.id}`,
            { ...payload, teacherUserId: payload.teacherUserId },
          );
        } else if (teacherChanged) {
          await apiClient.put(
            `/admin/academies/${academy.id}/offerings/${editingOffering.id}/teacher`,
            { teacherUserId: offerForm.teacherUserId },
          );
        }
      } else {
        savedOffering = (
          await apiClient.post<CourseOffering>(
          `/admin/academies/${academy.id}/courses/${course.id}/offerings`,
          payload,
          )
        ).data;
      }
      const classroomConfigurationChanged =
        editingOffering !== null &&
        ((editingOffering.classroomMode ?? "Scheduled") !== offerForm.classroomMode ||
        (offerForm.classroomMode === "Free" &&
          new Date(editingOffering.classroomAvailableFromUtc ?? editingOffering.startsAtUtc).getTime() !==
            new Date(startsAtUtc).getTime()));
      if (savedOffering && classroomConfigurationChanged) {
        await apiClient.put(
          `/admin/academies/${academy.id}/offerings/${savedOffering.id}/classroom-configuration`,
          {
            mode: offerForm.classroomMode,
            availableFromUtc:
              offerForm.classroomMode === "Free"
                ? startsAtUtc
                : null,
          },
        );
      }
      await loadOffers();
      feedback.success(
        editingOffering ? "Oferta actualizada" : "Oferta creada",
        editingOffering
          ? "Se guardaron todos los datos del grupo ofertado."
          : "Ya puedes configurar sus inscripciones y aula en los siguientes puntos.",
      );
      setEditingOffering(null);
      setIsCreatingOffering(false);
      setOfferForm(initialOfferForm());
    } catch (error) {
      feedback.error(
        editingOffering
          ? "No se pudo actualizar la oferta"
          : "No se pudo crear la oferta",
        requestErrorDetail(error) ??
          "Revisa los campos obligatorios: vigencia, docente, monto y sesiones.",
      );
    }
  };
  const editOffering = (item: CourseOffering) => {
    setIsCreatingOffering(false);
    setSelectedOfferingId(item.id);
    setEditingOffering(item);
    setOfferForm({
      teacherUserId: item.teacherUserId,
      name: item.name,
      description: item.description,
      startsAtUtc: item.startsAtUtc.slice(0, 16),
      endsAtUtc: item.endsAtUtc.slice(0, 16),
      amount: String(item.amount),
      sessionCount: String(item.sessionCount),
      capacity: String(item.capacity),
      schedule: item.schedule,
      paymentMode: item.paymentMode,
      paymentFrequency: String(item.paymentFrequency ?? 1),
      paymentFrequencyUnit: item.paymentFrequencyUnit ?? "Months",
      meetingLink: item.meetingLink ?? "",
      classroomMode: item.classroomMode ?? "Scheduled",
    });
  };
  const changeOffering = async (
    offering: CourseOffering,
    endpoint: "publication" | "status",
    body: object,
  ) => {
    try {
      await apiClient.put(
        `/admin/academies/${academy.id}/offerings/${offering.id}/${endpoint}`,
        body,
      );
      await loadOffers();
      feedback.success(
        "Oferta actualizada",
        "Se guardó el nuevo estado de la oferta.",
      );
    } catch (error) {
      feedback.error(
        "No se pudo actualizar la oferta",
        requestErrorDetail(error) ??
          "La oferta ya tiene operaciones que impiden este cambio.",
      );
    }
  };
  const archiveSelectedOfferings = async () => {
    const selected = offerings.filter(
      (offering) =>
        selectedOfferingIds.includes(offering.id) && offering.isPublic,
    );
    if (
      selected.length === 0 ||
      bulkOfferingBusy ||
      !(await feedback.confirm(
        "¿Archivar grupos seleccionados?",
        `${selected.length} grupo(s) dejarán de aparecer en el catálogo público.`,
        { confirmLabel: "Archivar", cancelLabel: "Conservar" },
      ))
    )
      return;
    setBulkOfferingBusy(true);
    try {
      const results = await Promise.allSettled(
        selected.map(async (offering) => {
          await apiClient.put(
            `/admin/academies/${academy.id}/offerings/${offering.id}/publication`,
            { isPublic: false },
          );
          return offering.id;
        }),
      );
      const completed = results.flatMap((result) =>
        result.status === "fulfilled" ? [result.value] : [],
      );
      setSelectedOfferingIds((current) =>
        current.filter((id) => !completed.includes(id)),
      );
      await loadOffers();
      const failed = results.length - completed.length;
      if (failed)
        feedback.error(
          "Archivo masivo incompleto",
          `${completed.length} grupo(s) archivados y ${failed} rechazados.`,
        );
      else
        feedback.success(
          "Grupos archivados",
          `${completed.length} grupo(s) fueron retirados del catálogo.`,
        );
    } finally {
      setBulkOfferingBusy(false);
    }
  };
  const offeringColumns: BackofficeGridColumn<CourseOffering>[] = [
    {
      id: "offering",
      title: "Grupo ofertado",
      render: (item) => (
        <span>
          <strong>{item.name}</strong>
          <small>{item.description || "Sin descripción"}</small>
        </span>
      ),
      sortValue: (item) => item.name,
    },
    {
      id: "schedule",
      title: "Vigencia y horario",
      render: (item) => (
        <span>
          {new Intl.DateTimeFormat("es-PE", {
            dateStyle: "short",
            timeStyle: "short",
          }).format(new Date(item.startsAtUtc))}
          <small>
            {(item.classroomMode ?? "Scheduled") === "Free" ? (
              <>Inicio libre{item.schedule ? ` · ${item.schedule}` : ""}</>
            ) : (
              <>
                hasta{" "}
                {new Intl.DateTimeFormat("es-PE", {
                  dateStyle: "short",
                  timeStyle: "short",
                }).format(new Date(item.endsAtUtc))}
                {item.schedule ? ` · ${item.schedule}` : ""}
              </>
            )}
          </small>
        </span>
      ),
      sortValue: (item) => item.startsAtUtc,
    },
    {
      id: "payment",
      title: "Pago, sesiones y cupo",
      render: (item) => (
        <span>
          S/ {item.amount.toFixed(2)} ·{" "}
          {item.paymentMode === "Subscription"
            ? `Recurrente cada ${item.paymentFrequency} ${item.paymentFrequencyUnit === "Days" ? "días" : "meses"}`
            : "Único"}
          <small>
            {item.sessionCount} sesiones · {item.capacity} cupos
          </small>
        </span>
      ),
    },
    {
      id: "session",
      title: "Sesión",
      render: (item) => (
        <span>
          {item.sessionState === "InSession" ? "En sesión" : "Inactivo"}
          <small>
            {item.status}
            {item.isPublic ? " · Pública" : ""}
          </small>
        </span>
      ),
      sortValue: (item) => item.status,
    },
  ];
  const selectedModule = content.find((item) => item.id === moduleId);
  const selectedOffering = offerings.find(
    (item) => item.id === selectedOfferingId,
  );
  const selectedOfferingTeacher = offeringTeachers.find(
    (item) => item.id === selectedOffering?.teacherUserId,
  );
  const showOfferingList =
    !selectedOffering && !editingOffering && !isCreatingOffering;
  const selectedCategory = selectedModule?.categories.find(
    (item) => item.id === categoryId,
  );
  const classroomUrl = (offeringId: string) =>
    `/admin/aula-virtual/configurar?academyId=${encodeURIComponent(academy.id)}&courseId=${encodeURIComponent(course.id)}&offeringId=${encodeURIComponent(offeringId)}&returnTo=${encodeURIComponent(`/admin/academias/${academy.id}/cursos`)}`;
  return (
    <section
      className="admin-panel record-detail-children"
      role="tabpanel"
      aria-label="Detalle de curso"
    >
      <div className="record-editor-heading">
        <div>
          <span>Curso de {academy.name}</span>
          <h2>{course.name}</h2>
          <p>
            {course.code} · {course.isActive ? "Publicado" : "Retirado"}
          </p>
        </div>
        <div className="record-toolbar-actions">
          <button
            type="button"
            className="button button-small button-ghost"
            onClick={onBack}
          >
            Volver a cursos
          </button>
          {canEdit && (
            <button
              type="button"
              className="button button-small button-outline"
              onClick={onEdit}
            >
              Editar curso
            </button>
          )}
        </div>
      </div>
      <nav
        className="module-tabs"
        role="tablist"
        aria-label="Secciones del curso"
      >
        {(
          [
            ["informacion", "Información"],
            ["ofertas", "Grupos y ofertas"],
            ["contenido", "Contenido"],
          ] as const
        ).map((item) => (
          <button
            key={item[0]}
            type="button"
            role="tab"
            aria-selected={tab === item[0]}
            className={tab === item[0] ? "active" : ""}
            onClick={() => setTab(item[0])}
          >
            {item[1]}
          </button>
        ))}
      </nav>
      {tab === "informacion" && (
        <>
          <dl className="record-detail-grid">
            <div>
              <dt>Código</dt>
              <dd>{course.code}</dd>
            </div>
            <div>
              <dt>Estado</dt>
              <dd>{course.isActive ? "Publicado" : "Retirado"}</dd>
            </div>
            <div className="record-detail-wide">
              <dt>Descripción</dt>
              <dd>{course.description || "Sin descripción"}</dd>
            </div>
          </dl>
          {canEdit && (
            <div className="record-editor-actions">
              <button
                type="button"
                className="button button-ghost"
                onClick={onTogglePublication}
              >
                {course.isActive ? "Retirar curso" : "Publicar curso"}
              </button>
            </div>
          )}
        </>
      )}
      {tab === "ofertas" && (
        <div role="tabpanel" aria-label="Grupos y ofertas">
          {showOfferingList && (
            <div className="academy-group-heading">
              <div>
                <span>Grupos del curso</span>
                <h3>Elige un grupo ofertado</h3>
                <p>
                  Cada grupo conserva su propio docente, horario, cupo, precio y
                  aula. Selecciona uno para revisar su detalle.
                </p>
              </div>
              <div className="record-toolbar-actions">
                <BackofficeBulkArchiveButton
                  selectedCount={selectedOfferingIds.length}
                  eligibleCount={
                    offerings.filter(
                      (item) =>
                        selectedOfferingIds.includes(item.id) && item.isPublic,
                    ).length
                  }
                  busy={bulkOfferingBusy}
                  onArchive={
                    canEdit ? () => void archiveSelectedOfferings() : undefined
                  }
                />
                <button
                  type="button"
                  className="button button-small button-ghost"
                  onClick={() => setTab("informacion")}
                >
                  Ver información del curso
                </button>
                {canEdit && (
                  <button
                    type="button"
                    className="button button-small button-green"
                    onClick={() => {
                      setSelectedOfferingId(null);
                      setEditingOffering(null);
                      setIsCreatingOffering(true);
                      setOfferForm(initialOfferForm());
                    }}
                  >
                    Nuevo grupo
                  </button>
                )}
              </div>
            </div>
          )}
          {selectedOffering && !editingOffering && !isCreatingOffering && (
            <section
              className="academy-group-detail"
              aria-label={`Detalle de ${selectedOffering.name}`}
            >
              <div className="academy-group-detail-heading">
                <div>
                  <span>Grupo seleccionado</span>
                  <h3>{selectedOffering.name}</h3>
                  <p>{selectedOffering.description || "Sin descripción"}</p>
                </div>
                <div className="record-toolbar-actions">
                  <a
                    className="button button-small button-ghost"
                    href={classroomUrl(selectedOffering.id)}
                  >
                    Configurar aula
                  </a>
                  {canEdit && (
                    <>
                      <button
                        type="button"
                        className="button button-small button-outline"
                        onClick={() => editOffering(selectedOffering)}
                      >
                        Editar grupo
                      </button>
                      <button
                        type="button"
                        className="button button-small button-ghost"
                        onClick={() =>
                          void changeOffering(selectedOffering, "publication", {
                            isPublic: !selectedOffering.isPublic,
                          })
                        }
                      >
                        {selectedOffering.isPublic
                          ? "Retirar del catálogo"
                          : "Publicar en catálogo"}
                      </button>
                      <button
                        type="button"
                        className="button button-small button-ghost"
                        onClick={() =>
                          void changeOffering(selectedOffering, "status", {
                            status:
                              selectedOffering.status === "Open"
                                ? "Closed"
                                : "Open",
                          })
                        }
                      >
                        {selectedOffering.status === "Open"
                          ? "Cerrar oferta"
                          : "Reabrir oferta"}
                      </button>
                    </>
                  )}
                  <button
                    type="button"
                    className="button button-small button-ghost"
                    onClick={() => setSelectedOfferingId(null)}
                  >
                    Volver a grupos
                  </button>
                </div>
              </div>
              <dl className="record-detail-grid">
                <div>
                  <dt>Identificador del grupo</dt>
                  <dd>
                    <code>{selectedOffering.id}</code>
                  </dd>
                </div>
                <div>
                  <dt>Nombre</dt>
                  <dd>{selectedOffering.name}</dd>
                </div>
                <div>
                  <dt>Academia</dt>
                  <dd>
                    {academy.name}
                    <small>
                      <code>{selectedOffering.academyId}</code>
                    </small>
                  </dd>
                </div>
                <div>
                  <dt>Curso</dt>
                  <dd>
                    {course.code} · {course.name}
                    <small>
                      <code>{selectedOffering.courseId}</code>
                    </small>
                  </dd>
                </div>
                <div>
                  <dt>Docente</dt>
                  <dd>
                    {selectedOfferingTeacher
                      ? `${selectedOfferingTeacher.displayName} · ${selectedOfferingTeacher.email}`
                      : "Docente no disponible"}
                  </dd>
                </div>
                <div>
                  <dt>Identificador del docente</dt>
                  <dd>
                    <code>{selectedOffering.teacherUserId}</code>
                  </dd>
                </div>
                <div className="record-detail-wide">
                  <dt>Descripción</dt>
                  <dd>{selectedOffering.description || "Sin descripción"}</dd>
                </div>
                <div>
                  <dt>Inicio</dt>
                  <dd>
                    {new Intl.DateTimeFormat("es-PE", {
                      dateStyle: "medium",
                      timeStyle: "short",
                    }).format(new Date(selectedOffering.startsAtUtc))}
                  </dd>
                </div>
                {(selectedOffering.classroomMode ?? "Scheduled") === "Scheduled" && (
                  <div>
                    <dt>Fin</dt>
                    <dd>
                      {new Intl.DateTimeFormat("es-PE", {
                        dateStyle: "medium",
                        timeStyle: "short",
                      }).format(new Date(selectedOffering.endsAtUtc))}
                    </dd>
                  </div>
                )}
                <div>
                  <dt>Horario</dt>
                  <dd>{selectedOffering.schedule || "No especificado"}</dd>
                </div>
                <div>
                  <dt>Monto</dt>
                  <dd>S/ {selectedOffering.amount.toFixed(2)}</dd>
                </div>
                <div>
                  <dt>Modalidad de pago</dt>
                  <dd>
                    {selectedOffering.paymentMode === "Subscription"
                      ? "Recurrente"
                      : "Único"}
                  </dd>
                </div>
                <div>
                  <dt>Frecuencia de pago</dt>
                  <dd>{selectedOffering.paymentFrequency ?? "No aplica"}</dd>
                </div>
                <div>
                  <dt>Unidad de frecuencia</dt>
                  <dd>
                    {selectedOffering.paymentFrequencyUnit === "Days"
                      ? "Días"
                      : selectedOffering.paymentFrequencyUnit === "Months"
                        ? "Meses"
                        : "No aplica"}
                  </dd>
                </div>
                <div>
                  <dt>Sesiones</dt>
                  <dd>{selectedOffering.sessionCount}</dd>
                </div>
                <div>
                  <dt>Modalidad del aula</dt>
                  <dd>
                    {(selectedOffering.classroomMode ?? "Scheduled") === "Free"
                      ? "Inicio libre del docente"
                      : "Sesiones programadas"}
                  </dd>
                </div>
                <div>
                  <dt>Cupo</dt>
                  <dd>
                    {selectedOffering.capacity === 0
                      ? "Sin límite"
                      : selectedOffering.capacity}
                  </dd>
                </div>
                <div>
                  <dt>Estado de la oferta</dt>
                  <dd>
                    {selectedOffering.status === "Open"
                      ? "Abierta"
                      : selectedOffering.status === "Closed"
                        ? "Cerrada"
                        : selectedOffering.status}
                  </dd>
                </div>
                <div>
                  <dt>Catálogo</dt>
                  <dd>{selectedOffering.isPublic ? "Pública" : "Privada"}</dd>
                </div>
                <div>
                  <dt>Aula</dt>
                  <dd>
                    {selectedOffering.sessionState === "InSession"
                      ? "En sesión"
                      : "Inactiva"}
                  </dd>
                </div>
                <div>
                  <dt>Enlace configurado</dt>
                  <dd>
                    {selectedOffering.meetingLink ? (
                      <a
                        href={selectedOffering.meetingLink}
                        target="_blank"
                        rel="noopener noreferrer"
                      >
                        Abrir enlace externo
                      </a>
                    ) : (
                      "No configurado"
                    )}
                  </dd>
                </div>
              </dl>
            </section>
          )}
          {canEdit && (isCreatingOffering || editingOffering) && (
            <form
              className="inline-form academy-offering-form"
              onSubmit={saveOffer}
            >
              <h3 className="academy-wide">
                {editingOffering
                  ? `Editar grupo: ${editingOffering.name}`
                  : "Nuevo grupo ofertado"}
              </h3>
              <fieldset className="academy-offering-section academy-wide">
                <legend>Datos del grupo</legend>
                <label className="academy-offering-half">
                  Nombre *
                  <input
                    required
                    value={offerForm.name}
                    onChange={(e) =>
                      setOfferForm((x) => ({ ...x, name: e.target.value }))
                    }
                  />
                </label>
                <label className="academy-offering-half">
                  Horario
                  <input
                    maxLength={500}
                    placeholder="Opcional"
                    value={offerForm.schedule}
                    onChange={(e) =>
                      setOfferForm((x) => ({ ...x, schedule: e.target.value }))
                    }
                  />
                </label>
                <label className="academy-wide">
                  Descripción
                  <textarea
                    value={offerForm.description}
                    onChange={(e) =>
                      setOfferForm((x) => ({
                        ...x,
                        description: e.target.value,
                      }))
                    }
                  />
                </label>
              </fieldset>
              <fieldset className="academy-offering-section academy-wide">
                <legend>Modalidad del aula virtual</legend>
                <div className="classroom-mode-picker academy-wide" role="radiogroup" aria-label="Modalidad del aula virtual">
                  <label className={offerForm.classroomMode === "Free" ? "is-selected" : undefined}>
                    <input
                      type="radio"
                      name="offering-classroom-mode"
                      value="Free"
                      checked={offerForm.classroomMode === "Free"}
                      onChange={() => setOfferForm((current) => ({ ...current, classroomMode: "Free" }))}
                    />
                    <strong>Inicio libre del docente</strong>
                    <span>El docente abre el aula desde la fecha habilitada. El alumno no puede ingresar ni ver el contenido hasta que el docente la inicie.</span>
                  </label>
                  <label className={offerForm.classroomMode === "Scheduled" ? "is-selected" : undefined}>
                    <input
                      type="radio"
                      name="offering-classroom-mode"
                      value="Scheduled"
                      checked={offerForm.classroomMode === "Scheduled"}
                      onChange={() => setOfferForm((current) => ({ ...current, classroomMode: "Scheduled" }))}
                    />
                    <strong>Sesiones programadas</strong>
                    <span>Las clases se crean con fechas y horas específicas desde la configuración del aula.</span>
                  </label>
                </div>
              </fieldset>
              <fieldset className="academy-offering-section academy-wide">
                <legend>Condiciones y acceso</legend>
                <label className="academy-offering-half">
                  Vigencia del grupo desde *
                  <input
                    required
                    type="datetime-local"
                    value={offerForm.startsAtUtc}
                    onChange={(e) =>
                      setOfferForm((x) => ({ ...x, startsAtUtc: e.target.value }))
                    }
                  />
                </label>
                {offerForm.classroomMode === "Scheduled" && (
                  <label className="academy-offering-half">
                    Vigencia del grupo hasta *
                    <input
                      required
                      type="datetime-local"
                      value={offerForm.endsAtUtc}
                      onChange={(e) =>
                        setOfferForm((x) => ({ ...x, endsAtUtc: e.target.value }))
                      }
                    />
                  </label>
                )}
                <label>
                  Monto *
                  <input
                    required
                    min="0"
                    step="0.01"
                    type="number"
                    value={offerForm.amount}
                    onChange={(e) =>
                      setOfferForm((x) => ({ ...x, amount: e.target.value }))
                    }
                  />
                </label>
                <label>
                  Tipo de pago *
                  <select
                    value={offerForm.paymentMode}
                    onChange={(e) =>
                      setOfferForm((x) => ({
                        ...x,
                        paymentMode: e.target.value,
                      }))
                    }
                  >
                    <option value="OneTime">Único</option>
                    <option value="Subscription">Recurrente</option>
                  </select>
                </label>
                <label>
                  Cantidad de sesiones *
                  <input
                    required
                    min="1"
                    type="number"
                    value={offerForm.sessionCount}
                    onChange={(e) =>
                      setOfferForm((x) => ({
                        ...x,
                        sessionCount: e.target.value,
                      }))
                    }
                  />
                </label>
                <label>
                  Cupo
                  <input
                    required
                    min="0"
                    type="number"
                    value={offerForm.capacity}
                    onChange={(e) =>
                      setOfferForm((x) => ({ ...x, capacity: e.target.value }))
                    }
                  />
                </label>
                {offerForm.paymentMode === "Subscription" && (
                  <>
                    <label className="academy-offering-half">
                      Frecuencia de pago *
                      <input
                        required
                        min="1"
                        type="number"
                        value={offerForm.paymentFrequency}
                        onChange={(e) =>
                          setOfferForm((x) => ({
                            ...x,
                            paymentFrequency: e.target.value,
                          }))
                        }
                      />
                    </label>
                    <label className="academy-offering-half">
                      Tipo de frecuencia *
                      <select
                        value={offerForm.paymentFrequencyUnit}
                        onChange={(e) =>
                          setOfferForm((x) => ({
                            ...x,
                            paymentFrequencyUnit: e.target.value,
                          }))
                        }
                      >
                        <option value="Days">Días</option>
                        <option value="Months">Meses</option>
                      </select>
                    </label>
                  </>
                )}
                <label className="academy-offering-link">
                  Enlace
                  <input
                    type="url"
                    placeholder="https://…"
                    value={offerForm.meetingLink}
                    onChange={(e) =>
                      setOfferForm((x) => ({
                        ...x,
                        meetingLink: e.target.value,
                      }))
                    }
                  />
                </label>
                <label>
                  Estado de sesión
                  <select
                    disabled
                    value={editingOffering?.sessionState ?? "Inactive"}
                  >
                    <option value="Inactive">Inactivo</option>
                    <option value="InSession">En sesión</option>
                  </select>
                </label>
              </fieldset>
              <OfferingTeacherPicker
                teachers={offeringTeachers}
                value={offerForm.teacherUserId}
                onChange={(teacherUserId) =>
                  setOfferForm((current) => ({
                    ...current,
                    teacherUserId,
                  }))
                }
              />
              <div className="record-editor-actions academy-wide">
                <button
                  type="button"
                  className="button button-ghost"
                  onClick={() => {
                    setEditingOffering(null);
                    setIsCreatingOffering(false);
                    setOfferForm(initialOfferForm());
                  }}
                >
                  {editingOffering ? "Volver al detalle" : "Volver a grupos"}
                </button>
                <button className="button button-green">
                  {editingOffering
                    ? "Guardar grupo ofertado"
                    : "Crear grupo ofertado"}
                </button>
              </div>
            </form>
          )}
          {showOfferingList && (
            <BackofficeDataGrid
              rows={offerings}
              columns={offeringColumns}
              rowKey={(item) => item.id}
              rowLabel={(item) => item.name}
              label="grupos ofertados"
              emptyMessage="Aún no hay grupos ofertados para este curso."
              initialSort={{ columnId: "schedule" }}
              onRowActivate={(item) => {
                setEditingOffering(null);
                setIsCreatingOffering(false);
                setSelectedOfferingId(item.id);
              }}
              selectedKeys={selectedOfferingIds}
              onSelectedKeysChange={setSelectedOfferingIds}
              isRowSelectable={(item) => canEdit && item.isPublic}
            />
          )}
          {showOfferingList && offerings.length === 0 && (
            <p className="table-empty">
              Aún no hay grupos ofertados para este curso.
            </p>
          )}
        </div>
      )}
      {tab === "contenido" && (
        <div role="tabpanel" aria-label="Contenido">
          <p className="record-context-note">
            Jerarquía: Módulo → Categoría → Actividad → Hoja.
          </p>
          <div className="catalog-list">
            {content.map((module) => (
              <article key={module.id}>
                <strong>
                  Módulo {module.sortOrder}: {module.name}
                </strong>
                {module.categories.map((category) => (
                  <div key={category.id}>
                    <small>Categoría: {category.name}</small>
                    {category.activities.map((activity) => (
                      <div key={activity.id}>
                        <small>
                          Actividad: {activity.name} · {activity.activityType}
                        </small>
                        {activity.sheets.map((sheet) => (
                          <small key={sheet.id}>Hoja: {sheet.name}</small>
                        ))}
                      </div>
                    ))}
                  </div>
                ))}
              </article>
            ))}
          </div>
          {canEdit && (
            <>
              <form
                className="inline-form"
                onSubmit={(e) => {
                  e.preventDefault();
                  void post(
                    `/admin/academies/${academy.id}/courses/${course.id}/modules`,
                    {
                      name: nameForm.name,
                      sortOrder: Number(nameForm.sortOrder),
                    },
                    "Módulo creado",
                  );
                }}
              >
                <label>
                  Módulo
                  <input
                    required
                    value={nameForm.name}
                    onChange={(e) =>
                      setNameForm((x) => ({ ...x, name: e.target.value }))
                    }
                  />
                </label>
                <label>
                  Orden
                  <input
                    required
                    min="1"
                    type="number"
                    value={nameForm.sortOrder}
                    onChange={(e) =>
                      setNameForm((x) => ({ ...x, sortOrder: e.target.value }))
                    }
                  />
                </label>
                <button className="button button-green">Crear módulo</button>
              </form>
              <label>
                Módulo padre
                <select
                  value={moduleId}
                  onChange={(e) => {
                    setModuleId(e.target.value);
                    setCategoryId("");
                    setActivityId("");
                  }}
                >
                  <option value="">Selecciona un módulo</option>
                  {content.map((item) => (
                    <option key={item.id} value={item.id}>
                      {item.name}
                    </option>
                  ))}
                </select>
              </label>
              {selectedModule && (
                <form
                  className="inline-form"
                  onSubmit={(e) => {
                    e.preventDefault();
                    void post(
                      `/admin/academies/${academy.id}/courses/${course.id}/modules/${moduleId}/categories`,
                      {
                        name: nameForm.name,
                        description: nameForm.description,
                        sortOrder: Number(nameForm.sortOrder),
                      },
                      "Categoría creada",
                    );
                  }}
                >
                  <label>
                    Categoría
                    <input
                      required
                      value={nameForm.name}
                      onChange={(e) =>
                        setNameForm((x) => ({ ...x, name: e.target.value }))
                      }
                    />
                  </label>
                  <button className="button button-green">
                    Crear categoría
                  </button>
                </form>
              )}
              <label>
                Categoría padre
                <select
                  value={categoryId}
                  onChange={(e) => {
                    setCategoryId(e.target.value);
                    setActivityId("");
                  }}
                >
                  <option value="">Selecciona una categoría</option>
                  {selectedModule?.categories.map((item) => (
                    <option key={item.id} value={item.id}>
                      {item.name}
                    </option>
                  ))}
                </select>
              </label>
              {selectedCategory && (
                <form
                  className="inline-form"
                  onSubmit={(e) => {
                    e.preventDefault();
                    void post(
                      `/admin/academies/${academy.id}/courses/${course.id}/modules/${moduleId}/categories/${categoryId}/activities`,
                      {
                        name: nameForm.name,
                        description: nameForm.description,
                        activityType: nameForm.activityType,
                        estimatedMinutes: Number(nameForm.estimatedMinutes),
                        maximumQuestions: null,
                        sortOrder: selectedCategory.activities.length + 1,
                        boardPgn: nameForm.activityType === "board" ? nameForm.boardPgn : null,
                      },
                      "Actividad creada",
                    );
                  }}
                >
                  <label>
                    Actividad
                    <input
                      required
                      value={nameForm.name}
                      onChange={(e) =>
                        setNameForm((x) => ({ ...x, name: e.target.value }))
                      }
                    />
                  </label>
                  <label>
                    Tipo
                    <select
                      value={nameForm.activityType}
                      onChange={(e) =>
                        setNameForm((x) => ({
                          ...x,
                          activityType: e.target.value,
                        }))
                      }
                    >
                      {COURSE_ACTIVITY_TYPES.map((item) => (
                        <option key={item.code} value={item.code}>
                          {item.name}
                        </option>
                      ))}
                    </select>
                  </label>
                  {nameForm.activityType === "board" && <label className="course-activity-pgn-field">
                    Archivo PGN
                    <input
                      accept=".pgn"
                      aria-label="Archivo PGN"
                      required={!nameForm.boardPgn}
                      type="file"
                      onChange={(event) => {
                        const file = event.currentTarget.files?.[0];
                        if (!file) return;
                        void file.text().then((value) => {
                          const pgn = value.trim();
                          if (!/\.pgn$/i.test(file.name) || (!/\b1\.(?:\.\.)?\s*\S+/.test(pgn) && !/^\s*\[FEN\s+"[^"]+"\]/im.test(pgn))) {
                            setNameForm((current) => ({ ...current, boardPgn: "", boardPgnFileName: "Archivo PGN inválido" }));
                            feedback.info("Archivo PGN", "Selecciona un archivo .pgn con una partida válida.");
                            return;
                          }
                          setNameForm((current) => ({ ...current, boardPgn: pgn, boardPgnFileName: file.name }));
                        });
                      }}
                    />
                    <small>{nameForm.boardPgnFileName || "Selecciona el PGN que se cargará en el tablero."}</small>
                  </label>}
                  <button className="button button-green">
                    Crear actividad
                  </button>
                </form>
              )}
              <label>
                Actividad padre
                <select
                  value={activityId}
                  onChange={(e) => setActivityId(e.target.value)}
                >
                  <option value="">Selecciona una actividad</option>
                  {selectedCategory?.activities.map((item) => (
                    <option key={item.id} value={item.id}>
                      {item.name}
                    </option>
                  ))}
                </select>
              </label>
              {activityId && (
                <form
                  className="inline-form"
                  onSubmit={(e) => {
                    e.preventDefault();
                    void post(
                      `/admin/academies/${academy.id}/courses/${course.id}/modules/${moduleId}/categories/${categoryId}/activities/${activityId}/sheets`,
                      {
                        name: nameForm.name,
                        description: nameForm.description,
                        text1: nameForm.text1,
                        score: Number(nameForm.score),
                        sortOrder: Number(nameForm.sortOrder),
                      },
                      "Hoja creada",
                    );
                  }}
                >
                  <label>
                    Hoja
                    <input
                      required
                      value={nameForm.name}
                      onChange={(e) =>
                        setNameForm((x) => ({ ...x, name: e.target.value }))
                      }
                    />
                  </label>
                  <label>
                    Puntaje
                    <input
                      min="0"
                      type="number"
                      value={nameForm.score}
                      onChange={(e) =>
                        setNameForm((x) => ({ ...x, score: e.target.value }))
                      }
                    />
                  </label>
                  <button className="button button-green">Crear hoja</button>
                </form>
              )}
            </>
          )}
        </div>
      )}
    </section>
  );
}
