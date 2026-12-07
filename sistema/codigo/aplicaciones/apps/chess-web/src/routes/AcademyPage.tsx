import { useCallback, useEffect, useMemo, useRef, useState, type FormEvent } from "react";
import { Link, useLocation, useNavigate, useParams, useSearchParams } from "react-router-dom";
import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import {
  faArrowLeft,
  faBars,
  faBookOpen,
  faCalendarDays,
  faComments,
  faDesktop,
  faExpand,
  faGraduationCap,
  faHand,
  faMagnifyingGlass,
  faMicrophone,
  faMicrophoneSlash,
  faRotate,
  faSchool,
  faStar,
  faVideo,
} from "@fortawesome/free-solid-svg-icons";
import { useAppSelector } from "../app/hooks";
import { useFeedback } from "../components/FeedbackDialog";
import { classroomMeetingUrl } from "../features/classroom/classroomMeeting";
import { JitsiMeetingPanel, type JitsiMeetingPanelHandle } from "../features/classroom/JitsiMeetingPanel";
import { browserTimeZone, classroomArrivalStatus, classroomJoinFailureMessage, formatClassroomDateTime, sessionStartReminder } from "../features/classroom/sessionSchedule";
import { ClassroomChessBoard, type ClassroomBoardAnnotations, type ClassroomBoardToolbarCommand } from "../features/chess/ClassroomChessBoard";
import { apiClient } from "../infrastructure/http/apiClient";
import { createAuthenticatedHubConnection, maintainHubSynchronization } from "../infrastructure/realtime/realtimeClient";
import { classroomLoadFailure, type ClassroomLoadFailure } from "../features/classroom/classroomAccessState";
import { classroomPathWithReturn, safeClassroomReturnPath } from "../features/classroom/classroomReturn";
import { acceptRealtimeEvent } from "../features/realtime/realtimeEvent";
import { appendNotification, mergeNotifications, type RealtimeNotification } from "../features/notifications/notificationCollection";
import { mergeClassroomMessages, prepareClassroomMessageCommand, startClassroomMessageReconciliation, type PendingClassroomMessageCommand } from "../features/classroom/classroomMessages";
import { filterClassroomMessages } from "../features/classroom/classroomMessageSearch";
import { managedAcademyMediaPath } from "../features/media/managedAcademyMedia";
import { useDocumentTitle } from "../features/navigation/useDocumentTitle";
import { downloadClassroomBoardExport } from "../features/classroom/classroomBoardExport";
import { classroomAssignmentDeadline } from "../features/classroom/classroomAssignmentDeadline";
import { getCourseActivityType } from "../features/classroom/courseActivityTypes";
import "./ClassroomLegacyParity.css";
import { downloadClassroomChatAttachment, uploadClassroomChatAttachment } from "../features/classroom/classroomChatAttachment";
import { downloadClassroomMessageCsv } from "../features/classroom/classroomMessageExport";
import { ClassroomOperationalEvents } from "../features/classroom/ClassroomOperationalEvents";
import { appendClassroomChatEventToMap, createClassroomChatEvent, type ClassroomChatEventMap } from "../features/classroom/classroomChatEvents";
import { ClassroomExerciseResultsDialog, type ClassroomExerciseResults } from "../features/classroom/ClassroomExerciseResultsDialog";
import { ClassroomActivityRankingDialog, type ClassroomActivityRanking } from "../features/classroom/ClassroomActivityRankingDialog";
import { canAccessBackoffice } from "../features/auth/backofficeAccess";

type Assignment = {
  id: string;
  puzzleCode: string;
  puzzleName: string;
  dueAtUtc: string | null;
  startsAtUtc: string | null;
  durationMinutes: number;
  maximumAttempts: number;
  attemptCount: number;
  isCompleted: boolean;
  teacherFeedback: string;
  correctScore: number;
  incorrectScore: number;
  hint: string;
  initialMove: string;
  initialFen: string;
  currentFen: string;
  sequenceMoves: string;
  sequenceRevision: number;
  instructions: string;
  rubricCriteria: RubricCriterion[];
  latestScore: number | null;
  rubricScores: RubricScore[];
  source: string;
  exercisePgn: string;
  returnBoardFen: string;
  returnBoardPgn: string;
  returnBoardPgnSelectedPath: string;
  returnBoardRevision: number;
};
type ClassroomAssignmentCreated = { classroomSessionId: string; classroomAssignmentId: string; createdAtUtc: string; startsAtUtc?: string | null; dueAtUtc?: string | null; durationMinutes?: number };
type RubricCriterion = {
  id: string;
  name: string;
  description: string;
  maximumScore: number;
  sortOrder: number;
};
type RubricScore = {
  criterionId: string;
  criterionName: string;
  criterionDescription: string;
  maximumScore: number;
  score: number;
  feedback: string;
  updatedAtUtc: string | null;
};
type Session = {
  id: string;
  startsAtUtc: string;
  endsAtUtc: string;
  status: string;
  meetingUrl: string;
  transmissionActive?: boolean;
  transmissionStartedAtUtc?: string | null;
  transmissionEndedAtUtc?: string | null;
  joinedAtUtc: string | null;
  leftAtUtc: string | null;
  arrivalMinutes?: number | null;
  arrivalStatus?: string | null;
  assignments: Assignment[];
};

const classroomSessionForWorkspace = (sessions: Session[]) => {
  const ordered = [...sessions].sort((left, right) => new Date(right.startsAtUtc).getTime() - new Date(left.startsAtUtc).getTime());
  return ordered.find((session) => session.status === "Open")
    ?? ordered.find((session) => session.status === "Scheduled")
    ?? ordered.find((session) => session.status === "Closed")
    ?? ordered[0];
};
type AttendanceResponse = {
  id: string;
  joinedAtUtc: string | null;
  leftAtUtc: string | null;
  arrivalMinutes: number | null;
  arrivalStatus: string;
  isNewRegistration: boolean;
};
type Enrollment = {
  enrollmentId: string;
  offeringId: string;
  academyName: string;
  academyId: string;
  academyLogoPath?: string;
  academyDescription?: string;
  courseName: string;
  offeringName: string;
  availableSessions: number;
  isFreeCourse?: boolean;
  classroomMode?: "Scheduled" | "Free";
  sessions: Session[];
  content: CourseModule[];
};
type Board = { classroomSessionId: string; fen: string; revision: number; lastMoveFrom?: string | null; lastMoveTo?: string | null; pgn?: string | null; pgnInitialFen?: string | null; pgnSelectedPath?: string | null; pgnMainlineMoveCount?: number; pgnVariationCount?: number; teacherUserId?: string; teacherName?: string; whiteControllerUserId?: string; whiteControllerName?: string; blackControllerUserId?: string; blackControllerName?: string };
type ClassroomBoardSynchronization = { synchronizationId: string; synchronizedAtUtc: string; board: Board; annotations: ClassroomBoardAnnotations };
type ClassroomMessage = {
  id: string;
  classroomSessionId: string;
  senderUserId: string;
  senderName: string;
  body: string;
  sentAtUtc: string;
  attachmentKey?: string | null;
  attachmentFileName?: string | null;
  attachmentContentType?: string | null;
};
type AssignmentAttempt = {
  attemptNumber: number;
  isCorrect: boolean;
  score: number;
  remainingAttempts: number;
};
type AssignmentProgress = {
  currentFen: string;
  moves: string;
  revision: number;
};
type Notification = RealtimeNotification;

const apiErrorCode = (error: unknown) => {
  if (!error || typeof error !== "object" || !("response" in error)) return undefined;
  const response = (error as { response?: { data?: { code?: unknown } } }).response;
  return typeof response?.data?.code === "string" ? response.data.code : undefined;
};
type Sheet = {
  id: string;
  name: string;
  description: string;
  text1?: string;
  score: number;
  isCompleted: boolean;
  questionType: "UnaOpcion" | "SeleccionMultiple";
  timeLimitMinutes: number;
  options: SheetOption[];
  attachment?: { fileName: string; contentType: string; fileSize: number } | null;
  homeworkSubmission?: { id: string; status: "Submitted" | "Reviewed"; fileName: string; contentType: string; fileSize: number; submittedAtUtc: string; reviewedAtUtc?: string | null; score?: number | null; feedback?: string | null } | null;
};
type SheetOption = { id: string; name: string; description: string; sortOrder: number };
type SheetResult = { id: string; score: number; isCorrect: boolean; elapsedSeconds: number };
type Activity = {
  id: string;
  name: string;
  description: string;
  activityType: string;
  estimatedMinutes: number;
  evaluationStatus?: "Pending" | "InProgress" | "Finished" | "NotApplicable";
  evaluationStartedAtUtc?: string | null;
  evaluationExpiresAtUtc?: string | null;
  evaluationFinishedAtUtc?: string | null;
  evaluationAnsweredQuestions?: number;
  evaluationTotalQuestions?: number;
  evaluationScore?: number;
  evaluationMaximumScore?: number;
  sheets: Sheet[];
};
type Category = {
  id: string;
  name: string;
  description: string;
  activities: Activity[];
};
type CourseModule = { id: string; name: string; categories: Category[] };
type CourseActivityVisibilityChanged = { classroomSessionId: string; courseId: string; activityId: string; isVisible: boolean; changedAtUtc: string };
type ClassroomSessionStatusChanged = { classroomSessionId: string; status: string; changedAtUtc: string };
type ClassroomTransmissionStatusChanged = { classroomSessionId: string; isActive: boolean; meetingUrl: string; changedAtUtc: string; startedAtUtc?: string | null; endedAtUtc?: string | null };
type ClassroomVideoPresentationState = { classroomSessionId: string; expanded: boolean; changedAtUtc: string };
type ClassroomBoardVisualState = { classroomSessionId: string; flipped: boolean; fullScreen: boolean; changedAtUtc: string };
type ClassroomActivitySelectionState = { classroomSessionId: string; activityId: string; activityType: string; changedAtUtc: string };
type ClassroomBoardPresentationState = { classroomSessionId: string; active: boolean; fen: string; pgn?: string | null; revision: number; lastMoveFrom?: string | null; lastMoveTo?: string | null; changedAtUtc: string };
type ClassroomModerationSnapshot = { classroomSessionId: string; raisedStudentUserIds: string[]; microphoneStudentUserId: string | null; microphoneEnabled: boolean; updatedAtUtc?: string | null };
type ClassroomStarGranted = { classroomSessionId: string; studentUserId: string; grantedAtUtc: string };
type PublicOffering = {
  academyId: string;
  academyName: string;
  academyDescription: string;
  academyLogoPath?: string;
  courseId: string;
  courseCode: string;
  courseName: string;
  courseDescription: string;
  offeringId: string;
  offeringName: string;
  offeringDescription: string;
  startsAtUtc: string;
  endsAtUtc: string;
  amount: number;
  sessionCount: number;
  capacity: number;
  enrolledCount: number;
  schedule: string;
};
type PublicAcademy = {
  academyId: string;
  name: string;
  description: string;
  logoPath?: string;
  bannerPath?: string;
  openOfferingCount?: number;
  availableSeatCount?: number;
};
type PublicAcademyDirectoryPage = { items: PublicAcademy[]; page: number; pageSize: number; totalCount: number; totalPages: number };
type AcademyMembership = { academyId: string; academyName: string; academyDescription: string; academyLogoPath?: string; joinedAtUtc: string; relationship?: "Owner" | "Teacher" | "Member" };
type TeacherClassroomSession = {
  id: string;
  startsAtUtc: string;
  endsAtUtc: string;
  status: string;
  meetingUrl: string;
};
type TeacherCourseGroup = {
  offeringId: string;
  academyId: string;
  academyName: string;
  courseId: string;
  courseCode: string;
  courseName: string;
  offeringName: string;
  offeringDescription: string;
  startsAtUtc: string;
  endsAtUtc: string;
  schedule: string;
  status: string;
  sessionCount: number;
  sessions: TeacherClassroomSession[];
  classroomMode?: "Scheduled" | "Free";
  classroomAvailableFromUtc?: string | null;
};
const LEGACY_ACADEMY_PAGE_SIZE = 6;
type EnrollmentReceipt = {
  id: string;
  status: string;
  availableSessions: number;
};

function AcademyLogo({ path, name, className }: { path?: string; name: string; className?: string }) {
  const [unavailable, setUnavailable] = useState(!path);
  if (unavailable) return <span className={`${className ?? ""} academy-logo-fallback`} role="img" aria-label={`Sin imagen para ${name}`}><FontAwesomeIcon icon={faSchool} /></span>;
  return <img className={className} src={path} alt={`Logo de ${name}`} onError={() => setUnavailable(true)} />;
}

const allCourseActivities = (content: CourseModule[]) => content.flatMap(module => module.categories.flatMap(category => category.activities));

function CourseContentNavigation({ content, selectedActivityId, onSelect }: { content: CourseModule[]; selectedActivityId?: string; onSelect: (activity: Activity) => void }) {
  if (content.length === 0) return <p className="academy-classroom-content-empty">No hay contenido disponible.</p>;
  return <section className="academy-classroom-content-tree" aria-label="Contenido del curso">
    {content.map(module => <details open key={module.id}><summary>{module.name}</summary>
      {module.categories.map(category => <div className="academy-classroom-content-category" key={category.id}><strong>{category.name}</strong>
        {category.activities.map(activity => {
          const definition = getCourseActivityType(activity.activityType);
          return <button className={selectedActivityId === activity.id ? "is-selected" : ""} type="button" aria-pressed={selectedActivityId === activity.id} key={activity.id} onClick={() => onSelect(activity)}><span aria-hidden="true">{definition.icon}</span><span>{activity.name}<small>{definition.name}</small></span></button>;
        })}
      </div>)}
    </details>)}
  </section>;
}

function CourseContent({
  enrollmentId,
  content,
  selectedActivityId,
  onComplete,
  onAnswer,
  onStartEvaluation,
  onFinishEvaluation,
  onSubmitHomework,
  onDownloadMaterial,
  onDownloadHomework,
}: {
  enrollmentId: string;
  content: CourseModule[];
  selectedActivityId?: string;
  onComplete: (sheetId: string) => void;
  onAnswer: (enrollmentId: string, sheetId: string, optionIds: string[], elapsedSeconds: number) => Promise<void>;
  onStartEvaluation: (enrollmentId: string, activityId: string) => Promise<void>;
  onFinishEvaluation: (enrollmentId: string, activityId: string) => Promise<void>;
  onSubmitHomework: (enrollmentId: string, sheetId: string, file: File) => Promise<void>;
  onDownloadMaterial: (sheetId: string, fileName: string) => Promise<void>;
  onDownloadHomework: (submissionId: string, fileName: string) => Promise<void>;
}) {
  const [answers, setAnswers] = useState<Record<string, string[]>>({});
  const [startedAt, setStartedAt] = useState<Record<string, number>>({});
  const [changingEvaluations, setChangingEvaluations] = useState<Record<string, boolean>>({});
  const [evaluationNow, setEvaluationNow] = useState(() => Date.now());
  const reportedExpirations = useRef(new Set<string>());
  const hasRunningTimer = content.some(module => module.categories.some(category => category.activities.some(activity => activity.activityType === "test" && activity.evaluationStatus === "InProgress" && activity.evaluationExpiresAtUtc)));
  useEffect(() => {
    if (!hasRunningTimer) return;
    setEvaluationNow(Date.now());
    const timer = window.setInterval(() => setEvaluationNow(Date.now()), 1000);
    return () => window.clearInterval(timer);
  }, [hasRunningTimer]);
  useEffect(() => {
    for (const activity of content.flatMap(module => module.categories.flatMap(category => category.activities))) {
      if (activity.activityType !== "test" || activity.evaluationStatus !== "InProgress" || !activity.evaluationExpiresAtUtc) continue;
      if (evaluationNow < new Date(activity.evaluationExpiresAtUtc).getTime() || reportedExpirations.current.has(activity.id)) continue;
      reportedExpirations.current.add(activity.id);
      void onFinishEvaluation(enrollmentId, activity.id);
    }
  }, [content, enrollmentId, evaluationNow, onFinishEvaluation]);
  useEffect(() => {
    const visibleSheetIds = new Set(content.flatMap(module => module.categories.flatMap(category => category.activities.flatMap(activity => {
      const hasExpired = activity.evaluationExpiresAtUtc ? evaluationNow >= new Date(activity.evaluationExpiresAtUtc).getTime() : false;
      return activity.activityType !== "test" || activity.evaluationStatus === "InProgress" && !hasExpired ? activity.sheets.map(sheet => sheet.id) : [];
    }))));
    setAnswers(current => Object.fromEntries(Object.entries(current).filter(([sheetId]) => visibleSheetIds.has(sheetId))));
    setStartedAt(current => Object.fromEntries(Object.entries(current).filter(([sheetId]) => visibleSheetIds.has(sheetId))));
  }, [content, evaluationNow]);
  if (content.length === 0) return null;
  const displayContent = selectedActivityId ? content.map(module => ({ ...module, categories: module.categories.map(category => ({ ...category, activities: category.activities.filter(activity => activity.id === selectedActivityId) })).filter(category => category.activities.length > 0) })).filter(module => module.categories.length > 0) : content;
  if (displayContent.length === 0) return <section className="record-detail academy-classroom-activity-view"><h3>Actividad no disponible</h3><p>El contenido seleccionado ya no está habilitado.</p></section>;
  const selectOption = (sheet: Sheet, optionId: string) => {
    setStartedAt((current) => current[sheet.id] ? current : { ...current, [sheet.id]: Date.now() });
    setAnswers((current) => {
      if (sheet.questionType === "UnaOpcion") return { ...current, [sheet.id]: [optionId] };
      const selected = current[sheet.id] ?? [];
      return { ...current, [sheet.id]: selected.includes(optionId) ? selected.filter((id) => id !== optionId) : [...selected, optionId] };
    });
  };
  return (
    <section className="record-detail">
      <h3>Contenido del curso</h3>
      {displayContent.map((module) => (
        <details key={module.id}>
          <summary>{module.name}</summary>
          {module.categories.map((category) => (
            <div key={category.id}>
              <strong>{category.name}</strong>
              {category.description && <p>{category.description}</p>}
              {category.activities.map((activity) => {
                const definition = getCourseActivityType(activity.activityType);
                const isEvaluation = activity.activityType === "test";
                const isHomework = activity.activityType === "homework";
                const evaluationStatus = isEvaluation ? activity.evaluationStatus ?? "Pending" : "NotApplicable";
                const expiresAt = activity.evaluationExpiresAtUtc ? new Date(activity.evaluationExpiresAtUtc).getTime() : null;
                const evaluationExpired = evaluationStatus === "InProgress" && expiresAt !== null && evaluationNow >= expiresAt;
                const effectiveEvaluationStatus = evaluationExpired ? "Finished" : evaluationStatus;
                const remainingSeconds = expiresAt === null ? null : Math.max(0, Math.ceil((expiresAt - evaluationNow) / 1000));
                const remainingLabel = remainingSeconds === null ? null : `${Math.floor(remainingSeconds / 60).toString().padStart(2, "0")}:${(remainingSeconds % 60).toString().padStart(2, "0")}`;
                const canInteract = !isEvaluation || effectiveEvaluationStatus === "InProgress";
                const answeredQuestions = activity.evaluationAnsweredQuestions ?? activity.sheets.filter(sheet => sheet.isCompleted).length;
                const totalQuestions = activity.evaluationTotalQuestions ?? activity.sheets.length;
                const evaluationComplete = totalQuestions > 0 && answeredQuestions === totalQuestions;
                const changeEvaluation = async (action: "start" | "finish") => {
                  if (changingEvaluations[activity.id]) return;
                  setChangingEvaluations((current) => ({ ...current, [activity.id]: true }));
                  try {
                    if (action === "start") await onStartEvaluation(enrollmentId, activity.id);
                    else await onFinishEvaluation(enrollmentId, activity.id);
                  } finally {
                    setChangingEvaluations((current) => ({ ...current, [activity.id]: false }));
                  }
                };
                return (
                <div key={activity.id} data-activity-tool={definition.tool}>
                  <small>
                    {definition.icon} {activity.name} · {definition.name} ·{" "}
                    {activity.estimatedMinutes} min.
                  </small>
                  <p><small>{definition.help}</small></p>
                  {activity.description && <p>{activity.description}</p>}
                  {isEvaluation && effectiveEvaluationStatus === "Pending" && <button className="button button-green button-small" type="button" disabled={changingEvaluations[activity.id]} onClick={() => void changeEvaluation("start")}>{changingEvaluations[activity.id] ? "Iniciando…" : "Iniciar"}</button>}
                  {isEvaluation && effectiveEvaluationStatus === "InProgress" && <p><strong>Evaluación en proceso.</strong>{activity.evaluationStartedAtUtc ? ` Iniciada ${new Date(activity.evaluationStartedAtUtc).toLocaleString()}.` : ""}{remainingLabel ? ` Tiempo restante: ${remainingLabel}.` : " Sin límite de tiempo."}</p>}
                  {isEvaluation && effectiveEvaluationStatus !== "Pending" && <p className="evaluation-progress"><strong>Progreso:</strong> {answeredQuestions} de {totalQuestions} pregunta(s).{effectiveEvaluationStatus === "Finished" ? ` Resultado: ${activity.evaluationScore ?? 0} de ${activity.evaluationMaximumScore ?? 0} puntos.` : ""}</p>}
                  {isEvaluation && effectiveEvaluationStatus === "Finished" && <p><strong>{evaluationExpired ? "Tiempo finalizado." : "Evaluación finalizada."}</strong>{activity.evaluationFinishedAtUtc ? ` Finalizada ${new Date(activity.evaluationFinishedAtUtc).toLocaleString()}.` : ""}</p>}
                  {effectiveEvaluationStatus !== "Pending" && activity.sheets.map((sheet, sheetIndex) => (
                    <article key={sheet.id}>
                      {isEvaluation && <small><strong>Pregunta {sheetIndex + 1} de {activity.sheets.length}</strong></small>}
                      <strong>{sheet.name}</strong>
                      <p>{sheet.description}</p>
                      {sheet.text1 && <p>{sheet.text1}</p>}
                      {sheet.score > 0 && (
                        <small>Puntaje de la hoja: {sheet.score}</small>
                      )}
                      {sheet.timeLimitMinutes > 0 && <p><small>Tiempo de la actividad: {sheet.timeLimitMinutes} minuto(s).</small></p>}
                      {isHomework && sheet.attachment && <p><button className="button button-ghost button-small" type="button" onClick={() => void onDownloadMaterial(sheet.id, sheet.attachment!.fileName)}>Descargar adjunto: {sheet.attachment.fileName}</button></p>}
                      {isHomework && sheet.homeworkSubmission ? (
                        <div className="homework-submission-state">
                          <p><strong>{sheet.homeworkSubmission.status === "Reviewed" ? "Tarea revisada." : "Tarea entregada."}</strong> Enviada {new Date(sheet.homeworkSubmission.submittedAtUtc).toLocaleString()}.</p>
                          {sheet.homeworkSubmission.reviewedAtUtc && <p><small>Revisada {new Date(sheet.homeworkSubmission.reviewedAtUtc).toLocaleString()}.</small></p>}
                          {sheet.homeworkSubmission.status === "Reviewed" && <p><strong>Puntaje publicado:</strong> {sheet.homeworkSubmission.score ?? 0} / {sheet.score}</p>}
                          {sheet.homeworkSubmission.status === "Reviewed" && sheet.homeworkSubmission.feedback && <p><strong>Retroalimentación del docente:</strong> {sheet.homeworkSubmission.feedback}</p>}
                          <button className="button button-ghost button-small" type="button" onClick={() => void onDownloadHomework(sheet.homeworkSubmission!.id, sheet.homeworkSubmission!.fileName)}>Descargar mi entrega: {sheet.homeworkSubmission.fileName}</button>
                        </div>
                      ) : isHomework ? (
                        <form className="course-sheet-question" onSubmit={(event) => { event.preventDefault(); const input = event.currentTarget.elements.namedItem("homeworkFile") as HTMLInputElement | null; const file = input?.files?.[0]; if (file) void onSubmitHomework(enrollmentId, sheet.id, file); }}>
                          <label>Archivo de la tarea<input name="homeworkFile" type="file" accept=".pdf,.docx,.txt,.pgn,.png,.jpg,.jpeg,.webp" required /></label>
                          <small>PDF, DOCX, TXT, PGN o imagen. Máximo 10 MB. La entrega se cierra al enviarla.</small>
                          <button className="button button-green button-small">Enviar archivo</button>
                        </form>
                      ) : null}
                      {(sheet.options ?? []).length > 0 && !sheet.isCompleted && canInteract && (
                        <form className="course-sheet-question" onSubmit={(event) => { event.preventDefault(); const selected = answers[sheet.id] ?? []; const elapsed = Math.max(0, Math.floor((Date.now() - (startedAt[sheet.id] ?? Date.now())) / 1000)); void onAnswer(enrollmentId, sheet.id, selected, elapsed); }}>
                          <fieldset><legend>{sheet.questionType === "SeleccionMultiple" ? "Selecciona todas las respuestas correctas" : "Selecciona una respuesta"}</legend>
                            {(sheet.options ?? []).map((option) => <label key={option.id}><input type={sheet.questionType === "SeleccionMultiple" ? "checkbox" : "radio"} name={`sheet-${sheet.id}`} checked={(answers[sheet.id] ?? []).includes(option.id)} onChange={() => selectOption(sheet, option.id)} /> <span><strong>{option.name}</strong>{option.description && <small>{option.description}</small>}</span></label>)}
                          </fieldset>
                          <button className="button button-green button-small" disabled={(answers[sheet.id] ?? []).length === 0}>Enviar respuesta</button>
                        </form>
                      )}
                      {sheet.isCompleted ? (
                        <p>
                          <strong>Contenido completado.</strong>
                        </p>
                      ) : !isHomework && (sheet.options ?? []).length === 0 && canInteract ? (
                        <button
                          className="button button-green button-small"
                          type="button"
                          onClick={() => void onComplete(sheet.id)}
                        >
                          Marcar como completado
                        </button>
                      ) : null}
                    </article>
                  ))}
                  {isEvaluation && effectiveEvaluationStatus === "InProgress" && <button className="button button-ghost button-small" type="button" disabled={changingEvaluations[activity.id] || !evaluationComplete} title={!evaluationComplete ? "Responde todas las preguntas seleccionadas para finalizar." : undefined} onClick={() => void changeEvaluation("finish")}>{changingEvaluations[activity.id] ? "Finalizando…" : "Finalizar"}</button>}
                </div>
                );
              })}
            </div>
          ))}
        </details>
      ))}
    </section>
  );
}

export function AcademyPage({ classroomOnly = false }: { classroomOnly?: boolean }) {
  const { enrollmentId } = useParams<{ enrollmentId: string }>();
  const location = useLocation();
  const navigate = useNavigate();
  useDocumentTitle(classroomOnly ? "Aula virtual" : "Academias");
  const auth = useAppSelector((state) => state.auth);
  const canConfigureTeachingGroups = auth.user?.roles.some(
    (role) => role === "Administrator" || role === "AcademyOwner",
  ) ?? false;
  const [searchParams, setSearchParams] = useSearchParams();
  const academySourcePath = location.pathname.startsWith("/academias") && !classroomOnly
    ? `${location.pathname}${location.search}${location.hash}`
    : "/academias";
  const classroomReturnTo = safeClassroomReturnPath(searchParams.get("returnUrl"), "/academias");
  const feedback = useFeedback();
  const timeZone = useMemo(() => browserTimeZone(), []);
  const remindedSessions = useRef(new Set<string>());
  const seenRealtimeEvents = useRef(new Set<string>());
  const promptedMicrophoneAssignments = useRef(new Set<string>());
  const automaticAttendanceSessions = useRef(new Set<string>());
  const exerciseRestoreAttempted = useRef(false);
  const classroomConnection = useRef<ReturnType<typeof createAuthenticatedHubConnection> | null>(null);
  const academyCarouselRef = useRef<HTMLDivElement>(null);
  const coursesCarouselRef = useRef<HTMLDivElement>(null);
  const [items, setItems] = useState<Enrollment[]>([]);
  const [academyMemberships, setAcademyMemberships] = useState<AcademyMembership[]>([]);
  const [teacherGroups, setTeacherGroups] = useState<TeacherCourseGroup[]>([]);
  const [teacherGroupsLoading, setTeacherGroupsLoading] = useState(false);
  const [teacherGroupsFailed, setTeacherGroupsFailed] = useState(false);
  const [loadFailure, setLoadFailure] = useState<ClassroomLoadFailure | null>(null);
  const [loading, setLoading] = useState(false);
  const [catalog, setCatalog] = useState<PublicOffering[]>([]);
  const [publicAcademies, setPublicAcademies] = useState<PublicAcademy[]>([]);
  const [academySearch, setAcademySearch] = useState(() => searchParams.get("buscar") ?? "");
  const [academyDirectory, setAcademyDirectory] = useState<PublicAcademyDirectoryPage>({ items: [], page: 1, pageSize: LEGACY_ACADEMY_PAGE_SIZE, totalCount: 0, totalPages: 1 });
  const [academyDirectoryLoading, setAcademyDirectoryLoading] = useState(false);
  const [cancellationTarget, setCancellationTarget] = useState<Enrollment | null>(null);
  const [cancellingEnrollment, setCancellingEnrollment] = useState(false);
  const [enrollingOfferingId, setEnrollingOfferingId] = useState<string | null>(null);
  const [academyDirectoryFailed, setAcademyDirectoryFailed] = useState(false);
  const [boards, setBoards] = useState<Record<string, Board>>({});
  const [boardAnnotations, setBoardAnnotations] = useState<Record<string, ClassroomBoardAnnotations>>({});
  const [synchronizingBoards, setSynchronizingBoards] = useState<Record<string, boolean>>({});
  const [answers, setAnswers] = useState<Record<string, string>>({});
  const [activeAssignmentId, setActiveAssignmentId] = useState<string | null>(null);
  const [submittingAssignments, setSubmittingAssignments] = useState<Record<string, boolean>>({});
  const [latestExerciseResults, setLatestExerciseResults] = useState<Record<string, ClassroomExerciseResults>>({});
  const [visibleExerciseResults, setVisibleExerciseResults] = useState<ClassroomExerciseResults | null>(null);
  const [latestActivityRankings, setLatestActivityRankings] = useState<Record<string, ClassroomActivityRanking[]>>({});
  const [visibleActivityRanking, setVisibleActivityRanking] = useState<ClassroomActivityRanking | null>(null);
  const [assignmentClock, setAssignmentClock] = useState(() => Date.now());
  const [, setNotifications] = useState<Notification[]>([]);
  const [messages, setMessages] = useState<Record<string, ClassroomMessage[]>>(
    {},
  );
  const [chatEvents, setChatEvents] = useState<ClassroomChatEventMap>({});
  const [messageDrafts, setMessageDrafts] = useState<Record<string, string>>(
    {},
  );
  const [messageAttachments, setMessageAttachments] = useState<Record<string, File | undefined>>({});
  const [messageAttachmentInputVersions, setMessageAttachmentInputVersions] = useState<Record<string, number>>({});
  const [sendingMessageSessions, setSendingMessageSessions] = useState<Record<string, boolean>>({});
  const messageCommands = useRef<Record<string, PendingClassroomMessageCommand>>({});
  const messageSends = useRef(new Set<string>());
  const [messageSearches, setMessageSearches] = useState<Record<string, string>>({});
  const [activeMeetingSessionId, setActiveMeetingSessionId] = useState<string | null>(null);
  const meetingPanels = useRef<Record<string, JitsiMeetingPanelHandle | null>>({});
  const pendingMeetingMicrophoneToggles = useRef(new Set<string>());
  const [meetingMicrophones, setMeetingMicrophones] = useState<Record<string, boolean>>({});
  const [boardToolbarCommands, setBoardToolbarCommands] = useState<Record<string, ClassroomBoardToolbarCommand>>({});
  const [classroomMenuPanels, setClassroomMenuPanels] = useState<Record<string, boolean>>({});
  const [classroomLiveBars, setClassroomLiveBars] = useState<Record<string, boolean>>({});
  const [videoExpandedSessions, setVideoExpandedSessions] = useState<Record<string, boolean>>({});
  const [boardVisualStates, setBoardVisualStates] = useState<Record<string, ClassroomBoardVisualState>>({});
  const [selectedActivities, setSelectedActivities] = useState<Record<string, string>>({});
  const [microphoneAuthorizations, setMicrophoneAuthorizations] = useState<Record<string, boolean>>({});
  const [raisedHandSessions, setRaisedHandSessions] = useState<Record<string, boolean>>({});
  const [starCelebrations, setStarCelebrations] = useState<Record<string, ClassroomStarGranted>>({});
  const canTeach = Boolean(auth.user && (
    auth.user.roles?.some((role) => role === "Teacher" || role === "AcademyOwner")
    || academyMemberships.some((membership) => membership.relationship === "Teacher")
  ));
  const load = useCallback(async () => {
    setLoadFailure(null);
    setLoading(true);
    try {
      setItems((await apiClient.get<Enrollment[]>("/learning/mine")).data);
    } catch (error) {
      setLoadFailure(classroomLoadFailure(error));
      throw error;
    } finally {
      setLoading(false);
    }
  }, []);
  const loadAcademyMemberships = useCallback(async () => {
    try { setAcademyMemberships((await apiClient.get<AcademyMembership[]>("/learning/academy-memberships")).data); }
    catch { setAcademyMemberships([]); }
  }, []);
  const loadNotifications = useCallback(async () => {
    const response = await apiClient.get<Notification[]>("/notifications");
    setNotifications((current) => mergeNotifications(current, response.data));
  }, []);
  const loadTeacherGroups = useCallback(async () => {
    setTeacherGroupsLoading(true);
    setTeacherGroupsFailed(false);
    try {
      setTeacherGroups((await apiClient.get<TeacherCourseGroup[]>("/teaching/groups")).data);
    } catch {
      setTeacherGroups([]);
      setTeacherGroupsFailed(true);
    } finally {
      setTeacherGroupsLoading(false);
    }
  }, []);
  const recoverClassroomMessages = useCallback(async (sessionIds: string[]) => {
    const recovered = await Promise.all(sessionIds.map(async (sessionId) => {
      try {
        return [sessionId, (await apiClient.get<ClassroomMessage[]>("/learning/classroom-sessions/" + sessionId + "/messages")).data] as const;
      } catch {
        return null;
      }
    }));
    setMessages((current) => recovered.reduce<Record<string, ClassroomMessage[]>>((next, item) => {
      if (item) next[item[0]] = mergeClassroomMessages(current[item[0]] ?? [], item[1]);
      return next;
    }, { ...current }));
  }, []);
  const recoverClassroomBoards = useCallback(async (sessionIds: string[]) => {
    const recovered = await Promise.all(sessionIds.map(async (sessionId) => {
      try {
        return (await apiClient.get<Board>("/learning/classroom-sessions/" + sessionId + "/board")).data;
      } catch {
        return null;
      }
    }));
    setBoards((current) => recovered.filter((board): board is Board => board !== null).reduce<Record<string, Board>>((next, board) => {
      if (!next[board.classroomSessionId] || board.revision >= next[board.classroomSessionId].revision) next[board.classroomSessionId] = board;
      return next;
    }, { ...current }));
  }, []);
  const recoverClassroomAnnotations = useCallback(async (sessionIds: string[]) => {
    const recovered = await Promise.all(sessionIds.map(async (sessionId) => { try { return (await apiClient.get<ClassroomBoardAnnotations>("/learning/classroom-sessions/" + sessionId + "/board/annotations")).data; } catch { return null; } }));
    setBoardAnnotations((current) => recovered.filter((item): item is ClassroomBoardAnnotations => item !== null).reduce<Record<string, ClassroomBoardAnnotations>>((next, item) => !next[item.classroomSessionId] || item.revision >= next[item.classroomSessionId].revision ? { ...next, [item.classroomSessionId]: item } : next, { ...current }));
  }, []);
  const loadAcademyDirectory = useCallback(async (page: number, search: string) => {
    const params = new URLSearchParams({ page: String(page), pageSize: String(LEGACY_ACADEMY_PAGE_SIZE) });
    if (search) params.set("search", search);
    setAcademyDirectoryLoading(true);
    setAcademyDirectoryFailed(false);
    try {
      const response = await apiClient.get<PublicAcademyDirectoryPage>(`/public/academy-directory?${params}`);
      setAcademyDirectory(response.data);
      setPublicAcademies(response.data.items);
    } catch {
      try {
        const response = await apiClient.get<PublicAcademy[]>("/public/academies");
        const normalizedSearch = search.toLocaleLowerCase();
        const matches = normalizedSearch
          ? response.data.filter((academy) => `${academy.name} ${academy.description}`.toLocaleLowerCase().includes(normalizedSearch))
          : response.data;
        const totalPages = Math.max(1, Math.ceil(matches.length / LEGACY_ACADEMY_PAGE_SIZE));
        const currentPage = Math.min(Math.max(1, page), totalPages);
        const items = matches.slice((currentPage - 1) * LEGACY_ACADEMY_PAGE_SIZE, currentPage * LEGACY_ACADEMY_PAGE_SIZE);
        setAcademyDirectory({ items, page: currentPage, pageSize: LEGACY_ACADEMY_PAGE_SIZE, totalCount: matches.length, totalPages });
        setPublicAcademies(items);
      } catch {
        setAcademyDirectory({ items: [], page: 1, pageSize: LEGACY_ACADEMY_PAGE_SIZE, totalCount: 0, totalPages: 1 });
        setPublicAcademies([]);
        setAcademyDirectoryFailed(true);
      }
    } finally {
      setAcademyDirectoryLoading(false);
    }
  }, []);
  useEffect(() => {
    const timer = window.setInterval(() => setAssignmentClock(Date.now()), 1000);
    return () => window.clearInterval(timer);
  }, []);
  useEffect(() => {
    if (!classroomOnly || !enrollmentId) return;
    exerciseRestoreAttempted.current = false;
    setActiveAssignmentId(window.sessionStorage.getItem(`chessai:classroom:${enrollmentId}:exercise`));
  }, [classroomOnly, enrollmentId]);
  useEffect(() => {
    if (!classroomOnly || !enrollmentId) return;
    const key = `chessai:classroom:${enrollmentId}:exercise`;
    if (activeAssignmentId) window.sessionStorage.setItem(key, activeAssignmentId);
    else window.sessionStorage.removeItem(key);
  }, [activeAssignmentId, classroomOnly, enrollmentId]);
  useEffect(() => {
    void apiClient
      .get<PublicOffering[]>("/public/academy-offerings")
      .then((response) => setCatalog(response.data))
      .catch(() => setCatalog([]));
  }, []);
  const requestedAcademySearch = searchParams.get("buscar") ?? "";
  const requestedAcademyPage = Math.max(1, Number.parseInt(searchParams.get("pagina") ?? "1", 10) || 1);
  useEffect(() => {
    setAcademySearch(requestedAcademySearch);
    void loadAcademyDirectory(requestedAcademyPage, requestedAcademySearch);
  }, [auth.accessToken, loadAcademyDirectory, requestedAcademyPage, requestedAcademySearch, searchParams]);
  useEffect(() => {
    if (auth.user) {
      void load().catch(() => undefined);
      void loadAcademyMemberships();
      void loadNotifications().catch(() => setNotifications([]));
      if (canTeach) void loadTeacherGroups();
      else {
        setTeacherGroups([]);
        setTeacherGroupsFailed(false);
        setTeacherGroupsLoading(false);
      }
    } else setAcademyMemberships([]);
  }, [auth.user, canTeach, load, loadAcademyMemberships, loadNotifications, loadTeacherGroups]);
  useEffect(() => {
    const notifyUpcomingSessions = () => {
      items.forEach((enrollment) => {
        if (enrollment.classroomMode === "Free") return;
        enrollment.sessions.forEach((session) => {
          if (session.status === "Cancelled" || remindedSessions.current.has(session.id)) return;
          const reminder = sessionStartReminder(session.startsAtUtc);
          if (!reminder) return;
          remindedSessions.current.add(session.id);
          feedback.info("Recordatorio de aula", `${reminder}. Revisa tu calendario y entra al aula cuando sea abierta.`);
        });
      });
    };
    notifyUpcomingSessions();
    const timer = window.setInterval(notifyUpcomingSessions, 60_000);
    return () => window.clearInterval(timer);
  }, [feedback, items]);
  useEffect(() => {
    const onNotificationCreated = (event: Event) => {
      const notification = (event as CustomEvent<Notification>).detail;
      if (!notification?.id || !notification.title || !notification.body) return;
      setNotifications((current) => appendNotification(current, notification));
      if (notification.type?.startsWith("classroom.")) void load().catch(() => undefined);
    };
    window.addEventListener("chess:notification-created", onNotificationCreated);
    return () => window.removeEventListener("chess:notification-created", onNotificationCreated);
  }, [load]);
  useEffect(() => {
    const recoverNotifications = () => {
      void Promise.all([loadNotifications(), load()]).catch(() => undefined);
    };
    window.addEventListener("chess:notifications-reconnected", recoverNotifications);
    return () => window.removeEventListener("chess:notifications-reconnected", recoverNotifications);
  }, [load, loadNotifications]);
  useEffect(() => {
    if (!auth.accessToken) return;
    const ids = items.flatMap((enrollment) => enrollment.sessions.filter((session) => session.status === "Open").map((session) => session.id));
    if (ids.length === 0) return;
    const connection = createAuthenticatedHubConnection("/hubs/classrooms", () => auth.accessToken);
    classroomConnection.current = connection;
    // Legacy ChatSync only announces a student from the LMSCourse page after
    // attendance was authorized. Merely browsing the academy catalog must not
    // make the student appear online in the classroom.
    const presenceIds = !classroomOnly || !enrollmentId
      ? []
      : items
        .filter((enrollment) => enrollment.enrollmentId === enrollmentId)
        .flatMap((enrollment) => enrollment.sessions
          .filter((session) => session.status === "Open" && !!session.joinedAtUtc && !session.leftAtUtc)
          .map((session) => session.id));
    const applyMicrophoneInvitation = (event: { classroomSessionId: string; studentUserId: string; enabled: boolean }) => {
      if (event.studentUserId !== auth.user?.userId) return;
      setChatEvents((current) => appendClassroomChatEventToMap(current, createClassroomChatEvent(event.classroomSessionId, event.enabled ? "microphone-invited" : "microphone-revoked", event.studentUserId)));
      if (!event.enabled) {
        promptedMicrophoneAssignments.current.delete(event.classroomSessionId);
        setMicrophoneAuthorizations((current) => ({ ...current, [event.classroomSessionId]: false }));
        feedback.info("Micrófono retirado", "El docente terminó tu participación por micrófono.");
        return;
      }
      if (promptedMicrophoneAssignments.current.has(event.classroomSessionId)) return;
      promptedMicrophoneAssignments.current.add(event.classroomSessionId);
      void feedback.confirm("Invitación para hablar", "El docente te invita a activar el micrófono.", { confirmLabel: "Aceptar invitación", cancelLabel: "Ahora no" }).then((accepted) => {
        setMicrophoneAuthorizations((current) => ({ ...current, [event.classroomSessionId]: accepted }));
      });
    };
    const applyModerationSnapshot = (snapshot: ClassroomModerationSnapshot | null | undefined) => {
      if (!snapshot?.classroomSessionId) return;
      const isRaised = snapshot.raisedStudentUserIds?.includes(auth.user?.userId ?? "") === true;
      setRaisedHandSessions((current) => ({ ...current, [snapshot.classroomSessionId]: isRaised }));
      if (snapshot.microphoneStudentUserId === auth.user?.userId) {
          applyMicrophoneInvitation({ classroomSessionId: snapshot.classroomSessionId, studentUserId: snapshot.microphoneStudentUserId, enabled: true });
        } else {
          promptedMicrophoneAssignments.current.delete(snapshot.classroomSessionId);
          setMicrophoneAuthorizations((current) => ({ ...current, [snapshot.classroomSessionId]: false }));
        }
    };
    const recoverModeration = async () => {
      const snapshots = await Promise.all(presenceIds.map((id) => connection.invoke<ClassroomModerationSnapshot>("GetClassroomModerationSnapshot", id)));
      snapshots.forEach(applyModerationSnapshot);
    };
    const recoverVideoPresentation = async () => {
      const states = await Promise.all(ids.map((id) => connection.invoke<ClassroomVideoPresentationState>("GetClassroomVideoPresentation", id)));
      const validStates = states.filter((item): item is ClassroomVideoPresentationState => !!item?.classroomSessionId);
      setVideoExpandedSessions((current) => validStates.reduce<Record<string, boolean>>((next, item) => ({ ...next, [item.classroomSessionId]: item.expanded }), { ...current }));
    };
    const recoverBoardVisualState = async () => {
      const states = await Promise.all(ids.map((id) => connection.invoke<ClassroomBoardVisualState>("GetClassroomBoardVisualState", id)));
      setBoardVisualStates((current) => states.reduce<Record<string, ClassroomBoardVisualState>>((next, item) => item?.classroomSessionId ? { ...next, [item.classroomSessionId]: item } : next, { ...current }));
    };
    const applyActivitySelection = (selection: ClassroomActivitySelectionState | null | undefined) => {
      if (!selection?.classroomSessionId || !selection.activityId) return;
      setSelectedActivities((current) => ({ ...current, [selection.classroomSessionId]: selection.activityId }));
      setClassroomMenuPanels((current) => {
        const enrollment = items.find(item => item.sessions.some(session => session.id === selection.classroomSessionId));
        return enrollment ? { ...current, [enrollment.enrollmentId]: false } : current;
      });
      if (getCourseActivityType(selection.activityType).tool === "board") void showBoard(selection.classroomSessionId);
    };
    const recoverActivitySelection = async () => {
      const states = await Promise.all(ids.map((id) => connection.invoke<ClassroomActivitySelectionState | null>("GetClassroomActivitySelection", id)));
      states.forEach(applyActivitySelection);
    };
    const applyBoardPresentation = (presentation: ClassroomBoardPresentationState | null | undefined) => {
      if (!presentation?.classroomSessionId) return;
      if (!presentation.active) {
        void showBoard(presentation.classroomSessionId);
        return;
      }
      setBoards((current) => {
        const persisted = current[presentation.classroomSessionId];
        const board: Board = {
          ...(persisted ?? { classroomSessionId: presentation.classroomSessionId }),
          classroomSessionId: presentation.classroomSessionId,
          fen: presentation.fen,
          pgn: presentation.pgn,
          revision: presentation.revision,
          lastMoveFrom: presentation.lastMoveFrom,
          lastMoveTo: presentation.lastMoveTo,
        };
        return { ...current, [presentation.classroomSessionId]: board };
      });
    };
    const recoverBoardPresentation = async () => {
      const states = await Promise.all(ids.map((id) => connection.invoke<ClassroomBoardPresentationState | null>("GetClassroomBoardPresentation", id)));
      states.forEach(applyBoardPresentation);
    };
    const join = async () => {
      await Promise.all(ids.map((id) => connection.invoke("JoinClassroom", id)));
      await Promise.all(presenceIds.map((id) => connection.invoke("EnterClassroomPresence", id)));
      await Promise.all([recoverModeration(), recoverVideoPresentation(), recoverBoardVisualState(), recoverActivitySelection()]);
    };
    const chatReconciler = startClassroomMessageReconciliation(() => recoverClassroomMessages(ids));
    const recoverChatAfterPageRestore = () => chatReconciler.request();
    window.addEventListener("pageshow", recoverChatAfterPageRestore);
    connection.on("classroom.message", (event: unknown) => { const message = acceptRealtimeEvent<ClassroomMessage>(event, "classroom.message", seenRealtimeEvents.current); if (message) setMessages((current) => ({ ...current, [message.classroomSessionId]: mergeClassroomMessages(current[message.classroomSessionId] ?? [], [message]) })); });
    connection.on("classroom.board.updated", (event: unknown) => { const board = acceptRealtimeEvent<Board>(event, "classroom.board.updated", seenRealtimeEvents.current); if (board) setBoards((current) => !current[board.classroomSessionId] || board.revision >= current[board.classroomSessionId].revision ? { ...current, [board.classroomSessionId]: board } : current); });
    connection.on("classroom.board.annotations.updated", (event: unknown) => { const annotations = acceptRealtimeEvent<ClassroomBoardAnnotations>(event, "classroom.board.annotations.updated", seenRealtimeEvents.current); if (annotations) setBoardAnnotations((current) => !current[annotations.classroomSessionId] || annotations.revision >= current[annotations.classroomSessionId].revision ? { ...current, [annotations.classroomSessionId]: annotations } : current); });
    connection.on("classroom.board.synchronized", (event: unknown) => {
      const synchronization = acceptRealtimeEvent<ClassroomBoardSynchronization>(event, "classroom.board.synchronized", seenRealtimeEvents.current);
      if (!synchronization) return;
      const sessionId = synchronization.board.classroomSessionId;
      setBoards((current) => !current[sessionId] || synchronization.board.revision >= current[sessionId].revision ? { ...current, [sessionId]: synchronization.board } : current);
      setBoardAnnotations((current) => !current[sessionId] || synchronization.annotations.revision >= current[sessionId].revision ? { ...current, [sessionId]: synchronization.annotations } : current);
      feedback.info("Tablero sincronizado", "Se restauró el estado autoritativo enviado por el docente.");
    });
    connection.on("classroom.content.visibility.updated", (event: unknown) => {
      const change = acceptRealtimeEvent<CourseActivityVisibilityChanged>(event, "classroom.content.visibility.updated", seenRealtimeEvents.current);
      if (!change) return;
      if (!change.isVisible) {
        setItems(current => current.map(enrollment => {
          if (!enrollment.sessions.some(session => session.id === change.classroomSessionId)) return enrollment;
          return {
            ...enrollment,
            content: enrollment.content.map(module => ({
              ...module,
              categories: module.categories.map(category => ({
                ...category,
                activities: category.activities.filter(activity => activity.id !== change.activityId),
              })),
            })),
          };
        }));
      }
      feedback.info(change.isVisible ? "Nueva actividad disponible" : "Actividad deshabilitada", change.isVisible ? "El docente habilitó contenido del curso." : "El docente ocultó una actividad del curso.");
      void load().catch(() => undefined);
    });
    connection.on("classroom.assignment.created", (event: unknown) => {
      const assignment = acceptRealtimeEvent<ClassroomAssignmentCreated>(event, "classroom.assignment.created", seenRealtimeEvents.current);
      if (!assignment) return;
      void (async () => {
        for (let attempt = 0; attempt < 2; attempt += 1) {
          try {
            await load();
            setActiveAssignmentId(assignment.classroomAssignmentId);
            feedback.info("Nuevo ejercicio asignado", "El ejercicio se abrió dentro del aula y conserva tu avance si recargas.");
            return;
          } catch {
            if (attempt === 0) await new Promise<void>((resolve) => window.setTimeout(resolve, 6000));
          }
        }
        feedback.error("No se pudo abrir el ejercicio", "Se intentó recuperar la asignación dos veces. Revisa la conexión y vuelve a ingresar al aula.");
      })();
    });
    connection.on("classroom.exercise.results.published", (event: unknown) => {
      const publication = acceptRealtimeEvent<ClassroomExerciseResults>(event, "classroom.exercise.results.published", seenRealtimeEvents.current);
      if (!publication) return;
      setLatestExerciseResults((current) => ({ ...current, [publication.classroomSessionId]: publication }));
      setVisibleExerciseResults(publication);
    });
    connection.on("classroom.activity.results.published", (event: unknown) => {
      const publication = acceptRealtimeEvent<ClassroomActivityRanking>(event, "classroom.activity.results.published", seenRealtimeEvents.current);
      if (!publication) return;
      setLatestActivityRankings((current) => ({
        ...current,
        [publication.classroomSessionId]: [publication, ...(current[publication.classroomSessionId] ?? []).filter((item) => item.courseActivityId !== publication.courseActivityId)],
      }));
      setVisibleActivityRanking(publication);
    });
    connection.on("classroom.session.status.updated", (event: unknown) => {
      const change = acceptRealtimeEvent<ClassroomSessionStatusChanged>(event, "classroom.session.status.updated", seenRealtimeEvents.current);
      if (!change) return;
      setChatEvents((current) => appendClassroomChatEventToMap(current, createClassroomChatEvent(
        change.classroomSessionId,
        change.status === "Open" ? "session-opened" : "session-closed",
        undefined,
        change.changedAtUtc,
        `session:${change.classroomSessionId}:${change.status}:${change.changedAtUtc}`,
      )));
      setItems((current) => current.map((enrollment) => {
        const sessions = enrollment.sessions.map((session) => session.id === change.classroomSessionId ? { ...session, status: change.status, meetingUrl: change.status === "Open" ? session.meetingUrl : "" } : session);
        return {
          ...enrollment,
          sessions,
          content: change.status === "Open" || sessions.some((session) => session.status === "Open") ? enrollment.content : [],
        };
      }));
      if (change.status === "Open") void load().catch(() => undefined);
      if (change.status !== "Open") {
        setActiveMeetingSessionId((current) => current === change.classroomSessionId ? null : current);
        setMicrophoneAuthorizations((current) => ({ ...current, [change.classroomSessionId]: false }));
        setVideoExpandedSessions((current) => ({ ...current, [change.classroomSessionId]: false }));
        setBoardVisualStates((current) => ({
          ...current,
          [change.classroomSessionId]: {
            classroomSessionId: change.classroomSessionId,
            flipped: false,
            fullScreen: false,
            changedAtUtc: change.changedAtUtc,
          },
        }));
        const closesCurrentClassroom = classroomOnly && items.some((enrollment) =>
          enrollment.enrollmentId === enrollmentId
          && enrollment.sessions.some((session) => session.id === change.classroomSessionId));
        if (closesCurrentClassroom) {
          navigate(classroomReturnTo, { replace: true });
          return;
        }
        feedback.info("Sesión finalizada", "El docente ha finalizado la sesión. El contenido del aula vuelve a quedar bloqueado para el alumno.");
      }
    });
    connection.on("classroom.transmission.status.updated", (event: unknown) => {
      const change = acceptRealtimeEvent<ClassroomTransmissionStatusChanged>(event, "classroom.transmission.status.updated", seenRealtimeEvents.current);
      if (!change) return;
      setChatEvents((current) => appendClassroomChatEventToMap(current, createClassroomChatEvent(
        change.classroomSessionId,
        change.isActive ? "transmission-started" : "transmission-ended",
        undefined,
        change.changedAtUtc,
        `transmission:${change.classroomSessionId}:${change.isActive}:${change.changedAtUtc}`,
      )));
      setItems((current) => current.map((enrollment) => ({ ...enrollment, sessions: enrollment.sessions.map((session) => session.id === change.classroomSessionId ? { ...session, transmissionActive: change.isActive, meetingUrl: change.isActive ? change.meetingUrl : "", transmissionStartedAtUtc: change.startedAtUtc, transmissionEndedAtUtc: change.endedAtUtc } : session) })));
      if (change.isActive && presenceIds.includes(change.classroomSessionId)) {
        setActiveMeetingSessionId(change.classroomSessionId);
        feedback.info("Transmisión iniciada", "El docente inició la transmisión en vivo.");
      } else if (!change.isActive) {
        setActiveMeetingSessionId((current) => current === change.classroomSessionId ? null : current);
        setVideoExpandedSessions((current) => ({ ...current, [change.classroomSessionId]: false }));
        feedback.info("Transmisión finalizada", "El docente finalizó la transmisión en vivo.");
      }
    });
    connection.on("classroom.video.presentation.updated", (event: ClassroomVideoPresentationState) => {
      if (!event?.classroomSessionId) return;
      setVideoExpandedSessions((current) => ({ ...current, [event.classroomSessionId]: event.expanded }));
      feedback.info(event.expanded ? "Imagen expandida" : "Imagen contraída", event.expanded ? "El docente expandió el video del aula." : "El docente contrajo el video del aula.");
    });
    connection.on("classroom.board.visual.updated", (event: ClassroomBoardVisualState) => {
      if (!event?.classroomSessionId) return;
      setBoardVisualStates((current) => ({ ...current, [event.classroomSessionId]: event }));
      feedback.info(event.fullScreen ? "Pantalla completa" : "Vista normal", event.fullScreen ? "El docente activó pantalla completa." : "El docente desactivó pantalla completa.");
    });
    connection.on("classroom.activity.selected", applyActivitySelection);
    connection.on("classroom.board.presentation.updated", applyBoardPresentation);
    connection.on("classroom.hand.raised", (event: { classroomSessionId: string; studentUserId: string }) => {
      if (event.studentUserId !== auth.user?.userId) return;
      setChatEvents((current) => appendClassroomChatEventToMap(current, createClassroomChatEvent(event.classroomSessionId, "hand-raised", event.studentUserId)));
    });
    connection.on("classroom.star.granted", (event: ClassroomStarGranted) => {
      if (!event?.classroomSessionId || !event.studentUserId) return;
      setStarCelebrations((current) => ({ ...current, [event.classroomSessionId]: event }));
      window.setTimeout(() => setStarCelebrations((current) => {
        if (current[event.classroomSessionId]?.grantedAtUtc !== event.grantedAtUtc) return current;
        const next = { ...current };
        delete next[event.classroomSessionId];
        return next;
      }), 2600);
    });
    connection.on("classroom.microphone.invitation", applyMicrophoneInvitation);
    connection.on("classroom.moderation.snapshot.updated", applyModerationSnapshot);
    const stopSynchronization = maintainHubSynchronization(connection, async () => {
      presenceIds.forEach((id) => promptedMicrophoneAssignments.current.delete(id));
      await join();
      await Promise.all([recoverClassroomMessages(ids), recoverClassroomBoards(ids), recoverClassroomAnnotations(ids)]);
      await recoverBoardPresentation();
    });
    return () => { stopSynchronization(); chatReconciler.stop(); window.removeEventListener("pageshow", recoverChatAfterPageRestore); if (classroomConnection.current === connection) classroomConnection.current = null; connection.off("classroom.message"); connection.off("classroom.board.updated"); connection.off("classroom.board.annotations.updated"); connection.off("classroom.board.synchronized"); connection.off("classroom.content.visibility.updated"); connection.off("classroom.assignment.created"); connection.off("classroom.exercise.results.published"); connection.off("classroom.activity.results.published"); connection.off("classroom.session.status.updated"); connection.off("classroom.transmission.status.updated"); connection.off("classroom.video.presentation.updated"); connection.off("classroom.board.visual.updated"); connection.off("classroom.activity.selected"); connection.off("classroom.board.presentation.updated"); connection.off("classroom.hand.raised"); connection.off("classroom.star.granted"); connection.off("classroom.microphone.invitation"); connection.off("classroom.moderation.snapshot.updated"); void connection.stop(); };
  }, [auth.accessToken, auth.user?.userId, classroomOnly, classroomReturnTo, enrollmentId, feedback, items, navigate, recoverClassroomAnnotations, recoverClassroomBoards, recoverClassroomMessages]);
  useEffect(() => {
    if (!classroomOnly || !enrollmentId) return;
    const enrollment = items.find((item) => item.enrollmentId === enrollmentId);
    const activeSession = enrollment?.sessions.find((session) => session.status === "Open" && session.joinedAtUtc && !session.leftAtUtc)
      ?? enrollment?.sessions.find((session) => session.status === "Closed");
    if (!activeSession) return;

    if (activeSession.status === "Open" && classroomMeetingUrl(activeSession)) setActiveMeetingSessionId((current) => current ?? activeSession.id);
    void Promise.all([
      recoverClassroomMessages([activeSession.id]),
      recoverClassroomBoards([activeSession.id]),
      recoverClassroomAnnotations([activeSession.id]),
      apiClient.get<ClassroomExerciseResults | null>(`/learning/classroom-sessions/${activeSession.id}/exercise-results/latest`).then((response) => { const publication = response.data; if (publication) setLatestExerciseResults((current) => ({ ...current, [activeSession.id]: publication })); }),
      apiClient.get<ClassroomActivityRanking[]>(`/learning/classroom-sessions/${activeSession.id}/activity-rankings/latest`).then((response) => setLatestActivityRankings((current) => ({ ...current, [activeSession.id]: response.data }))),
    ]).catch(() => undefined);
  }, [classroomOnly, enrollmentId, items, recoverClassroomAnnotations, recoverClassroomBoards, recoverClassroomMessages]);
  useEffect(() => {
    if (!classroomOnly || !enrollmentId || !auth.user) return;
    const enrollment = items.find((item) => item.enrollmentId === enrollmentId);
    if (!enrollment || enrollment.sessions.some((session) => session.status === "Open")) return;
    const timer = window.setInterval(() => void load().catch(() => undefined), 3000);
    return () => window.clearInterval(timer);
  }, [auth.user, classroomOnly, enrollmentId, items, load]);
  const raiseHand = async (sessionId: string) => {
    try {
      await classroomConnection.current?.invoke("RaiseHand", sessionId);
      setRaisedHandSessions((current) => ({ ...current, [sessionId]: true }));
    } catch {
      feedback.error("No se pudo solicitar participación", "Verifica que el aula siga abierta y vuelve a intentarlo.");
    }
  };
  const reportMicrophoneState = (sessionId: string, enabled: boolean) => {
    setMeetingMicrophones((current) => ({ ...current, [sessionId]: enabled }));
    void classroomConnection.current?.invoke("ReportMicrophoneState", sessionId, enabled).catch(() => undefined);
  };
  const toggleClassroomMicrophone = (sessionId: string) => {
    if (microphoneAuthorizations[sessionId] !== true) return;
    const panel = meetingPanels.current[sessionId];
    if (panel) {
      if (!panel.toggleMicrophone()) pendingMeetingMicrophoneToggles.current.add(sessionId);
      return;
    }
    pendingMeetingMicrophoneToggles.current.add(sessionId);
    setActiveMeetingSessionId(sessionId);
  };
  const flushPendingMicrophoneToggle = (sessionId: string) => {
    if (!pendingMeetingMicrophoneToggles.current.delete(sessionId)) return;
    meetingPanels.current[sessionId]?.toggleMicrophone();
  };
  const showBoard = async (id: string) => {
    try {
      const [boardResponse, annotationResponse] = await Promise.all([apiClient.get<Board>("/learning/classroom-sessions/" + id + "/board"), apiClient.get<ClassroomBoardAnnotations>("/learning/classroom-sessions/" + id + "/board/annotations")]);
      const board = boardResponse.data;
      setBoards((current) => !current[id] || board.revision >= current[id].revision ? { ...current, [id]: board } : current);
      setBoardAnnotations((current) => !current[id] || annotationResponse.data.revision >= current[id].revision ? { ...current, [id]: annotationResponse.data } : current);
    } catch {
      feedback.error(
        "No se pudo abrir el tablero",
        "El aula debe estar abierta y tu matrícula debe estar activa.",
      );
    }
  };
  const rotateStudentBoard = async (id: string) => {
    if (!boards[id]) await showBoard(id);
    setBoardToolbarCommands((current) => ({
      ...current,
      [id]: { id: (current[id]?.id ?? 0) + 1, action: "rotate" },
    }));
  };
  const moveClassroomBoard = async (sessionId: string, from: string, to: string, promotion: string | undefined, revision: number) => {
    const board = (await apiClient.post<Board>(`/learning/classroom-sessions/${sessionId}/board/moves`, { from, to, promotion, expectedRevision: revision })).data;
    setBoards((current) => ({ ...current, [sessionId]: board }));
    return board;
  };
  const recoverClassroomBoard = async (sessionId: string) => {
    const board = (await apiClient.get<Board>(`/learning/classroom-sessions/${sessionId}/board`)).data;
    setBoards((current) => ({ ...current, [sessionId]: board }));
    return board;
  };
  const synchronizeClassroomBoard = async (sessionId: string) => {
    if (synchronizingBoards[sessionId]) return;
    setSynchronizingBoards((current) => ({ ...current, [sessionId]: true }));
    try {
      const [boardResponse, annotationsResponse] = await Promise.all([
        apiClient.get<Board>(`/learning/classroom-sessions/${sessionId}/board`),
        apiClient.get<ClassroomBoardAnnotations>(`/learning/classroom-sessions/${sessionId}/board/annotations`),
      ]);
      setBoards((current) => !current[sessionId] || boardResponse.data.revision >= current[sessionId].revision ? { ...current, [sessionId]: boardResponse.data } : current);
      setBoardAnnotations((current) => !current[sessionId] || annotationsResponse.data.revision >= current[sessionId].revision ? { ...current, [sessionId]: annotationsResponse.data } : current);
      feedback.success("Tablero sincronizado", "Se restauró la posición autoritativa sin crear una jugada nueva.");
    } catch {
      feedback.error("No se pudo sincronizar", "El aula debe estar abierta y tu matrícula debe estar activa.");
    } finally {
      setSynchronizingBoards((current) => ({ ...current, [sessionId]: false }));
    }
  };
  const submit = async (event: FormEvent, assignment: Assignment) => {
    event.preventDefault();
    if (submittingAssignments[assignment.id]) return;
    const answer = (answers[assignment.id] ?? assignment.sequenceMoves).trim();
    if (!answer) return;
    setSubmittingAssignments((current) => ({ ...current, [assignment.id]: true }));
    try {
      const result = (
        await apiClient.post<AssignmentAttempt>(
          "/learning/assignments/" + assignment.id + "/attempts",
          { answer },
        )
      ).data;
      setAnswers((current) => ({ ...current, [assignment.id]: "" }));
      await load();
      if (result.isCorrect)
      {
        feedback.success(
          "Ejercicio resuelto",
          "Respuesta correcta en el intento " +
            result.attemptNumber +
            ". Puntaje: " +
            result.score +
            ".",
        );
        window.setTimeout(() => setActiveAssignmentId((current) => current === assignment.id ? null : current), 1800);
      }
      else
        feedback.info(
          "Intento registrado",
          "La respuesta no es correcta. Quedan " +
            result.remainingAttempts +
            " intento(s). El tablero volvió a la posición inicial.",
        );
    } catch (error) {
      const code = apiErrorCode(error);
      if (code === "learning.assignment_progress_required" || code === "learning.assignment_answer_mismatch") {
        feedback.error("Secuencia no validada", "Realiza las jugadas en el tablero. Sólo se envían movimientos que el servidor validó como legales.");
      } else {
        feedback.error(
          "No se pudo registrar el intento",
          "Verifica el plazo, tus intentos disponibles y tu matrícula activa.",
        );
      }
    } finally {
      setSubmittingAssignments((current) => ({ ...current, [assignment.id]: false }));
    }
  };
  const collectPuzzleMove = async (
    assignment: Assignment,
    from: string,
    to: string,
    promotion: string | undefined,
    _revision: number,
    _fen: string,
  ) => {
    const result = (
      await apiClient.post<AssignmentProgress>(
        "/learning/assignments/" + assignment.id + "/progress/moves",
        { from, to, promotion: promotion ?? null, expectedRevision: _revision },
      )
    ).data;
    setAnswers((current) => ({ ...current, [assignment.id]: result.moves }));
    return { fen: result.currentFen, revision: result.revision };
  };
  const resetPuzzleProgress = async (assignment: Assignment) => {
    try {
      await apiClient.post(
        "/learning/assignments/" + assignment.id + "/progress/reset",
      );
      setAnswers((current) => ({ ...current, [assignment.id]: "" }));
      await load();
      feedback.success(
        "Ejercicio reiniciado",
        "Volviste a la posición inicial sin consumir un intento.",
      );
    } catch {
      feedback.error(
        "No se pudo reiniciar",
        "Verifica que sigas teniendo acceso a este ejercicio.",
      );
    }
  };
  const attendance = async (session: Session, action: "join" | "leave") => {
    try {
      if (action === "leave") await classroomConnection.current?.invoke("LeaveClassroomPresence", session.id).catch(() => undefined);
      await apiClient.post(
        "/learning/classroom-sessions/" + session.id + "/attendance/" + action,
      );
      await load();
      feedback.success(
        action === "join" ? "Ingreso registrado" : "Salida registrada",
        action === "join"
          ? "Tu asistencia fue registrada."
          : "Tu salida del aula fue registrada.",
      );
    } catch {
      feedback.error(
        "No se pudo actualizar tu asistencia",
        "El aula debe estar disponible y tu matrícula debe estar activa.",
      );
    }
  };
  const enterClassroom = async (session: Session, options?: { silent?: boolean }) => {
    let registered: AttendanceResponse | null = null;
    try {
      if (!session.joinedAtUtc) {
        registered = (await apiClient.post<AttendanceResponse>(
          "/learning/classroom-sessions/" + session.id + "/attendance/join",
        )).data;
        // La asistencia ya quedó confirmada por el backend. La recarga de la
        // proyección es reconciliación secundaria y no debe convertirla en un
        // error si coincide con una reconexión del hub.
        await load().catch(() => undefined);
        const joinedAtUtc = registered.joinedAtUtc ?? new Date().toISOString();
        setItems((current) => current.map((enrollment) => ({
          ...enrollment,
          sessions: enrollment.sessions.map((candidate) => candidate.id === session.id
            ? {
                ...candidate,
                joinedAtUtc,
                leftAtUtc: registered?.leftAtUtc ?? null,
                arrivalMinutes: registered?.arrivalMinutes ?? candidate.arrivalMinutes,
                arrivalStatus: registered?.arrivalStatus ?? candidate.arrivalStatus,
              }
            : candidate),
        })));
      }
    } catch (error) {
      feedback.error(
        "No se pudo ingresar al aula",
        classroomJoinFailureMessage(apiErrorCode(error), session),
      );
      return false;
    }

    // El efecto de conexión incorpora la presencia cuando observa la
    // asistencia persistida. Invocarlo aquí competía con el reinicio del hub
    // provocado por la actualización de `items` y mostraba un falso error.
    setActiveMeetingSessionId(session.id);
    if (registered && !registered.isNewRegistration) {
      feedback.info("En sesión", "Has regresado a la sesión.");
    } else if (registered?.arrivalStatus === "Late") {
      feedback.warning(
        "Tardanza",
        `Tu asistencia NO ha sido considerada por ingresar con ${registered.arrivalMinutes ?? 0} minutos de tardanza. Justifica tu tardanza de considerarlo necesario enviando un FUT.`,
      );
    } else if (!options?.silent) {
      feedback.success("Asistencia", "Asistencia registrada conforme.");
    }
    return true;
  };
  useEffect(() => {
    if (!classroomOnly || !enrollmentId) return;
    const enrollment = items.find((item) => item.enrollmentId === enrollmentId);
    const session = enrollment?.sessions.find((candidate) => candidate.status === "Open");
    if (enrollment && !enrollment.isFreeCourse && enrollment.availableSessions <= 0 && !session?.joinedAtUtc) return;
    if (!session || session.joinedAtUtc || session.leftAtUtc || automaticAttendanceSessions.current.has(session.id)) return;
    automaticAttendanceSessions.current.add(session.id);
    void enterClassroom(session, { silent: true }).then((entered) => {
      if (!entered) automaticAttendanceSessions.current.delete(session.id);
    });
  }, [classroomOnly, enrollmentId, items]);
  const loadMessages = async (sessionId: string) => {
    try {
      const rows = (
        await apiClient.get<ClassroomMessage[]>(
          "/learning/classroom-sessions/" + sessionId + "/messages",
        )
      ).data;
      setMessages((current) => ({ ...current, [sessionId]: mergeClassroomMessages(current[sessionId] ?? [], rows) }));
    } catch {
      feedback.error(
        "No se pudo cargar el chat",
        "Solo puedes consultar el chat de tus aulas con matrícula activa.",
      );
    }
  };
  const sendMessage = async (session: Session) => {
    const body = (messageDrafts[session.id] ?? "").trim();
    const attachmentFile = messageAttachments[session.id];
    if ((!body && !attachmentFile) || messageSends.current.has(session.id)) return;
    const fingerprint = `${body}\u0000${attachmentFile ? `${attachmentFile.name}:${attachmentFile.size}:${attachmentFile.lastModified}` : ""}`;
    const command = prepareClassroomMessageCommand(messageCommands.current[session.id], fingerprint);
    messageCommands.current[session.id] = command;
    messageSends.current.add(session.id);
    setSendingMessageSessions((current) => ({ ...current, [session.id]: true }));
    try {
      const attachment = attachmentFile ? await uploadClassroomChatAttachment(session.id, attachmentFile) : undefined;
      const message = (
        await apiClient.post<ClassroomMessage>(
          "/learning/classroom-sessions/" + session.id + "/messages",
          { body, commandId: command.commandId, attachmentKey: attachment?.key, attachmentFileName: attachment?.fileName, attachmentContentType: attachment?.contentType },
        )
      ).data;
      setMessages((current) => ({ ...current, [session.id]: mergeClassroomMessages(current[session.id] ?? [], [message]) }));
      setMessageDrafts((current) => ({ ...current, [session.id]: "" }));
      setMessageAttachments((current) => ({ ...current, [session.id]: undefined }));
      setMessageAttachmentInputVersions((current) => ({ ...current, [session.id]: (current[session.id] ?? 0) + 1 }));
      if (messageCommands.current[session.id]?.commandId === command.commandId) delete messageCommands.current[session.id];
    } catch {
      feedback.error(
        "No se pudo enviar el mensaje",
        "El aula debe estar abierta y tu matrícula debe estar activa.",
      );
    } finally {
      messageSends.current.delete(session.id);
      setSendingMessageSessions((current) => ({ ...current, [session.id]: false }));
    }
  };
  const completeSheet = async (sheetId: string) => {
    try {
      await apiClient.post("/learning/course-sheets/" + sheetId + "/complete");
      await load();
      feedback.success(
        "Progreso registrado",
        "La hoja fue marcada como completada.",
      );
    } catch {
      feedback.error(
        "No se pudo registrar el progreso",
        "La hoja debe pertenecer a un curso visible de tu matrícula activa.",
      );
    }
  };
  const submitHomework = async (enrollmentId: string, sheetId: string, file: File) => {
    try {
      const form = new FormData();
      form.append("file", file);
      await apiClient.post(`/learning/enrollments/${enrollmentId}/homework/${sheetId}/submission`, form, { headers: { "Content-Type": "multipart/form-data" } });
      await load();
      feedback.success("Tarea entregada", "El archivo quedó registrado con su fecha de entrega.");
    } catch { feedback.error("No se pudo entregar la tarea", "Verifica el formato, el tamaño y que la tarea no haya sido enviada antes."); }
  };
  const downloadPrivateFile = async (path: string, fileName: string) => {
    try {
      const response = await apiClient.get<Blob>(path, { responseType: "blob" });
      const url = URL.createObjectURL(response.data);
      const link = document.createElement("a");
      link.href = url;
      link.download = fileName;
      link.click();
      window.setTimeout(() => URL.revokeObjectURL(url), 60_000);
    } catch { feedback.error("No se pudo descargar el archivo", "Verifica tu matrícula y vuelve a intentarlo."); }
  };
  const submitSheetResponse = async (enrollmentId: string, sheetId: string, optionIds: string[], elapsedSeconds: number) => {
    try {
      const { data } = await apiClient.post<SheetResult>(`/learning/course-sheets/${sheetId}/responses`, { optionIds, elapsedSeconds, enrollmentId });
      await load();
      if (data.isCorrect) feedback.success("Respuesta correcta", `Obtuviste ${data.score} punto(s). La hoja quedó completada.`);
      else feedback.info("Respuesta incorrecta", "El resultado fue registrado y la pregunta quedó finalizada.");
    } catch { feedback.error("No se pudo registrar la respuesta", "Verifica las opciones y el tiempo disponible de la actividad."); }
  };
  const startEvaluation = async (targetEnrollmentId: string, activityId: string) => {
    try {
      await apiClient.post(`/learning/enrollments/${targetEnrollmentId}/activities/${activityId}/evaluation/start`);
      await load();
      feedback.success("Evaluación iniciada", "Ya puedes responder las preguntas. La fecha de inicio quedó registrada.");
    } catch { feedback.error("No se pudo iniciar la evaluación", "Verifica que la evaluación esté habilitada y tu matrícula continúe activa."); }
  };
  const finishEvaluation = async (targetEnrollmentId: string, activityId: string) => {
    try {
      await apiClient.post(`/learning/enrollments/${targetEnrollmentId}/activities/${activityId}/evaluation/finish`);
      await load();
      feedback.success("Evaluación finalizada", "Las respuestas quedaron cerradas y ya no pueden modificarse.");
    } catch { feedback.error("No se pudo finalizar la evaluación", "La evaluación debe estar iniciada y disponible para tu matrícula."); }
  };
  const enroll = async (offering: PublicOffering) => {
    if (enrollingOfferingId) return;
    const confirmed = await feedback.confirm(
      "¿Unirte a este grupo?",
      `Registrarás tu matrícula en ${offering.offeringName}. Las condiciones de pago se aplicarán antes de habilitar el aula cuando corresponda.`,
      { confirmLabel: "Registrar matrícula", cancelLabel: "Volver" },
    );
    if (!confirmed) return;
    setEnrollingOfferingId(offering.offeringId);
    try {
      const result = (
        await apiClient.post<EnrollmentReceipt>(
          "/learning/academy-offerings/" + offering.offeringId + "/enroll",
        )
      ).data;
      await load();
      feedback.success(
        result.status === "Active"
          ? "Matrícula activada"
          : "Matrícula registrada",
        result.status === "Active"
          ? "Tu acceso y sesiones ya están disponibles."
          : "La inscripción queda pendiente. Abre Mis pagos desde tu cuenta para enviar la referencia.",
      );
    } catch {
      feedback.error(
        "No se pudo registrar la matrícula",
        "La oferta debe seguir pública y disponible; propietarios y docentes asignados no pueden inscribirse como alumnos.",
      );
    } finally {
      setEnrollingOfferingId(null);
    }
  };
  const cancelEnrollment = async (offeringId: string) => {
    setCancellingEnrollment(true);
    try {
      await apiClient.post(
        `/learning/academy-offerings/${offeringId}/cancel-enrollment`,
      );
      await load();
      setCancellationTarget(null);
      feedback.success(
        "Matrícula cancelada",
        "Tu cupo fue liberado y tu historial se conservó.",
      );
    } catch {
      feedback.error(
        "No se pudo cancelar la matrícula",
        "Solo puedes retirarte antes del inicio y sin asistencias registradas.",
      );
    } finally {
      setCancellingEnrollment(false);
    }
  };

  // The directory is academy-based, while available enrollments remain
  // offer-based. This preserves legacy discovery without inventing academy
  // membership from an enrollment.
  const selectedOffering = useMemo(() => {
    const offeringId = searchParams.get("oferta");
    return offeringId ? catalog.find((offering) => offering.offeringId === offeringId) : undefined;
  }, [catalog, searchParams]);
  const academies = useMemo(() => {
    const listed = publicAcademies.map((academy) => ({
      id: academy.academyId,
      name: academy.name,
      description: academy.description,
      logoPath: academy.logoPath,
      openOfferingCount: academy.openOfferingCount,
      availableSeatCount: academy.availableSeatCount,
      offerings: catalog.filter((offering) => offering.academyId === academy.academyId),
    }));
    if (!selectedOffering || listed.some((academy) => academy.id === selectedOffering.academyId)) return listed;
    return [...listed, {
      id: selectedOffering.academyId,
      name: selectedOffering.academyName,
      description: selectedOffering.academyDescription,
      logoPath: selectedOffering.academyLogoPath,
      openOfferingCount: 1,
      availableSeatCount: selectedOffering.capacity > 0 ? Math.max(0, selectedOffering.capacity - selectedOffering.enrolledCount) : 0,
      offerings: [selectedOffering],
    }];
  }, [catalog, publicAcademies, selectedOffering]);
  const enrolledAcademyIds = useMemo(() => new Set(
    items.map((item) => item.academyId).filter(Boolean),
  ), [items]);
  const enrolledAcademyNames = useMemo(() => new Set(
    items.map((item) => item.academyName.trim().toLocaleLowerCase()),
  ), [items]);
  const visibleAcademies = useMemo(() => academies.filter((academy) =>
    selectedOffering?.academyId === academy.id
    || (!enrolledAcademyIds.has(academy.id) && !enrolledAcademyNames.has(academy.name.trim().toLocaleLowerCase())),
  ), [academies, enrolledAcademyIds, enrolledAcademyNames, selectedOffering]);
  const searchAcademies = (page = 1) => {
    setSearchParams((current) => {
      const next = new URLSearchParams(current);
      const search = academySearch.trim();
      if (search) next.set("buscar", search);
      else next.delete("buscar");
      if (page > 1) next.set("pagina", String(page));
      else next.delete("pagina");
      return next;
    });
  };
  const clearAcademySearch = () => {
    setSearchParams((current) => {
      const next = new URLSearchParams(current);
      next.delete("buscar");
      next.delete("pagina");
      return next;
    });
  };
  const myAcademies = Array.from(new Map([
    ...items.map((item) => [item.academyId || item.academyName, {
      academyId: item.academyId,
      academyName: item.academyName,
      academyDescription: item.academyDescription ?? "",
      academyLogoPath: item.academyLogoPath,
      joinedAtUtc: "",
      relationship: "Member" as const,
    }] as const),
    ...academyMemberships.map((membership) => [membership.academyId, membership] as const),
  ]).values());
  const myAcademyCount = myAcademies.length;
  const myCourseCount = items.length + teacherGroups.length;
  const visibleEnrollments = classroomOnly
    ? items.filter((item) => item.enrollmentId === enrollmentId)
    : items;
  const enrollmentsByOffering = useMemo(() => new Map(items.map((item) => [item.offeringId, item])), [items]);
  const selectedEnrollment = selectedOffering ? enrollmentsByOffering.get(selectedOffering.offeringId) : undefined;
  const moveAcademyCarousel = (direction: -1 | 1) => {
    academyCarouselRef.current?.scrollBy({
      left: direction * Math.max(260, academyCarouselRef.current.clientWidth * 0.82),
      behavior: "smooth",
    });
  };
  const moveCoursesCarousel = (direction: -1 | 1) => {
    coursesCarouselRef.current?.scrollBy({
      left: direction * Math.max(260, coursesCarouselRef.current.clientWidth * 0.82),
      behavior: "smooth",
    });
  };

  const activeExerciseContext = classroomOnly && activeAssignmentId
    ? visibleEnrollments.flatMap((item) => item.sessions.map((session) => ({ item, session, assignment: session.assignments.find((candidate) => candidate.id === activeAssignmentId) })))
        .find((candidate) => candidate.assignment !== undefined)
    : undefined;
  const activeExerciseAssignment = activeExerciseContext?.assignment;
  const activeExerciseDeadline = activeExerciseContext?.assignment
    ? classroomAssignmentDeadline(activeExerciseContext.assignment.dueAtUtc, assignmentClock, activeExerciseContext.assignment.startsAtUtc)
    : undefined;
  const activeExerciseFinished = Boolean(
    activeExerciseContext?.assignment &&
    (activeExerciseContext.assignment.isCompleted ||
      activeExerciseDeadline?.isExpired ||
      activeExerciseContext.assignment.attemptCount >= activeExerciseContext.assignment.maximumAttempts),
  );

  useEffect(() => {
    if (!classroomOnly || loading || items.length === 0 || activeAssignmentId || exerciseRestoreAttempted.current) return;
    exerciseRestoreAttempted.current = true;
    const resumable = items
      .flatMap((item) => item.sessions)
      .flatMap((session) => session.assignments)
      .find((assignment) => assignment.sequenceMoves && !assignment.isCompleted && assignment.attemptCount < assignment.maximumAttempts);
    if (resumable) setActiveAssignmentId(resumable.id);
  }, [activeAssignmentId, classroomOnly, items, loading]);
  useEffect(() => {
    if (!classroomOnly || loading || !activeAssignmentId || activeExerciseContext) return;
    setActiveAssignmentId(null);
  }, [activeAssignmentId, activeExerciseContext, classroomOnly, loading]);
  useEffect(() => {
    if (!activeExerciseFinished || !activeAssignmentId) return;
    const timer = window.setTimeout(
      () => setActiveAssignmentId((current) => current === activeAssignmentId ? null : current),
      1800,
    );
    return () => window.clearTimeout(timer);
  }, [activeAssignmentId, activeExerciseFinished]);

  return (
    <div className={`workspace-page academy-page${classroomOnly ? " academy-classroom-page" : ""}`}>
      <div className={`page-container${classroomOnly ? " academy-classroom-container" : ""}`}>
        {!classroomOnly && <section className="academy-hub" aria-labelledby="academy-hub-title">
          <header className="academy-hub-heading">
            <h1 id="academy-hub-title">Academias</h1>
            <p>Encuentra y gestiona tus academias de ajedrez.</p>
          </header>
          <section className="academy-hub-section academy-memberships" aria-labelledby="my-academies-title">
              <div className="academy-section-title">
                <div>
                  <h2 id="my-academies-title"><FontAwesomeIcon icon={faGraduationCap} /> Mis academias</h2>
                  <p>Academias a las que perteneces como miembro, propietario o alumno.</p>
                </div>
                <div className="academy-membership-tools">
                  <span className="academy-count" aria-label={`${myAcademyCount} academias`}>{myAcademyCount}</span>
                  {myAcademyCount > 2 && <button className="academy-carousel-button" type="button" aria-label="Academias anteriores" onClick={() => moveAcademyCarousel(-1)}>‹</button>}
                  {myAcademyCount > 2 && <button className="academy-carousel-button" type="button" aria-label="Siguientes academias" onClick={() => moveAcademyCarousel(1)}>›</button>}
                </div>
              </div>
              {!auth.user ? <div className="academy-membership-empty"><FontAwesomeIcon icon={faGraduationCap} /><strong>Inicia sesión para ver tus academias</strong><Link className="button button-green button-small" to="/login" state={{ from: "/academias" }}>Iniciar sesión</Link></div>
                : loading ? <div className="academy-membership-empty" aria-live="polite">Cargando tus academias…</div>
                : myAcademyCount === 0 ? <div className="academy-membership-empty"><FontAwesomeIcon icon={faGraduationCap} /><strong>Aún no perteneces a ninguna academia</strong></div>
                : <div className={`academy-carousel${myAcademyCount <= 2 ? " academy-carousel-contained" : ""}`} ref={academyCarouselRef}>
                  {myAcademies.map((membership) => {
                    const academyLogo = managedAcademyMediaPath(membership.academyId, "logo", membership.academyLogoPath);
                    return <article className="academy-membership-card" key={`membership-${membership.academyId}`}>
                      <div className="academy-membership-media"><AcademyLogo path={academyLogo} name={membership.academyName} /></div>
                      <span className="tag green"><FontAwesomeIcon icon={faSchool} /> {membership.academyName}</span>
                      <h3>{membership.academyName}</h3>
                      <p>{membership.academyDescription || "Explora sus cursos, grupos y actividades públicas."}</p>
                      <small>{membership.relationship === "Owner" ? "Propietario de la academia" : "Miembro de la academia"}</small>
                      <div className="academy-membership-actions"><Link className="button button-green button-small" to={`/academias/${membership.academyId}`}>Ver detalle</Link></div>
                    </article>;
                  })}
                </div>}
            </section>
          {auth.user && <section className="academy-hub-section academy-memberships academy-student-courses" aria-labelledby="my-courses-title">
              <div className="academy-section-title">
                <div>
                  <h2 id="my-courses-title"><FontAwesomeIcon icon={faBookOpen} /> Mis cursos</h2>
                  <p>Cursos en los que participas como alumno o docente y accesos a sus aulas.</p>
                </div>
                <div className="academy-membership-tools">
                  <span className="academy-count" aria-label={`${myCourseCount} cursos`}>{myCourseCount}</span>
                  {myCourseCount > 2 && <button className="academy-carousel-button" type="button" aria-label="Cursos anteriores" onClick={() => moveCoursesCarousel(-1)}>‹</button>}
                  {myCourseCount > 2 && <button className="academy-carousel-button" type="button" aria-label="Siguientes cursos" onClick={() => moveCoursesCarousel(1)}>›</button>}
                </div>
              </div>
              {teacherGroupsFailed && <div className="academy-course-warning" role="status"><span>No se pudieron cargar todos tus cursos como docente.</span><button className="button button-ghost button-small" type="button" onClick={() => void loadTeacherGroups()}>Reintentar</button></div>}
              {loading || teacherGroupsLoading ? <div className="academy-membership-empty" aria-live="polite">Cargando tus cursos…</div>
                : myCourseCount === 0 ? <div className="academy-membership-empty"><FontAwesomeIcon icon={faBookOpen} /><strong>Aún no tienes cursos asignados o inscritos</strong></div>
                : <div className={`academy-carousel${myCourseCount <= 2 ? " academy-carousel-contained" : ""}`} ref={coursesCarouselRef}>
                  {teacherGroups.map((group) => {
                    const orderedSessions = [...group.sessions].sort((left, right) => Date.parse(left.startsAtUtc) - Date.parse(right.startsAtUtc));
                    const classroom = orderedSessions.find((session) => session.status === "Open") ?? orderedSessions.find((session) => session.status === "Scheduled") ?? orderedSessions[0];
                    const freeClassroomPending = group.classroomMode === "Free" && group.classroomAvailableFromUtc && Date.parse(group.classroomAvailableFromUtc) > Date.now();
                    const groupConfigurationPath = `/admin/aula-virtual/configurar?academyId=${encodeURIComponent(group.academyId)}&courseId=${encodeURIComponent(group.courseId)}&offeringId=${encodeURIComponent(group.offeringId)}&returnTo=${encodeURIComponent("/academias")}#configuracion-aula`;
                    return <article className="academy-membership-card" key={`teacher-${group.offeringId}`}>
                      <div className="academy-membership-media"><AcademyLogo name={group.academyName} /></div>
                      <span className="tag green"><FontAwesomeIcon icon={faSchool} /> {group.academyName}</span>
                      <h3>{group.courseName}</h3>
                      <p>{group.offeringDescription || group.offeringName}</p>
                      <small>Docente · {group.offeringName} · {group.classroomMode === "Free" ? "Acceso libre" : `${group.sessions.length} de ${group.sessionCount} sesión(es) programada(s)`}</small>
                      {classroom
                        ? <p>Próxima aula: {formatClassroomDateTime(classroom.startsAtUtc, timeZone)} · {classroom.status === "Open" ? "Abierta" : classroom.status}</p>
                        : <p>Aún no hay sesiones de aula programadas para este grupo.</p>}
                      <div className="academy-membership-actions">
                        {classroom
                          ? freeClassroomPending
                            ? <button className="button button-ghost button-small" type="button" disabled>Disponible desde {formatClassroomDateTime(group.classroomAvailableFromUtc!, timeZone)}</button>
                            : <Link className="button button-green button-small" to={classroomPathWithReturn(`/docente/aula/${classroom.id}`, academySourcePath)} target="_blank" rel="noopener noreferrer">{classroom.status === "Open" ? "Entrar al aula" : "Abrir aula"}</Link>
                          : !canConfigureTeachingGroups && <button className="button button-ghost button-small" type="button" disabled>Sin aula programada</button>}
                        {canConfigureTeachingGroups && <Link className={`button button-small ${classroom ? "button-ghost" : "button-green"}`} to={groupConfigurationPath}>{classroom ? "Configurar grupo" : "Programar aula"}</Link>}
                      </div>
                    </article>;
                  })}
                  {items.map((item) => {
                    const academyLogo = managedAcademyMediaPath(item.academyId, "logo", item.academyLogoPath);
                    const openClassroom = item.sessions.find((session) => session.status === "Open");
                    return (
                    <article className="academy-membership-card" key={item.enrollmentId}>
                      <div className="academy-membership-media"><AcademyLogo path={academyLogo} name={item.academyName} /></div>
                      <span className="tag green"><FontAwesomeIcon icon={faSchool} /> {item.academyName}</span>
                      <h3>{item.courseName}</h3>
                      <p>{item.academyDescription || "Continúa tu aprendizaje, revisa actividades y participa con tu comunidad."}</p>
                      <small>Alumno · {item.offeringName} · {item.availableSessions} sesión(es) disponible(s)</small>
                      <div className="academy-membership-actions">{openClassroom ? <Link className="button button-green button-small" to={classroomPathWithReturn(`/academias/aula/${item.enrollmentId}`, academySourcePath)} target="_blank" rel="noopener noreferrer">Entrar al aula</Link> : <button className="button button-ghost button-small" type="button" disabled title="El docente todavía no ha iniciado la clase">Esperando al docente</button>}<button type="button" className="button button-ghost button-small" onClick={() => setCancellationTarget(item)}>Salir del curso</button></div>
                    </article>
                    );
                  })}
                </div>}
            </section>}
          <section className="academy-hub-section academy-directory" aria-labelledby="academy-directory-title">
            <div className="academy-section-title">
              <div>
                <h2 id="academy-directory-title"><FontAwesomeIcon icon={faMagnifyingGlass} /> Buscar academias</h2>
              </div>
            </div>
            <label className="academy-search">
              <span className="sr-only">Buscar por nombre de academia</span>
              <input value={academySearch} onChange={(event) => setAcademySearch(event.target.value)} onKeyDown={(event) => { if (event.key === "Enter") { event.preventDefault(); void searchAcademies(); } }} placeholder="Buscar por nombre de academia..." />
              <button className="button button-green button-small" type="button" onClick={() => void searchAcademies()}>Buscar</button>
              {requestedAcademySearch && <button className="button button-ghost button-small" type="button" onClick={clearAcademySearch}>Limpiar búsqueda</button>}
            </label>
            {searchParams.get("oferta") && (selectedOffering
              ? <div className="academy-offering-selection" role="status">{selectedEnrollment
                ? <><strong>Ya estás inscrito:</strong> {selectedOffering.courseName} · {selectedOffering.offeringName}. Puedes continuar en tu aula.</>
                : <><strong>Oferta seleccionada:</strong> {selectedOffering.courseName} · {selectedOffering.offeringName}. Revisa los datos y continúa con tu inscripción.</>}</div>
              : <div className="academy-offering-selection academy-offering-selection-warning" role="status">La oferta seleccionada ya no está disponible públicamente.</div>)}
            {academyDirectoryLoading ? <div className="academy-directory-empty" role="status">Cargando academias…</div>
              : academyDirectoryFailed ? <div className="academy-directory-empty" role="status"><p>No se pudo cargar el directorio de academias.</p><button className="button button-ghost button-small" type="button" onClick={() => void loadAcademyDirectory(requestedAcademyPage, requestedAcademySearch)}>Reintentar</button></div>
              : visibleAcademies.length === 0 ? <div className="academy-directory-empty">{requestedAcademySearch ? <>No encontramos academias para <strong>“{requestedAcademySearch}”</strong>. <button className="button button-ghost button-small" type="button" onClick={clearAcademySearch}>Ver todas</button></> : "Aún no hay academias públicas disponibles."}</div> : <div className="academy-directory-grid">
              {visibleAcademies.map((academy) => {
                const logoPath = managedAcademyMediaPath(academy.id, "logo", academy.logoPath);
                const firstOffering = academy.offerings[0];
                const offeringForAction = selectedOffering?.academyId === academy.id ? selectedOffering : firstOffering;
                const existingEnrollment = offeringForAction ? enrollmentsByOffering.get(offeringForAction.offeringId) : undefined;
                const full = offeringForAction !== undefined && offeringForAction.capacity > 0 && offeringForAction.enrolledCount >= offeringForAction.capacity;
                return <article className={`academy-directory-card${selectedOffering?.academyId === academy.id ? " academy-directory-card-selected" : ""}`} key={academy.id}>
                  <div className="academy-directory-media"><AcademyLogo path={logoPath} name={academy.name} /></div>
                  <div className="academy-directory-copy"><h3>{academy.name}</h3><p>{academy.description || "Continúa tu aprendizaje, revisa sus cursos y aulas disponibles."}</p></div>
                  <div className="academy-directory-actions">
                    <Link to={{ pathname: `/academias/${academy.id}`, search: searchParams.toString() ? `?${searchParams}` : "" }} className="button button-ghost button-small">Ver</Link>
                    {!offeringForAction ? <Link to={`/academias/${academy.id}`} className="button button-green button-small">Unirse</Link>
                    : !auth.user ? <Link to="/login" state={{ from: `/academias?oferta=${offeringForAction.offeringId}` }} className="button button-green button-small">Unirse</Link>
                      : existingEnrollment ? <Link to={classroomPathWithReturn(`/academias/aula/${existingEnrollment.enrollmentId}`, academySourcePath)} target="_blank" rel="noopener noreferrer" className="button button-green button-small">Ver mi aula</Link>
                      : full ? <button type="button" className="button button-ghost button-small" disabled>Cupo completo</button>
                      : <button type="button" className="button button-green button-small" disabled={enrollingOfferingId === offeringForAction.offeringId} onClick={() => void enroll(offeringForAction)}>{enrollingOfferingId === offeringForAction.offeringId ? "Registrando…" : "Unirse"}</button>}
                  </div>
                </article>;
              })}
            </div>}
            {academyDirectory.totalCount > 0 && <nav className="academy-directory-pagination" aria-label="Paginación de academias"><span>{academyDirectory.totalCount} academias disponibles</span>{academyDirectory.totalPages > 1 && <div><button className="button button-small button-ghost" type="button" disabled={academyDirectory.page === 1} onClick={() => void searchAcademies(academyDirectory.page - 1)}>Anterior</button><strong>Página {academyDirectory.page} de {academyDirectory.totalPages}</strong><button className="button button-small button-ghost" type="button" disabled={academyDirectory.page === academyDirectory.totalPages} onClick={() => void searchAcademies(academyDirectory.page + 1)}>Siguiente</button></div>}</nav>}
          </section>
          {auth.user && <p className="academy-management-link">{canAccessBackoffice(auth.user.roles)
            ? <>¿Quieres gestionar tus academias o clases? <Link to="/admin">Ir al Backoffice</Link>.</>
            : <>¿Quieres enseñar y gestionar tu propia academia? <Link to="/admin/mi-gestion?crear=academia">Crear mi academia</Link>.</>}</p>}
        </section>}
        {classroomOnly && !auth.user && (
          <div className="empty-state academy-empty">
            <FontAwesomeIcon icon={faGraduationCap} />
            <h3>Inicia sesión para ver tus cursos</h3>
            <p>
              Tu formación, aulas y ejercicios asignados aparecerán aquí al
              activar una matrícula.
            </p>
            <Link to="/login" className="button button-green">
              Iniciar sesión
            </Link>
          </div>
        )}
        {classroomOnly && auth.user && loadFailure && (
          <div className="empty-state academy-empty">
            <FontAwesomeIcon icon={faSchool} />
            <h3>{loadFailure === "denied" ? "Acceso al aula no disponible" : "No se pudo validar el acceso al aula"}</h3>
            <p>{loadFailure === "denied" ? "Tu cuenta ya no tiene una matrícula autorizada para esta aula." : "Inténtalo nuevamente al recuperar la conexión."}</p>
            {loadFailure === "unavailable" && <button className="button button-green" type="button" onClick={() => void load().catch(() => undefined)}>Reintentar</button>}
          </div>
        )}
        {classroomOnly && auth.user && !loadFailure && loading && visibleEnrollments.length === 0 && (
          <div className="empty-state academy-empty" aria-live="polite">
            <FontAwesomeIcon icon={faGraduationCap} />
            <h3>Cargando tus cursos…</h3>
            <p>Estamos recuperando tus sesiones, contenido y tareas.</p>
          </div>
        )}
        {classroomOnly && auth.user && !loadFailure && !loading && visibleEnrollments.length === 0 && (
          <div className="empty-state academy-empty">
            <FontAwesomeIcon icon={faGraduationCap} />
            <h3>{classroomOnly ? "No se encontró esta aula" : "Aún no tienes cursos activos"}</h3>
            <p>
              {classroomOnly
                ? "Verifica que la matrícula siga activa o vuelve a tus academias."
                : "Cuando tu matrícula esté activa, verás aquí sesiones y tareas."}
            </p>
            {classroomOnly && <Link className="button button-green" to={classroomReturnTo}>Volver</Link>}
          </div>
        )}
        {classroomOnly && visibleEnrollments.map((item) => {
          const openSession = item.sessions.find((session) => session.status === "Open");
          const closedSession = item.sessions.find((session) => session.status === "Closed");
          if (item.sessions.length > 0 && !openSession && !closedSession) {
            return <section key={item.enrollmentId} className="academy-classroom-access-gate" role="status" aria-live="polite">
              <FontAwesomeIcon icon={faGraduationCap} />
              <span>ACCESO AL AULA</span>
              <h2>Esperando al docente</h2>
              <p>La clase todavía no ha sido iniciada. Esta pantalla se actualizará automáticamente cuando el docente abra el aula.</p>
              <Link className="button button-ghost" to={classroomReturnTo}>Volver a academias</Link>
            </section>;
          }
          if (openSession && !openSession.joinedAtUtc && !item.isFreeCourse && item.availableSessions <= 0) {
            return <section key={item.enrollmentId} className="academy-classroom-access-gate" role="status" aria-live="polite">
              <FontAwesomeIcon icon={faGraduationCap} />
              <span>ACCESO AL AULA</span>
              <h2>Sin sesiones disponibles</h2>
              <p>No cuenta con sesiones disponibles para este grupo. Por favor, comuníquese con soporte.</p>
              <Link className="button button-ghost" to={classroomReturnTo}>Volver a academias</Link>
            </section>;
          }
          if (openSession && (!openSession.joinedAtUtc || openSession.leftAtUtc)) {
            return <section key={item.enrollmentId} className="academy-classroom-access-gate" role="status" aria-live="polite">
              <FontAwesomeIcon icon={faGraduationCap} />
              <span>CLASE INICIADA</span>
              <h2>Registrando tu asistencia…</h2>
              <p>Estamos confirmando tu ingreso antes de habilitar el aula y conectarte con el docente.</p>
            </section>;
          }
          return (
          <section
            key={item.enrollmentId}
            id={`academy-enrollment-${item.enrollmentId}`}
            className={`highlight-card academy-classroom-shell${classroomMenuPanels[item.enrollmentId] === true ? " is-menu-open" : ""}${classroomLiveBars[item.enrollmentId] === true ? " is-live-open" : ""}`}
            style={{ marginBottom: "1.25rem" }}
          >
            {Object.values(starCelebrations).find((event) => item.sessions.some((session) => session.id === event.classroomSessionId)) && (() => {
              const event = Object.values(starCelebrations).find((candidate) => item.sessions.some((session) => session.id === candidate.classroomSessionId))!;
              return <div key={event.grantedAtUtc} className="classroom-star-celebration" role="status">
                <FontAwesomeIcon icon={faStar} />
                <span>{event.studentUserId === auth.user?.userId ? "¡El docente te otorgó una estrella!" : "El docente otorgó una estrella"}</span>
              </div>;
            })()}
            <div className="academy-classroom-course-header">
            <Link className="academy-classroom-back" to={classroomReturnTo} title="Volver" aria-label="Volver"><FontAwesomeIcon className="academy-classroom-back-icon" aria-hidden="true" icon={faArrowLeft} /><span>Volver</span></Link>
            <button className="academy-classroom-responsive-toggle" type="button" aria-label="Mostrar u ocultar contenido del curso" aria-controls={`academy-classroom-sidebar-${item.enrollmentId}`} aria-expanded={classroomMenuPanels[item.enrollmentId] === true} onClick={() => { const nextOpen = classroomMenuPanels[item.enrollmentId] !== true; setClassroomMenuPanels((current) => ({ ...current, [item.enrollmentId]: nextOpen })); if (nextOpen) setClassroomLiveBars((current) => ({ ...current, [item.enrollmentId]: false })); }}><FontAwesomeIcon aria-hidden="true" icon={faBars} /></button>
            <button className="academy-classroom-responsive-toggle" type="button" aria-label="Mostrar u ocultar chat del aula" aria-expanded={classroomLiveBars[item.enrollmentId] === true} onClick={() => { const nextOpen = classroomLiveBars[item.enrollmentId] !== true; setClassroomLiveBars((current) => ({ ...current, [item.enrollmentId]: nextOpen })); if (nextOpen) setClassroomMenuPanels((current) => ({ ...current, [item.enrollmentId]: false })); }}><FontAwesomeIcon aria-hidden="true" icon={faComments} /></button>
            <span className="academy-classroom-course-label">Curso:</span>
            <h2>{item.courseName}</h2>
            <p>
              {item.academyName} · {item.offeringName} · {item.isFreeCourse
                ? "Curso gratuito"
                : `Sesiones disponibles: ${item.availableSessions}`}
            </p>
            <button
              className="button button-ghost button-small"
              type="button"
              onClick={() => setCancellationTarget(item)}
            >
              Retirarme del curso
            </button>
            </div>
            <aside id={`academy-classroom-sidebar-${item.enrollmentId}`} className="academy-classroom-sidebar">
              {(() => { const workspaceSession = classroomSessionForWorkspace(item.sessions); const firstActivity = allCourseActivities(item.content)[0]; return <CourseContentNavigation content={item.content} selectedActivityId={workspaceSession ? selectedActivities[workspaceSession.id] ?? firstActivity?.id : firstActivity?.id} onSelect={(activity) => { if (!workspaceSession) return; setSelectedActivities((current) => ({ ...current, [workspaceSession.id]: activity.id })); setClassroomMenuPanels((current) => ({ ...current, [item.enrollmentId]: false })); if (getCourseActivityType(activity.activityType).tool === "board") void showBoard(workspaceSession.id); }} />; })()}
            </aside>
            {!classroomSessionForWorkspace(item.sessions) && allCourseActivities(item.content)[0] && <section className="academy-classroom-activity-view academy-classroom-activity-without-session">
              <CourseContent enrollmentId={item.enrollmentId} content={item.content} selectedActivityId={allCourseActivities(item.content)[0].id} onComplete={completeSheet} onAnswer={submitSheetResponse} onStartEvaluation={startEvaluation} onFinishEvaluation={finishEvaluation} onSubmitHomework={submitHomework} onDownloadMaterial={(sheetId, fileName) => downloadPrivateFile(`/learning/course-sheets/${sheetId}/material`, fileName)} onDownloadHomework={(submissionId, fileName) => downloadPrivateFile(`/learning/homework-submissions/${submissionId}/file`, fileName)} />
            </section>}
            <section
              className="academy-session-calendar academy-classroom-workspace"
              aria-label={`Calendario de sesiones de ${item.courseName}`}
            >
              <h3>Calendario de sesiones</h3>
              <p>Consulta el orden de tus aulas y entra cuando la sesión esté abierta. Horario mostrado en {timeZone}.</p>
              <div className="home-two-columns">
              {[classroomSessionForWorkspace(item.sessions)]
                .filter((session): session is Session => Boolean(session))
                .map((session) => {
                const hasSessionAccess = item.isFreeCourse === true || item.availableSessions > 0 || Boolean(session.joinedAtUtc);
                const selectedActivity = allCourseActivities(item.content).find(activity => activity.id === selectedActivities[session.id]) ?? allCourseActivities(item.content)[0];
                const selectedActivityIsBoard = !selectedActivity || getCourseActivityType(selectedActivity.activityType).tool === "board";
                return <article key={session.id} className="feature-card blue academy-classroom-session">
                  <div className="academy-classroom-session-meta">
                  <span>
                    <FontAwesomeIcon icon={faCalendarDays} />
                  </span>
                  <h3>{formatClassroomDateTime(session.startsAtUtc, timeZone)}</h3>
                  <p>
                    Estado: {session.status}. Finaliza{" "}
                    {formatClassroomDateTime(session.endsAtUtc, timeZone)}.
                  </p>
                  {session.status === "Closed" && <p className="status-copy" role="status">Esta sesión ya finalizó. Puedes consultar el contenido y el registro disponible.</p>}
                  {session.status === "Cancelled" && <p className="status-copy" role="status">Esta sesión fue cancelada y ya no admite ingreso.</p>}
                  {item.classroomMode !== "Free" && sessionStartReminder(session.startsAtUtc) && (
                    <p className="status-copy">{sessionStartReminder(session.startsAtUtc)}</p>
                  )}
                  {session.status === "Open" && !session.joinedAtUtc && !hasSessionAccess && (
                    <p className="status-copy" role="status">No cuenta con sesiones disponibles para este grupo. Por favor, comuníquese con soporte.</p>
                  )}
                  {session.status === "Open" && !session.joinedAtUtc && hasSessionAccess && (
                    <button
                      className="button button-green button-small"
                      type="button"
                      onClick={() => void enterClassroom(session)}
                    >
                      Ingresar al aula
                    </button>
                  )}
                  {session.status === "Open" &&
                    session.joinedAtUtc &&
                    !session.leftAtUtc &&
                    classroomMeetingUrl(session) && (
                      <button className="button button-green button-small" type="button" onClick={() => void enterClassroom(session)}>Ingresar al aula</button>
                    )}
                  {session.joinedAtUtc && !session.leftAtUtc && (
                    <button
                      className="button button-ghost button-small"
                      type="button"
                      onClick={() => void attendance(session, "leave")}
                    >
                      Registrar salida
                    </button>
                  )}
                  {session.joinedAtUtc && (
                    <p>
                      Ingreso: {formatClassroomDateTime(session.joinedAtUtc, timeZone)}
                      {" · " + classroomArrivalStatus(session.joinedAtUtc, session.startsAtUtc, session.arrivalMinutes, session.arrivalStatus)}
                      {session.leftAtUtc
                        ? " · Salida: " +
                          formatClassroomDateTime(session.leftAtUtc, timeZone)
                        : ""}
                    </p>
                  )}
                  </div>
                  {classroomOnly && (() => {
                    const classroomActive = session.status === "Open" && Boolean(session.joinedAtUtc) && !session.leftAtUtc;
                    return <nav className="academy-classroom-toolbar" aria-label="Herramientas del aula del alumno">
                      <div className="academy-classroom-tool-tabs" role="tablist" aria-label="Grupos de herramientas del alumno">
                        <button type="button" role="tab" aria-selected="true" className="is-active">Sesión</button>
                      </div>
                      <div className="academy-classroom-tool-group is-active" role="tabpanel">
                        <button type="button" disabled={!classroomActive} title={classroomActive ? "Solicitar participación al docente" : "Ingresa al aula para solicitar participación"} onClick={() => void raiseHand(session.id)}><FontAwesomeIcon icon={faHand} /><span>Solicitar</span></button>
                        {boards[session.id] && <button type="button" title="Girar tablero" onClick={() => void rotateStudentBoard(session.id)}><FontAwesomeIcon icon={faRotate} /><span>Girar</span></button>}
                        <button type="button" aria-pressed={meetingMicrophones[session.id] === true} disabled={!classroomActive || microphoneAuthorizations[session.id] !== true} title={microphoneAuthorizations[session.id] === true ? (meetingMicrophones[session.id] === true ? "Desactivar micrófono" : "Activar micrófono") : "El docente debe autorizar tu micrófono"} onClick={() => toggleClassroomMicrophone(session.id)}><FontAwesomeIcon icon={meetingMicrophones[session.id] === true ? faMicrophone : faMicrophoneSlash} /><span>{meetingMicrophones[session.id] === true ? "Silenciar" : "Micrófono"}</span></button>
                        {session.transmissionActive && <>
                          <button type="button" disabled title="La cámara se controla dentro de Jitsi"><FontAwesomeIcon icon={faVideo} /><span>Cámara</span></button>
                          <button type="button" disabled title="La pantalla se controla dentro de Jitsi"><FontAwesomeIcon icon={faDesktop} /><span>Pantalla</span></button>
                          <button type="button" disabled={!classroomActive || !classroomMeetingUrl(session)} title="Expandir o contraer la presentación" onClick={() => { setVideoExpandedSessions((current) => ({ ...current, [session.id]: current[session.id] !== true })); setActiveMeetingSessionId(session.id); }}><FontAwesomeIcon icon={faExpand} /><span>Expandido</span></button>
                        </>}
                      </div>
                    </nav>;
                  })()}
                  {session.status === "Open" && (
                    <button
                      className="button button-ghost button-small academy-classroom-open-board"
                      type="button"
                      onClick={() => void showBoard(session.id)}
                    >
                      Ver tablero de aula
                    </button>
                  )}
                  {activeMeetingSessionId === session.id && <JitsiMeetingPanel ref={(panel) => { meetingPanels.current[session.id] = panel; }} session={session} displayName={auth.user?.displayName} role="student" allowInactiveMeeting={microphoneAuthorizations[session.id] === true} expanded={videoExpandedSessions[session.id] === true} microphoneAuthorized={microphoneAuthorizations[session.id] === true} handRaised={raisedHandSessions[session.id] === true} onRaiseHand={() => void raiseHand(session.id)} onConnected={() => flushPendingMicrophoneToggle(session.id)} onMicrophoneStateChanged={(enabled) => reportMicrophoneState(session.id, enabled)} onClose={() => { meetingPanels.current[session.id] = null; setActiveMeetingSessionId(null); }} />}
                  <button
                    className="button button-ghost button-small academy-classroom-open-chat"
                    type="button"
                      onClick={() => { setClassroomLiveBars((current) => ({ ...current, [item.enrollmentId]: true })); setClassroomMenuPanels((current) => ({ ...current, [item.enrollmentId]: false })); void loadMessages(session.id); }}
                  >
                    Ver chat
                  </button>
                  {(classroomOnly || messages[session.id]) && (
                    <section className="record-detail academy-classroom-chat">
                      <div id={`academy-classroom-pgn-${session.id}`} className="academy-classroom-pgn-slot" aria-label="Panel PGN del aula" />
                      <h4>Chat del aula</h4>
                      <div className="classroom-chat-filter">
                        <input
                          aria-label={`Buscar mensajes de ${session.id}`}
                          type="search"
                          placeholder="Buscar en el chat"
                          value={messageSearches[session.id] ?? ""}
                          onChange={(event) => setMessageSearches((current) => ({ ...current, [session.id]: event.target.value }))}
                        />
                        <button aria-label="Exportar chat CSV" className="button button-ghost button-small" type="button" onClick={() => downloadClassroomMessageCsv(session.id, filterClassroomMessages(messages[session.id] ?? [], messageSearches[session.id] ?? ""))}>
                          Exportar
                        </button>
                      </div>
                      <div className="classroom-chat-feed">
                      <ClassroomOperationalEvents
                        events={chatEvents[session.id] ?? []}
                        viewerUserId={auth.user?.userId}
                        participantName={() => auth.user?.displayName}
                      />
                      {filterClassroomMessages(messages[session.id] ?? [], messageSearches[session.id] ?? "").map((message) => (
                        <p key={message.id} className={`classroom-chat-message${message.senderUserId === auth.user?.userId ? " is-own" : ""}`}>
                          <strong className="classroom-chat-sender">{message.senderName}</strong>
                          <span className="classroom-chat-body">{message.body}</span>
                          {message.attachmentKey && message.attachmentFileName && message.attachmentContentType && <button className="button button-ghost button-small" type="button" onClick={() => void downloadClassroomChatAttachment(session.id, { attachmentKey: message.attachmentKey!, attachmentFileName: message.attachmentFileName!, attachmentContentType: message.attachmentContentType! })}>Descargar {message.attachmentFileName}</button>}
                        </p>
                      ))}
                      {(messages[session.id] ?? []).length === 0 && (
                        <p>Aún no hay mensajes escritos en esta aula.</p>
                      )}
                      {(messages[session.id] ?? []).length > 0 && filterClassroomMessages(messages[session.id] ?? [], messageSearches[session.id] ?? "").length === 0 && (
                        <p>No hay mensajes que coincidan con la búsqueda.</p>
                      )}
                      </div>
                      <form className="inline-form" onSubmit={(event) => { event.preventDefault(); void sendMessage(session); }}>
                        <textarea
                          maxLength={1200}
                          placeholder="Escribe un mensaje para el aula"
                          value={messageDrafts[session.id] ?? ""}
                          onChange={(event) =>
                            setMessageDrafts((current) => ({
                              ...current,
                              [session.id]: event.target.value,
                            }))
                          }
                          onKeyDown={(event) => {
                            if (event.key !== "Enter" || event.shiftKey || event.nativeEvent.isComposing) return;
                            event.preventDefault();
                            if (
                              session.status !== "Open"
                              || sendingMessageSessions[session.id] === true
                              || (!(messageDrafts[session.id] ?? "").trim() && !messageAttachments[session.id])
                            ) return;
                            void sendMessage(session);
                          }}
                        />
                        <label>
                          Adjunto opcional (PDF, PNG, JPG o WebP; máximo 5 MB)
                          <input
                            key={`${session.id}:${messageAttachmentInputVersions[session.id] ?? 0}`}
                            aria-label={`Adjunto de ${session.id}`}
                            type="file"
                            accept="application/pdf,image/png,image/jpeg,image/webp"
                            onChange={(event) => setMessageAttachments((current) => ({ ...current, [session.id]: event.target.files?.[0] }))}
                          />
                        </label>
                        <button
                          className="button button-green button-small"
                          disabled={session.status !== "Open" || sendingMessageSessions[session.id] === true || (!(messageDrafts[session.id] ?? "").trim() && !messageAttachments[session.id])}
                          type="submit"
                        >
                          {sendingMessageSessions[session.id] ? "Enviando…" : "Enviar"}
                        </button>
                      </form>
                    </section>
                  )}
                  {selectedActivity && !selectedActivityIsBoard && <section className="academy-classroom-activity-view">
                    <CourseContent enrollmentId={item.enrollmentId} content={item.content} selectedActivityId={selectedActivity.id} onComplete={completeSheet} onAnswer={submitSheetResponse} onStartEvaluation={startEvaluation} onFinishEvaluation={finishEvaluation} onSubmitHomework={submitHomework} onDownloadMaterial={(sheetId, fileName) => downloadPrivateFile(`/learning/course-sheets/${sheetId}/material`, fileName)} onDownloadHomework={(submissionId, fileName) => downloadPrivateFile(`/learning/homework-submissions/${submissionId}/file`, fileName)} />
                  </section>}
                  {selectedActivityIsBoard && boards[session.id] && (
                    <section className="record-detail academy-classroom-board">
                    <button className="button button-ghost button-small" type="button" disabled={session.status !== "Open" || synchronizingBoards[session.id] === true} onClick={() => void synchronizeClassroomBoard(session.id)}>
                      {synchronizingBoards[session.id] ? "Sincronizando…" : "Sincronizar"}
                    </button>
                    <button className="button button-ghost button-small" type="button" onClick={() => downloadClassroomBoardExport(boards[session.id], boardAnnotations[session.id])}>Exportar posición y anotaciones</button>
                    <ClassroomChessBoard
                      key={`${session.id}:${selectedActivities[session.id] ?? "session-board"}`}
                      mode="classroom"
                      fen={boards[session.id].fen}
                      revision={boards[session.id].revision}
                      pgn={boards[session.id].pgn}
                      pgnSelectedPath={boards[session.id].pgnSelectedPath}
                      displayOrientation={boardVisualStates[session.id]?.flipped ? "b" : "w"}
                      displayFullScreen={boardVisualStates[session.id]?.fullScreen === true}
                      lastMove={boards[session.id].lastMoveFrom && boards[session.id].lastMoveTo ? { from: boards[session.id].lastMoveFrom as import("chess.js").Square, to: boards[session.id].lastMoveTo as import("chess.js").Square } : null}
                      readOnly={session.status !== "Open" || (boards[session.id].whiteControllerUserId !== auth.user?.userId && boards[session.id].blackControllerUserId !== auth.user?.userId)}
                      controllableColors={[
                        ...(boards[session.id].whiteControllerUserId === auth.user?.userId ? ["w" as const] : []),
                        ...(boards[session.id].blackControllerUserId === auth.user?.userId ? ["b" as const] : []),
                      ]}
                      whitePlayerName={boards[session.id].whiteControllerName ?? "Docente"}
                      whitePlayerDetail="Controla las piezas blancas"
                      blackPlayerName={boards[session.id].blackControllerName ?? "Docente"}
                      blackPlayerDetail="Controla las piezas negras"
                      onMove={(from, to, promotion, revision) => moveClassroomBoard(session.id, from, to, promotion, revision)}
                      onRecoverPosition={() => recoverClassroomBoard(session.id)}
                      annotations={boardAnnotations[session.id]}
                      toolbarCommand={boardToolbarCommands[session.id]}
                      livePanelTargetId={classroomOnly ? `academy-classroom-pgn-${session.id}` : undefined}
                    />
                    </section>
                  )}
                  {(latestActivityRankings[session.id] ?? []).length > 0 && <section className="record-detail" aria-label="Rankings publicados">
                    <h4>Resultados publicados</h4>
                    {(latestActivityRankings[session.id] ?? []).map((ranking) => <button key={ranking.courseActivityId} className="button button-ghost button-small" type="button" onClick={() => setVisibleActivityRanking(ranking)}>Ver ranking: {ranking.activityName}</button>)}
                  </section>}
                  {session.assignments.length > 0 && (
                    <div id={`academy-assignments-${session.id}`}>
                      <h4>Ejercicios asignados</h4>
                      {latestExerciseResults[session.id] && <button className="button button-ghost button-small" type="button" onClick={() => setVisibleExerciseResults(latestExerciseResults[session.id])}>Ver resultados publicados</button>}
                      {session.assignments.map((assignment) => {
                        const deadline = classroomAssignmentDeadline(assignment.dueAtUtc, assignmentClock, assignment.startsAtUtc);
                        const expired = deadline?.isExpired ?? false;
                        const pending = deadline?.isPending ?? false;
                        const exhausted =
                          assignment.attemptCount >= assignment.maximumAttempts;
                        return (
                          <div key={assignment.id}>
                            <p>
                              <strong>{assignment.puzzleName}</strong> (
                              {assignment.puzzleCode}) ·{" "}
                              {assignment.attemptCount}/
                              {assignment.maximumAttempts} intento(s)
                              {assignment.durationMinutes > 0 ? ` · ${assignment.durationMinutes} min` : ""}
                            </p>
                            {deadline && <p><strong>{deadline.message}</strong></p>}
                            <p>
                              Puntaje: correcto {assignment.correctScore} ·
                              incorrecto {assignment.incorrectScore}
                            </p>
                            {assignment.initialMove && (
                              <p>
                                <strong>Movimiento inicial:</strong>{" "}
                                {assignment.initialMove}
                              </p>
                            )}
                            {assignment.hint && (
                              <p>
                                <strong>Pista:</strong> {assignment.hint}
                              </p>
                            )}
                            {assignment.instructions && (
                              <p>
                                <strong>Instrucciones:</strong>{" "}
                                {assignment.instructions}
                              </p>
                            )}
                            {assignment.rubricCriteria?.length > 0 && (
                              <div className="record-detail">
                                <strong>Rúbrica de evaluación</strong>
                                {assignment.rubricCriteria.map((criterion) => (
                                  <p key={criterion.id}>
                                    {criterion.sortOrder}.{" "}
                                    <strong>{criterion.name}</strong> ·{" "}
                                    {criterion.maximumScore} punto(s)
                                    {criterion.description
                                      ? ` — ${criterion.description}`
                                      : ""}
                                  </p>
                                ))}
                              </div>
                            )}
                            {assignment.teacherFeedback && (
                              <p>
                                <strong>Comentario del docente:</strong>{" "}
                                {assignment.teacherFeedback}
                              </p>
                            )}
                            {assignment.latestScore !== null && (
                              <p>
                                <strong>Último puntaje:</strong>{" "}
                                {assignment.latestScore}
                              </p>
                            )}
                            {assignment.rubricScores?.some(
                              (score) => score.updatedAtUtc,
                            ) && (
                              <div className="record-detail">
                                <strong>Revisión docente por criterio</strong>
                                {assignment.rubricScores.map((score) => (
                                  <p key={score.criterionId}>
                                    <strong>{score.criterionName}:</strong>{" "}
                                    {score.score}/{score.maximumScore}
                                    {score.feedback
                                      ? ` — ${score.feedback}`
                                      : ""}
                                  </p>
                                ))}
                              </div>
                            )}
                            {assignment.initialFen &&
                              !assignment.isCompleted &&
                              !pending &&
                              !expired &&
                              !exhausted && (
                                <button
                                  className="button button-green button-small"
                                  type="button"
                                  onClick={() => setActiveAssignmentId(assignment.id)}
                                >
                                  {assignment.sequenceMoves ? "Continuar ejercicio" : "Abrir ejercicio"}
                                </button>
                              )}
                            {assignment.isCompleted ? (
                              <p>
                                <strong>Resuelto.</strong>
                              </p>
                            ) : pending ? (
                              <p>El ejercicio se habilitará cuando inicie el contador común.</p>
                            ) : expired ? (
                              <p>El tiempo de este ejercicio finalizó.</p>
                            ) : exhausted ? (
                              <p>Ya utilizaste todos los intentos.</p>
                            ) : assignment.initialFen ? (
                              <p>El ejercicio se resuelve en el tablero embebido del aula.</p>
                            ) : (
                              <form
                                className="inline-form"
                                onSubmit={(event) =>
                                  void submit(event, assignment)
                                }
                              >
                                <label>
                                  {assignment.initialFen
                                    ? "Secuencia de jugadas"
                                    : "Respuesta final"}
                                  <input
                                    required
                                    aria-label={
                                      "Respuesta para " + assignment.puzzleName
                                    }
                                    placeholder={
                                      assignment.initialFen
                                        ? "Ej.: e2e4 e7e5"
                                        : "Ej.: e4"
                                    }
                                    value={
                                      answers[assignment.id] ??
                                      assignment.sequenceMoves
                                    }
                                    onChange={(event) =>
                                      setAnswers((current) => ({
                                        ...current,
                                        [assignment.id]: event.target.value,
                                      }))
                                    }
                                  />
                                </label>
                                <button className="button button-green button-small">
                                  Enviar intento
                                </button>
                              </form>
                            )}
                          </div>
                        );
                      })}
                    </div>
                  )}
                </article>;
              })}
                {item.sessions.length === 0 && (
                  <p>Aún no hay sesiones programadas para esta oferta.</p>
                )}
              </div>
            </section>
          </section>
          );
        })}
      </div>
    {activeExerciseContext && activeExerciseAssignment && (
      <section className="academy-exercise-workspace" aria-labelledby="academy-exercise-title">
        <header className="academy-exercise-header">
          <div>
            <span className="tag green">EJERCICIO EN EL AULA</span>
            <h2 id="academy-exercise-title">{activeExerciseAssignment.puzzleName}</h2>
            <p>{activeExerciseContext.item.courseName} · {activeExerciseContext.item.offeringName}</p>
          </div>
          <button className="button button-ghost" type="button" onClick={() => setActiveAssignmentId(null)}>Volver al tablero</button>
        </header>
        <div className="academy-exercise-layout">
          <div className="academy-exercise-board">
            {activeExerciseAssignment.initialFen && !activeExerciseDeadline?.isPending && !activeExerciseDeadline?.isExpired && !activeExerciseAssignment.isCompleted && activeExerciseAssignment.attemptCount < activeExerciseAssignment.maximumAttempts ? (
              <ClassroomChessBoard
                key={`${activeExerciseAssignment.id}:${activeExerciseAssignment.sequenceRevision}:${activeExerciseAssignment.attemptCount}`}
                mode="exercise"
                fen={activeExerciseAssignment.currentFen || activeExerciseAssignment.initialFen}
                revision={activeExerciseAssignment.sequenceRevision}
                title="Tablero de resolución"
                onClientMove={(from, to, promotion, revision, fen) => collectPuzzleMove(activeExerciseAssignment, from, to, promotion, revision, fen)}
              />
            ) : (
              <div className="academy-exercise-status" role="status">
                {activeExerciseAssignment.isCompleted
                  ? "Ejercicio resuelto. Volviendo al tablero del aula…"
                  : activeExerciseDeadline?.isPending
                    ? "El tablero se habilitará cuando inicie el contador común."
                    : activeExerciseDeadline?.isExpired
                      ? "El tiempo finalizó. Volviendo al tablero del aula…"
                      : "Ya utilizaste todos los intentos. Volviendo al tablero del aula…"}
              </div>
            )}
          </div>
          <aside className="academy-exercise-panel">
            {activeExerciseDeadline && <strong className="academy-exercise-clock">{activeExerciseDeadline.message}</strong>}
            <p><strong>{activeExerciseAssignment.puzzleCode}</strong> · Intento {Math.min(activeExerciseAssignment.attemptCount + 1, activeExerciseAssignment.maximumAttempts)} de {activeExerciseAssignment.maximumAttempts}</p>
            <p>Puntaje: correcto {activeExerciseAssignment.correctScore} · incorrecto {activeExerciseAssignment.incorrectScore}</p>
            {activeExerciseAssignment.instructions && <p><strong>Instrucciones:</strong> {activeExerciseAssignment.instructions}</p>}
            {activeExerciseAssignment.hint && <p><strong>Pista:</strong> {activeExerciseAssignment.hint}</p>}
            {activeExerciseAssignment.initialMove && <p><strong>Movimiento inicial:</strong> {activeExerciseAssignment.initialMove}</p>}
            {(answers[activeExerciseAssignment.id] ?? activeExerciseAssignment.sequenceMoves) && (
              <p className="academy-exercise-sequence"><strong>Jugadas validadas:</strong> {answers[activeExerciseAssignment.id] ?? activeExerciseAssignment.sequenceMoves}</p>
            )}
            {!activeExerciseAssignment.isCompleted && !activeExerciseDeadline?.isPending && !activeExerciseDeadline?.isExpired && activeExerciseAssignment.attemptCount < activeExerciseAssignment.maximumAttempts && (
              <form className="academy-exercise-actions" onSubmit={(event) => void submit(event, activeExerciseAssignment)}>
                {!activeExerciseAssignment.initialFen && (
                  <label>Respuesta final<input required aria-label={`Respuesta para ${activeExerciseAssignment.puzzleName}`} value={answers[activeExerciseAssignment.id] ?? ""} onChange={(event) => setAnswers((current) => ({ ...current, [activeExerciseAssignment.id]: event.target.value }))} /></label>
                )}
                {activeExerciseAssignment.initialFen && (activeExerciseAssignment.sequenceMoves || answers[activeExerciseAssignment.id]) && (
                  <button className="button button-ghost" type="button" disabled={submittingAssignments[activeExerciseAssignment.id]} onClick={() => void resetPuzzleProgress(activeExerciseAssignment)}>Reiniciar secuencia</button>
                )}
                <button className="button button-green" disabled={submittingAssignments[activeExerciseAssignment.id] || !(answers[activeExerciseAssignment.id] ?? activeExerciseAssignment.sequenceMoves).trim()}>
                  {submittingAssignments[activeExerciseAssignment.id] ? "Enviando…" : "Enviar intento"}
                </button>
              </form>
            )}
          </aside>
        </div>
      </section>
    )}
    {cancellationTarget && <div className="academy-confirmation-backdrop" role="presentation">
      <section className="academy-confirmation-dialog" role="dialog" aria-modal="true" aria-labelledby="academy-cancellation-title" aria-describedby="academy-cancellation-message">
        <h2 id="academy-cancellation-title">¿Cancelar matrícula?</h2>
        <p id="academy-cancellation-message">Te retirarás de <strong>{cancellationTarget.courseName}</strong> · {cancellationTarget.offeringName}. El cupo se liberará y conservaremos el historial. No podrás cancelar si el curso ya inició, registraste asistencia o existe un pago en revisión.</p>
        <div className="academy-confirmation-actions">
          <button className="button button-ghost" type="button" disabled={cancellingEnrollment} onClick={() => setCancellationTarget(null)}>Conservar matrícula</button>
          <button className="button button-danger" type="button" disabled={cancellingEnrollment} onClick={() => void cancelEnrollment(cancellationTarget.offeringId)}>{cancellingEnrollment ? "Cancelando…" : "Cancelar matrícula"}</button>
        </div>
      </section>
    </div>}
    {visibleExerciseResults && <ClassroomExerciseResultsDialog publication={visibleExerciseResults} onClose={() => setVisibleExerciseResults(null)} />}
    {visibleActivityRanking && <ClassroomActivityRankingDialog publication={visibleActivityRanking} onClose={() => setVisibleActivityRanking(null)} />}
    </div>
  );
}
