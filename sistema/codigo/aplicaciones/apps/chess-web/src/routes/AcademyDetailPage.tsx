import { useCallback, useEffect, useState } from "react";
import { Link, useLocation, useParams } from "react-router-dom";
import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import { faArrowLeft, faArrowRight, faBookOpen, faCalendarDays, faCirclePlay, faGraduationCap, faTrophy, faUsers } from "@fortawesome/free-solid-svg-icons";
import { useAppSelector } from "../app/hooks";
import { useFeedback } from "../components/FeedbackDialog";
import { apiClient } from "../infrastructure/http/apiClient";
import { managedAcademyMediaPath } from "../features/media/managedAcademyMedia";
import { useDocumentTitle } from "../features/navigation/useDocumentTitle";
import "./AcademyDetailPage.css";

type AcademyCourse = {
  courseId: string;
  code: string;
  name: string;
  description: string;
  groups: string[];
};
type AcademyDetail = {
  academy: { academyId: string; name: string; description: string; logoPath?: string; bannerPath?: string; websiteUrl?: string };
  courses: AcademyCourse[];
  offerings?: Array<{
    offeringId: string;
    courseName: string;
    offeringName: string;
    offeringDescription: string;
    startsAtUtc: string;
    endsAtUtc: string;
    amount: number;
    sessionCount: number;
    capacity: number;
    enrolledCount: number;
    schedule: string;
  }>;
  tournaments?: Array<{ tournamentId: string; code: string; name: string; type: string; gameMode: string; variant: string; initialSeconds: number; incrementSeconds: number; rounds: number; maximumPlayers: number; registeredPlayers: number; status: string; startsAtUtc: string; endsAtUtc: string }>;
};
type MembershipState = "Loading" | "Available" | "Active" | "Owner" | "Teacher" | "Unknown";

function formatDate(value: string) {
  return new Intl.DateTimeFormat("es-PE", { day: "2-digit", month: "short", year: "numeric" }).format(new Date(value));
}

function formatAmount(value: number) {
  return new Intl.NumberFormat("es-PE", { style: "currency", currency: "PEN", minimumFractionDigits: 0 }).format(value);
}

function isNotFound(error: unknown) {
  return typeof error === "object" && error !== null && "response" in error
    && (error as { response?: { status?: unknown } }).response?.status === 404;
}

function safeExternalAcademyLink(value?: string) {
  if (!value) return undefined;
  try {
    const url = new URL(value);
    return url.protocol === "https:" || url.protocol === "http:" ? url.toString() : undefined;
  } catch { return undefined; }
}

function AcademyDetailLogo({ path, academyName }: { path?: string; academyName: string }) {
  const [unavailable, setUnavailable] = useState(!path);
  return <div className="academy-detail-logo">
    {unavailable ? <span className="academy-detail-logo-fallback" role="img" aria-label={`Sin imagen para ${academyName}`}><FontAwesomeIcon icon={faGraduationCap} /></span>
      : <img src={path} alt={`Logo de ${academyName}`} onError={() => setUnavailable(true)} />}
  </div>;
}

export function AcademyDetailPage() {
  const { academyId } = useParams<{ academyId: string }>();
  const location = useLocation();
  const auth = useAppSelector((state) => state.auth);
  const feedback = useFeedback();
  const [detail, setDetail] = useState<AcademyDetail | null>(null);
  const [missing, setMissing] = useState(false);
  const [loadFailed, setLoadFailed] = useState(false);
  const [membershipState, setMembershipState] = useState<MembershipState>("Loading");
  const [changingMembership, setChangingMembership] = useState(false);
  const [selectedCourseId, setSelectedCourseId] = useState<string | null>(null);
  useDocumentTitle(detail?.academy.name ?? "Academia");

  const loadAcademy = useCallback(() => {
    if (!academyId) { setMissing(true); return; }
    setDetail(null);
    setMissing(false);
    setLoadFailed(false);
    void apiClient.get<AcademyDetail>(`/public/academies/${academyId}`)
      .then((response) => setDetail(response.data))
      .catch((error: unknown) => {
        if (isNotFound(error)) setMissing(true);
        else setLoadFailed(true);
      });
  }, [academyId]);
  useEffect(() => {
    loadAcademy();
  }, [loadAcademy]);
  useEffect(() => {
    if (!academyId || !detail) return;
    if (!auth.user) { setMembershipState("Available"); return; }
    let active = true;
    setMembershipState("Loading");
    void apiClient.get<{ state: MembershipState }>(`/learning/academies/${academyId}/membership-state`)
      .then((response) => { if (active) setMembershipState(response.data.state); })
      .catch(() => { if (active) setMembershipState("Unknown"); });
    return () => { active = false; };
  }, [academyId, auth.user, detail]);

  const joinAcademy = async () => {
    if (!academyId || changingMembership) return;
    setChangingMembership(true);
    try {
      await apiClient.post(`/learning/academies/${academyId}/join`);
      setMembershipState("Active");
      feedback.success("Ya perteneces a la academia", "Podrás consultar su detalle en cualquier momento y matricularte en sus grupos cuando estén disponibles.");
    } catch (error: unknown) {
      const detailMessage = typeof error === "object" && error !== null && "response" in error
        ? (error as { response?: { data?: { detail?: string } } }).response?.data?.detail : undefined;
      feedback.error("No se pudo completar la unión", detailMessage || "La academia ya no está disponible. Actualiza la página e inténtalo nuevamente.");
    } finally { setChangingMembership(false); }
  };

  const leaveAcademy = async () => {
    if (!academyId || changingMembership) return;
    if (!await feedback.confirm("¿Salir de esta academia?", "Dejarás de verla en Mis academias. Tus matrículas de cursos se conservan y se gestionan por separado.", { confirmLabel: "Salir", cancelLabel: "Cancelar" })) return;
    setChangingMembership(true);
    try {
      await apiClient.post(`/learning/academies/${academyId}/leave`);
      setMembershipState("Available");
      feedback.success("Saliste de la academia", "Puedes volver a unirte desde este detalle cuando lo desees.");
    } catch {
      feedback.error("No se pudo salir", "Actualiza la página e inténtalo nuevamente.");
    } finally { setChangingMembership(false); }
  };

  const directoryLocation = { pathname: "/academias", search: location.search };
  if (!academyId || missing) return <div className="academy-detail-page"><section className="academy-detail-empty"><h1>Academia no disponible</h1><p>La academia no existe o ya no está activa.</p><Link className="button button-ghost" to={directoryLocation}>Volver a academias</Link></section></div>;
  if (loadFailed) return <div className="academy-detail-page"><section className="academy-detail-empty" role="status"><h1>No se pudo cargar la academia</h1><p>Comprueba tu conexión e inténtalo nuevamente.</p><div><button className="button button-green" type="button" onClick={loadAcademy}>Reintentar</button><Link className="button button-ghost" to={directoryLocation}>Volver a academias</Link></div></section></div>;
  if (!detail) return <div className="academy-detail-page"><div className="academy-detail-loading">Cargando academia…</div></div>;

  const { academy, courses } = detail;
  const offerings = detail.offerings ?? [];
  const tournaments = detail.tournaments ?? [];
  const logo = managedAcademyMediaPath(academy.academyId, "logo", academy.logoPath);
  const banner = managedAcademyMediaPath(academy.academyId, "banner", academy.bannerPath);
  const academyVideoUrl = safeExternalAcademyLink(academy.websiteUrl);
  return <div className="academy-detail-page">
    <div className="academy-detail-shell">
      <section className="academy-detail-hero">
        {banner && <div className="academy-detail-hero-media" style={{ backgroundImage: `url("${banner}")` }} />}
        <div className="academy-detail-hero-content">
          <AcademyDetailLogo path={logo} academyName={academy.name} />
          <div>
            <span className="academy-detail-eyebrow">Academia ChessFace</span>
            <h1>{academy.name}</h1>
            <strong>Lleva tu ajedrez al siguiente nivel</strong>
            {academy.description && <p>{academy.description}</p>}
            {academyVideoUrl && <a className="academy-detail-video-link" href={academyVideoUrl} target="_blank" rel="noopener noreferrer"><FontAwesomeIcon icon={faCirclePlay} /> Ver presentación de la academia</a>}
          </div>
        </div>
        <div className="academy-detail-actions">
          <Link to={directoryLocation} className="button button-ghost button-small"><FontAwesomeIcon icon={faArrowLeft} /> Volver</Link>
          {!auth.user ? <Link className="button button-green button-small" to={`/login?returnUrl=${encodeURIComponent(`/academias/${academy.academyId}`)}`}>Inicia sesión para unirte</Link>
            : membershipState === "Loading" ? <button className="button button-ghost button-small" type="button" disabled>Verificando pertenencia…</button>
            : membershipState === "Active" ? <><span className="academy-detail-membership-status">Ya perteneces a esta academia</span><button className="button button-ghost button-small" type="button" disabled={changingMembership} onClick={() => void leaveAcademy()}>{changingMembership ? "Procesando…" : "Salir de la academia"}</button></>
            : membershipState === "Owner" ? <Link className="button button-green button-small" to={`/admin/academias/${academy.academyId}/informacion`}>Administrar academia</Link>
            : membershipState === "Teacher" ? <span className="academy-detail-membership-status">Formas parte como docente</span>
            : <button className="button button-green button-small" type="button" disabled={changingMembership} onClick={() => void joinAcademy()}>{changingMembership ? "Uniéndote…" : "Unirme a la academia"}</button>}
        </div>
      </section>
      <section className="academy-detail-summary" aria-label="Resumen de academia">
        <article><span>Academia</span><strong>{academy.name}</strong></article>
        <article><span>Programa</span><strong>Cursos y grupos</strong></article>
      </section>
      <section className="academy-detail-program">
        <header><span>Programa de estudio</span><h2>Cursos disponibles</h2><p>Selecciona un curso para consultar sus grupos ofertados, horarios, vacantes y condiciones de inscripción.</p></header>
        {courses.length === 0 ? <div className="academy-detail-no-courses"><FontAwesomeIcon icon={faBookOpen} /><p>Aún no hay cursos activos publicados para esta academia.</p></div>
          : <div className="academy-detail-courses">{courses.map((course) => {
            const courseOfferings = offerings.filter(item => item.courseName === course.name);
            const expanded = selectedCourseId === course.courseId;
            return <article key={course.courseId} className={`academy-detail-course${expanded ? " is-expanded" : ""}`}>
              <button className="academy-detail-course-select" type="button" aria-expanded={expanded} aria-controls={`course-offerings-${course.courseId}`} onClick={() => setSelectedCourseId(expanded ? null : course.courseId)}>
                <span className="academy-detail-course-media"><FontAwesomeIcon icon={faBookOpen} /></span>
                <span className="academy-detail-course-copy"><span>Curso</span><strong>{course.name}</strong>{course.description && <small>{course.description}</small>}</span>
                <span className="academy-detail-course-action">{courseOfferings.length === 0 ? "Sin grupos ofertados" : expanded ? "Ocultar grupos" : `Ver ${courseOfferings.length} ${courseOfferings.length === 1 ? "grupo ofertado" : "grupos ofertados"}`}</span>
              </button>
              {expanded && <div id={`course-offerings-${course.courseId}`} className="academy-detail-course-offerings" aria-label={`Grupos ofertados de ${course.name}`}>
                <div className="academy-detail-course-offerings-heading"><span>Grupos ofertados</span><h3>{course.name}</h3></div>
                {courseOfferings.length === 0 ? <div className="academy-detail-no-offerings"><p>Este curso todavía no tiene grupos públicos abiertos para inscripción.</p></div>
                  : <div className="academy-detail-offering-grid">{courseOfferings.map((offering) => {
                    const available = Math.max(offering.capacity - offering.enrolledCount, 0);
                    return <article id={`offering-${offering.offeringId}`} key={offering.offeringId} className="academy-detail-offering academy-detail-group-card">
                      <div className="academy-detail-group-heading"><span className="academy-detail-offering-course">Grupo ofertado</span><h3>{offering.offeringName}</h3>{offering.offeringDescription && <p>{offering.offeringDescription}</p>}</div>
                      <dl>
                        <div><dt><FontAwesomeIcon icon={faCalendarDays} /> Fechas</dt><dd>{formatDate(offering.startsAtUtc)} — {formatDate(offering.endsAtUtc)}</dd></div>
                        {offering.schedule && <div><dt>Horario</dt><dd>{offering.schedule}</dd></div>}
                        <div><dt><FontAwesomeIcon icon={faUsers} /> Vacantes</dt><dd>{offering.capacity > 0 ? `${available} de ${offering.capacity}` : "Sin límite"}</dd></div>
                        <div><dt><FontAwesomeIcon icon={faGraduationCap} /> Sesiones</dt><dd>{offering.sessionCount}</dd></div>
                      </dl>
                      <footer><div className="academy-detail-group-price"><span>Precio</span><strong>{offering.amount > 0 ? formatAmount(offering.amount) : "Gratis"}</strong></div><div className="academy-detail-offering-actions">{offering.capacity > 0 && available === 0 && <span className="academy-detail-capacity-status">Cupo completo</span>}<Link className="button button-green" to={`/academias/grupos/${offering.offeringId}`}>{offering.capacity > 0 && available === 0 ? "Ver detalle" : "Ver detalle e inscripción"}<FontAwesomeIcon icon={faArrowRight} /></Link></div></footer>
                    </article>;
                  })}</div>}
              </div>}
            </article>;
          })}</div>}
      </section>
      <section className="academy-detail-offerings" aria-labelledby="academy-tournaments-title">
        <header><span>Competencia</span><h2 id="academy-tournaments-title">Torneos de la academia</h2></header>
        {tournaments.length === 0 ? <div className="academy-detail-no-offerings"><p>No hay torneos públicos próximos de esta academia.</p><Link className="button button-ghost button-small" to="/jugar#game-tournaments">Ver calendario general</Link></div>
          : <div className="academy-detail-offering-grid">{tournaments.map((tournament) => <article key={tournament.tournamentId} className="academy-detail-offering"><span className="academy-detail-offering-course"><FontAwesomeIcon icon={faTrophy} /> {tournament.code}</span><h3>{tournament.name}</h3><p>{tournament.type} · {tournament.gameMode} · {tournament.variant}</p><dl><div><dt><FontAwesomeIcon icon={faCalendarDays} /> Inicio</dt><dd>{formatDate(tournament.startsAtUtc)}</dd></div><div><dt><FontAwesomeIcon icon={faUsers} /> Jugadores</dt><dd>{tournament.registeredPlayers}/{tournament.maximumPlayers}</dd></div><div><dt>Ritmo</dt><dd>{Math.floor(tournament.initialSeconds / 60)}+{tournament.incrementSeconds}</dd></div><div><dt>Rondas</dt><dd>{tournament.rounds}</dd></div></dl><footer><strong>{tournament.status === 'Running' ? 'En curso' : 'Inscripción abierta'}</strong><Link className="button button-primary button-small" to={`/torneos/${tournament.tournamentId}`}>Ver torneo</Link></footer></article>)}</div>}
      </section>
    </div>
  </div>;
}
