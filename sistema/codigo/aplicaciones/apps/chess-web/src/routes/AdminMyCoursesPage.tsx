import { useEffect, useMemo, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { apiClient } from "../infrastructure/http/apiClient";
import { useFeedback } from "../components/FeedbackDialog";
import { BackofficeBulkArchiveButton } from "../components/BackofficeBulkArchiveButton";
import { useAppSelector } from "../app/hooks";
import {
  BackofficeDataGrid,
  type BackofficeGridColumn,
} from "../components/BackofficeDataGrid";

type Session = {
  id: string;
  startsAtUtc: string;
  endsAtUtc: string;
  status: string;
  assignments: unknown[];
};
type CourseModule = { categories: { activities: { sheets: unknown[] }[] }[] };
type Enrollment = {
  enrollmentId: string;
  academyName: string;
  courseName: string;
  offeringName: string;
  startsAtUtc: string;
  endsAtUtc: string;
  availableSessions: number;
  sessions: Session[];
  content: CourseModule[];
};
type TeachingGroup = {
  offeringId: string;
  academyId: string;
  academyName: string;
  courseId: string;
  courseName: string;
  offeringName: string;
  startsAtUtc: string;
  endsAtUtc: string;
  sessionCount: number;
  sessions: Session[];
};
type CourseRow = {
  id: string;
  academyId?: string;
  courseId?: string;
  offeringId: string;
  academyName: string;
  courseName: string;
  offeringName: string;
  startsAtUtc: string;
  endsAtUtc: string;
  role: "Alumno" | "Docente";
  availableSessions: number;
  sessionCount: number;
  sessions: Session[];
  content: CourseModule[];
};

const formatDate = (value: string) =>
  new Date(value).toLocaleDateString("es-PE", {
    day: "2-digit",
    month: "short",
    year: "numeric",
  });
const sheetCount = (item: CourseRow) =>
  item.content.reduce(
    (total, module) =>
      total +
      module.categories.reduce(
        (categories, category) =>
          categories +
          category.activities.reduce(
            (activities, activity) => activities + activity.sheets.length,
            0,
          ),
        0,
      ),
    0,
  );

export function AdminMyCoursesPage() {
  const feedback = useFeedback();
  const navigate = useNavigate();
  const roles = useAppSelector((state) => state.auth.user?.roles ?? []);
  const canConfigureGroups = roles.includes("Administrator") || roles.includes("AcademyOwner");
  const [items, setItems] = useState<CourseRow[]>([]);
  const [loading, setLoading] = useState(true);
  const [filter, setFilter] = useState("");
  const reload = async () => {
    setLoading(true);
    try {
      const [enrollmentsResult, teachingResult] = await Promise.allSettled([
        apiClient.get<Enrollment[]>("/learning/mine"),
        apiClient.get<TeachingGroup[]>("/teaching/groups"),
      ]);
      const enrollments = enrollmentsResult.status === "fulfilled" ? enrollmentsResult.value.data : [];
      const teachingGroups = teachingResult.status === "fulfilled" ? teachingResult.value.data : [];
      if (enrollmentsResult.status === "rejected" && teachingResult.status === "rejected") throw enrollmentsResult.reason;
      setItems([
        ...teachingGroups.map((item): CourseRow => ({
          id: `teacher-${item.offeringId}`,
          academyId: item.academyId,
          courseId: item.courseId,
          offeringId: item.offeringId,
          academyName: item.academyName,
          courseName: item.courseName,
          offeringName: item.offeringName,
          startsAtUtc: item.startsAtUtc,
          endsAtUtc: item.endsAtUtc,
          role: "Docente",
          availableSessions: item.sessions.length,
          sessionCount: item.sessionCount,
          sessions: item.sessions,
          content: [],
        })),
        ...enrollments.map((item): CourseRow => ({
          id: `student-${item.enrollmentId}`,
          offeringId: item.enrollmentId,
          academyName: item.academyName,
          courseName: item.courseName,
          offeringName: item.offeringName,
          startsAtUtc: item.startsAtUtc,
          endsAtUtc: item.endsAtUtc,
          role: "Alumno",
          availableSessions: item.availableSessions,
          sessionCount: item.sessions.length,
          sessions: item.sessions,
          content: item.content,
        })),
      ]);
    } catch {
      feedback.error(
        "No se pudieron cargar tus cursos",
        "Intenta nuevamente. Se muestran tus matrículas y los grupos que dictas.",
      );
    } finally {
      setLoading(false);
    }
  };
  useEffect(() => {
    void reload();
  }, []);
  const rows = useMemo(
    () =>
      items.filter((item) =>
        `${item.academyName} ${item.courseName} ${item.offeringName}`
          .toLocaleLowerCase()
          .includes(filter.toLocaleLowerCase()),
      ),
    [filter, items],
  );
  const columns: BackofficeGridColumn<CourseRow>[] = [
    {
      id: "role",
      title: "Participación",
      render: (item) => <strong>{item.role}</strong>,
      sortValue: (item) => item.role,
    },
    {
      id: "academy",
      title: "Academia",
      render: (item) => <strong>{item.academyName}</strong>,
      sortValue: (item) => item.academyName,
    },
    {
      id: "course",
      title: "Curso y oferta",
      render: (item) => (
        <span className="record-primary">
          <strong>{item.courseName}</strong>
          <small>{item.offeringName}</small>
        </span>
      ),
      sortValue: (item) => `${item.courseName} ${item.offeringName}`,
    },
    {
      id: "dates",
      title: "Vigencia",
      render: (item) => (
        <span className="record-primary">
          <strong>{formatDate(item.startsAtUtc)}</strong>
          <small>hasta {formatDate(item.endsAtUtc)}</small>
        </span>
      ),
      sortValue: (item) => item.startsAtUtc,
    },
    {
      id: "learning",
      title: "Aprendizaje",
      render: (item) =>
        item.role === "Docente"
          ? "Contenido y actividades del curso"
          : `${sheetCount(item)} ficha${sheetCount(item) === 1 ? "" : "s"} de contenido`,
      sortValue: (item) => item.role === "Docente" ? Number.MAX_SAFE_INTEGER : sheetCount(item),
    },
    {
      id: "classroom",
      title: "Aula",
      render: (item) => (
        <span className="record-primary">
          <strong>
            {item.sessions.length} sesión
            {item.sessions.length === 1 ? "" : "es"}
          </strong>
          <small>
            {item.role === "Docente"
              ? `${item.sessions.length} de ${item.sessionCount} programada${item.sessionCount === 1 ? "" : "s"}`
              : `${item.availableSessions} disponible${item.availableSessions === 1 ? "" : "s"}`}
          </small>
        </span>
      ),
      sortValue: (item) => item.sessions.length,
    },
  ];
  return (
    <div className="admin-page">
      <div className="admin-page-heading">
        <span>Operaciones personales</span>
        <h1>Mis cursos</h1>
        <p>
          Consulta los cursos en los que participas como alumno o docente y
          accede al aula o a su programación según tu función.
        </p>
      </div>
      <section className="admin-panel record-toolbar">
        <div>
          <h2>Cursos asignados e inscritos</h2>
          <p>
            {rows.length} curso{rows.length === 1 ? "" : "s"} disponible
            {rows.length === 1 ? "" : "s"}
          </p>
        </div>
        <div className="record-toolbar-actions">
          <BackofficeBulkArchiveButton selectedCount={0} />
          <label className="record-search">
            Buscar
            <input
              value={filter}
              onChange={(event) => setFilter(event.target.value)}
              placeholder="Academia, curso u oferta"
            />
          </label>
          <button
            type="button"
            className="button button-ghost"
            onClick={() => void reload()}
            disabled={loading}
          >
            {loading ? "Actualizando…" : "Actualizar"}
          </button>
        </div>
      </section>
      <section className="admin-panel record-grid-panel">
        {loading ? (
          <p>Cargando tus cursos…</p>
        ) : (
          <>
            <BackofficeDataGrid
              rows={rows}
              columns={columns}
              rowKey={(item) => item.id}
              rowLabel={(item) => `${item.courseName}, ${item.role}`}
              label="cursos"
              emptyMessage="Aún no tienes cursos asignados o inscritos."
              initialSort={{ columnId: "academy" }}
              onRowActivate={(item) => {
                if (item.role === "Alumno") {
                  navigate(`/academias#academy-enrollment-${item.offeringId}`);
                  return;
                }
                const classroom = item.sessions.find((session) => session.status === "Open")
                  ?? item.sessions.find((session) => session.status === "Scheduled")
                  ?? item.sessions[0];
                if (classroom) {
                  navigate(`/docente/aula/${classroom.id}?returnUrl=${encodeURIComponent("/admin/mis-cursos")}`);
                  return;
                }
                if (canConfigureGroups && item.academyId && item.courseId) {
                  navigate(`/admin/aula-virtual/configurar?academyId=${encodeURIComponent(item.academyId)}&courseId=${encodeURIComponent(item.courseId)}&offeringId=${encodeURIComponent(item.offeringId)}&returnTo=${encodeURIComponent("/admin/mis-cursos")}#configuracion-aula`);
                  return;
                }
                navigate("/docente");
              }}
            />
            {rows.length === 0 && (
              <div className="table-empty">
                <Link className="button button-green" to="/academias">
                  Explorar academias y cursos
                </Link>
              </div>
            )}
          </>
        )}
      </section>
    </div>
  );
}
