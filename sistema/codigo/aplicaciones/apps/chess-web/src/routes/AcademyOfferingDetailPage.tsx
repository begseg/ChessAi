import { useCallback, useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import { faArrowLeft, faCalendarDays, faChalkboardTeacher, faClock, faGraduationCap, faUsers } from "@fortawesome/free-solid-svg-icons";
import { useAppSelector } from "../app/hooks";
import { useFeedback } from "../components/FeedbackDialog";
import { managedAcademyMediaPath } from "../features/media/managedAcademyMedia";
import { useDocumentTitle } from "../features/navigation/useDocumentTitle";
import { apiClient } from "../infrastructure/http/apiClient";
import "./AcademyOfferingDetailPage.css";

type PublicOffering = {
  academyId: string; academyName: string; academyDescription: string; academyLogoPath?: string; academyBannerPath?: string;
  courseId: string; courseCode: string; courseName: string; courseDescription: string;
  offeringId: string; offeringName: string; offeringDescription: string; startsAtUtc: string; endsAtUtc: string;
  amount: number; sessionCount: number; capacity: number; enrolledCount: number; schedule: string;
  teacherName?: string | null; paymentMode?: string; paymentFrequency?: number | null; paymentFrequencyUnit?: string | null;
};
type EnrollmentState = "Loading" | "Available" | "Pending" | "Active" | "Suspended" | "Completed" | "Cancelled" | "Owner" | "Teacher" | "Unknown";

function isNotFound(error: unknown) {
  return typeof error === "object" && error !== null && "response" in error && (error as { response?: { status?: unknown } }).response?.status === 404;
}
function date(value: string) { return new Intl.DateTimeFormat("es-PE", { dateStyle: "long" }).format(new Date(value)); }
function amount(value: number) { return new Intl.NumberFormat("es-PE", { style: "currency", currency: "PEN" }).format(value); }
function paymentTerms(offering: PublicOffering) {
  if (offering.paymentMode !== "Recurring") return "Pago único";
  const frequency = offering.paymentFrequency ?? 1;
  const unit = offering.paymentFrequencyUnit === "Month" ? "mes" : offering.paymentFrequencyUnit === "Week" ? "semana" : "periodo";
  return `Pago recurrente cada ${frequency} ${unit}${frequency === 1 ? "" : "es"}`;
}
function sessionTerms(offering: PublicOffering) {
  const sessions = offering.sessionCount;
  if (offering.paymentMode !== "Recurring") return `Incluye ${sessions} ${sessions === 1 ? "sesión" : "sesiones"}`;
  return `${sessions} ${sessions === 1 ? "sesión" : "sesiones"} por cada pago`;
}

function AcademyOfferingLogo({ path, academyName }: { path?: string; academyName: string }) {
  const [unavailable, setUnavailable] = useState(!path);
  return <div className="academy-offering-logo">{unavailable
    ? <span className="academy-offering-logo-fallback" role="img" aria-label={`Sin imagen para ${academyName}`}><FontAwesomeIcon icon={faGraduationCap} /></span>
    : <img src={path} alt={`Logo de ${academyName}`} onError={() => setUnavailable(true)} />}</div>;
}

export function AcademyOfferingDetailPage() {
  const { offeringId } = useParams<{ offeringId: string }>();
  const auth = useAppSelector((state) => state.auth);
  const feedback = useFeedback();
  const [offering, setOffering] = useState<PublicOffering | null>(null);
  const [missing, setMissing] = useState(false);
  const [failed, setFailed] = useState(false);
  const [enrolling, setEnrolling] = useState(false);
  const [enrollmentState, setEnrollmentState] = useState<EnrollmentState>("Loading");
  useDocumentTitle(offering ? `${offering.offeringName} | ${offering.academyName}` : "Grupo de academia");

  const load = useCallback(() => {
    if (!offeringId) { setMissing(true); return; }
    setOffering(null); setMissing(false); setFailed(false); setEnrollmentState("Loading");
    void apiClient.get<PublicOffering>(`/public/academy-offerings/${offeringId}`).then((response) => setOffering(response.data)).catch((error: unknown) => {
      if (isNotFound(error)) setMissing(true); else setFailed(true);
    });
  }, [offeringId]);
  useEffect(() => { load(); }, [load]);
  useEffect(() => {
    if (!offering) return;
    if (!auth.user) { setEnrollmentState("Available"); return; }
    let active = true;
    setEnrollmentState("Loading");
    void apiClient.get<{ state: EnrollmentState }>(`/learning/academy-offerings/${offering.offeringId}/enrollment-state`)
      .then(response => { if (active) setEnrollmentState(response.data.state); })
      .catch(() => { if (active) setEnrollmentState("Unknown"); });
    return () => { active = false; };
  }, [auth.user, offering]);

  const enroll = async () => {
    if (!offering) return;
    if (!auth.user) return;
    if (!await feedback.confirm("¿Inscribirte en este grupo?", "Tu solicitud se registrará con las condiciones de pago de la academia.", { confirmLabel: "Inscribirme", cancelLabel: "Volver" })) return;
    setEnrolling(true);
    try {
      const response = await apiClient.post<{ status: EnrollmentState }>(`/learning/academy-offerings/${offering.offeringId}/enroll`);
      setEnrollmentState(response.data.status);
      feedback.success(response.data.status === "Active" ? "Ya estás inscrito" : "Solicitud registrada", response.data.status === "Active" ? "Tu matrícula está activa y ya puedes abrir tu curso." : "Tu inscripción quedó registrada. Revisa Mis academias para conocer el estado y continuar cuando sea activada.");
    } catch (error: unknown) {
      const detail = typeof error === "object" && error !== null && "response" in error
        ? (error as { response?: { data?: { detail?: string } } }).response?.data?.detail : undefined;
      feedback.error("No se pudo registrar la inscripción", detail || "No cumples los requisitos del grupo o la disponibilidad cambió. Actualiza la página e inténtalo nuevamente.");
    } finally { setEnrolling(false); }
  };

  if (!offeringId || missing) return <main className="academy-offering-page"><section className="academy-offering-empty"><h1>Grupo no disponible</h1><p>El grupo no existe, no está publicado o su periodo de inscripción finalizó.</p><Link className="button button-ghost" to="/academias">Volver a academias</Link></section></main>;
  if (failed) return <main className="academy-offering-page"><section className="academy-offering-empty" role="status"><h1>No se pudo cargar el grupo</h1><p>Comprueba tu conexión e inténtalo nuevamente.</p><button className="button button-green" type="button" onClick={load}>Reintentar</button></section></main>;
  if (!offering) return <main className="academy-offering-page"><div className="academy-offering-loading">Cargando grupo…</div></main>;

  const logo = managedAcademyMediaPath(offering.academyId, "logo", offering.academyLogoPath);
  const banner = managedAcademyMediaPath(offering.academyId, "banner", offering.academyBannerPath);
  const available = offering.capacity === 0 ? null : Math.max(0, offering.capacity - offering.enrolledCount);
  const canEnroll = available === null || available > 0;
  const enrollmentAction = () => {
    if (!auth.user) return <Link className="button button-green" to={`/login?returnUrl=${encodeURIComponent(`/academias/grupos/${offering.offeringId}`)}`}>Inicia sesión para inscribirte</Link>;
    if (enrollmentState === "Loading") return <button className="button button-ghost" type="button" disabled>Verificando inscripción…</button>;
    if (enrollmentState === "Pending") return <div className="academy-offering-status" role="status"><strong>Tu inscripción está siendo evaluada</strong><Link to="/academias">Ver mis academias</Link></div>;
    if (enrollmentState === "Active") return <div className="academy-offering-status" role="status"><strong>Ya estás inscrito en este grupo</strong><Link className="button button-green" to="/admin/mis-cursos">Ir al curso</Link></div>;
    if (enrollmentState === "Owner") return <div className="academy-offering-status academy-offering-status-blocked" role="status"><strong>No puedes inscribirte como alumno porque eres propietario de esta academia.</strong><Link className="button button-ghost" to={`/admin/academias/${offering.academyId}`}>Administrar academia</Link></div>;
    if (enrollmentState === "Teacher") return <div className="academy-offering-status academy-offering-status-blocked" role="status"><strong>No puedes inscribirte como alumno porque eres docente de este grupo.</strong><Link className="button button-ghost" to="/admin/mis-cursos">Ir a mis cursos</Link></div>;
    if (enrollmentState === "Suspended" || enrollmentState === "Completed" || enrollmentState === "Cancelled") return <div className="academy-offering-status" role="status"><strong>{enrollmentState === "Suspended" ? "Tu matrícula está suspendida." : enrollmentState === "Completed" ? "Esta matrícula ya fue completada." : "Tu inscripción fue cancelada."}</strong><Link to="/academias">Ver mis academias</Link></div>;
    if (!canEnroll) return <button className="button button-ghost" type="button" disabled>Cupo completo</button>;
    return <button className="button button-green" type="button" disabled={enrolling} onClick={() => void enroll()}>{enrolling ? "Registrando…" : "Inscribirme"}</button>;
  };
  return <main className="academy-offering-page">
    <section className="academy-offering-hero">
      {banner && <div className="academy-offering-banner" style={{ backgroundImage: `url("${banner}")` }} />}
      <div className="academy-offering-hero-content">
        <div className="academy-offering-identity"><AcademyOfferingLogo path={logo} academyName={offering.academyName} /><div><span className="academy-offering-eyebrow">{offering.academyName}</span><h1>{offering.offeringName}</h1><div className="academy-offering-schedule"><span>Horario:</span><strong>{offering.schedule || "Por confirmar con la academia"}</strong></div><p>{offering.offeringDescription || offering.courseDescription || "Grupo de aprendizaje de ajedrez."}</p></div></div>
        <div className="academy-offering-hero-actions"><Link className="button button-ghost" to={`/academias/${offering.academyId}`}><FontAwesomeIcon icon={faArrowLeft} /> Volver a {offering.academyName}</Link></div>
      </div>
    </section>
    <section className="academy-offering-dashboard" aria-label="Resumen del grupo"><article><span>Curso</span><strong>{offering.courseName}</strong></article><article><span>Academia</span><strong>{offering.academyName}</strong></article><article><span>Condición de pago</span><strong>{paymentTerms(offering)}</strong></article><article><span>Sesiones</span><strong>{sessionTerms(offering)}</strong></article></section>
    <div className="academy-offering-content">
      <section className="academy-offering-main" aria-label="Información del grupo">
        <header><span>Información</span><h2>{offering.courseName}</h2></header>
        {offering.courseDescription && <p className="academy-offering-course-description">{offering.courseDescription}</p>}
        <dl className="academy-offering-facts">
          <div><dt><FontAwesomeIcon icon={faCalendarDays} /> Fechas</dt><dd>{date(offering.startsAtUtc)} al {date(offering.endsAtUtc)}</dd></div>
          <div><dt><FontAwesomeIcon icon={faClock} /> Horario</dt><dd>{offering.schedule || "Por confirmar con la academia"}</dd></div>
          <div><dt><FontAwesomeIcon icon={faChalkboardTeacher} /> Docente</dt><dd>{offering.teacherName || "Asignado por la academia"}</dd></div>
          <div><dt><FontAwesomeIcon icon={faUsers} /> Vacantes</dt><dd>{available === null ? "Sin límite de vacantes" : `${available} vacante(s) de ${offering.capacity}`}</dd></div>
        </dl>
        <section className="academy-offering-requirements"><h2>Requisitos e inscripción</h2><ul><li>La academia debe mantener este grupo publicado y con vacantes.</li><li>La inscripción se asocia a tu cuenta ChessFace; no puedes inscribirte como docente o propietario del mismo grupo.</li><li>El acceso al aula, sesiones y material se habilita desde Mis academias cuando la matrícula esté activa.</li><li>Las condiciones de pago y revisión se aplican antes de habilitar el aula cuando corresponda.</li></ul></section>
      </section>
      <aside className="academy-offering-enrollment" aria-label="Condiciones de inscripción">
        <span>Inscripción</span><strong>{amount(offering.amount)}</strong><p>{paymentTerms(offering)}</p><dl><div><dt>Sesiones</dt><dd>{offering.sessionCount}</dd></div><div><dt>Academia</dt><dd>{offering.academyName}</dd></div></dl>
        <div className="academy-offering-enrollment-action">{enrollmentAction()}</div>
      </aside>
    </div>
  </main>;
}
