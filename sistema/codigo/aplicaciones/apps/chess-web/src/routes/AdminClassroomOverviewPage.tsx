import { useEffect, useMemo, useState } from "react";
import { Link } from "react-router-dom";
import { BackofficeBulkArchiveButton } from "../components/BackofficeBulkArchiveButton";
import {
  BackofficeDataGrid,
  type BackofficeGridColumn,
} from "../components/BackofficeDataGrid";
import { formatClassroomDateTime } from "../features/classroom/sessionSchedule";
import { apiClient } from "../infrastructure/http/apiClient";

type ClassroomOverview = {
  sessionId: string;
  academyId: string;
  academyName: string;
  ownerUserId: string;
  ownerDisplayName: string;
  ownerUserName: string;
  courseId: string;
  courseCode: string;
  courseName: string;
  offeringId: string;
  offeringName: string;
  teacherUserId: string;
  teacherDisplayName: string;
  startsAtUtc: string;
  endsAtUtc: string;
  status: string;
  transmissionActive: boolean;
  enrolledStudents: number;
  attendedStudents: number;
  meetingUrl: string;
};

type Enrollment = {
  id: string;
  studentUserId: string;
  studentName: string;
  studentEmail: string;
  status: string;
  amount: number;
  availableSessions: number;
  createdAtUtc: string;
};

const normalizeSearch = (value: string) =>
  value
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .toLocaleLowerCase()
    .trim();

const statusLabel = (status: string, transmissionActive: boolean) => {
  if (status === "Open") return transmissionActive ? "En vivo" : "Abierta";
  if (status === "Scheduled") return "Programada";
  if (status === "Closed") return "Finalizada";
  if (status === "Cancelled") return "Cancelada";
  return status;
};

const enrollmentStatusLabel = (status: string) => {
  if (status === "Active") return "Activa";
  if (status === "Pending") return "Pendiente";
  if (status === "Suspended") return "Suspendida";
  if (status === "Completed") return "Finalizada";
  if (status === "Cancelled") return "Cancelada";
  return status;
};

export function AdminClassroomOverviewPage() {
  const [classrooms, setClassrooms] = useState<ClassroomOverview[]>([]);
  const [filters, setFilters] = useState({
    academy: "",
    course: "",
    offering: "",
    owner: "",
  });
  const [selected, setSelected] = useState<ClassroomOverview | null>(null);
  const [enrollments, setEnrollments] = useState<Enrollment[]>([]);
  const [loading, setLoading] = useState(true);
  const [detailLoading, setDetailLoading] = useState(false);
  const [error, setError] = useState("");
  const [detailError, setDetailError] = useState("");

  useEffect(() => {
    let active = true;
    void apiClient
      .get<ClassroomOverview[]>("/admin/academies/classroom-overview")
      .then(({ data }) => {
        if (active) setClassrooms(data);
      })
      .catch(() => {
        if (active)
          setError("No se pudo cargar el listado de aulas virtuales.");
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, []);

  const filteredClassrooms = useMemo(
    () =>
      classrooms.filter((item) => {
        const academy = normalizeSearch(filters.academy);
        const course = normalizeSearch(filters.course);
        const offering = normalizeSearch(filters.offering);
        const owner = normalizeSearch(filters.owner);
        return (
          (!academy || normalizeSearch(item.academyName).includes(academy)) &&
          (!course ||
            normalizeSearch(`${item.courseName} ${item.courseCode}`).includes(
              course,
            )) &&
          (!offering ||
            normalizeSearch(item.offeringName).includes(offering)) &&
          (!owner ||
            normalizeSearch(
              `${item.ownerDisplayName} ${item.ownerUserName}`,
            ).includes(owner))
        );
      }),
    [classrooms, filters],
  );
  const changeFilter = (name: keyof typeof filters, value: string) => {
    setFilters((current) => ({ ...current, [name]: value }));
  };

  const openDetail = async (classroom: ClassroomOverview) => {
    setSelected(classroom);
    setEnrollments([]);
    setDetailError("");
    setDetailLoading(true);
    try {
      const { data } = await apiClient.get<Enrollment[]>(
        `/admin/academies/${classroom.academyId}/offerings/${classroom.offeringId}/enrollments`,
      );
      setEnrollments(data);
    } catch {
      setDetailError("No se pudieron cargar las inscripciones de este grupo.");
    } finally {
      setDetailLoading(false);
    }
  };

  const classroomColumns: BackofficeGridColumn<ClassroomOverview>[] = [
    {
      id: "academy",
      title: "Academia y propietario",
      render: (item) => (
        <span className="record-primary">
          <strong>{item.academyName}</strong>
          <small>
            {item.ownerDisplayName} · {item.ownerUserName}
          </small>
        </span>
      ),
      sortValue: (item) => item.academyName,
    },
    {
      id: "course",
      title: "Curso y grupo",
      render: (item) => (
        <span className="record-primary">
          <strong>{item.courseName}</strong>
          <small>
            {item.courseCode} · {item.offeringName}
          </small>
        </span>
      ),
      sortValue: (item) => `${item.courseName} ${item.offeringName}`,
    },
    {
      id: "teacher",
      title: "Docente",
      render: (item) => item.teacherDisplayName,
      sortValue: (item) => item.teacherDisplayName,
    },
    {
      id: "schedule",
      title: "Programación",
      render: (item) => (
        <span className="record-primary">
          <strong>{formatClassroomDateTime(item.startsAtUtc)}</strong>
          <small>Hasta {formatClassroomDateTime(item.endsAtUtc)}</small>
        </span>
      ),
      sortValue: (item) => item.startsAtUtc,
    },
    {
      id: "status",
      title: "Estado",
      render: (item) => (
        <span
          className={`classroom-status-badge is-${item.status.toLocaleLowerCase()}`}
        >
          {statusLabel(item.status, item.transmissionActive)}
        </span>
      ),
      sortValue: (item) => item.status,
    },
    {
      id: "attendance",
      title: "Participación",
      render: (item) => (
        <span className="record-primary">
          <strong>
            {item.attendedStudents}/{item.enrolledStudents}
          </strong>
          <small>asistentes / inscritos</small>
        </span>
      ),
      sortValue: (item) => item.enrolledStudents,
    },
  ];

  const enrollmentColumns: BackofficeGridColumn<Enrollment>[] = [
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
      id: "status",
      title: "Estado",
      render: (item) => enrollmentStatusLabel(item.status),
      sortValue: (item) => item.status,
    },
    {
      id: "sessions",
      title: "Sesiones disponibles",
      render: (item) => item.availableSessions,
      sortValue: (item) => item.availableSessions,
    },
    {
      id: "created",
      title: "Fecha de inscripción",
      render: (item) => formatClassroomDateTime(item.createdAtUtc),
      sortValue: (item) => item.createdAtUtc,
    },
  ];

  return (
    <div className="admin-page classroom-consultation-page">
      <div className="admin-page-heading">
        <span>Operaciones</span>
        <h1>Aula virtual</h1>
        <p>Consulta las clases virtuales disponibles para tu perfil.</p>
      </div>
      <section
        className="admin-panel classroom-overview-panel"
        aria-labelledby="classroom-overview-title"
      >
        <div className="classroom-overview-heading">
          <div>
            <span>Consulta</span>
            <h2 id="classroom-overview-title">Clases virtuales</h2>
            <p>
              El administrador visualiza todas las clases; cada propietario,
              únicamente las de sus academias.
            </p>
          </div>
          <div className="record-toolbar-actions">
            <BackofficeBulkArchiveButton selectedCount={0} />
            <strong>{filteredClassrooms.length} clase(s)</strong>
          </div>
        </div>
        <div
          className="classroom-overview-filters"
          role="search"
          aria-label="Buscar clases virtuales"
        >
          <label>
            Academia
            <input
              aria-label="Academia"
              type="search"
              value={filters.academy}
              placeholder="Nombre de academia"
              onChange={(event) => changeFilter("academy", event.target.value)}
            />
          </label>
          <label>
            Curso
            <input
              aria-label="Curso"
              type="search"
              value={filters.course}
              placeholder="Nombre o código"
              onChange={(event) => changeFilter("course", event.target.value)}
            />
          </label>
          <label>
            Grupo
            <input
              aria-label="Grupo"
              type="search"
              value={filters.offering}
              placeholder="Nombre del grupo"
              onChange={(event) => changeFilter("offering", event.target.value)}
            />
          </label>
          <label>
            Propietario
            <input
              aria-label="Propietario"
              type="search"
              value={filters.owner}
              placeholder="Nombre o usuario"
              onChange={(event) => changeFilter("owner", event.target.value)}
            />
          </label>
        </div>
        {error && (
          <p className="form-error" role="alert">
            {error}
          </p>
        )}
        {loading ? (
          <p role="status">Cargando clases virtuales…</p>
        ) : (
          <>
            <BackofficeDataGrid
              rows={filteredClassrooms}
              columns={classroomColumns}
              rowKey={(item) => item.sessionId}
              rowLabel={(item) => `${item.courseName}, ${item.offeringName}`}
              label="clases virtuales"
              emptyMessage={
                classrooms.length === 0
                  ? "Aún no hay clases virtuales programadas para tu alcance."
                  : "No hay clases que coincidan con los filtros."
              }
              initialSort={{ columnId: "schedule", direction: "descending" }}
              onRowActivate={(item) => void openDetail(item)}
            />
            {classrooms.length === 0 && <div className="table-empty classroom-empty-guidance">
              <p>Los cursos y grupos asignados sin sesiones todavía se encuentran en Mis cursos.</p>
              <Link className="button button-green button-small" to="/admin/mis-cursos">Ir a Mis cursos</Link>
            </div>}
          </>
        )}
      </section>

      {selected && (
        <div
          className="classroom-detail-backdrop"
          role="presentation"
          onMouseDown={(event) => {
            if (event.currentTarget === event.target) setSelected(null);
          }}
        >
          <section
            className="classroom-detail-dialog"
            role="dialog"
            aria-modal="true"
            aria-labelledby="classroom-detail-title"
          >
            <header className="classroom-detail-header">
              <div>
                <span>Detalle del aula virtual</span>
                <h2 id="classroom-detail-title">{selected.courseName}</h2>
                <p>
                  {selected.academyName} · {selected.offeringName}
                </p>
              </div>
              <button
                type="button"
                className="classroom-detail-close"
                aria-label="Cerrar detalle"
                onClick={() => setSelected(null)}
              >
                ×
              </button>
            </header>
            <dl className="classroom-detail-summary">
              <div>
                <dt>Propietario</dt>
                <dd>
                  {selected.ownerDisplayName}
                  <small>{selected.ownerUserName}</small>
                </dd>
              </div>
              <div>
                <dt>Docente</dt>
                <dd>{selected.teacherDisplayName}</dd>
              </div>
              <div>
                <dt>Curso</dt>
                <dd>
                  {selected.courseCode} · {selected.courseName}
                </dd>
              </div>
              <div>
                <dt>Grupo</dt>
                <dd>{selected.offeringName}</dd>
              </div>
              <div>
                <dt>Inicio</dt>
                <dd>{formatClassroomDateTime(selected.startsAtUtc)}</dd>
              </div>
              <div>
                <dt>Fin</dt>
                <dd>{formatClassroomDateTime(selected.endsAtUtc)}</dd>
              </div>
              <div>
                <dt>Estado</dt>
                <dd>
                  {statusLabel(selected.status, selected.transmissionActive)}
                </dd>
              </div>
              <div>
                <dt>Participación</dt>
                <dd>
                  {selected.attendedStudents} asistentes de{" "}
                  {selected.enrolledStudents} inscritos
                </dd>
              </div>
            </dl>
            <div className="classroom-enrollment-heading">
              <div>
                <span>Inscripciones</span>
                <h3>Alumnos del grupo</h3>
              </div>
              <div className="record-toolbar-actions">
                <BackofficeBulkArchiveButton selectedCount={0} />
                <strong>{enrollments.length}</strong>
              </div>
            </div>
            {detailError && (
              <p className="form-error" role="alert">
                {detailError}
              </p>
            )}
            {detailLoading ? (
              <p role="status">Cargando inscripciones…</p>
            ) : (
              <BackofficeDataGrid
                rows={enrollments}
                columns={enrollmentColumns}
                rowKey={(item) => item.id}
                rowLabel={(item) => item.studentName}
                label="inscripciones del aula"
                emptyMessage="Este grupo aún no tiene alumnos inscritos."
                initialSort={{ columnId: "student" }}
              />
            )}
            <footer className="classroom-detail-footer">
              <button
                type="button"
                className="button button-ghost"
                onClick={() => setSelected(null)}
              >
                Cerrar
              </button>
            </footer>
          </section>
        </div>
      )}
    </div>
  );
}
