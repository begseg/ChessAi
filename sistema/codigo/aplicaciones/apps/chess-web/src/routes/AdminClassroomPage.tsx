import { useEffect, useRef, useState, type FormEvent, type ReactNode } from "react";
import { apiClient, isRequestConflict } from "../infrastructure/http/apiClient";
import { useFeedback } from "../components/FeedbackDialog";
import { ClassroomChessBoard, type ClassroomBoardAnnotations } from "../features/chess/ClassroomChessBoard";
import { classroomMeetingUrl, isOpenClassroomMeeting } from "../features/classroom/classroomMeeting";
import { JitsiMeetingPanel } from "../features/classroom/JitsiMeetingPanel";
import { browserTimeZone, classroomArrivalStatus, formatClassroomDateTime, sessionStartReminder, validateClassroomSchedule } from "../features/classroom/sessionSchedule";
import { downloadClassroomAgendaIcs } from "../features/classroom/sessionAgendaExport";
import { ClassroomRecordingPanel } from "../features/classroom/ClassroomRecordingPanel";
import { downloadClassroomBoardExport } from "../features/classroom/classroomBoardExport";
import { downloadClassroomMessageCsv } from "../features/classroom/classroomMessageExport";
import { filterClassroomMessages } from "../features/classroom/classroomMessageSearch";
import { downloadClassroomChatAttachment, uploadClassroomChatAttachment } from "../features/classroom/classroomChatAttachment";
import { attendanceSummary, downloadClassroomAttendanceCsv } from "../features/classroom/classroomAttendanceReport";
import { downloadEnrollmentCsv } from "../features/classroom/enrollmentReport";
import { localDateTimeMinimum } from "../features/classroom/classroomAssignmentDeadline";
import { mergeClassroomMessages, prepareClassroomMessageCommand, type PendingClassroomMessageCommand } from "../features/classroom/classroomMessages";
import { useAppSelector } from "../app/hooks";
import { acceptRealtimeEvent } from "../features/realtime/realtimeEvent";
import { createAuthenticatedHubConnection, maintainHubSynchronization } from "../infrastructure/realtime/realtimeClient";
import { BackofficePagination, useBackofficePagination } from "../components/Pagination";
import { COURSE_ACTIVITY_TYPES, getCourseActivityType } from "../features/classroom/courseActivityTypes";

type Academy = { id: string; code: string; name: string };
type Course = { id: string; code: string; name: string; description: string; isActive: boolean };
type Sheet = {
  id: string;
  name: string;
  description: string;
  text1: string | null;
  score: number;
  teacherFeedback: string;
  sortOrder: number;
  questionType: "UnaOpcion" | "SeleccionMultiple";
  timeLimitMinutes: number;
  options: SheetOption[];
};
type SheetOption = { id: string; name: string; description: string; isCorrect: boolean; sortOrder: number };
type Activity = {
  id: string;
  name: string;
  description: string;
  activityType: string;
  estimatedMinutes: number;
  maximumQuestions: number | null;
  sortOrder: number;
  isVisible: boolean;
  sheets: Sheet[];
};
type ActivityForm = {
  name: string;
  description: string;
  activityType: string;
  estimatedMinutes: string;
  maximumQuestions: string;
  sortOrder: string;
  boardPgn: string;
  boardPgnFileName: string;
};
type Category = {
  id: string;
  name: string;
  description: string;
  sortOrder: number;
  activities: Activity[];
};
type Module = {
  id: string;
  name: string;
  sortOrder: number;
  categories: Category[];
};

const activityPayload = (form: ActivityForm, sortOrder: number) => ({
  name: form.name,
  description: form.activityType === "board" ? "" : form.description,
  activityType: form.activityType,
  estimatedMinutes: form.activityType === "board" ? 0 : Number(form.estimatedMinutes),
  maximumQuestions: form.activityType === "board" ? null : form.maximumQuestions ? Number(form.maximumQuestions) : null,
  sortOrder,
  boardPgn: form.activityType === "board" ? form.boardPgn : null,
});
type ContentEditorKind = "module" | "category" | "activity" | "sheet";
type ContentEditorState = {
  kind: ContentEditorKind;
  mode: "create" | "edit";
  returnTo?: ContentEditorKind;
};
type Offering = {
  id: string;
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
  paymentMode: "OneTime" | "Subscription";
  paymentFrequency: number | null;
  paymentFrequencyUnit: "Days" | "Months" | null;
  classroomMode?: "Scheduled" | "Free";
  classroomAvailableFromUtc?: string | null;
};
type ClassroomSession = {
  id: string;
  startsAtUtc: string;
  endsAtUtc: string;
  status: string;
  meetingUrl: string;
};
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
type AdminUser = {
  id: string;
  email: string;
  displayName: string;
  isActive: boolean;
  roles: string[];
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
type Attendance = {
  id: string;
  classroomSessionId: string;
  studentUserId: string;
  studentName: string;
  studentEmail: string;
  joinedAtUtc: string | null;
  leftAtUtc: string | null;
  arrivalMinutes?: number | null;
  arrivalStatus?: string | null;
};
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
type PuzzleCatalog = {
  id: string;
  module: string;
  code: string;
  name: string;
  status: string;
};
type Assignment = {
  id: string;
  puzzleId: string;
  puzzleCode: string;
  puzzleName: string;
  dueAtUtc: string | null;
  maximumAttempts: number;
  correctScore: number;
  incorrectScore: number;
  instructions: string;
  rubricCriteria: RubricCriterion[];
};
type RubricCriterion = {
  id?: string;
  name: string;
  description: string;
  maximumScore: number;
};
type RubricCriterionInput = {
  name: string;
  description: string;
  maximumScore: string;
};
type AssignmentAttemptResult = {
  id: string;
  classroomAssignmentId: string;
  studentName: string;
  studentEmail: string;
  attemptNumber: number;
  answer: string;
  isCorrect: boolean;
  score: number;
  teacherFeedback: string;
  submittedAtUtc: string;
  rubricScores: RubricScore[];
};
type AssignmentGradeSummary = { classroomAssignmentId: string; registeredStudents: number; submittedStudents: number; completedStudents: number; averageLatestScore: number; highestLatestScore: number | null; lowestLatestScore: number | null };
type RubricScore = {
  criterionId: string;
  criterionName: string;
  maximumScore: number;
  score: number;
  feedback: string;
  updatedAtUtc: string | null;
};
type ClassroomBoard = {
  classroomSessionId: string;
  fen: string;
  revision: number;
  lastMoveFrom?: string | null;
  lastMoveTo?: string | null;
  pgn?: string | null;
  pgnInitialFen?: string | null;
  pgnSelectedPath?: string | null;
  pgnMainlineMoveCount?: number;
  pgnVariationCount?: number;
};
type ClassroomBoardSynchronization = { synchronizationId: string; synchronizedAtUtc: string; board: ClassroomBoard; annotations: ClassroomBoardAnnotations };
const localDate = (date: Date) =>
  new Date(date.getTime() - date.getTimezoneOffset() * 60_000)
    .toISOString()
    .slice(0, 16);
const initialDate = localDate(new Date(Date.now() + 86_400_000));
const initialEndDate = localDate(new Date(Date.now() + 90_000_000));
const normalizeOverviewSearch = (value: string) => value.trim().normalize("NFD").replace(/[\u0300-\u036f]/g, "").toLocaleLowerCase("es");
const classroomStatusLabel = (status: string, transmissionActive: boolean) => {
  if (status === "Open") return transmissionActive ? "En vivo" : "Abierta";
  if (status === "Scheduled") return "Programada";
  if (status === "Closed") return "Finalizada";
  if (status === "Cancelled") return "Cancelada";
  return status;
};

export function AdminClassroomPage() {
  const feedback = useFeedback();
  const classroomContext = new URLSearchParams(window.location.search);
  const contextualAcademyId = classroomContext.get("academyId") ?? "";
  const contextualCourseId = classroomContext.get("courseId") ?? "";
  const contextualOfferingId = classroomContext.get("offeringId") ?? "";
  const candidateReturnTo = classroomContext.get("returnTo");
  const returnTo = candidateReturnTo === "/academias" || candidateReturnTo === "/admin/mis-cursos" || candidateReturnTo?.startsWith("/admin/academias/")
    ? candidateReturnTo
    : null;
  const accessToken = useAppSelector((state) => state.auth.accessToken);
  const displayName = useAppSelector((state) => state.auth.user?.displayName);
  const roles = useAppSelector((state) => state.auth.user?.roles ?? []);
  const canLoadAdministrativeCatalogs = roles.includes("Administrator") || roles.includes("Architect");
  const seenRealtimeEvents = useRef(new Set<string>());
  const [academies, setAcademies] = useState<Academy[]>([]);
  const [classroomOverview, setClassroomOverview] = useState<ClassroomOverview[]>([]);
  const [overviewFilters, setOverviewFilters] = useState({ academy: "", course: "", offering: "", owner: "" });
  const [courses, setCourses] = useState<Course[]>([]);
  const [content, setContent] = useState<Module[]>([]);
  const [offerings, setOfferings] = useState<Offering[]>([]);
  const [sessions, setSessions] = useState<ClassroomSession[]>([]);
  const [users, setUsers] = useState<AdminUser[]>([]);
  const [enrollments, setEnrollments] = useState<Enrollment[]>([]);
  const [attendances, setAttendances] = useState<Attendance[]>([]);
  const [messages, setMessages] = useState<ClassroomMessage[]>([]);
  const [messageDraft, setMessageDraft] = useState("");
  const [messageAttachment, setMessageAttachment] = useState<File>();
  const [messageAttachmentInputVersion, setMessageAttachmentInputVersion] = useState(0);
  const [sendingMessage, setSendingMessage] = useState(false);
  const messageCommand = useRef<PendingClassroomMessageCommand | undefined>(undefined);
  const messageSendActive = useRef(false);
  const [messageSearch, setMessageSearch] = useState("");
  const [puzzles, setPuzzles] = useState<PuzzleCatalog[]>([]);
  const [assignments, setAssignments] = useState<Assignment[]>([]);
  const [assignmentAttempts, setAssignmentAttempts] = useState<
    AssignmentAttemptResult[]
  >([]);
  const [resultAssignmentId, setResultAssignmentId] = useState("");
  const [assignmentGradeSummary, setAssignmentGradeSummary] = useState<AssignmentGradeSummary | null>(null);
  const [feedbackDrafts, setFeedbackDrafts] = useState<Record<string, string>>({});
  const [rubricDrafts, setRubricDrafts] = useState<Record<string, Record<string, { score: string; feedback: string }>>>({});
  const [classroomBoard, setClassroomBoard] = useState<ClassroomBoard | null>(
    null,
  );
  const [classroomBoardAnnotations, setClassroomBoardAnnotations] = useState<ClassroomBoardAnnotations | null>(null);
  const [academyId, setAcademyId] = useState(contextualAcademyId);
  const [courseId, setCourseId] = useState(contextualCourseId);
  const [moduleId, setModuleId] = useState("");
  const [categoryId, setCategoryId] = useState("");
  const [activityId, setActivityId] = useState("");
  const [sheetId, setSheetId] = useState("");
  const [contentEditor, setContentEditor] = useState<ContentEditorState | null>(null);
  const [offeringId, setOfferingId] = useState(contextualOfferingId);
  const [studentUserId, setStudentUserId] = useState("");
  const [attendanceSessionId, setAttendanceSessionId] = useState("");
  const [assignmentForm, setAssignmentForm] = useState({
    puzzleId: "",
    dueAtUtc: "",
    maximumAttempts: "1",
    correctScore: "100",
    incorrectScore: "0",
    instructions: "",
    rubricCriteria: [] as RubricCriterionInput[],
  });
  const [activeSession, setActiveSession] = useState<ClassroomSession | null>(
    null,
  );
  const [courseForm, setCourseForm] = useState({
    code: "",
    name: "",
    description: "",
  });
  const [editingCourseId, setEditingCourseId] = useState("");
  const [moduleForm, setModuleForm] = useState({ name: "", sortOrder: "2" });
  const [categoryForm, setCategoryForm] = useState({
    name: "",
    description: "",
    sortOrder: "1",
  });
  const [newCategoryForm, setNewCategoryForm] = useState({
    name: "",
    description: "",
  });
  const [activityForm, setActivityForm] = useState({
    name: "",
    description: "",
    activityType: "board",
    estimatedMinutes: "0",
    maximumQuestions: "",
    sortOrder: "1",
    boardPgn: "",
    boardPgnFileName: "",
  });
  const [newActivityForm, setNewActivityForm] = useState({
    name: "",
    description: "",
    activityType: "board",
    estimatedMinutes: "0",
    maximumQuestions: "",
    sortOrder: "1",
    boardPgn: "",
    boardPgnFileName: "",
  });
  const [sheetForm, setSheetForm] = useState({
    name: "",
    description: "",
    text1: "",
    score: "0",
    sortOrder: "1",
    questionType: "UnaOpcion" as "UnaOpcion" | "SeleccionMultiple",
  });
  const [optionForm, setOptionForm] = useState({ name: "", description: "", isCorrect: false });
  const [editingOptionId, setEditingOptionId] = useState("");
  const [offeringForm, setOfferingForm] = useState({
    teacherUserId: "",
    name: "",
    description: "",
    startsAtUtc: initialDate,
    endsAtUtc: initialEndDate,
    amount: "0",
    sessionCount: "1",
    capacity: "0",
    schedule: "",
    paymentMode: "OneTime",
    paymentFrequency: "1",
    paymentFrequencyUnit: "Months",
  });
  const [editingOfferingId, setEditingOfferingId] = useState("");
  const [sessionForm, setSessionForm] = useState({
    startsAtUtc: initialDate,
    endsAtUtc: initialEndDate,
    occurrences: "1",
    intervalDays: "7",
  });
  const [classroomMode, setClassroomMode] = useState<"Scheduled" | "Free">("Scheduled");
  const [freeClassroomStartsAt, setFreeClassroomStartsAt] = useState(initialDate);

  const loadAcademies = async () =>
    setAcademies((await apiClient.get<Academy[]>("/admin/academies")).data);
  const loadClassroomOverview = async () =>
    setClassroomOverview((await apiClient.get<ClassroomOverview[]>("/admin/academies/classroom-overview")).data);
  const loadCourses = async (academy: string) =>
    setCourses(
      (await apiClient.get<Course[]>(`/admin/academies/${academy}/courses`))
        .data,
    );
  const loadContent = async (academy: string, course: string) =>
    setContent(
      (
        await apiClient.get<Module[]>(
          `/admin/academies/${academy}/courses/${course}/content`,
        )
      ).data,
    );
  const loadOfferings = async (academy: string, course: string) =>
    setOfferings(
      (
        await apiClient.get<Offering[]>(
          `/admin/academies/${academy}/courses/${course}/offerings`,
        )
      ).data,
    );
  const loadSessions = async (academy: string, offering: string) =>
    setSessions(
      (
        await apiClient.get<ClassroomSession[]>(
          `/admin/academies/${academy}/offerings/${offering}/classroom-sessions`,
        )
      ).data,
    );
  const loadUsers = async () =>
    setUsers(
      (await apiClient.get<AdminUser[]>("/admin/users?take=100")).data.filter(
        (item) => item.isActive,
      ),
    );
  const loadEnrollments = async (academy: string, offering: string) =>
    setEnrollments(
      (
        await apiClient.get<Enrollment[]>(
          `/admin/academies/${academy}/offerings/${offering}/enrollments`,
        )
      ).data,
    );
  const loadAttendance = async (
    academy: string,
    offering: string,
    session: string,
  ) =>
    setAttendances(
      (
        await apiClient.get<Attendance[]>(
          `/admin/academies/${academy}/offerings/${offering}/classroom-sessions/${session}/attendance`,
        )
      ).data,
    );
  const loadPuzzles = async () =>
    setPuzzles(
      (await apiClient.get<PuzzleCatalog[]>("/admin/modules")).data.filter(
        (item) => item.module === "Puzzle" && item.status === "Active",
      ),
    );
  const loadAssignments = async (
    academy: string,
    offering: string,
    session: string,
  ) =>
    setAssignments(
      (
        await apiClient.get<Assignment[]>(
          `/admin/academies/${academy}/offerings/${offering}/classroom-sessions/${session}/assignments`,
        )
      ).data,
    );
  const loadMessages = async (academy: string, offering: string, session: string) => {
    const rows = (await apiClient.get<ClassroomMessage[]>(`/admin/academies/${academy}/offerings/${offering}/classroom-sessions/${session}/messages`)).data;
    setMessages((current) => mergeClassroomMessages(current, rows));
  };
  const loadAssignmentAttempts = async (
    academy: string,
    offering: string,
    session: string,
    assignment: string,
  ) => {
    const [attempts, summary] = await Promise.all([
      apiClient.get<AssignmentAttemptResult[]>(
          `/admin/academies/${academy}/offerings/${offering}/classroom-sessions/${session}/assignments/${assignment}/attempts`,
        ),
      apiClient.get<AssignmentGradeSummary>(`/admin/academies/${academy}/offerings/${offering}/classroom-sessions/${session}/assignments/${assignment}/grade-summary`),
    ]);
    setAssignmentAttempts(attempts.data);
    setAssignmentGradeSummary(summary.data);
  };
  const saveAttemptFeedback = async (attempt: AssignmentAttemptResult) => {
    if (!academyId || !offeringId || !attendanceSessionId || !resultAssignmentId) return;
    try {
      const saved = (await apiClient.put<AssignmentAttemptResult>(`/admin/academies/${academyId}/offerings/${offeringId}/classroom-sessions/${attendanceSessionId}/assignments/${resultAssignmentId}/attempts/${attempt.id}/feedback`, { feedback: feedbackDrafts[attempt.id] ?? attempt.teacherFeedback, rubricScores: attempt.rubricScores?.map(score => ({ criterionId: score.criterionId, score: Number(rubricDrafts[attempt.id]?.[score.criterionId]?.score ?? score.score), feedback: rubricDrafts[attempt.id]?.[score.criterionId]?.feedback ?? score.feedback })) ?? null })).data;
      setAssignmentAttempts(current => current.map(item => item.id === saved.id ? saved : item));
      setFeedbackDrafts(current => ({ ...current, [attempt.id]: saved.teacherFeedback }));
      setRubricDrafts(current => ({ ...current, [attempt.id]: Object.fromEntries(saved.rubricScores.map(score => [score.criterionId, { score: String(score.score), feedback: score.feedback }])) }));
      feedback.success("Revisión guardada", "El alumno recibirá una notificación de revisión si hubo cambios.");
    } catch (error) {
      if (isRequestConflict(error)) {
        await loadAssignmentAttempts(academyId, offeringId, attendanceSessionId, resultAssignmentId).catch(() => undefined);
        feedback.info("Revisión actualizada por otro operador", "Se recuperó el resultado durable. Revisa el intento antes de volver a guardar.");
        return;
      }
      feedback.error("No se pudo guardar el comentario", "Verifica que el intento pertenezca a la sesión seleccionada.");
    }
  };
  const loadBoard = async (
    academy: string,
    offering: string,
    session: string,
  ) => {
    const [board, annotations] = await Promise.all([
      apiClient.get<ClassroomBoard>(`/admin/academies/${academy}/offerings/${offering}/classroom-sessions/${session}/board`),
      apiClient.get<ClassroomBoardAnnotations>(`/admin/academies/${academy}/offerings/${offering}/classroom-sessions/${session}/board/annotations`),
    ]);
    setClassroomBoard((current) => !current || board.data.revision >= current.revision ? board.data : current);
    setClassroomBoardAnnotations((current) => !current || annotations.data.revision >= current.revision ? annotations.data : current);
  };
  useEffect(() => {
    if (!accessToken || !academyId || !offeringId || !attendanceSessionId) return;
    const sessionId = attendanceSessionId;
    const connection = createAuthenticatedHubConnection("/hubs/classrooms", () => accessToken);
    const join = () => connection.invoke("JoinClassroom", sessionId);
    const recover = async () => {
      const [board, annotations, recoveredMessages] = await Promise.all([
        apiClient.get<ClassroomBoard>(`/admin/academies/${academyId}/offerings/${offeringId}/classroom-sessions/${sessionId}/board`),
        apiClient.get<ClassroomBoardAnnotations>(`/admin/academies/${academyId}/offerings/${offeringId}/classroom-sessions/${sessionId}/board/annotations`),
        apiClient.get<ClassroomMessage[]>(`/admin/academies/${academyId}/offerings/${offeringId}/classroom-sessions/${sessionId}/messages`),
      ]);
      setClassroomBoard((current) => !current || board.data.revision >= current.revision ? board.data : current);
      setClassroomBoardAnnotations((current) => !current || annotations.data.revision >= current.revision ? annotations.data : current);
      setMessages((current) => mergeClassroomMessages(current, recoveredMessages.data));
    };
    connection.on("classroom.board.updated", (event: unknown) => {
      const board = acceptRealtimeEvent<ClassroomBoard>(event, "classroom.board.updated", seenRealtimeEvents.current);
      if (board?.classroomSessionId === sessionId) setClassroomBoard((current) => !current || board.revision >= current.revision ? board : current);
    });
    connection.on("classroom.board.annotations.updated", (event: unknown) => {
      const annotations = acceptRealtimeEvent<ClassroomBoardAnnotations>(event, "classroom.board.annotations.updated", seenRealtimeEvents.current);
      if (annotations?.classroomSessionId === sessionId) setClassroomBoardAnnotations((current) => !current || annotations.revision >= current.revision ? annotations : current);
    });
    connection.on("classroom.board.synchronized", (event: unknown) => {
      const synchronization = acceptRealtimeEvent<ClassroomBoardSynchronization>(event, "classroom.board.synchronized", seenRealtimeEvents.current);
      if (synchronization?.board.classroomSessionId !== sessionId) return;
      setClassroomBoard((current) => !current || synchronization.board.revision >= current.revision ? synchronization.board : current);
      setClassroomBoardAnnotations((current) => !current || synchronization.annotations.revision >= current.revision ? synchronization.annotations : current);
    });
    connection.on("classroom.message", (event: unknown) => {
      const message = acceptRealtimeEvent<ClassroomMessage>(event, "classroom.message", seenRealtimeEvents.current);
      if (message?.classroomSessionId === sessionId) setMessages((current) => mergeClassroomMessages(current, [message]));
    });
    const stopSynchronization = maintainHubSynchronization(connection, async () => { await join(); await recover(); });
    return () => { stopSynchronization(); connection.off("classroom.board.updated"); connection.off("classroom.board.annotations.updated"); connection.off("classroom.board.synchronized"); connection.off("classroom.message"); void connection.stop(); };
  }, [accessToken, academyId, offeringId, attendanceSessionId]);
  const selectAttendanceSession = (sessionId: string) => {
    setAttendanceSessionId(sessionId);
    setAttendances([]);
    setMessages([]);
    setMessageDraft("");
    setAssignments([]);
    setAssignmentAttempts([]);
    setResultAssignmentId("");
    setClassroomBoard(null);
    if (!sessionId) return;
    void loadAttendance(academyId, offeringId, sessionId).catch(() =>
      feedback.error("No se pudo cargar", "No se pudo cargar la asistencia."),
    );
    void loadAssignments(academyId, offeringId, sessionId).catch(() =>
      feedback.error(
        "No se pudo cargar",
        "No se pudieron cargar las asignaciones.",
      ),
    );
    void loadMessages(academyId, offeringId, sessionId).catch(() =>
      feedback.error("No se pudo cargar", "No se pudo cargar el chat de aula."),
    );
    void loadBoard(academyId, offeringId, sessionId).catch(() =>
      feedback.error(
        "No se pudo cargar",
        "No se pudo cargar el tablero de aula.",
      ),
    );
  };

  useEffect(() => {
    void loadAcademies().catch(() =>
      feedback.error(
        "No se pudo cargar",
        "No se pudieron cargar las academias.",
      ),
    );
  }, [feedback]);
  useEffect(() => {
    void loadClassroomOverview().catch(() =>
      feedback.error(
        "No se pudo cargar",
        "No se pudo cargar el listado de aulas virtuales.",
      ),
    );
  }, [feedback]);
  useEffect(() => {
    if (!canLoadAdministrativeCatalogs) return;
    void loadUsers().catch(() =>
      feedback.error(
        "No se pudo cargar",
        "No se pudieron cargar los usuarios para matrícula.",
      ),
    );
  }, [canLoadAdministrativeCatalogs, feedback]);
  useEffect(() => {
    if (!canLoadAdministrativeCatalogs) return;
    void loadPuzzles().catch(() =>
      feedback.error(
        "No se pudo cargar",
        "No se pudieron cargar los ejercicios activos.",
      ),
    );
  }, [canLoadAdministrativeCatalogs, feedback]);
  useEffect(() => {
    setCourseId(academyId === contextualAcademyId ? contextualCourseId : "");
    setModuleId("");
    setCategoryId("");
    setActivityId("");
    setSheetId("");
    setOfferingId(current => academyId === contextualAcademyId && courseId === contextualCourseId ? current || contextualOfferingId : "");
    setCourses([]);
    setContent([]);
    setOfferings([]);
    setSessions([]);
    if (academyId)
      void loadCourses(academyId).catch(() =>
        feedback.error(
          "No se pudo cargar",
          "No se pudieron cargar los cursos.",
        ),
      );
  }, [academyId, feedback]);
  useEffect(() => {
    setModuleId("");
    setCategoryId("");
    setActivityId("");
    setSheetId("");
    setOfferingId(current => academyId === contextualAcademyId && courseId === contextualCourseId ? current || contextualOfferingId : "");
    setContent([]);
    setOfferings([]);
    setSessions([]);
    if (academyId && courseId) {
      void loadContent(academyId, courseId).catch(() =>
        feedback.error("No se pudo cargar", "No se pudo cargar el contenido."),
      );
      void loadOfferings(academyId, courseId).catch(() =>
        feedback.error(
          "No se pudo cargar",
          "No se pudieron cargar las ofertas.",
        ),
      );
    }
  }, [academyId, courseId, feedback]);
  useEffect(() => {
    setSessions([]);
    setEnrollments([]);
    setAttendances([]);
    setAssignments([]);
    setAssignmentAttempts([]);
    setResultAssignmentId("");
    setClassroomBoard(null);
    setAttendanceSessionId("");
    setStudentUserId("");
    if (academyId && offeringId) {
      void loadSessions(academyId, offeringId).catch(() =>
        feedback.error(
          "No se pudo cargar",
          "No se pudieron cargar las sesiones.",
        ),
      );
      void loadEnrollments(academyId, offeringId).catch(() =>
        feedback.error(
          "No se pudieron cargar",
          "No se pudieron cargar las matrículas.",
        ),
      );
    }
  }, [academyId, offeringId, feedback]);

  const saveCourse = async (event: FormEvent) => {
    event.preventDefault();
    if (!academyId) return;
    try {
      if (editingCourseId) {
        await apiClient.put(`/admin/academies/${academyId}/courses/${editingCourseId}`, courseForm);
      } else {
        await apiClient.post(`/admin/academies/${academyId}/courses`, courseForm);
      }
      setCourseForm({ code: "", name: "", description: "" });
      setEditingCourseId("");
      await loadCourses(academyId);
      feedback.success(editingCourseId ? "Curso actualizado" : "Curso creado", editingCourseId ? "Se guardó la información general del curso." : "Se creó el árbol inicial Tablero.");
    } catch {
      feedback.error(
        editingCourseId ? "No se pudo actualizar el curso" : "No se pudo crear el curso",
        "Verifica los campos requeridos y que el código no esté repetido.",
      );
    }
  };
  const updateCoursePublication = async () => {
    if (!academyId || !selectedCourse) return;
    try {
      await apiClient.put(`/admin/academies/${academyId}/courses/${selectedCourse.id}/publication`, { isActive: !selectedCourse.isActive });
      await loadCourses(academyId);
      feedback.success(selectedCourse.isActive ? "Curso retirado" : "Curso publicado", selectedCourse.isActive ? "El curso deja de estar disponible para publicar ofertas nuevas." : "El curso vuelve a estar disponible para sus ofertas públicas vigentes.");
    } catch {
      feedback.error("No se pudo cambiar la publicación del curso", "Actualiza la academia y vuelve a intentarlo.");
    }
  };
  const saveOffering = async (event: FormEvent) => {
    event.preventDefault();
    if (!academyId || !courseId) return;
    try {
      const payload = {
        ...offeringForm,
        teacherUserId: offeringForm.teacherUserId || null,
        startsAtUtc: new Date(offeringForm.startsAtUtc).toISOString(),
        endsAtUtc: new Date(offeringForm.endsAtUtc).toISOString(),
        amount: Number(offeringForm.amount),
        sessionCount: Number(offeringForm.sessionCount),
        capacity: Number(offeringForm.capacity),
        paymentFrequency:
          offeringForm.paymentMode === "Subscription"
            ? Number(offeringForm.paymentFrequency)
            : null,
        paymentFrequencyUnit:
          offeringForm.paymentMode === "Subscription"
            ? offeringForm.paymentFrequencyUnit
            : null,
      };
      if (editingOfferingId) {
        await apiClient.put(`/admin/academies/${academyId}/offerings/${editingOfferingId}`, { ...payload, teacherUserId: offeringForm.teacherUserId });
      } else {
        await apiClient.post(`/admin/academies/${academyId}/courses/${courseId}/offerings`, payload);
      }
      setEditingOfferingId("");
      await loadOfferings(academyId, courseId);
      feedback.success(editingOfferingId ? "Oferta actualizada" : "Oferta creada", editingOfferingId ? "Se guardaron los términos de la oferta." : "Ahora puedes programar su aula.");
    } catch {
      feedback.error(
        editingOfferingId ? "No se pudo actualizar la oferta" : "No se pudo crear la oferta",
        editingOfferingId ? "Solo se pueden editar ofertas sin matrículas ni sesiones de aula." : "Verifica docente, fechas, precio, sesiones y capacidad.",
      );
    }
  };
  const changeOfferingPublication = async (isPublic: boolean) => {
    if (!academyId || !courseId || !offeringId) return;
    try {
      await apiClient.put(
        `/admin/academies/${academyId}/offerings/${offeringId}/publication`,
        { isPublic },
      );
      await loadOfferings(academyId, courseId);
      feedback.success(
        isPublic ? "Oferta publicada" : "Oferta retirada",
        isPublic
          ? "La oferta ahora aparece en el catálogo público."
          : "La oferta dejó de aparecer en el catálogo público.",
      );
    } catch {
      feedback.error(
        "No se pudo actualizar la publicación",
        "La academia, el curso y la oferta deben estar activos y la oferta no debe haber vencido.",
      );
    }
  };
  const changeOfferingStatus = async (status: "Open" | "Closed" | "Cancelled") => {
    if (!academyId || !courseId || !offeringId) return;
    if (status === "Cancelled" && !await feedback.confirm("¿Cancelar oferta?", "La oferta dejará de recibir matrículas y sesiones nuevas; el historial se conservará.", { confirmLabel: "Cancelar oferta", cancelLabel: "Conservar oferta" })) return;
    try {
      await apiClient.put(`/admin/academies/${academyId}/offerings/${offeringId}/status`, { status });
      await loadOfferings(academyId, courseId);
      feedback.success(status === "Open" ? "Oferta reabierta" : status === "Closed" ? "Oferta cerrada" : "Oferta cancelada", status === "Open" ? "La oferta puede volver a publicarse y recibir operaciones." : "La oferta fue retirada del catálogo y no admite nuevas matrículas ni sesiones.");
    } catch {
      feedback.error("No se pudo cambiar el estado de la oferta", "Actualiza la oferta y vuelve a intentarlo.");
    }
  };
  const createSession = async (event: FormEvent) => {
    event.preventDefault();
    if (!academyId || !offeringId) return;
    const offering = offerings.find((item) => item.id === offeringId);
    if (!offering) return;
    const validationMessage = validateClassroomSchedule({
      startsAtUtc: sessionForm.startsAtUtc,
      endsAtUtc: sessionForm.endsAtUtc,
      occurrences: Number(sessionForm.occurrences),
      intervalDays: Number(sessionForm.intervalDays),
    }, offering, sessions);
    if (validationMessage) {
      feedback.error(
        "Programación no válida",
        validationMessage,
      );
      return;
    }
    try {
      await apiClient.put(
        `/admin/academies/${academyId}/offerings/${offeringId}/classroom-configuration`,
        { mode: "Scheduled", availableFromUtc: null },
      );
      const startsAtUtc = new Date(sessionForm.startsAtUtc).toISOString();
      const endsAtUtc = new Date(sessionForm.endsAtUtc).toISOString();
      const occurrences = Number(sessionForm.occurrences);
      if (occurrences > 1) await apiClient.post<ClassroomSession[]>(
        `/admin/academies/${academyId}/offerings/${offeringId}/classroom-sessions/recurring`,
        { firstStartsAtUtc: startsAtUtc, firstEndsAtUtc: endsAtUtc, intervalDays: Number(sessionForm.intervalDays), occurrences },
      );
      else await apiClient.post<ClassroomSession>(
        `/admin/academies/${academyId}/offerings/${offeringId}/classroom-sessions`,
        { startsAtUtc, endsAtUtc },
      );
      await loadSessions(academyId, offeringId);
      setActiveSession(null);
      feedback.success(
        occurrences > 1 ? "Aulas recurrentes programadas" : "Aula programada",
        occurrences > 1 ? `Se registraron ${occurrences} sesiones. Ábrelas cuando inicien para habilitar Jitsi.` : "La sesión quedó programada. Ábrela cuando inicie para habilitar Jitsi.",
      );
    } catch {
      feedback.error(
        "No se pudo programar el aula",
        "Las sesiones deben estar dentro de la vigencia de la oferta, no cruzarse con la agenda del docente y respetar su recurrencia.",
      );
    }
  };
  const saveFreeClassroom = async (event: FormEvent) => {
    event.preventDefault();
    if (!academyId || !courseId || !offeringId || !freeClassroomStartsAt) return;
    try {
      await apiClient.put(
        `/admin/academies/${academyId}/offerings/${offeringId}/classroom-configuration`,
        { mode: "Free", availableFromUtc: new Date(freeClassroomStartsAt).toISOString() },
      );
      await Promise.all([loadOfferings(academyId, courseId), loadSessions(academyId, offeringId)]);
      feedback.success(
        "Aula libre configurada",
        "Desde la fecha indicada el docente podrá iniciar la clase. Los alumnos no verán el contenido ni podrán ingresar hasta que el docente abra el aula.",
      );
    } catch {
      feedback.error(
        "No se pudo configurar el aula libre",
        "La fecha debe ser anterior al fin de vigencia del grupo y no puede existir una clase abierta.",
      );
    }
  };
  const createEnrollment = async (event: FormEvent) => {
    event.preventDefault();
    if (!academyId || !offeringId || !studentUserId) return;
    try {
      await apiClient.post(
        `/admin/academies/${academyId}/offerings/${offeringId}/enrollments`,
        { studentUserId },
      );
      await loadEnrollments(academyId, offeringId);
      setStudentUserId("");
      feedback.success(
        "Matrícula registrada",
        "La oferta gratuita queda activa; una oferta de pago queda pendiente de confirmación.",
      );
    } catch {
      feedback.error(
        "No se pudo registrar la matrícula",
        "Verifica el alumno y el estado de la oferta.",
      );
    }
  };
  const changeEnrollmentStatus = async (enrollment: Enrollment, status: "Suspended" | "Active" | "Completed" | "Cancelled") => {
    if (!academyId || !offeringId) return;
    if (status === "Cancelled" && !await feedback.confirm("¿Cancelar matrícula?", "El alumno perderá acceso a esta oferta y el cupo quedará disponible; el historial se conservará.", { confirmLabel: "Cancelar matrícula", cancelLabel: "Conservar matrícula" })) return;
    try {
      await apiClient.put(
        `/admin/academies/${academyId}/offerings/${offeringId}/enrollments/${enrollment.id}/status`,
        { status },
      );
      await loadEnrollments(academyId, offeringId);
      feedback.success(
        "Matrícula actualizada",
        status === "Suspended" ? "El acceso al aula quedó suspendido." : status === "Active" ? "La matrícula volvió a estar activa." : status === "Completed" ? "La matrícula quedó finalizada." : "La matrícula fue cancelada y el cupo quedó disponible.",
      );
    } catch {
      feedback.error("No se pudo actualizar la matrícula", "La transición solicitada no está permitida para su estado actual.");
    }
  };
  const changeSessionStatus = async (action: "close" | "cancel") => {
    if (!academyId || !offeringId || !attendanceSessionId) return;
    if (action === "cancel" && !await feedback.confirm("¿Cancelar sesión?", "La sesión no se eliminará: quedará cancelada y se conservará su historial de aula.", { confirmLabel: "Cancelar sesión", cancelLabel: "Conservar sesión" })) return;
    try {
      await apiClient.post<ClassroomSession>(
        `/admin/academies/${academyId}/offerings/${offeringId}/classroom-sessions/${attendanceSessionId}/${action}`,
      );
      await loadSessions(academyId, offeringId);
      if (activeSession?.id === attendanceSessionId) setActiveSession(null);
      feedback.success(
        action === "close"
            ? "Aula cerrada"
            : "Aula cancelada",
        action === "cancel"
          ? "La sesión fue cancelada sin eliminar su historial."
          : "El estado de la sesión fue actualizado.",
      );
    } catch {
      feedback.error(
        "No se pudo actualizar el aula",
        "Solo una sesión programada puede cancelarse; las demás transiciones deben respetar su estado actual.",
      );
    }
  };
  const registerAttendance = async (student: string) => {
    if (!academyId || !offeringId || !attendanceSessionId) return;
    try {
      await apiClient.post(
        `/admin/academies/${academyId}/offerings/${offeringId}/classroom-sessions/${attendanceSessionId}/attendance/${student}`,
      );
      await loadAttendance(academyId, offeringId, attendanceSessionId);
      await loadEnrollments(academyId, offeringId);
      feedback.success(
        "Asistencia registrada",
        "Se consumió una sesión disponible del alumno.",
      );
    } catch {
      feedback.error(
        "No se pudo registrar asistencia",
        "El aula debe estar abierta y el alumno debe tener matrícula activa con sesiones disponibles.",
      );
    }
  };
  const createAssignment = async (event: FormEvent) => {
    event.preventDefault();
    if (
      !academyId ||
      !offeringId ||
      !attendanceSessionId ||
      !assignmentForm.puzzleId
    )
      return;
    try {
      await apiClient.post(
        `/admin/academies/${academyId}/offerings/${offeringId}/classroom-sessions/${attendanceSessionId}/assignments`,
        {
          puzzleId: assignmentForm.puzzleId,
          dueAtUtc: assignmentForm.dueAtUtc
            ? new Date(assignmentForm.dueAtUtc).toISOString()
            : null,
          maximumAttempts: Number(assignmentForm.maximumAttempts),
          correctScore: Number(assignmentForm.correctScore),
          incorrectScore: Number(assignmentForm.incorrectScore),
          instructions: assignmentForm.instructions || null,
          rubricCriteria: assignmentForm.rubricCriteria.map((criterion) => ({
            name: criterion.name,
            description: criterion.description || null,
            maximumScore: Number(criterion.maximumScore),
          })),
        },
      );
      await loadAssignments(academyId, offeringId, attendanceSessionId);
      setAssignmentForm({
        puzzleId: "",
        dueAtUtc: "",
        maximumAttempts: "1",
        correctScore: "100",
        incorrectScore: "0",
        instructions: "",
        rubricCriteria: [],
      });
      feedback.success(
        "Ejercicio asignado",
        "La tarea quedó asociada a esta sesión.",
      );
    } catch {
      feedback.error(
        "No se pudo asignar el ejercicio",
        "Verifica que el ejercicio esté activo, los puntajes no sean negativos y la sesión no haya sido cerrada.",
      );
    }
  };
  const sendMessage = async () => {
    const body = messageDraft.trim();
    if (!academyId || !offeringId || !attendanceSessionId || messageSendActive.current || (!body && !messageAttachment)) return;
    const fingerprint = `${attendanceSessionId}\u0000${body}\u0000${messageAttachment ? `${messageAttachment.name}:${messageAttachment.size}:${messageAttachment.lastModified}` : ""}`;
    const command = prepareClassroomMessageCommand(messageCommand.current, fingerprint);
    messageCommand.current = command;
    messageSendActive.current = true;
    setSendingMessage(true);
    try {
      const attachment = messageAttachment ? await uploadClassroomChatAttachment(attendanceSessionId, messageAttachment) : undefined;
      const message = (await apiClient.post<ClassroomMessage>(
        `/admin/academies/${academyId}/offerings/${offeringId}/classroom-sessions/${attendanceSessionId}/messages`,
        { body, commandId: command.commandId, attachmentKey: attachment?.key, attachmentFileName: attachment?.fileName, attachmentContentType: attachment?.contentType },
      )).data;
      setMessages((current) => mergeClassroomMessages(current, [message]));
      setMessageDraft("");
      setMessageAttachment(undefined);
      setMessageAttachmentInputVersion((current) => current + 1);
      if (messageCommand.current?.commandId === command.commandId) messageCommand.current = undefined;
    } catch {
      feedback.error("No se pudo enviar el mensaje", "El aula debe estar abierta y el mensaje debe tener contenido válido.");
    } finally {
      messageSendActive.current = false;
      setSendingMessage(false);
    }
  };

  const createModule = async (event: FormEvent) => {
    event.preventDefault();
    if (!academyId || !courseId) return;
    try {
      const created = (await apiClient.post<{ id: string }>(`/admin/academies/${academyId}/courses/${courseId}/modules`, {
        name: moduleForm.name,
        sortOrder: content.length + 1,
      })).data;
      await loadContent(academyId, courseId);
      setModuleId(created.id);
      setCategoryId("");
      setActivityId("");
      setSheetId("");
      setContentEditor({ kind: "module", mode: "edit" });
      feedback.success("Módulo creado", "El módulo se agregó al curso y permanece seleccionado para continuar su preparación.");
    } catch {
      feedback.error("No se pudo crear el módulo", "Escribe un nombre válido e inténtalo nuevamente.");
    }
  };
  const saveModule = async (event: FormEvent) => {
    event.preventDefault();
    if (!academyId || !courseId || !selectedModule) return;
    try {
      await apiClient.put(`/admin/academies/${academyId}/courses/${courseId}/modules/${selectedModule.id}`, {
        name: moduleForm.name,
        sortOrder: selectedModule.sortOrder,
      });
      await loadContent(academyId, courseId);
      feedback.success("Módulo actualizado", "El nombre se guardó sin abandonar el contenido del curso.");
    } catch {
      feedback.error("No se pudo actualizar el módulo", "Escribe un nombre válido e inténtalo nuevamente.");
    }
  };
  const moveModule = async (id: string, direction: -1 | 1) => {
    if (!academyId || !courseId) return;
    const currentIndex = content.findIndex((item) => item.id === id);
    const targetIndex = currentIndex + direction;
    if (currentIndex < 0 || targetIndex < 0 || targetIndex >= content.length) return;
    const ordered = content.map((item) => item.id);
    [ordered[currentIndex], ordered[targetIndex]] = [ordered[targetIndex], ordered[currentIndex]];
    try {
      await apiClient.put(`/admin/academies/${academyId}/courses/${courseId}/modules/order`, { moduleIds: ordered });
      await loadContent(academyId, courseId);
      feedback.success("Módulos reordenados", "El nuevo orden quedó guardado para docentes y alumnos.");
    } catch {
      feedback.error("No se pudo cambiar el orden", "Se conservó el orden anterior. Actualiza la pantalla e inténtalo nuevamente.");
    }
  };
  const deleteModule = async (item: Module) => {
    if (!academyId || !courseId) return;
    const activityCount = item.categories.reduce((total, category) => total + category.activities.length, 0);
    const confirmed = await feedback.confirm(
      "Eliminar módulo",
      `Se eliminará “${item.name}” junto con ${item.categories.length} categoría(s) y ${activityCount} actividad(es). Esta acción no se puede deshacer.`,
      { confirmLabel: "Eliminar", cancelLabel: "Cancelar" },
    );
    if (!confirmed) return;
    try {
      await apiClient.delete(`/admin/academies/${academyId}/courses/${courseId}/modules/${item.id}`);
      if (moduleId === item.id) {
        selectModule("");
        if (contentEditor?.kind === "module") closeContentEditor();
      }
      await loadContent(academyId, courseId);
      feedback.success("Módulo eliminado", "El contenido y el orden restante del curso fueron actualizados.");
    } catch {
      feedback.error("No se pudo eliminar el módulo", "Actualiza el contenido del curso e inténtalo nuevamente.");
    }
  };
  const createCategory = async (event: FormEvent) => {
    event.preventDefault();
    if (!academyId || !courseId || !selectedModule) return;
    try {
      const sortOrder = selectedModule.categories.length + 1;
      const created = (await apiClient.post<{ id: string }>(
        `/admin/academies/${academyId}/courses/${courseId}/modules/${selectedModule.id}/categories`,
        { ...newCategoryForm, sortOrder },
      )).data;
      await loadContent(academyId, courseId);
      setCategoryId(created.id);
      setActivityId("");
      setSheetId("");
      setCategoryForm({ ...newCategoryForm, sortOrder: String(sortOrder) });
      setNewCategoryForm({ name: "", description: "" });
      setContentEditor((current) => ({ kind: "category", mode: "edit", returnTo: current?.returnTo ?? "module" }));
      feedback.success("Categoría creada", "Se agregó con su actividad y hoja iniciales, como en legacy.");
    } catch {
      feedback.error("No se pudo crear la categoría", "Escribe un nombre válido e inténtalo nuevamente.");
    }
  };
  const saveCategory = async (event: FormEvent) => {
    event.preventDefault();
    if (!academyId || !courseId || !selectedModule || !selectedCategory) return;
    try {
      await apiClient.put(
        `/admin/academies/${academyId}/courses/${courseId}/modules/${selectedModule.id}/categories/${selectedCategory.id}`,
        { ...categoryForm, sortOrder: selectedCategory.sortOrder },
      );
      await loadContent(academyId, courseId);
      feedback.success("Categoría actualizada", "El nombre y la descripción se guardaron dentro del módulo.");
    } catch {
      feedback.error("No se pudo actualizar la categoría", "Verifica el nombre y la descripción.");
    }
  };
  const moveCategory = async (id: string, direction: -1 | 1, parentModule = selectedModule) => {
    if (!academyId || !courseId || !parentModule) return;
    const currentIndex = parentModule.categories.findIndex((item) => item.id === id);
    const targetIndex = currentIndex + direction;
    if (currentIndex < 0 || targetIndex < 0 || targetIndex >= parentModule.categories.length) return;
    const ordered = parentModule.categories.map((item) => item.id);
    [ordered[currentIndex], ordered[targetIndex]] = [ordered[targetIndex], ordered[currentIndex]];
    try {
      await apiClient.put(
        `/admin/academies/${academyId}/courses/${courseId}/modules/${parentModule.id}/categories/order`,
        { categoryIds: ordered },
      );
      await loadContent(academyId, courseId);
      feedback.success("Categorías reordenadas", "El orden del árbol del curso quedó guardado.");
    } catch {
      feedback.error("No se pudo cambiar el orden", "Se conservó el orden anterior. Actualiza la pantalla e inténtalo nuevamente.");
    }
  };
  const deleteCategory = async (item: Category, parentModule = selectedModule) => {
    if (!academyId || !courseId || !parentModule) return;
    const sheetCount = item.activities.reduce((total, activity) => total + activity.sheets.length, 0);
    const confirmed = await feedback.confirm(
      "Eliminar categoría",
      `Se eliminará “${item.name}” junto con ${item.activities.length} actividad(es) y ${sheetCount} hoja(s). Esta acción no se puede deshacer.`,
      { confirmLabel: "Eliminar", cancelLabel: "Cancelar" },
    );
    if (!confirmed) return;
    try {
      await apiClient.delete(
        `/admin/academies/${academyId}/courses/${courseId}/modules/${parentModule.id}/categories/${item.id}`,
      );
      if (categoryId === item.id) {
        selectCategory("");
        if (contentEditor?.kind === "category") closeContentEditor();
      }
      await loadContent(academyId, courseId);
      feedback.success("Categoría eliminada", "Sus dependencias y el orden restante fueron actualizados.");
    } catch {
      feedback.error("No se pudo eliminar la categoría", "Actualiza el contenido del curso e inténtalo nuevamente.");
    }
  };
  const createActivity = async (event: FormEvent) => {
    event.preventDefault();
    if (!academyId || !courseId || !selectedModule || !selectedCategory) return;
    try {
      const sortOrder = selectedCategory.activities.length + 1;
      const created = (await apiClient.post<{ id: string }>(
        `/admin/academies/${academyId}/courses/${courseId}/modules/${selectedModule.id}/categories/${selectedCategory.id}/activities`,
        activityPayload(newActivityForm, sortOrder),
      )).data;
      await loadContent(academyId, courseId);
      setNewActivityForm({ name: "", description: "", activityType: "board", estimatedMinutes: "0", maximumQuestions: "", sortOrder: "1", boardPgn: "", boardPgnFileName: "" });
      setActivityId(created.id);
      setSheetId("");
      setActivityForm({ ...newActivityForm, sortOrder: String(sortOrder) });
      setContentEditor((current) => ({ kind: "activity", mode: "edit", returnTo: current?.returnTo ?? "category" }));
      feedback.success("Actividad creada", "Se agregó con su hoja inicial y el tipo válido seleccionado.");
    } catch {
      feedback.error("No se pudo crear la actividad", "Verifica el nombre, el tipo y los valores requeridos.");
    }
  };
  const saveActivity = async (event: FormEvent) => {
    event.preventDefault();
    if (!academyId || !courseId || !selectedModule || !selectedCategory || !selectedActivity) return;
    try {
      await apiClient.put(
        `/admin/academies/${academyId}/courses/${courseId}/modules/${selectedModule.id}/categories/${selectedCategory.id}/activities/${selectedActivity.id}`,
        activityPayload(activityForm, selectedActivity.sortOrder),
      );
      await loadContent(academyId, courseId);
      feedback.success("Actividad actualizada", "El tipo y la configuración quedaron guardados.");
    } catch {
      feedback.error("No se pudo actualizar la actividad", "Verifica el nombre, el tipo y los valores requeridos.");
    }
  };
  const setActivityVisibility = async (item: Activity, isVisible: boolean) => {
    if (!academyId || !courseId || !selectedModule || !selectedCategory) return;
    try {
      await apiClient.put(
        `/admin/academies/${academyId}/courses/${courseId}/modules/${selectedModule.id}/categories/${selectedCategory.id}/activities/${item.id}/visibility`,
        { isVisible },
      );
      await loadContent(academyId, courseId);
      feedback.success(isVisible ? "Actividad habilitada" : "Actividad deshabilitada", isVisible ? "Los alumnos ya pueden ver la actividad." : "La actividad queda interna y deja de mostrarse a los alumnos.");
    } catch {
      feedback.error("No se pudo cambiar la visibilidad", "Actualiza el contenido e inténtalo nuevamente.");
    }
  };
  const moveActivity = async (id: string, direction: -1 | 1, parentModule = selectedModule, parentCategory = selectedCategory) => {
    if (!academyId || !courseId || !parentModule || !parentCategory) return;
    const currentIndex = parentCategory.activities.findIndex((item) => item.id === id);
    const targetIndex = currentIndex + direction;
    if (currentIndex < 0 || targetIndex < 0 || targetIndex >= parentCategory.activities.length) return;
    const ordered = parentCategory.activities.map((item) => item.id);
    [ordered[currentIndex], ordered[targetIndex]] = [ordered[targetIndex], ordered[currentIndex]];
    try {
      await apiClient.put(
        `/admin/academies/${academyId}/courses/${courseId}/modules/${parentModule.id}/categories/${parentCategory.id}/activities/order`,
        { activityIds: ordered },
      );
      await loadContent(academyId, courseId);
      feedback.success("Actividades reordenadas", "El nuevo orden quedó guardado para docentes y alumnos.");
    } catch {
      feedback.error("No se pudo cambiar el orden", "Se conservó el orden anterior. Actualiza la pantalla e inténtalo nuevamente.");
    }
  };
  const deleteActivity = async (item: Activity, parentModule = selectedModule, parentCategory = selectedCategory) => {
    if (!academyId || !courseId || !parentModule || !parentCategory) return;
    const confirmed = await feedback.confirm(
      "Eliminar actividad",
      `Se eliminará “${item.name}” junto con ${item.sheets.length} hoja(s). Esta acción no se puede deshacer.`,
      { confirmLabel: "Eliminar", cancelLabel: "Cancelar" },
    );
    if (!confirmed) return;
    try {
      await apiClient.delete(
        `/admin/academies/${academyId}/courses/${courseId}/modules/${parentModule.id}/categories/${parentCategory.id}/activities/${item.id}`,
      );
      if (activityId === item.id) {
        selectActivity("");
        if (contentEditor?.kind === "activity") closeContentEditor();
      }
      await loadContent(academyId, courseId);
      feedback.success("Actividad eliminada", "Sus hojas, avances y el orden restante fueron actualizados.");
    } catch {
      feedback.error("No se pudo eliminar la actividad", "Actualiza el contenido del curso e inténtalo nuevamente.");
    }
  };

  const selectedCourse = courses.find((item) => item.id === courseId);
  const selectedAcademy = academies.find((item) => item.id === academyId);
  const selectedModule = content.find((item) => item.id === moduleId);
  const selectedCategory = selectedModule?.categories.find(
    (item) => item.id === categoryId,
  );
  const selectedActivity = selectedCategory?.activities.find(
    (item) => item.id === activityId,
  );
  const selectedSheet = selectedActivity?.sheets.find(
    (item) => item.id === sheetId,
  );
  const selectedOffering = offerings.find((item) => item.id === offeringId);
  const isContextualGroupConfiguration = Boolean(
    contextualAcademyId && contextualCourseId && contextualOfferingId,
  );
  useEffect(() => {
    if (!selectedOffering) return;
    setClassroomMode(selectedOffering.classroomMode ?? "Scheduled");
    setFreeClassroomStartsAt(
      localDate(new Date(selectedOffering.classroomAvailableFromUtc ?? selectedOffering.startsAtUtc)),
    );
  }, [selectedOffering?.id, selectedOffering?.classroomMode, selectedOffering?.classroomAvailableFromUtc, selectedOffering?.startsAtUtc]);
  const selectModule = (id: string) => {
    const item = content.find((current) => current.id === id);
    setModuleId(id);
    setCategoryId("");
    setActivityId("");
    setSheetId("");
    setModuleForm(
      item
        ? { name: item.name, sortOrder: String(item.sortOrder) }
        : { name: "", sortOrder: "2" },
    );
  };
  const selectCategory = (id: string) => {
    const item = selectedModule?.categories.find(
      (current) => current.id === id,
    );
    setCategoryId(id);
    setActivityId("");
    setSheetId("");
    setCategoryForm(
      item
        ? {
            name: item.name,
            description: item.description,
            sortOrder: String(item.sortOrder),
          }
        : { name: "", description: "", sortOrder: "1" },
    );
  };
  const selectActivity = (id: string) => {
    const item = selectedCategory?.activities.find(
      (current) => current.id === id,
    );
    setActivityId(id);
    setSheetId("");
    setActivityForm(
      item
        ? {
            name: item.name,
            description: item.description,
            activityType: item.activityType,
            estimatedMinutes: String(item.estimatedMinutes),
            maximumQuestions: item.maximumQuestions?.toString() ?? "",
            sortOrder: String(item.sortOrder),
            boardPgn: item.activityType === "board" ? item.sheets[0]?.text1 ?? "" : "",
            boardPgnFileName: item.activityType === "board" && item.sheets[0]?.text1 ? "PGN guardado" : "",
          }
        : {
            name: "",
            description: "",
            activityType: "board",
            estimatedMinutes: "0",
            maximumQuestions: "",
            sortOrder: "1",
            boardPgn: "",
            boardPgnFileName: "",
          },
    );
  };
  const selectSheet = (id: string) => {
    const item = selectedActivity?.sheets.find((current) => current.id === id);
    setSheetId(id);
    setSheetForm(
      item
        ? {
            name: item.name,
            description: item.description,
            text1: item.text1 ?? "",
            score: String(item.score),
            sortOrder: String(item.sortOrder),
            questionType: item.questionType ?? "UnaOpcion",
          }
        : { name: "", description: "", text1: "", score: "0", sortOrder: "1", questionType: "UnaOpcion" },
    );
    setOptionForm({ name: "", description: "", isCorrect: false });
    setEditingOptionId("");
  };

  const closeContentEditor = () => {
    setContentEditor(null);
    setEditingOptionId("");
    setOptionForm({ name: "", description: "", isCorrect: false });
  };
  const openModuleEditor = (item?: Module) => {
    setModuleId(item?.id ?? "");
    setCategoryId("");
    setActivityId("");
    setSheetId("");
    setModuleForm({ name: item?.name ?? "", sortOrder: String(item?.sortOrder ?? content.length + 1) });
    setContentEditor({ kind: "module", mode: item ? "edit" : "create" });
  };
  const openCategoryEditor = (parent: Module, item?: Category, returnTo: ContentEditorKind = "module") => {
    setModuleId(parent.id);
    setCategoryId(item?.id ?? "");
    setActivityId("");
    setSheetId("");
    if (item) setCategoryForm({ name: item.name, description: item.description, sortOrder: String(item.sortOrder) });
    else setNewCategoryForm({ name: "", description: "" });
    setContentEditor({ kind: "category", mode: item ? "edit" : "create", returnTo });
  };
  const openActivityEditor = (parentModule: Module, parentCategory: Category, item?: Activity, returnTo: ContentEditorKind = "category") => {
    setModuleId(parentModule.id);
    setCategoryId(parentCategory.id);
    setActivityId(item?.id ?? "");
    setSheetId("");
    const form = item
      ? { name: item.name, description: item.description, activityType: item.activityType, estimatedMinutes: String(item.estimatedMinutes), maximumQuestions: item.maximumQuestions?.toString() ?? "", sortOrder: String(item.sortOrder), boardPgn: item.activityType === "board" ? item.sheets[0]?.text1 ?? "" : "", boardPgnFileName: item.activityType === "board" && item.sheets[0]?.text1 ? "PGN guardado" : "" }
      : { name: "", description: "", activityType: "board", estimatedMinutes: "0", maximumQuestions: "", sortOrder: String(parentCategory.activities.length + 1), boardPgn: "", boardPgnFileName: "" };
    if (item) setActivityForm(form); else setNewActivityForm(form);
    setContentEditor({ kind: "activity", mode: item ? "edit" : "create", returnTo });
  };
  const openSheetEditor = (parentModule: Module, parentCategory: Category, parentActivity: Activity, item?: Sheet, returnTo: ContentEditorKind = "activity") => {
    setModuleId(parentModule.id);
    setCategoryId(parentCategory.id);
    setActivityId(parentActivity.id);
    setSheetId(item?.id ?? "");
    setSheetForm(item
      ? { name: item.name, description: item.description, text1: item.text1 ?? "", score: String(item.score), sortOrder: String(item.sortOrder), questionType: item.questionType ?? "UnaOpcion" }
      : { name: "", description: "", text1: "", score: "0", sortOrder: String(parentActivity.sheets.length + 1), questionType: "UnaOpcion" });
    setOptionForm({ name: "", description: "", isCorrect: false });
    setEditingOptionId("");
    setContentEditor({ kind: "sheet", mode: item ? "edit" : "create", returnTo });
  };
  const returnFromContentEditor = () => {
    if (!contentEditor?.returnTo) return closeContentEditor();
    setContentEditor({ kind: contentEditor.returnTo, mode: "edit", returnTo: contentEditor.returnTo === "module" ? undefined : contentEditor.returnTo === "category" ? "module" : "category" });
  };

  useEffect(() => {
    if (!contentEditor) return;
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === "Escape") closeContentEditor();
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [contentEditor]);

  const sheetBasePath = selectedModule && selectedCategory && selectedActivity
    ? `/admin/academies/${academyId}/courses/${courseId}/modules/${selectedModule.id}/categories/${selectedCategory.id}/activities/${selectedActivity.id}/sheets`
    : "";
  const moveSheet = async (id: string, direction: -1 | 1) => {
    if (!sheetBasePath || !selectedActivity) return;
    const currentIndex = selectedActivity.sheets.findIndex((item) => item.id === id);
    const targetIndex = currentIndex + direction;
    if (currentIndex < 0 || targetIndex < 0 || targetIndex >= selectedActivity.sheets.length) return;
    const ordered = selectedActivity.sheets.map((item) => item.id);
    [ordered[currentIndex], ordered[targetIndex]] = [ordered[targetIndex], ordered[currentIndex]];
    try {
      await apiClient.put(`${sheetBasePath}/order`, { sheetIds: ordered });
      await loadContent(academyId, courseId);
      feedback.success("Hojas reordenadas", "El orden de preguntas quedó guardado.");
    } catch { feedback.error("No se pudo cambiar el orden", "Actualiza el contenido e inténtalo nuevamente."); }
  };
  const deleteSheet = async (item: Sheet) => {
    if (!sheetBasePath) return;
    if (!await feedback.confirm("Eliminar hoja", `Se eliminará “${item.name}” y sus opciones. La actividad debe conservar al menos una hoja.`, { confirmLabel: "Eliminar", cancelLabel: "Cancelar" })) return;
    try {
      await apiClient.delete(`${sheetBasePath}/${item.id}`);
      if (sheetId === item.id) {
        selectSheet("");
        if (contentEditor?.kind === "sheet") closeContentEditor();
      }
      await loadContent(academyId, courseId);
      feedback.success("Hoja eliminada", "El orden restante fue actualizado.");
    } catch { feedback.error("No se pudo eliminar la hoja", "No se puede eliminar la última hoja de una actividad ni una hoja con dependencias no válidas."); }
  };
  const saveOption = async (event?: FormEvent) => {
    event?.preventDefault();
    if (!sheetBasePath || !selectedSheet) return;
    const options = selectedSheet.options ?? [];
    const payload = { ...optionForm, sortOrder: editingOptionId ? (options.find((item) => item.id === editingOptionId)?.sortOrder ?? 1) : options.length + 1 };
    try {
      if (editingOptionId) await apiClient.put(`${sheetBasePath}/${selectedSheet.id}/options/${editingOptionId}`, payload);
      else await apiClient.post(`${sheetBasePath}/${selectedSheet.id}/options`, payload);
      setOptionForm({ name: "", description: "", isCorrect: false });
      setEditingOptionId("");
      await loadContent(academyId, courseId);
      feedback.success(editingOptionId ? "Opción actualizada" : "Opción creada", "La respuesta quedó asociada a la hoja.");
    } catch { feedback.error("No se pudo guardar la opción", "Verifica el texto y la configuración de validez."); }
  };
  const moveOption = async (id: string, direction: -1 | 1) => {
    if (!sheetBasePath || !selectedSheet) return;
    const options = selectedSheet.options ?? [];
    const currentIndex = options.findIndex((item) => item.id === id);
    const targetIndex = currentIndex + direction;
    if (currentIndex < 0 || targetIndex < 0 || targetIndex >= options.length) return;
    const ordered = options.map((item) => item.id);
    [ordered[currentIndex], ordered[targetIndex]] = [ordered[targetIndex], ordered[currentIndex]];
    try { await apiClient.put(`${sheetBasePath}/${selectedSheet.id}/options/order`, { optionIds: ordered }); await loadContent(academyId, courseId); }
    catch { feedback.error("No se pudo ordenar la opción", "Actualiza el contenido e inténtalo nuevamente."); }
  };
  const deleteOption = async (item: SheetOption) => {
    if (!sheetBasePath || !selectedSheet || !await feedback.confirm("Eliminar opción", `Se eliminará “${item.name}”.`, { confirmLabel: "Eliminar", cancelLabel: "Cancelar" })) return;
    try { await apiClient.delete(`${sheetBasePath}/${selectedSheet.id}/options/${item.id}`); await loadContent(academyId, courseId); feedback.success("Opción eliminada", "Las opciones restantes fueron reordenadas."); }
    catch { feedback.error("No se pudo eliminar la opción", "Las opciones con respuestas de alumnos se conservan para proteger resultados."); }
  };

  const saveSheet = async (event: FormEvent) => {
    event.preventDefault();
    if (!sheetBasePath || !selectedActivity) return;
    const payload = { ...sheetForm, score: Number(sheetForm.score), sortOrder: contentEditor?.mode === "create" ? selectedActivity.sheets.length + 1 : Number(sheetForm.sortOrder) };
    try {
      if (contentEditor?.mode === "create") {
        const created = (await apiClient.post<{ id: string }>(sheetBasePath, payload)).data;
        await loadContent(academyId, courseId);
        setSheetId(created.id);
        setContentEditor((current) => current ? { ...current, mode: "edit" } : current);
        feedback.success("Hoja creada", "La hoja fue asociada a la actividad y ya puedes configurar sus opciones.");
      } else if (selectedSheet) {
        await apiClient.put(`${sheetBasePath}/${selectedSheet.id}`, payload);
        await loadContent(academyId, courseId);
        feedback.success("Hoja actualizada", "La configuración de la hoja quedó guardada.");
      }
    } catch {
      feedback.error("No se pudo guardar la hoja", "Verifica los campos requeridos e inténtalo nuevamente.");
    }
  };

  const enrollmentPagination = useBackofficePagination(enrollments);
  const attendancePagination = useBackofficePagination(attendances);
  const filteredMessages = filterClassroomMessages(messages, messageSearch);
  const messagePagination = useBackofficePagination(filteredMessages);
  const assignmentPagination = useBackofficePagination(assignments);
  const assignmentAttemptPagination = useBackofficePagination(assignmentAttempts);
  const sessionsByDate = [...sessions].sort((left, right) => new Date(left.startsAtUtc).getTime() - new Date(right.startsAtUtc).getTime());
  const sessionPagination = useBackofficePagination(sessionsByDate);
  const filteredClassroomOverview = classroomOverview.filter((item) => {
    const academy = normalizeOverviewSearch(overviewFilters.academy);
    const course = normalizeOverviewSearch(overviewFilters.course);
    const offering = normalizeOverviewSearch(overviewFilters.offering);
    const owner = normalizeOverviewSearch(overviewFilters.owner);
    return (!academy || normalizeOverviewSearch(item.academyName).includes(academy))
      && (!course || normalizeOverviewSearch(`${item.courseName} ${item.courseCode}`).includes(course))
      && (!offering || normalizeOverviewSearch(item.offeringName).includes(offering))
      && (!owner || normalizeOverviewSearch(`${item.ownerDisplayName} ${item.ownerUserName}`).includes(owner));
  });
  const classroomOverviewPagination = useBackofficePagination(filteredClassroomOverview);

  return (
    <div className="admin-page">
      <div className="admin-page-heading">
        <span>Operaciones</span>
        <h1>Aula virtual</h1>
        <p>{returnTo ? "Aula abierta desde la oferta seleccionada. Conserva Academia → Curso → Oferta al volver." : "Consulta las clases virtuales disponibles para tu perfil y gestiona su configuración."}</p>
        {returnTo && <a className="button button-small button-ghost" href={returnTo}>{returnTo === "/academias" || returnTo === "/admin/mis-cursos" ? "Volver a mis cursos" : "Volver a la academia"}</a>}
      </div>
      {!contextualOfferingId && <section className="admin-panel classroom-overview-panel" aria-labelledby="classroom-overview-title">
        <div className="classroom-overview-heading">
          <div>
            <span>Seguimiento operativo</span>
            <h2 id="classroom-overview-title">Clases virtuales</h2>
            <p>Consulta el estado, programación y participación de las aulas disponibles para tu perfil.</p>
          </div>
          <strong>{filteredClassroomOverview.length} clase(s)</strong>
        </div>
        <div className="classroom-overview-filters" role="search" aria-label="Buscar clases virtuales">
          <label>
            Academia
            <input type="search" value={overviewFilters.academy} placeholder="Nombre de academia" onChange={(event) => { setOverviewFilters({ ...overviewFilters, academy: event.target.value }); classroomOverviewPagination.setPage(1); }} />
          </label>
          <label>
            Curso
            <input type="search" value={overviewFilters.course} placeholder="Nombre o código" onChange={(event) => { setOverviewFilters({ ...overviewFilters, course: event.target.value }); classroomOverviewPagination.setPage(1); }} />
          </label>
          <label>
            Grupo
            <input type="search" value={overviewFilters.offering} placeholder="Nombre del grupo" onChange={(event) => { setOverviewFilters({ ...overviewFilters, offering: event.target.value }); classroomOverviewPagination.setPage(1); }} />
          </label>
          <label>
            Propietario
            <input type="search" value={overviewFilters.owner} placeholder="Nombre o usuario" onChange={(event) => { setOverviewFilters({ ...overviewFilters, owner: event.target.value }); classroomOverviewPagination.setPage(1); }} />
          </label>
        </div>
        <div className="record-grid-scroll classroom-overview-grid-scroll">
          <table className="record-grid classroom-overview-grid">
            <thead>
              <tr>
                <th>Academia y propietario</th>
                <th>Curso y grupo</th>
                <th>Docente</th>
                <th>Programación</th>
                <th>Estado</th>
                <th>Participación</th>
                <th>Acciones</th>
              </tr>
            </thead>
            <tbody>
              {classroomOverviewPagination.pageItems.map((item) => (
                <tr key={item.sessionId}>
                  <td><strong>{item.academyName}</strong><small>{item.ownerDisplayName} · {item.ownerUserName}</small></td>
                  <td><strong>{item.courseName}</strong><small>{item.courseCode} · {item.offeringName}</small></td>
                  <td>{item.teacherDisplayName}</td>
                  <td><strong>{formatClassroomDateTime(item.startsAtUtc)}</strong><small>Hasta {formatClassroomDateTime(item.endsAtUtc)}</small></td>
                  <td><span className={`classroom-status-badge is-${item.status.toLocaleLowerCase()}`}>{classroomStatusLabel(item.status, item.transmissionActive)}</span></td>
                  <td><strong>{item.attendedStudents}/{item.enrolledStudents}</strong><small>asistentes / matriculados</small></td>
                  <td><a className="button button-small button-ghost" href={`/admin/aula-virtual/configurar?academyId=${encodeURIComponent(item.academyId)}&courseId=${encodeURIComponent(item.courseId)}&offeringId=${encodeURIComponent(item.offeringId)}`}>Gestionar</a></td>
                </tr>
              ))}
              {classroomOverviewPagination.total === 0 && (
                <tr><td className="record-grid-empty" colSpan={7}>{classroomOverview.length === 0 ? "Aún no hay clases virtuales programadas para tu alcance." : "No hay clases que coincidan con los filtros."}</td></tr>
              )}
            </tbody>
          </table>
        </div>
        <BackofficePagination {...classroomOverviewPagination} label="clases virtuales" />
      </section>}
      <div className="admin-section-heading" id="configuracion-aula">
        <span>{isContextualGroupConfiguration ? "Grupo seleccionado" : "Configuración"}</span>
        <h2>{isContextualGroupConfiguration ? "Configurar contenido y sesiones" : "Gestionar academia, curso, contenido, grupo y sesión"}</h2>
      </div>
      {isContextualGroupConfiguration && (
        <section className="admin-panel classroom-context-summary" aria-labelledby="classroom-context-title">
          <div className="admin-section-heading">
            <span>Grupo ofertado</span>
            <h2 id="classroom-context-title">{selectedOffering?.name ?? "Cargando grupo…"}</h2>
          </div>
          <div className="classroom-overview-summary">
            <article>
              <span>Academia</span>
              <strong>{selectedAcademy?.name ?? "Cargando…"}</strong>
              <small>{selectedAcademy?.code ?? ""}</small>
            </article>
            <article>
              <span>Curso</span>
              <strong>{selectedCourse?.name ?? "Cargando…"}</strong>
              <small>{selectedCourse?.code ?? ""}</small>
            </article>
            <article>
              <span>Grupo</span>
              <strong>{selectedOffering?.name ?? "Cargando…"}</strong>
              <small>{selectedOffering?.schedule || "Sin horario visible"}</small>
            </article>
            <article>
              <span>Programación</span>
              <strong>{sessions.filter((session) => session.status !== "Cancelled").length}/{selectedOffering?.sessionCount ?? 0} sesiones</strong>
              <small>{selectedOffering ? `${formatClassroomDateTime(selectedOffering.startsAtUtc)} — ${formatClassroomDateTime(selectedOffering.endsAtUtc)}` : "Cargando…"}</small>
            </article>
          </div>
          {selectedOffering?.description && <p>{selectedOffering.description}</p>}
        </section>
      )}
      {!isContextualGroupConfiguration && <section className="admin-panel">
        <h2>1. Academia y curso</h2>
        <label>
          Academia
          <select
            value={academyId}
            onChange={(event) => setAcademyId(event.target.value)}
          >
            <option value="">Selecciona una academia</option>
            {academies.map((item) => (
              <option key={item.id} value={item.id}>
                {item.name} ({item.code})
              </option>
            ))}
          </select>
        </label>
        {academyId && (
          <form className="inline-form" onSubmit={saveCourse}>
            <label>
              Código
              <input
                required
                value={courseForm.code}
                onChange={(event) =>
                  setCourseForm({ ...courseForm, code: event.target.value })
                }
              />
            </label>
            <label>
              Curso
              <input
                required
                value={courseForm.name}
                onChange={(event) =>
                  setCourseForm({ ...courseForm, name: event.target.value })
                }
              />
            </label>
            <label>
              Descripción
              <textarea
                value={courseForm.description}
                onChange={(event) =>
                  setCourseForm({
                    ...courseForm,
                    description: event.target.value,
                  })
                }
              />
            </label>
            <button className="button button-ghost">
              {editingCourseId ? "Guardar curso" : "Crear curso"}
            </button>
            {editingCourseId && (
              <button
                type="button"
                className="button button-small button-ghost"
                onClick={() => {
                  setEditingCourseId("");
                  setCourseForm({ code: "", name: "", description: "" });
                }}
              >
                Cancelar edición
              </button>
            )}
          </form>
        )}
        {courses.length > 0 && (
          <label>
            Curso
            <select
              value={courseId}
              onChange={(event) => setCourseId(event.target.value)}
            >
              <option value="">Selecciona un curso</option>
              {courses.map((item) => (
                <option key={item.id} value={item.id}>
                  {item.name} ({item.code}){item.isActive ? "" : " · Retirado"}
                </option>
              ))}
            </select>
          </label>
        )}
        {selectedCourse && (
          <div className="catalog-actions">
            <span>{selectedCourse.description || "Sin descripción"} · {selectedCourse.isActive ? "Publicado" : "Retirado"}</span>
            <button
              type="button"
              className="button button-small button-ghost"
              onClick={() => {
                setEditingCourseId(selectedCourse.id);
                setCourseForm({ code: selectedCourse.code, name: selectedCourse.name, description: selectedCourse.description });
              }}
            >
              Editar curso
            </button>
            <button type="button" className="button button-small button-ghost" onClick={() => void updateCoursePublication()}>
              {selectedCourse.isActive ? "Retirar curso" : "Publicar curso"}
            </button>
          </div>
        )}
      </section>}
      {courseId && (
        <section className="admin-panel">
          <h2>{isContextualGroupConfiguration ? "Contenido y actividades" : "2. Contenido del curso"}</h2>
          <div className="course-content-heading">
            <p>Organiza el aula como en legacy: módulo → categoría → actividad → hoja. Edita cada nivel sin perder de vista la estructura.</p>
            <button className="button button-green" type="button" onClick={() => openModuleEditor()}>+ Nuevo módulo</button>
          </div>
          <div className="course-content-outline" aria-label="Contenido del curso">
            {content.length === 0 && <p className="course-module-empty">Este curso todavía no tiene módulos.</p>}
            {content.map((module, index) => (
              <article className="course-content-node course-content-module" key={module.id}>
                <div className="course-content-node-row">
                  <button className="course-content-node-title" type="button" onClick={() => openModuleEditor(module)}>
                    <span aria-hidden="true">◆</span><span><small>Módulo {index + 1}</small><strong>{module.name}</strong><em>{module.categories.length} categoría(s)</em></span>
                  </button>
                  <div className="course-content-node-actions" aria-label={`Acciones de ${module.name}`}>
                    <button type="button" onClick={() => openCategoryEditor(module)} aria-label={`Agregar categoría a ${module.name}`}>＋<span>Categoría</span></button>
                    <button type="button" disabled={index === 0} onClick={() => void moveModule(module.id, -1)} aria-label={`Subir ${module.name}`}>↑</button>
                    <button type="button" disabled={index === content.length - 1} onClick={() => void moveModule(module.id, 1)} aria-label={`Bajar ${module.name}`}>↓</button>
                    <button type="button" onClick={() => openModuleEditor(module)}>Editar</button>
                    <button className="is-danger" type="button" onClick={() => void deleteModule(module)}>Eliminar</button>
                  </div>
                </div>
                <div className="course-content-children">
                  {module.categories.map((category, categoryIndex) => (
                    <article className="course-content-node course-content-category" key={category.id}>
                      <div className="course-content-node-row">
                        <button className="course-content-node-title" type="button" onClick={() => openCategoryEditor(module, category)}>
                          <span aria-hidden="true">⚑</span><span><small>Categoría {categoryIndex + 1}</small><strong>{category.name}</strong><em>{category.activities.length} actividad(es)</em></span>
                        </button>
                        <div className="course-content-node-actions" aria-label={`Acciones de ${category.name}`}>
                          <button type="button" onClick={() => openActivityEditor(module, category)} aria-label={`Agregar actividad a ${category.name}`}>＋<span>Actividad</span></button>
                          <button type="button" disabled={categoryIndex === 0} onClick={() => void moveCategory(category.id, -1, module)} aria-label={`Subir ${category.name}`}>↑</button>
                          <button type="button" disabled={categoryIndex === module.categories.length - 1} onClick={() => void moveCategory(category.id, 1, module)} aria-label={`Bajar ${category.name}`}>↓</button>
                          <button type="button" onClick={() => openCategoryEditor(module, category)}>Editar</button>
                          <button className="is-danger" type="button" onClick={() => void deleteCategory(category, module)}>Eliminar</button>
                        </div>
                      </div>
                      <div className="course-content-children">
                        {category.activities.map((activity, activityIndex) => {
                          const definition = getCourseActivityType(activity.activityType);
                          return <article className="course-content-node course-content-activity" key={activity.id}>
                            <div className="course-content-node-row">
                              <button className="course-content-node-title" type="button" onClick={() => openActivityEditor(module, category, activity)}>
                                <span aria-hidden="true">{definition.icon}</span><span><small>{definition.name}</small><strong>{activity.name}</strong><em>{activity.sheets.length} hoja(s) · {activity.isVisible ? "Público" : "Interno"}</em></span>
                              </button>
                              <div className="course-content-node-actions" aria-label={`Acciones de ${activity.name}`}>
                                <button type="button" onClick={() => openSheetEditor(module, category, activity)} aria-label={`Agregar hoja a ${activity.name}`}>＋<span>Hoja</span></button>
                                <button type="button" disabled={activityIndex === 0} onClick={() => void moveActivity(activity.id, -1, module, category)} aria-label={`Subir ${activity.name}`}>↑</button>
                                <button type="button" disabled={activityIndex === category.activities.length - 1} onClick={() => void moveActivity(activity.id, 1, module, category)} aria-label={`Bajar ${activity.name}`}>↓</button>
                                <button type="button" onClick={() => openActivityEditor(module, category, activity)}>Editar</button>
                                <button className="is-danger" type="button" onClick={() => void deleteActivity(activity, module, category)}>Eliminar</button>
                              </div>
                            </div>
                            {activity.activityType !== "board" && <div className="course-content-children course-content-sheets">
                              {activity.sheets.map((sheet) => <button className="course-content-sheet-link" type="button" key={sheet.id} onClick={() => openSheetEditor(module, category, activity, sheet)}><span>▧</span><strong>{sheet.name}</strong><small>{sheet.score} punto(s) · {(sheet.options ?? []).length} opción(es)</small></button>)}
                            </div>}
                          </article>;
                        })}
                      </div>
                    </article>
                  ))}
                </div>
              </article>
            ))}
          </div>
          {contentEditor && <div className="course-content-editor-backdrop" role="presentation" onMouseDown={(event) => { if (event.target === event.currentTarget) closeContentEditor(); }}>
            <form className="course-content-editor" role="dialog" aria-modal="true" aria-labelledby="course-content-editor-title" onSubmit={contentEditor.kind === "module" ? (contentEditor.mode === "create" ? createModule : saveModule) : contentEditor.kind === "category" ? (contentEditor.mode === "create" ? createCategory : saveCategory) : contentEditor.kind === "activity" ? (contentEditor.mode === "create" ? createActivity : saveActivity) : saveSheet}>
              <header className="course-content-editor-heading">
                <div><span className="course-content-editor-icon" aria-hidden="true">{contentEditor.kind === "module" ? "◆" : contentEditor.kind === "category" ? "⚑" : contentEditor.kind === "activity" ? "♟" : "▧"}</span><span><b>{contentEditor.mode === "create" ? "Nuevo registro" : "Editar registro"}</b><strong id="course-content-editor-title">{contentEditor.kind === "module" ? "Módulo" : contentEditor.kind === "category" ? "Categoría" : contentEditor.kind === "activity" ? "Actividad" : "Hoja"}</strong><small>{[selectedCourse?.name, selectedModule?.name, selectedCategory?.name, selectedActivity?.name].filter(Boolean).join(" → ")}</small></span></div>
                <button type="button" onClick={closeContentEditor} aria-label="Cerrar editor">×</button>
              </header>
              <div className="course-content-editor-body">
                {contentEditor.kind === "module" && <label>Nombre del módulo<input aria-label={contentEditor.mode === "create" ? "Nuevo módulo" : "Nombre del módulo"} required maxLength={200} value={moduleForm.name} onChange={(event) => setModuleForm({ ...moduleForm, name: event.target.value })} /></label>}
                {contentEditor.kind === "category" && <div className="course-content-editor-fields"><label>Nombre de la categoría<input aria-label={contentEditor.mode === "create" ? "Nueva categoría" : "Nombre de la categoría"} required maxLength={200} value={(contentEditor.mode === "create" ? newCategoryForm : categoryForm).name} onChange={(event) => contentEditor.mode === "create" ? setNewCategoryForm({ ...newCategoryForm, name: event.target.value }) : setCategoryForm({ ...categoryForm, name: event.target.value })} /></label><label>Descripción<textarea aria-label="Descripción" maxLength={2000} value={(contentEditor.mode === "create" ? newCategoryForm : categoryForm).description} onChange={(event) => contentEditor.mode === "create" ? setNewCategoryForm({ ...newCategoryForm, description: event.target.value }) : setCategoryForm({ ...categoryForm, description: event.target.value })} /></label></div>}
                {contentEditor.kind === "activity" && <><ActivityFields form={contentEditor.mode === "create" ? newActivityForm : activityForm} setForm={contentEditor.mode === "create" ? setNewActivityForm : setActivityForm} showOrder={false} />{contentEditor.mode === "edit" && selectedActivity && <section className="course-activity-tool"><strong>Herramienta: {getCourseActivityType(selectedActivity.activityType).tool === "board" ? "Tablero del aula" : "Contenido por hojas"}</strong><p>{getCourseActivityType(selectedActivity.activityType).help}</p></section>}</>}
                {contentEditor.kind === "sheet" && <SheetFields form={sheetForm} setForm={setSheetForm} />}

                {contentEditor.mode === "edit" && contentEditor.kind === "module" && selectedModule && <ContentChildren title="Categorías" count={selectedModule.categories.length} addLabel="Agregar categoría" onAdd={() => openCategoryEditor(selectedModule)} empty="Este módulo todavía no tiene categorías.">{selectedModule.categories.map((item, index) => <ContentChild key={item.id} icon="⚑" name={item.name} description={`${item.description || "Sin descripción"} · ${item.activities.length} actividad(es)`} onMoveUp={index === 0 ? undefined : () => void moveCategory(item.id, -1)} onMoveDown={index === selectedModule.categories.length - 1 ? undefined : () => void moveCategory(item.id, 1)} onEdit={() => openCategoryEditor(selectedModule, item)} onDelete={() => void deleteCategory(item)} />)}</ContentChildren>}
                {contentEditor.mode === "edit" && contentEditor.kind === "category" && selectedModule && selectedCategory && <ContentChildren title="Actividades" count={selectedCategory.activities.length} addLabel="Agregar actividad" onAdd={() => openActivityEditor(selectedModule, selectedCategory)} empty="Esta categoría todavía no tiene actividades.">{selectedCategory.activities.map((item, index) => <ContentChild key={item.id} icon={getCourseActivityType(item.activityType).icon} name={item.name} description={`${getCourseActivityType(item.activityType).name} · ${item.sheets.length} hoja(s) · ${item.isVisible ? "Público" : "Interno"}`} extraLabel={item.isVisible ? "Ocultar" : "Publicar"} onExtra={() => void setActivityVisibility(item, !item.isVisible)} onMoveUp={index === 0 ? undefined : () => void moveActivity(item.id, -1)} onMoveDown={index === selectedCategory.activities.length - 1 ? undefined : () => void moveActivity(item.id, 1)} onEdit={() => openActivityEditor(selectedModule, selectedCategory, item)} onDelete={() => void deleteActivity(item)} />)}</ContentChildren>}
                {contentEditor.mode === "edit" && contentEditor.kind === "activity" && selectedModule && selectedCategory && selectedActivity && selectedActivity.activityType !== "board" && <ContentChildren title="Hojas" count={selectedActivity.sheets.length} addLabel="Agregar hoja" onAdd={() => openSheetEditor(selectedModule, selectedCategory, selectedActivity)} empty="Esta actividad todavía no tiene hojas.">{selectedActivity.sheets.map((item, index) => <ContentChild key={item.id} icon="▧" name={item.name} description={`${item.questionType === "SeleccionMultiple" ? "Selección múltiple" : "Una opción"} · ${item.score} punto(s) · ${(item.options ?? []).length} opción(es)`} onMoveUp={index === 0 ? undefined : () => void moveSheet(item.id, -1)} onMoveDown={index === selectedActivity.sheets.length - 1 ? undefined : () => void moveSheet(item.id, 1)} onEdit={() => openSheetEditor(selectedModule, selectedCategory, selectedActivity, item)} onDelete={() => void deleteSheet(item)} />)}</ContentChildren>}
                {contentEditor.mode === "edit" && contentEditor.kind === "sheet" && selectedSheet && <section className="course-content-editor-children"><header><h3>Opciones</h3><span>{(selectedSheet.options ?? []).length}</span></header><div className="course-content-option-form"><label>Texto de la opción<input required maxLength={500} value={optionForm.name} onChange={(event) => setOptionForm({ ...optionForm, name: event.target.value })} /></label><label>Descripción<textarea maxLength={2000} value={optionForm.description} onChange={(event) => setOptionForm({ ...optionForm, description: event.target.value })} /></label><label className="course-option-validity"><input type="checkbox" checked={optionForm.isCorrect} onChange={(event) => setOptionForm({ ...optionForm, isCorrect: event.target.checked })} /> Respuesta correcta</label><button className="button button-green button-small" type="button" onClick={() => void saveOption()}>{editingOptionId ? "Guardar opción" : "Agregar opción"}</button></div><div className="course-content-option-list">{(selectedSheet.options ?? []).map((item, index) => <ContentChild key={item.id} icon={item.isCorrect ? "✓" : "○"} name={item.name} description={`${item.isCorrect ? "Correcta" : "Incorrecta"}${item.description ? ` · ${item.description}` : ""}`} onMoveUp={index === 0 ? undefined : () => void moveOption(item.id, -1)} onMoveDown={index === (selectedSheet.options ?? []).length - 1 ? undefined : () => void moveOption(item.id, 1)} onEdit={() => { setEditingOptionId(item.id); setOptionForm({ name: item.name, description: item.description, isCorrect: item.isCorrect }); }} onDelete={() => void deleteOption(item)} />)}</div></section>}
              </div>
              <footer className="course-content-editor-footer">
                {contentEditor.mode === "edit" && <button className="button button-danger button-small" type="button" onClick={() => { if (contentEditor.kind === "module" && selectedModule) void deleteModule(selectedModule); else if (contentEditor.kind === "category" && selectedCategory) void deleteCategory(selectedCategory); else if (contentEditor.kind === "activity" && selectedActivity) void deleteActivity(selectedActivity); else if (contentEditor.kind === "sheet" && selectedSheet) void deleteSheet(selectedSheet); }}>Eliminar</button>}
                <span />
                <button className="button button-ghost button-small" type="button" onClick={returnFromContentEditor}>{contentEditor.returnTo ? "Volver" : "Cancelar"}</button>
                <button className="button button-green button-small" type="submit">{contentEditor.mode === "create" ? `Crear ${contentEditor.kind === "module" ? "módulo" : contentEditor.kind === "category" ? "categoría" : contentEditor.kind === "activity" ? "actividad" : "hoja"}` : `Guardar ${contentEditor.kind === "module" ? "módulo" : contentEditor.kind === "category" ? "categoría" : contentEditor.kind === "activity" ? "actividad" : "hoja"}`}</button>
              </footer>
            </form>
          </div>}
        </section>
      )}
      {courseId && !isContextualGroupConfiguration && (
        <section className="admin-panel">
          <h2>3. Oferta del curso</h2>
          <form
            className="inline-form classroom-form"
            onSubmit={saveOffering}
          >
            <label>
              Docente
              <select
                value={offeringForm.teacherUserId}
                onChange={(event) =>
                  setOfferingForm({
                    ...offeringForm,
                    teacherUserId: event.target.value,
                  })
                }
              >
                <option value="">Propietario de la academia</option>
                {users.filter((item) => item.roles.includes("Teacher") || item.id === offeringForm.teacherUserId).map((item) => (
                  <option key={item.id} value={item.id}>
                    {item.displayName} ({item.email})
                  </option>
                ))}
              </select>
            </label>
            <label>
              Nombre
              <input
                required
                value={offeringForm.name}
                onChange={(event) =>
                  setOfferingForm({ ...offeringForm, name: event.target.value })
                }
              />
            </label>
            <label>
              Descripción
              <textarea
                value={offeringForm.description}
                onChange={(event) =>
                  setOfferingForm({
                    ...offeringForm,
                    description: event.target.value,
                  })
                }
              />
            </label>
            <label>
              Inicio
              <input
                required
                type="datetime-local"
                min={selectedOffering ? localDate(new Date(selectedOffering.startsAtUtc)) : undefined}
                max={selectedOffering ? localDate(new Date(selectedOffering.endsAtUtc)) : undefined}
                value={offeringForm.startsAtUtc}
                onChange={(event) =>
                  setOfferingForm({
                    ...offeringForm,
                    startsAtUtc: event.target.value,
                  })
                }
              />
            </label>
            <label>
              Fin
              <input
                required
                type="datetime-local"
                min={selectedOffering ? localDate(new Date(selectedOffering.startsAtUtc)) : undefined}
                max={selectedOffering ? localDate(new Date(selectedOffering.endsAtUtc)) : undefined}
                value={offeringForm.endsAtUtc}
                onChange={(event) =>
                  setOfferingForm({
                    ...offeringForm,
                    endsAtUtc: event.target.value,
                  })
                }
              />
            </label>
            <label>
              Precio
              <input
                required
                min="0"
                step="0.01"
                type="number"
                value={offeringForm.amount}
                onChange={(event) =>
                  setOfferingForm({
                    ...offeringForm,
                    amount: event.target.value,
                  })
                }
              />
            </label>
            <label>
              Modalidad de pago
              <select
                value={offeringForm.paymentMode}
                onChange={(event) =>
                  setOfferingForm({
                    ...offeringForm,
                    paymentMode: event.target.value as "OneTime" | "Subscription",
                  })
                }
              >
                <option value="OneTime">Pago único</option>
                <option value="Subscription">Suscripción recurrente</option>
              </select>
            </label>
            {offeringForm.paymentMode === "Subscription" && (
              <>
                <label>
                  Cada
                  <input
                    required
                    min="1"
                    type="number"
                    value={offeringForm.paymentFrequency}
                    onChange={(event) =>
                      setOfferingForm({
                        ...offeringForm,
                        paymentFrequency: event.target.value,
                      })
                    }
                  />
                </label>
                <label>
                  Unidad de recurrencia
                  <select
                    value={offeringForm.paymentFrequencyUnit}
                    onChange={(event) =>
                      setOfferingForm({
                        ...offeringForm,
                        paymentFrequencyUnit: event.target.value as "Days" | "Months",
                      })
                    }
                  >
                    <option value="Months">mes(es)</option>
                    <option value="Days">día(s)</option>
                  </select>
                </label>
              </>
            )}
            <label>
              Sesiones
              <input
                required
                min="1"
                type="number"
                value={offeringForm.sessionCount}
                onChange={(event) =>
                  setOfferingForm({
                    ...offeringForm,
                    sessionCount: event.target.value,
                  })
                }
              />
            </label>
            <label>
              Capacidad
              <input
                required
                min="0"
                type="number"
                value={offeringForm.capacity}
                onChange={(event) =>
                  setOfferingForm({
                    ...offeringForm,
                    capacity: event.target.value,
                  })
                }
              />
              <small>0 = sin límite</small>
            </label>
            <label>
              Horario visible
              <input
                value={offeringForm.schedule}
                onChange={(event) =>
                  setOfferingForm({ ...offeringForm, schedule: event.target.value })
                }
                placeholder="Ej.: sábados 10:00"
              />
            </label>
            <button className="button button-green">
              {editingOfferingId ? "Guardar oferta" : "Crear oferta"}
            </button>
            {editingOfferingId && (
              <button
                type="button"
                className="button button-small button-ghost"
                onClick={() => {
                  setEditingOfferingId("");
                  setOfferingForm({ teacherUserId: "", name: "", description: "", startsAtUtc: initialDate, endsAtUtc: initialEndDate, amount: "0", sessionCount: "1", capacity: "0", schedule: "", paymentMode: "OneTime", paymentFrequency: "1", paymentFrequencyUnit: "Months" });
                }}
              >
                Cancelar edición
              </button>
            )}
          </form>
          {offerings.length > 0 && (
            <label>
              Oferta
              <select
                value={offeringId}
                onChange={(event) => setOfferingId(event.target.value)}
              >
                <option value="">Selecciona una oferta</option>
                {offerings.map((item) => (
                  <option key={item.id} value={item.id}>
                    {item.name} · {item.sessionCount} sesiones · {item.paymentMode === "Subscription" ? `suscripción / ${item.paymentFrequency} ${item.paymentFrequencyUnit === "Months" ? "mes(es)" : "día(s)"}` : "pago único"} · {item.status} ·{" "}
                    {item.isPublic ? "Pública" : "Privada"}
                  </option>
                ))}
              </select>
            </label>
          )}
          {selectedOffering && (
            <div className="catalog-actions">
              <span>
                Catálogo público:{" "}
                <strong>
                  {selectedOffering.isPublic ? "Publicado" : "No publicado"}
                </strong>
              </span>
              <button
                type="button"
                className="button button-small button-green"
                onClick={() => void changeOfferingPublication(true)}
                disabled={selectedOffering.isPublic}
              >
                Publicar oferta
              </button>
              <button
                type="button"
                className="button button-small button-ghost"
                onClick={() => void changeOfferingPublication(false)}
                disabled={!selectedOffering.isPublic}
              >
                Retirar del catálogo
              </button>
              {selectedOffering.status === "Open" ? <><button type="button" className="button button-small button-ghost" onClick={() => void changeOfferingStatus("Closed")}>Cerrar oferta</button><button type="button" className="button button-small button-ghost" onClick={() => void changeOfferingStatus("Cancelled")}>Cancelar oferta</button></> : <button type="button" className="button button-small button-ghost" onClick={() => void changeOfferingStatus("Open")}>Reabrir oferta</button>}
              <button
                type="button"
                className="button button-small button-ghost"
                onClick={() => {
                  setEditingOfferingId(selectedOffering.id);
                  setOfferingForm({
                    teacherUserId: selectedOffering.teacherUserId,
                    name: selectedOffering.name,
                    description: selectedOffering.description,
                    startsAtUtc: localDate(new Date(selectedOffering.startsAtUtc)),
                    endsAtUtc: localDate(new Date(selectedOffering.endsAtUtc)),
                    amount: String(selectedOffering.amount),
                    sessionCount: String(selectedOffering.sessionCount),
                    capacity: String(selectedOffering.capacity),
                    schedule: selectedOffering.schedule,
                    paymentMode: selectedOffering.paymentMode,
                    paymentFrequency: String(selectedOffering.paymentFrequency ?? 1),
                    paymentFrequencyUnit: selectedOffering.paymentFrequencyUnit ?? "Months",
                  });
                }}
              >
                Editar oferta
              </button>
            </div>
          )}
        </section>
      )}
      {offeringId && !isContextualGroupConfiguration && (
        <section className="admin-panel">
          <h2>4. Matrículas de la oferta</h2>
          <p>
            Las ofertas gratuitas activan acceso y sesiones de inmediato. Las de
            pago permanecen pendientes hasta la futura confirmación idempotente
            del proveedor.
          </p>
          <form className="inline-form" onSubmit={createEnrollment}>
            <label>
              Alumno
              <select
                required
                value={studentUserId}
                onChange={(event) => setStudentUserId(event.target.value)}
              >
                <option value="">Selecciona un usuario</option>
                {users.map((item) => (
                  <option key={item.id} value={item.id}>
                    {item.displayName} ({item.email})
                  </option>
                ))}
              </select>
            </label>
            <button className="button button-green">Registrar matrícula</button>
          </form>
          {enrollments.length > 0 && <button type="button" className="button button-ghost button-small" onClick={() => downloadEnrollmentCsv(offeringId, enrollments)}>Exportar matrículas CSV</button>}
          <div className="catalog-list">
            {enrollmentPagination.pageItems.map((item) => (
              <article key={item.id}>
                <b>{item.status.toUpperCase()}</b>
                <strong>{item.studentName}</strong>
                <small>{item.studentEmail}</small>
                <small>
                  Monto: {item.amount} · Sesiones disponibles:{" "}
                  {item.availableSessions}
                </small>
                <div className="catalog-actions">
                  {item.status === "Active" && <><button type="button" className="button button-secondary" onClick={() => void changeEnrollmentStatus(item, "Suspended")}>Suspender</button><button type="button" className="button button-secondary" onClick={() => void changeEnrollmentStatus(item, "Completed")}>Finalizar</button></>}
                  {item.status === "Suspended" && <button type="button" className="button button-green" onClick={() => void changeEnrollmentStatus(item, "Active")}>Reactivar</button>}
                  {(item.status === "Pending" || item.status === "Active" || item.status === "Suspended") && <button type="button" className="button button-danger" onClick={() => void changeEnrollmentStatus(item, "Cancelled")}>Cancelar</button>}
                </div>
              </article>
            ))}
            {enrollments.length === 0 && (
              <p>Aún no hay alumnos matriculados.</p>
            )}
          </div>
          <BackofficePagination {...enrollmentPagination} label="matrículas" />
        </section>
      )}
      {offeringId && !isContextualGroupConfiguration && (
        <section className="admin-panel">
          <h2>5. Apertura y asistencia</h2>
          <label>
            Sesión
            <select
              value={attendanceSessionId}
              onChange={(event) => selectAttendanceSession(event.target.value)}
            >
              <option value="">Selecciona una sesión</option>
              {sessions.map((item) => (
                <option key={item.id} value={item.id}>
                  {new Date(item.startsAtUtc).toLocaleString()} · {item.status}
                </option>
              ))}
            </select>
          </label>
          {attendanceSessionId && (
            <>
              <div className="catalog-actions">
                {sessions.find((item) => item.id === attendanceSessionId)?.status === "Scheduled" && (
                  <small className="status-copy" role="status">El docente asignado inicia esta sesión desde su aula.</small>
                )}
                {sessions.find((item) => item.id === attendanceSessionId)
                  ?.status === "Open" && (
                  <button
                    type="button"
                    className="button button-ghost button-small"
                    onClick={() => void changeSessionStatus("close")}
                  >
                    Cerrar aula
                  </button>
                )}
                {sessions.find((item) => item.id === attendanceSessionId)
                  ?.status === "Scheduled" && (
                  <button
                    type="button"
                    className="button button-ghost button-small"
                    onClick={() => void changeSessionStatus("cancel")}
                  >
                    Cancelar sesión
                  </button>
                )}
              </div>
              <h3>Registrar alumno presente</h3>
              <div className="catalog-actions">
                {enrollments
                  .filter(
                    (item) =>
                      item.status === "Active" && item.availableSessions > 0,
                  )
                  .map((item) => (
                    <button
                      key={item.id}
                      type="button"
                      className="button button-small button-ghost"
                      onClick={() =>
                        void registerAttendance(item.studentUserId)
                      }
                    >
                      {item.studentName}
                    </button>
                  ))}
              </div>
              <div className="catalog-list">
                {(() => {
                  const session = sessions.find((item) => item.id === attendanceSessionId);
                  const roster = enrollments.filter((item) => item.status === "Active");
                  if (!session) return null;
                  const summary = attendanceSummary(roster, attendances, session.startsAtUtc);
                  const offering = offerings.find((item) => item.id === offeringId);
                  const course = courses.find((item) => item.id === courseId);
                  return <section className="record-detail"><p>Registrados: {summary.registered} · Presentes: {summary.present} · Tardíos: {summary.late} · Ausentes: {summary.absent}</p><button className="button button-ghost button-small" type="button" onClick={() => downloadClassroomAttendanceCsv({ id: session.id, name: `${course?.name ?? "Curso"} · ${offering?.name ?? "Grupo"}`, startsAtUtc: session.startsAtUtc, endsAtUtc: session.endsAtUtc }, roster, attendances)}>Exportar asistencia CSV</button></section>;
                })()}
                {attendancePagination.pageItems.map((item) => (
                  <article key={item.id}>
                    <b>PRESENTE</b>
                    <strong>{item.studentName}</strong>
                    <small>{item.studentEmail}</small>
                    <small>
                      Ingreso:{" "}
                      {item.joinedAtUtc
                        ? new Date(item.joinedAtUtc).toLocaleString()
                        : "No registrado"}
                    </small>
                    {item.joinedAtUtc && (
                      <small>
                        {classroomArrivalStatus(
                          item.joinedAtUtc,
                          sessions.find((session) => session.id === attendanceSessionId)?.startsAtUtc ?? "",
                        )}
                      </small>
                    )}
                  </article>
                ))}
                {attendances.length === 0 && (
                  <p>Aún no hay asistencia registrada para esta sesión.</p>
                )}
              </div>
              <BackofficePagination {...attendancePagination} label="asistencias" />
            </>
          )}
        </section>
      )}
      {attendanceSessionId && (
        <ClassroomRecordingPanel
          sessionId={attendanceSessionId}
          classroomIsOpen={sessions.find((item) => item.id === attendanceSessionId)?.status === "Open"}
        />
      )}
      {attendanceSessionId && (
        <section className="admin-panel">
          <h2>6. Chat del aula</h2>
          <div className="catalog-actions">
            <input
              aria-label="Buscar mensajes del aula"
              type="search"
              placeholder="Buscar en el chat"
              value={messageSearch}
              onChange={(event) => setMessageSearch(event.target.value)}
            />
            <button className="button button-ghost button-small" type="button" onClick={() => downloadClassroomMessageCsv(attendanceSessionId, filteredMessages)}>
              Exportar chat CSV
            </button>
          </div>
          <div className="catalog-list">
            {messagePagination.pageItems.map((message) => (
              <article key={message.id}>
                <strong>{message.senderName}</strong>
                <span>{message.body}</span>
                {message.attachmentKey && message.attachmentFileName && message.attachmentContentType && <button className="button button-ghost button-small" type="button" onClick={() => void downloadClassroomChatAttachment(attendanceSessionId, { attachmentKey: message.attachmentKey!, attachmentFileName: message.attachmentFileName!, attachmentContentType: message.attachmentContentType! })}>Descargar {message.attachmentFileName}</button>}
                <small>{new Date(message.sentAtUtc).toLocaleString()}</small>
              </article>
            ))}
            {messages.length === 0 && <p>Aún no hay mensajes en esta aula.</p>}
            {messages.length > 0 && filteredMessages.length === 0 && <p>No hay mensajes que coincidan con la búsqueda.</p>}
          </div>
          <BackofficePagination {...messagePagination} label="mensajes" />
          <label>
            Mensaje
            <textarea
              value={messageDraft}
              maxLength={1200}
              onChange={(event) => setMessageDraft(event.target.value)}
              placeholder="Escribe un mensaje para los participantes..."
            />
          </label>
          <label>Adjunto opcional (PDF, PNG, JPG o WebP; máximo 5 MB)<input key={messageAttachmentInputVersion} type="file" accept="application/pdf,image/png,image/jpeg,image/webp" onChange={(event) => setMessageAttachment(event.target.files?.[0])} /></label>
          <button
            type="button"
            className="button button-green"
            disabled={sendingMessage || sessions.find((item) => item.id === attendanceSessionId)?.status !== "Open" || (!messageDraft.trim() && !messageAttachment)}
            onClick={() => void sendMessage()}
          >
            {sendingMessage ? "Enviando…" : "Enviar mensaje"}
          </button>
        </section>
      )}
      {classroomBoard && (
        <section className="admin-panel">
          <h2>7. Tablero de aula</h2>
          <p>
            El tablero usa el FEN y la revisión guardados para esta sesión. Las
            jugadas pasan por el motor del servidor.
          </p>
          <button className="button button-ghost button-small" type="button" onClick={() => downloadClassroomBoardExport(classroomBoard, classroomBoardAnnotations ?? undefined)}>Exportar posición y anotaciones</button>
          <ClassroomChessBoard
            mode="classroom"
            fen={classroomBoard.fen}
            revision={classroomBoard.revision}
            pgn={classroomBoard.pgn}
            pgnSelectedPath={classroomBoard.pgnSelectedPath}
            lastMove={classroomBoard.lastMoveFrom && classroomBoard.lastMoveTo ? { from: classroomBoard.lastMoveFrom as import("chess.js").Square, to: classroomBoard.lastMoveTo as import("chess.js").Square } : null}
            disabled={
              sessions.find((item) => item.id === attendanceSessionId)
                ?.status !== "Open"
            }
            onMove={async (from, to, promotion, expectedRevision) => {
              const response = await apiClient.post<ClassroomBoard>(
                `/admin/academies/${academyId}/offerings/${offeringId}/classroom-sessions/${attendanceSessionId}/board/moves`,
                { from, to, promotion: promotion ?? null, expectedRevision },
              );
              setClassroomBoard(response.data);
              return response.data;
            }}
            onRecoverPosition={async () => {
              const response = await apiClient.get<ClassroomBoard>(
                `/admin/academies/${academyId}/offerings/${offeringId}/classroom-sessions/${attendanceSessionId}/board`,
              );
              setClassroomBoard((current) => !current || response.data.revision >= current.revision
                ? response.data
                : current);
              return response.data;
            }}
            onLoadFen={async (fen, expectedRevision) => {
              const response = await apiClient.put<ClassroomBoard>(
                `/admin/academies/${academyId}/offerings/${offeringId}/classroom-sessions/${attendanceSessionId}/board/fen`,
                { fen, expectedRevision },
              );
              setClassroomBoard(response.data);
              return response.data;
            }}
            onLoadPgn={async (pgn, expectedRevision, selectedPath) => {
              const response = await apiClient.put<ClassroomBoard>(
                `/admin/academies/${academyId}/offerings/${offeringId}/classroom-sessions/${attendanceSessionId}/board/pgn`,
                { pgn, expectedRevision, selectedPath },
              );
              setClassroomBoard(response.data);
              return response.data;
            }}
            onSelectPgnNode={async (nodePath, expectedRevision) => {
              const response = await apiClient.put<ClassroomBoard>(
                `/admin/academies/${academyId}/offerings/${offeringId}/classroom-sessions/${attendanceSessionId}/board/pgn/selection`,
                { nodePath, expectedRevision },
              );
              setClassroomBoard(response.data);
              return response.data;
            }}
            annotations={classroomBoardAnnotations ?? undefined}
            onAddAnnotation={async (annotation) => {
              const response = await apiClient.post<ClassroomBoardAnnotations>(`/admin/academies/${academyId}/offerings/${offeringId}/classroom-sessions/${attendanceSessionId}/board/annotations`, annotation);
              setClassroomBoardAnnotations(response.data); return response.data;
            }}
            onDeleteAnnotation={async (annotationId, expectedRevision) => {
              const response = await apiClient.delete<ClassroomBoardAnnotations>(`/admin/academies/${academyId}/offerings/${offeringId}/classroom-sessions/${attendanceSessionId}/board/annotations/${annotationId}?expectedRevision=${expectedRevision}`);
              setClassroomBoardAnnotations(response.data); return response.data;
            }}
            onClearAnnotations={async (expectedRevision) => {
              const response = await apiClient.delete<ClassroomBoardAnnotations>(`/admin/academies/${academyId}/offerings/${offeringId}/classroom-sessions/${attendanceSessionId}/board/annotations?expectedRevision=${expectedRevision}`);
              setClassroomBoardAnnotations(response.data); return response.data;
            }}
          />
        </section>
      )}
      {attendanceSessionId && (
        <section className="admin-panel">
          <h2>8. Ejercicios asignados</h2>
          <form className="inline-form" onSubmit={createAssignment}>
            <label>
              Ejercicio
              <select
                required
                value={assignmentForm.puzzleId}
                onChange={(event) =>
                  setAssignmentForm({
                    ...assignmentForm,
                    puzzleId: event.target.value,
                  })
                }
              >
                <option value="">Selecciona un ejercicio activo</option>
                {puzzles.map((item) => (
                  <option key={item.id} value={item.id}>
                    {item.name} ({item.code})
                  </option>
                ))}
              </select>
            </label>
            <label>
              Plazo
              <input
                type="datetime-local"
                min={localDateTimeMinimum()}
                value={assignmentForm.dueAtUtc}
                onChange={(event) =>
                  setAssignmentForm({
                    ...assignmentForm,
                    dueAtUtc: event.target.value,
                  })
                }
              />
            </label>
            <label>
              Máx. intentos
              <input
                required
                min="1"
                type="number"
                value={assignmentForm.maximumAttempts}
                onChange={(event) =>
                  setAssignmentForm({
                    ...assignmentForm,
                    maximumAttempts: event.target.value,
                  })
                }
              />
            </label>
            <label>
              Puntaje correcto
              <input
                required
                min="0"
                step="0.01"
                type="number"
                value={assignmentForm.correctScore}
                onChange={(event) =>
                  setAssignmentForm({
                    ...assignmentForm,
                    correctScore: event.target.value,
                  })
                }
              />
            </label>
            <label>
              Puntaje incorrecto
              <input
                required
                min="0"
                step="0.01"
                type="number"
                value={assignmentForm.incorrectScore}
                onChange={(event) =>
                  setAssignmentForm({
                    ...assignmentForm,
                    incorrectScore: event.target.value,
                  })
                }
              />
            </label>
            <label>
              Instrucciones para el alumno
              <textarea
                value={assignmentForm.instructions}
                onChange={(event) =>
                  setAssignmentForm({
                    ...assignmentForm,
                    instructions: event.target.value,
                  })
                }
              />
            </label>
            <div className="record-detail">
              <strong>Rúbrica por criterios (opcional)</strong>
              <small>
                El total debe coincidir con el puntaje correcto (
                {assignmentForm.correctScore || "0"}).
              </small>
              {assignmentForm.rubricCriteria.map((criterion, index) => (
                <div className="inline-form" key={index}>
                  <input
                    required
                    placeholder="Criterio"
                    value={criterion.name}
                    onChange={(event) =>
                      setAssignmentForm({
                        ...assignmentForm,
                        rubricCriteria: assignmentForm.rubricCriteria.map(
                          (item, itemIndex) =>
                            itemIndex === index
                              ? { ...item, name: event.target.value }
                              : item,
                        ),
                      })
                    }
                  />
                  <input
                    required
                    min="0.01"
                    step="0.01"
                    type="number"
                    placeholder="Puntaje"
                    value={criterion.maximumScore}
                    onChange={(event) =>
                      setAssignmentForm({
                        ...assignmentForm,
                        rubricCriteria: assignmentForm.rubricCriteria.map(
                          (item, itemIndex) =>
                            itemIndex === index
                              ? { ...item, maximumScore: event.target.value }
                              : item,
                        ),
                      })
                    }
                  />
                  <input
                    placeholder="Descripción pedagógica"
                    value={criterion.description}
                    onChange={(event) =>
                      setAssignmentForm({
                        ...assignmentForm,
                        rubricCriteria: assignmentForm.rubricCriteria.map(
                          (item, itemIndex) =>
                            itemIndex === index
                              ? { ...item, description: event.target.value }
                              : item,
                        ),
                      })
                    }
                  />
                  <button
                    type="button"
                    className="button button-small button-ghost"
                    onClick={() =>
                      setAssignmentForm({
                        ...assignmentForm,
                        rubricCriteria: assignmentForm.rubricCriteria.filter(
                          (_, itemIndex) => itemIndex !== index,
                        ),
                      })
                    }
                  >
                    Quitar
                  </button>
                </div>
              ))}
              <button
                type="button"
                className="button button-small button-ghost"
                disabled={assignmentForm.rubricCriteria.length >= 10}
                onClick={() =>
                  setAssignmentForm({
                    ...assignmentForm,
                    rubricCriteria: [
                      ...assignmentForm.rubricCriteria,
                      { name: "", description: "", maximumScore: "" },
                    ],
                  })
                }
              >
                Agregar criterio
              </button>
            </div>
            <button className="button button-green">Asignar ejercicio</button>
          </form>
          <div className="catalog-list">
            {assignmentPagination.pageItems.map((item) => (
              <article key={item.id}>
                <b>{item.puzzleCode}</b>
                <strong>{item.puzzleName}</strong>
                <small>Intentos máximos: {item.maximumAttempts}</small>
                <small>
                  Plazo:{" "}
                  {item.dueAtUtc
                    ? new Date(item.dueAtUtc).toLocaleString()
                    : "Sin plazo"}
                </small>
                {item.instructions && (
                  <small>Instrucciones: {item.instructions}</small>
                )}
                {item.rubricCriteria?.length > 0 && (
                  <small>
                    Rúbrica:{" "}
                    {item.rubricCriteria
                      .map(
                        (criterion) =>
                          `${criterion.name} (${criterion.maximumScore})`,
                      )
                      .join(" · ")}
                  </small>
                )}
                <button
                  type="button"
                  className="button button-small button-ghost"
                  onClick={() => {
                    setResultAssignmentId(item.id);
                    void loadAssignmentAttempts(
                      academyId,
                      offeringId,
                      attendanceSessionId,
                      item.id,
                    ).catch(() =>
                      feedback.error(
                        "No se pudo cargar",
                        "No se pudieron cargar los resultados del ejercicio.",
                      ),
                    );
                  }}
                >
                  Ver resultados
                </button>
              </article>
            ))}
            {assignments.length === 0 && (
              <p>Aún no hay ejercicios asignados a esta sesión.</p>
            )}
          </div>
          <BackofficePagination {...assignmentPagination} label="ejercicios asignados" />
          {resultAssignmentId && (
            <div className="catalog-list">
              <h3>Resultados del ejercicio</h3>
              {assignmentGradeSummary?.classroomAssignmentId === resultAssignmentId && <p>Alumnos: {assignmentGradeSummary.registeredStudents} · Entregaron: {assignmentGradeSummary.submittedStudents} · Completaron: {assignmentGradeSummary.completedStudents} · Promedio: {assignmentGradeSummary.averageLatestScore} · Máximo: {assignmentGradeSummary.highestLatestScore ?? "—"} · Mínimo: {assignmentGradeSummary.lowestLatestScore ?? "—"}</p>}
              {assignmentAttemptPagination.pageItems.map((item) => (
                <article key={item.id}>
                  <b>{item.isCorrect ? "CORRECTO" : "INCORRECTO"}</b>
                  <strong>{item.studentName}</strong>
                  <small>{item.studentEmail}</small>
                  <small>
                    Intento {item.attemptNumber} · Respuesta: {item.answer}
                  </small>
                  <small>Puntaje: {item.score}</small>
                  {item.teacherFeedback && (
                    <small>Comentario docente: {item.teacherFeedback}</small>
                  )}
                  <label>Comentario para el alumno<textarea value={feedbackDrafts[item.id] ?? item.teacherFeedback ?? ""} onChange={(event) => setFeedbackDrafts(current => ({ ...current, [item.id]: event.target.value }))} /></label>
                  {item.rubricScores?.map(score => {
                    const draft = rubricDrafts[item.id]?.[score.criterionId];
                    return <fieldset key={score.criterionId}>
                      <legend>{score.criterionName} · máximo {score.maximumScore}</legend>
                      <label>Puntaje<input type="number" min="0" max={score.maximumScore} step="0.01" value={draft?.score ?? score.score} onChange={(event) => setRubricDrafts(current => ({ ...current, [item.id]: { ...current[item.id], [score.criterionId]: { score: event.target.value, feedback: current[item.id]?.[score.criterionId]?.feedback ?? score.feedback } } }))} /></label>
                      <label>Comentario del criterio<textarea value={draft?.feedback ?? score.feedback ?? ""} onChange={(event) => setRubricDrafts(current => ({ ...current, [item.id]: { ...current[item.id], [score.criterionId]: { score: current[item.id]?.[score.criterionId]?.score ?? String(score.score), feedback: event.target.value } } }))} /></label>
                    </fieldset>;
                  })}
                  <button className="button button-green button-small" type="button" onClick={() => void saveAttemptFeedback(item)}>Guardar revisión</button>
                  {item.rubricScores?.some((score) => score.updatedAtUtc) && (
                    <small>
                      Rúbrica:{" "}
                      {item.rubricScores
                        .map(
                          (score) =>
                            `${score.criterionName}: ${score.score}/${score.maximumScore}`,
                        )
                        .join(" · ")}
                    </small>
                  )}
                  <small>
                    {new Date(item.submittedAtUtc).toLocaleString()}
                  </small>
                </article>
              ))}
              {assignmentAttempts.length === 0 && (
                <p>Aún no hay intentos entregados.</p>
              )}
              <BackofficePagination {...assignmentAttemptPagination} label="intentos" />
            </div>
          )}
        </section>
      )}
      {offeringId && (
        <section className="admin-panel">
          <h2>{isContextualGroupConfiguration ? "Programación de sesiones" : "5. Sesión de aula y videoconferencia"}</h2>
          <div className="classroom-mode-picker" role="radiogroup" aria-label="Modalidad del aula">
            <label className={classroomMode === "Free" ? "is-selected" : undefined}>
              <input type="radio" name="classroom-mode" value="Free" checked={classroomMode === "Free"} onChange={() => setClassroomMode("Free")} />
              <strong>Acceso libre</strong>
              <span>El docente inicia la clase cuando lo necesite desde la fecha habilitada. El alumno no ve el contenido hasta que el aula esté abierta.</span>
            </label>
            <label className={classroomMode === "Scheduled" ? "is-selected" : undefined}>
              <input type="radio" name="classroom-mode" value="Scheduled" checked={classroomMode === "Scheduled"} onChange={() => setClassroomMode("Scheduled")} />
              <strong>Sesiones programadas</strong>
              <span>Define fecha, hora, cantidad e intervalo de las clases.</span>
            </label>
          </div>
          {classroomMode === "Free" ? <form className="inline-form classroom-form classroom-free-form" onSubmit={saveFreeClassroom}>
            <label>
              Disponible para el docente desde
              <input
                required
                type="datetime-local"
                min={localDateTimeMinimum()}
                max={selectedOffering ? localDate(new Date(selectedOffering.endsAtUtc)) : undefined}
                value={freeClassroomStartsAt}
                onChange={(event) => setFreeClassroomStartsAt(event.target.value)}
              />
            </label>
            <button className="button button-green">Guardar acceso libre</button>
            <small className="classroom-schedule-help">El docente podrá iniciar una clase desde esta fecha. Cada apertura conserva su propia asistencia e historial.</small>
          </form> : <form className="inline-form classroom-form" onSubmit={createSession}>
            <label>
              Inicio
              <input
                required
                type="datetime-local"
                value={sessionForm.startsAtUtc}
                onChange={(event) =>
                  setSessionForm({
                    ...sessionForm,
                    startsAtUtc: event.target.value,
                  })
                }
              />
            </label>
            <label>
              Fin
              <input
                required
                type="datetime-local"
                value={sessionForm.endsAtUtc}
                onChange={(event) =>
                  setSessionForm({
                    ...sessionForm,
                    endsAtUtc: event.target.value,
                  })
                }
              />
            </label>
            <label>
              Sesiones
              <input required type="number" min="1" max="52" value={sessionForm.occurrences} onChange={(event) => setSessionForm({ ...sessionForm, occurrences: event.target.value })} />
            </label>
            {Number(sessionForm.occurrences) > 1 && <label>
              Cada (días)
              <input required type="number" min="1" max="28" value={sessionForm.intervalDays} onChange={(event) => setSessionForm({ ...sessionForm, intervalDays: event.target.value })} />
            </label>}
            <button className="button button-green">
              {Number(sessionForm.occurrences) > 1 ? "Programar recurrencia" : "Programar aula virtual"}
            </button>
            {selectedOffering && <small className="classroom-schedule-help">
              {sessions.filter((session) => session.status !== "Cancelled").length}/{selectedOffering.sessionCount} sesiones programadas · vigencia {formatClassroomDateTime(selectedOffering.startsAtUtc)} — {formatClassroomDateTime(selectedOffering.endsAtUtc)}
            </small>}
          </form>}
          <div className="classroom-calendar" aria-label="Calendario de sesiones">
            <div className="classroom-calendar-heading">
              <div>
                <h3>Calendario de sesiones</h3>
                <p>Selecciona una sesión para abrir el aula, registrar asistencia o gestionar sus actividades. Horario mostrado en {browserTimeZone()}.</p>
              </div>
              <div className="catalog-actions"><span>{sessions.length} programada{sessions.length === 1 ? "" : "s"}</span>{sessions.length > 0 && <button type="button" className="button button-ghost button-small" onClick={() => downloadClassroomAgendaIcs(offeringId, sessions)}>Exportar agenda</button>}</div>
            </div>
            {sessions.length > 0 ? (
              <>
              <ol>
                {sessionPagination.pageItems.map((item) => {
                    const selected = item.id === attendanceSessionId;
                    return (
                      <li key={item.id} className={selected ? "is-selected" : undefined}>
                        <time dateTime={item.startsAtUtc}>
                          <strong>{new Date(item.startsAtUtc).toLocaleDateString("es-PE", { weekday: "short", day: "2-digit", month: "short" })}</strong>
                          <span>{new Date(item.startsAtUtc).toLocaleTimeString("es-PE", { hour: "2-digit", minute: "2-digit" })}</span>
                        </time>
                        <div>
                          <b>{item.status.toUpperCase()}</b>
                          <strong>{formatClassroomDateTime(item.startsAtUtc)}</strong>
                          <small>Finaliza: {formatClassroomDateTime(item.endsAtUtc)}</small>
                          {sessionStartReminder(item.startsAtUtc) && <small className="status-copy">{sessionStartReminder(item.startsAtUtc)}</small>}
                        </div>
                        <button
                          type="button"
                          className="button button-small button-ghost"
                          aria-pressed={selected}
                          onClick={() => selectAttendanceSession(item.id)}
                        >
                          {selected ? "Sesión seleccionada" : "Gestionar sesión"}
                        </button>
                      </li>
                    );
                  })}
              </ol>
              <BackofficePagination {...sessionPagination} label="sesiones" />
              </>
            ) : (
              <p className="classroom-calendar-empty">Aún no hay sesiones programadas para esta oferta.</p>
            )}
          </div>
          <div className="catalog-list">
            {sessionPagination.pageItems.map((item) => (
              <article key={item.id}>
                <b>{item.status.toUpperCase()}</b>
                <strong>{new Date(item.startsAtUtc).toLocaleString()}</strong>
                <small>
                  Finaliza: {new Date(item.endsAtUtc).toLocaleString()}
                </small>
                {isOpenClassroomMeeting(item) ? (
                  <div className="catalog-actions">
                    <button
                      type="button"
                      className="button button-small button-ghost"
                      onClick={() => setActiveSession(item)}
                    >
                      Abrir aula aquí
                    </button>
                    {classroomMeetingUrl(item) && (
                      <a
                        className="button button-small button-ghost"
                        href={classroomMeetingUrl(item)}
                        target="_blank"
                        rel="noreferrer"
                      >
                        Abrir en Jitsi
                      </a>
                    )}
                  </div>
                ) : (
                  <small>Jitsi estará disponible cuando el aula se abra.</small>
                )}
              </article>
            ))}
            {sessions.length === 0 && <p>Aún no hay sesiones programadas.</p>}
          </div>
          <BackofficePagination {...sessionPagination} label="sesiones" />
        </section>
      )}
      {activeSession && (
        <section className="admin-panel classroom-meeting">
          <div className="meeting-heading">
            <div>
              <h2>Aula en vivo</h2>
              <p>La sala usa el proveedor y patrón de ruta de legacy.</p>
            </div>
            <button
              className="button button-ghost button-small"
              onClick={() => setActiveSession(null)}
            >
              Cerrar aula
            </button>
          </div>
          <JitsiMeetingPanel session={activeSession} displayName={displayName} onClose={() => setActiveSession(null)} />
        </section>
      )}
    </div>
  );
}

function ContentChildren({ title, count, addLabel, onAdd, empty, children }: { title: string; count: number; addLabel: string; onAdd: () => void; empty: string; children: ReactNode }) {
  return <section className="course-content-editor-children">
    <header><h3>{title}</h3><div><span>{count}</span><button type="button" onClick={onAdd}>＋ {addLabel}</button></div></header>
    {count ? children : <p>{empty}</p>}
  </section>;
}

function ContentChild({ icon, name, description, extraLabel, onExtra, onMoveUp, onMoveDown, onEdit, onDelete }: { icon: string; name: string; description: string; extraLabel?: string; onExtra?: () => void; onMoveUp?: () => void; onMoveDown?: () => void; onEdit: () => void; onDelete: () => void }) {
  return <article className="course-content-editor-child">
    <span className="course-content-editor-child-icon" aria-hidden="true">{icon}</span>
    <span><strong>{name}</strong><small>{description}</small></span>
    <div>{onExtra && <button type="button" onClick={onExtra}>{extraLabel}</button>}{onMoveUp && <button type="button" onClick={onMoveUp} aria-label={`Subir ${name}`}>↑</button>}{onMoveDown && <button type="button" onClick={onMoveDown} aria-label={`Bajar ${name}`}>↓</button>}<button type="button" onClick={onEdit}>Editar</button><button className="is-danger" type="button" onClick={onDelete}>Eliminar</button></div>
  </article>;
}

function ActivityFields({
  form,
  setForm,
  showOrder = true,
}: {
  form: ActivityForm;
  setForm: (value: ActivityForm) => void;
  showOrder?: boolean;
}) {
  const isBoard = form.activityType === "board";
  const loadBoardPgn = async (file?: File) => {
    if (!file) return;
    if (!/\.pgn$/i.test(file.name)) {
      setForm({ ...form, boardPgn: "", boardPgnFileName: "Archivo PGN inválido" });
      return;
    }
    const pgn = (await file.text()).trim();
    if (!pgn || (!/\b1\.(?:\.\.)?\s*\S+/.test(pgn) && !/^\s*\[FEN\s+"[^"]+"\]/im.test(pgn))) {
      setForm({ ...form, boardPgn: "", boardPgnFileName: "Archivo PGN inválido" });
      return;
    }
    setForm({ ...form, boardPgn: pgn, boardPgnFileName: file.name });
  };
  return (
    <>
      <label>
        Nombre
        <input
          required
          value={form.name}
          onChange={(event) => setForm({ ...form, name: event.target.value })}
        />
      </label>
      <label>
        Tipo
        <select
          required
          value={form.activityType}
          onChange={(event) => setForm({
            ...form,
            activityType: event.target.value,
            description: event.target.value === "board" ? "" : form.description,
            estimatedMinutes: event.target.value === "board" ? "0" : form.estimatedMinutes,
            maximumQuestions: event.target.value === "board" ? "" : form.maximumQuestions,
          })}
        >
          {COURSE_ACTIVITY_TYPES.map((item) => (
            <option key={item.code} value={item.code}>{item.name}</option>
          ))}
        </select>
      </label>
      {isBoard ? <label className="course-activity-pgn-field">
        Archivo PGN
        <input
          accept=".pgn"
          aria-label="Archivo PGN"
          aria-describedby="course-activity-pgn-help"
          required={!form.boardPgn}
          type="file"
          onChange={(event) => void loadBoardPgn(event.currentTarget.files?.[0])}
        />
        <small id="course-activity-pgn-help">{form.boardPgnFileName || "Selecciona el PGN que se cargará al mostrar esta actividad en el tablero."}</small>
      </label> : <>
        <label>
          Descripción
          <textarea
            value={form.description}
            onChange={(event) => setForm({ ...form, description: event.target.value })}
          />
        </label>
        <label>
          Minutos
          <input
            required
            min="0"
            type="number"
            value={form.estimatedMinutes}
            onChange={(event) => setForm({ ...form, estimatedMinutes: event.target.value })}
          />
        </label>
        <label>
          Máx. preguntas
          <input
            min="1"
            type="number"
            value={form.maximumQuestions}
            onChange={(event) => setForm({ ...form, maximumQuestions: event.target.value })}
          />
        </label>
      </>}
      {showOrder && !isBoard && (
        <label>
          Orden
          <input
            required
            min="1"
            type="number"
            value={form.sortOrder}
            onChange={(event) =>
              setForm({ ...form, sortOrder: event.target.value })
            }
          />
        </label>
      )}
    </>
  );
}

function SheetFields({
  form,
  setForm,
}: {
  form: {
    name: string;
    description: string;
    text1: string;
    score: string;
    sortOrder: string;
    questionType: "UnaOpcion" | "SeleccionMultiple";
  };
  setForm: (value: {
    name: string;
    description: string;
    text1: string;
    score: string;
    sortOrder: string;
    questionType: "UnaOpcion" | "SeleccionMultiple";
  }) => void;
}) {
  return (
    <>
      <label>
        Nombre
        <input
          required
          value={form.name}
          onChange={(event) => setForm({ ...form, name: event.target.value })}
        />
      </label>
      <label>
        Descripción
        <textarea
          value={form.description}
          onChange={(event) =>
            setForm({ ...form, description: event.target.value })
          }
        />
      </label>
      <label>
        Contenido
        <textarea
          value={form.text1}
          onChange={(event) => setForm({ ...form, text1: event.target.value })}
        />
      </label>
      <label>
        Tipo de pregunta
        <select value={form.questionType} onChange={(event) => setForm({ ...form, questionType: event.target.value as "UnaOpcion" | "SeleccionMultiple" })}>
          <option value="UnaOpcion">Una opción</option>
          <option value="SeleccionMultiple">Selección múltiple</option>
        </select>
      </label>
      <label>
        Puntaje
        <input
          required
          min="0"
          step="0.01"
          type="number"
          value={form.score}
          onChange={(event) => setForm({ ...form, score: event.target.value })}
        />
      </label>
      <label>
        Orden
        <input
          required
          min="1"
          type="number"
          value={form.sortOrder}
          onChange={(event) =>
            setForm({ ...form, sortOrder: event.target.value })
          }
        />
      </label>
    </>
  );
}
