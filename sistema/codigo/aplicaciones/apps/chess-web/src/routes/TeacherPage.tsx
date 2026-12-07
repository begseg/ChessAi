import { type FormEvent, useEffect, useMemo, useRef, useState } from "react";
import { Chess } from "chess.js";
import { Link, useNavigate, useParams, useSearchParams } from "react-router-dom";
import { createPortal } from "react-dom";
import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import { faArrowLeft, faArrowsRotate, faBars, faBookOpen, faChartLine, faCheck, faChessBoard, faChessKing, faComments, faCube, faDesktop, faEraser, faExpand, faFileImport, faFlag, faGear, faListCheck, faMicrophone, faMicrophoneSlash, faPen, faPlay, faPlus, faPuzzlePiece, faRotate, faRotateLeft, faShareNodes, faShuffle, faStar, faStop, faTableCells, faTowerBroadcast, faTrash, faUsers, faVideo } from "@fortawesome/free-solid-svg-icons";
import { apiClient } from "../infrastructure/http/apiClient";
import { useFeedback } from "../components/FeedbackDialog";
import { JitsiMeetingPanel, type JitsiMeetingPanelHandle } from "../features/classroom/JitsiMeetingPanel";
import { browserTimeZone, formatClassroomDateTime, sessionStartReminder } from "../features/classroom/sessionSchedule";
import { ClassroomChessBoard, type ClassroomBoardAnnotations, type ClassroomBoardToolbarAction, type ClassroomBoardToolbarCommand } from "../features/chess/ClassroomChessBoard";
import { useAppSelector } from "../app/hooks";
import { acceptRealtimeEvent } from "../features/realtime/realtimeEvent";
import { mergeClassroomMessages, prepareClassroomMessageCommand, startClassroomMessageReconciliation, type PendingClassroomMessageCommand } from "../features/classroom/classroomMessages";
import { filterClassroomMessages } from "../features/classroom/classroomMessageSearch";
import { ClassroomRecordingPanel, type ClassroomRecordingCaptureState, type ClassroomRecordingPanelHandle } from "../features/classroom/ClassroomRecordingPanel";
import { downloadClassroomBoardExport } from "../features/classroom/classroomBoardExport";
import { downloadClassroomMessageCsv } from "../features/classroom/classroomMessageExport";
import { downloadClassroomChatAttachment, uploadClassroomChatAttachment } from "../features/classroom/classroomChatAttachment";
import { ClassroomOperationalEvents } from "../features/classroom/ClassroomOperationalEvents";
import { appendClassroomChatEventToMap, createClassroomChatEvent, type ClassroomChatEventMap } from "../features/classroom/classroomChatEvents";
import { downloadClassroomAttendanceCsv } from "../features/classroom/classroomAttendanceReport";
import { createAuthenticatedHubConnection, maintainHubSynchronization } from "../infrastructure/realtime/realtimeClient";
import { classroomLoadFailure, type ClassroomLoadFailure } from "../features/classroom/classroomAccessState";
import { classroomPathWithReturn, safeClassroomReturnPath } from "../features/classroom/classroomReturn";
import { ClassroomExerciseResultsDialog, type ClassroomExerciseResults } from "../features/classroom/ClassroomExerciseResultsDialog";
import { ClassroomActivityRankingDialog, type ClassroomActivityRanking } from "../features/classroom/ClassroomActivityRankingDialog";
import { getCourseActivityType } from "../features/classroom/courseActivityTypes";
import "./TeacherPage.css";
import "./ClassroomLegacyParity.css";

type Session = {
  id: string;
  academyName: string;
  courseName: string;
  offeringName: string;
  startsAtUtc: string;
  endsAtUtc: string;
  status: string;
  meetingUrl: string;
  transmissionActive?: boolean;
  transmissionStartedAtUtc?: string | null;
  transmissionEndedAtUtc?: string | null;
};
type Board = { classroomSessionId: string; fen: string; revision: number; lastMoveFrom?: string | null; lastMoveTo?: string | null; pgn?: string | null; pgnInitialFen?: string | null; pgnSelectedPath?: string | null; pgnMainlineMoveCount?: number; pgnVariationCount?: number; teacherUserId?: string; teacherName?: string; whiteControllerUserId?: string; whiteControllerName?: string; blackControllerUserId?: string; blackControllerName?: string };
const STANDARD_CLASSROOM_FEN = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
const activityBoardKey = (classroomSessionId: string, activityId: string) => `${classroomSessionId}:${activityId}`;
const activityBoardStorageKey = (key: string) => `chessai:classroom-activity-board:${key}`;
const readStoredActivityBoard = (key: string): Board | undefined => {
  try {
    const value = window.sessionStorage.getItem(activityBoardStorageKey(key));
    return value ? JSON.parse(value) as Board : undefined;
  } catch { return undefined; }
};
const storeActivityBoard = (key: string, board: Board) => {
  try { window.sessionStorage.setItem(activityBoardStorageKey(key), JSON.stringify(board)); } catch { /* The live state remains available when storage is disabled. */ }
};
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
type ClassroomMicrophoneAssignment = { classroomSessionId: string; studentUserId: string | null; enabled: boolean };
type ClassroomModerationSnapshot = { classroomSessionId: string; raisedStudentUserIds: string[]; microphoneStudentUserId: string | null; microphoneEnabled: boolean; updatedAtUtc?: string | null };
type ClassroomStarGranted = { classroomSessionId: string; studentUserId: string; grantedAtUtc: string };
type PresenceConnectionState = "Connecting" | "Live" | "Reconnecting" | "Offline";
type Student = {
  studentUserId: string;
  studentName: string;
  studentEmail: string;
  availableSessions: number;
};
type Attendance = {
  id: string;
  studentUserId: string;
  studentName: string;
  studentEmail: string;
  joinedAtUtc?: string;
  leftAtUtc?: string;
  arrivalMinutes?: number | null;
  arrivalStatus?: string | null;
  isNewRegistration?: boolean;
};
type Assignment = {
  id: string;
  puzzleCode: string;
  puzzleName: string;
  dueAtUtc?: string;
  startsAtUtc?: string;
  durationMinutes: number;
  maximumAttempts: number;
  instructions: string;
  rubricCriteria: RubricCriterion[];
  source: string;
  puzzleFenSnapshot: string;
  puzzlePgnSnapshot: string;
  boardFenSnapshot: string;
  boardPgnSnapshot: string;
  boardPgnSelectedPathSnapshot: string;
  boardRevisionSnapshot: number;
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
type Attempt = {
  id: string;
  studentName: string;
  attemptNumber: number;
  answer: string;
  isCorrect: boolean;
  score: number;
  teacherFeedback: string;
  rubricScores: RubricScore[];
  initialFen: string;
  attemptPgn: string;
  assignedExercisePgn: string;
  returnBoardFen: string;
  returnBoardPgn: string;
  returnBoardPgnSelectedPath: string;
};
type AssignmentGradeSummary = { classroomAssignmentId: string; registeredStudents: number; submittedStudents: number; completedStudents: number; averageLatestScore: number; highestLatestScore: number | null; lowestLatestScore: number | null };
type GroupResultSummary = { registeredStudents: number; submittedStudents: number; completedStudents: number; averageScore: number; highestScore: number | null; lowestScore: number | null };
type AssignmentAttemptSubmitted = { classroomSessionId: string; classroomAssignmentId: string; studentUserId: string; studentName: string; attemptNumber: number; isCorrect: boolean; score: number; isCompleted: boolean; submittedAtUtc: string };
type RubricScore = {
  criterionId: string;
  criterionName: string;
  criterionDescription: string;
  maximumScore: number;
  score: number;
  feedback: string;
};
type PuzzleTopic = { id: string; name: string; exerciseCount: number };
type Puzzle = { id: string; code: string; name: string; topicId: string; topicName: string; difficulty: string };
type PuzzleSearch = { open: boolean; difficulty: string; topicId: string; exerciseId: string; topics: PuzzleTopic[]; exercises: Puzzle[]; loading: boolean };
type AssignmentForm = {
  source: "last" | "file" | "preloaded";
  puzzleId: string;
  pgnText: string;
  pgnFileName: string;
  durationMinutes: string;
  maximumAttempts: string;
  correctScore: string;
  incorrectScore: string;
  instructions: string;
  rubricCriteria: RubricCriterionInput[];
};
type ExerciseRecording = { active: boolean; startBoard: Board; currentFen: string; moves: string[]; pgn: string };

function recordedExercisePosition(startFen: string, moves: string[]) {
  const game = new Chess(startFen);
  game.setHeader("SetUp", "1");
  game.setHeader("FEN", startFen);
  for (const coordinate of moves) {
    const move = game.move({ from: coordinate.slice(0, 2), to: coordinate.slice(2, 4), promotion: coordinate.length > 4 ? coordinate[4] : undefined });
    if (!move) throw new Error("La grabación contiene una jugada inválida.");
  }
  return { fen: game.fen(), pgn: game.pgn({ maxWidth: 0 }) };
}

function attemptReviewFen(attempt: Attempt | null) {
  if (!attempt?.initialFen) return new Chess().fen();
  if (!attempt.attemptPgn) return attempt.initialFen;
  try { const game = new Chess(); game.loadPgn(attempt.attemptPgn); return game.fen(); }
  catch { return attempt.initialFen; }
}
type CourseSheetOption = { id: string; name: string; description: string; isCorrect: boolean; sortOrder: number };
type CourseMaterialAttachment = { fileName: string; contentType: string; fileSize: number };
type CourseSheet = { id: string; name: string; description: string; text1?: string | null; score: number; sortOrder: number; questionType: string; options?: CourseSheetOption[]; attachment?: CourseMaterialAttachment | null };
type HomeworkSubmission = { id: string; enrollmentId: string; studentUserId: string; studentName: string; studentEmail: string; status: string; fileName: string; contentType: string; fileSize: number; submittedAtUtc: string; reviewedAtUtc?: string | null; score?: number | null; feedback?: string | null };
type HomeworkSheetResult = { courseSheetId: string; sheetName: string; maximumScore: number; status: string; submissionId?: string | null; fileName?: string | null; contentType?: string | null; fileSize?: number | null; submittedAtUtc?: string | null; reviewedAtUtc?: string | null; score?: number | null; feedback?: string | null };
type HomeworkStudentResult = { enrollmentId: string; studentUserId: string; studentName: string; studentEmail: string; score: number; maximumScore: number; submittedSheets: number; reviewedSheets: number; totalSheets: number; sheets: HomeworkSheetResult[] };
type HomeworkResults = { classroomSessionId: string; courseActivityId: string; activityName: string; students: HomeworkStudentResult[]; summary: GroupResultSummary };
type EvaluationQuestionResult = { courseSheetId: string; questionNumber: number; questionName: string; score: number; maximumScore: number; isCorrect?: boolean | null; elapsedSeconds?: number | null; submittedAtUtc?: string | null; selectedAnswers: string };
type EvaluationStudentResult = { enrollmentId: string; studentUserId: string; studentName: string; studentEmail: string; status: string; startedAtUtc?: string | null; expiresAtUtc?: string | null; finishedAtUtc?: string | null; score: number; maximumScore: number; answeredQuestions: number; totalQuestions: number; questions: EvaluationQuestionResult[] };
type EvaluationResults = { classroomSessionId: string; courseActivityId: string; activityName: string; students: EvaluationStudentResult[]; summary: GroupResultSummary };
type CourseActivity = { id: string; name: string; description: string; activityType: string; estimatedMinutes: number; maximumQuestions?: number | null; sortOrder: number; isVisible: boolean; sheets: CourseSheet[] };
type CourseCategory = { id: string; name: string; description: string; sortOrder: number; isVisible: boolean; activities: CourseActivity[] };
type CourseModule = { id: string; name: string; description: string; sortOrder: number; isVisible: boolean; categories: CourseCategory[] };
type CourseActivityVisibilityChanged = { classroomSessionId: string; courseId: string; activityId: string; isVisible: boolean; changedAtUtc: string };
type ClassroomSessionStatusChanged = { classroomSessionId: string; status: string; changedAtUtc: string };
type ClassroomTransmissionStatusChanged = { classroomSessionId: string; isActive: boolean; meetingUrl: string; changedAtUtc: string; startedAtUtc?: string | null; endedAtUtc?: string | null };
type ClassroomVideoPresentationState = { classroomSessionId: string; expanded: boolean; changedAtUtc: string };
type ClassroomBoardVisualState = { classroomSessionId: string; flipped: boolean; fullScreen: boolean; changedAtUtc: string };
type ClassroomActivitySelectionState = { classroomSessionId: string; activityId: string; activityType: string; changedAtUtc: string };
type ClassroomBoardPresentationState = { classroomSessionId: string; active: boolean; fen: string; pgn?: string | null; revision: number; lastMoveFrom?: string | null; lastMoveTo?: string | null; changedAtUtc: string };
type ClassroomParticipantPresenceChanged = { classroomSessionId: string; studentUserId: string; connected: boolean; changedAtUtc: string };

function ClassroomGroupSummary({ summary }: { summary: GroupResultSummary }) {
  const cells = [
    ["Registrados", summary.registeredStudents],
    ["Entregaron", summary.submittedStudents],
    ["Completaron", summary.completedStudents],
    ["Promedio", summary.averageScore],
    ["Máximo", summary.highestScore ?? "—"],
    ["Mínimo", summary.lowestScore ?? "—"],
  ];
  return <dl className="teacher-group-result-summary" aria-label="Resumen grupal">
    {cells.map(([label, value]) => <div key={label}><dt>{label}</dt><dd>{value}</dd></div>)}
  </dl>;
}

type ContentDraft = {
  sessionId: string;
  kind: "module" | "category" | "activity" | "sheet";
  id?: string;
  parentId?: string;
  parentName: string;
  name: string;
  description: string;
  isVisible: boolean;
  sortOrder: number;
  activityType: string;
  estimatedMinutes: string;
  maximumQuestions: string;
  boardPgn: string;
  boardPgnFileName: string;
  text1: string;
  score: string;
  questionType: string;
};
type SheetOptionDraft = {
  sessionId: string;
  sheetId: string;
  id?: string;
  name: string;
  description: string;
  isCorrect: boolean;
  sortOrder: number;
};

type TeacherClassroomPanel = "board" | "activity" | "exercises";
type TeacherClassroomLivePanel = "chat" | "attendance";
type TeacherClassroomToolTab = "session" | "presentation" | "board" | "exercise" | "edit";

function TeacherClassroomActivity({ activity }: { activity: CourseActivity }) {
  const definition = getCourseActivityType(activity.activityType);
  return <section className="teacher-classroom-activity-content" data-activity-type={definition.code}>
    <header>
      <span aria-hidden="true">{definition.icon}</span>
      <div><small>{definition.name}</small><h3>{activity.name}</h3><p>{activity.description || definition.help}</p></div>
    </header>
    <div className="teacher-classroom-activity-sheets">
      {activity.sheets.map((sheet, index) => <article key={sheet.id}>
        <small>{activity.activityType === "test" ? `Pregunta ${index + 1}` : `Hoja ${index + 1}`}</small>
        <h4>{sheet.name}</h4>
        {sheet.description && <p>{sheet.description}</p>}
        {sheet.text1 && <div className="teacher-classroom-activity-text">{sheet.text1}</div>}
        {sheet.score > 0 && <p><strong>Puntaje:</strong> {sheet.score}</p>}
        {sheet.attachment && <p><strong>Adjunto:</strong> {sheet.attachment.fileName}</p>}
        {(sheet.options ?? []).length > 0 && <ol className="teacher-classroom-activity-options">
          {[...(sheet.options ?? [])].sort((left, right) => left.sortOrder - right.sortOrder).map(option => <li className={option.isCorrect ? "is-correct" : ""} key={option.id}>{option.name}{option.description && <small>{option.description}</small>}{option.isCorrect && <b>Respuesta correcta</b>}</li>)}
        </ol>}
      </article>)}
      {activity.sheets.length === 0 && <div className="empty-state"><h4>Actividad sin hojas</h4><p>Agrega una hoja desde el editor de la actividad para mostrar su contenido.</p></div>}
    </div>
  </section>;
}

export function TeacherPage({ classroomOnly = false }: { classroomOnly?: boolean }) {
  const navigate = useNavigate();
  const { sessionId } = useParams();
  const [routeSearch] = useSearchParams();
  const classroomReturnTo = safeClassroomReturnPath(routeSearch.get("returnUrl"), "/docente");
  const accessToken = useAppSelector((state) => state.auth.accessToken);
  const displayName = useAppSelector((state) => state.auth.user?.displayName);
  const userId = useAppSelector((state) => state.auth.user?.userId);
  const feedback = useFeedback();
  const timeZone = useMemo(() => browserTimeZone(), []);
  const remindedSessions = useRef(new Set<string>());
  const seenRealtimeEvents = useRef(new Set<string>());
  const classroomConnection = useRef<ReturnType<typeof createAuthenticatedHubConnection> | null>(null);
  const recordingPanels = useRef<Record<string, ClassroomRecordingPanelHandle | null>>({});
  const exerciseRecordingsRef = useRef<Record<string, ExerciseRecording>>({});
  const [sessions, setSessions] = useState<Session[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadFailure, setLoadFailure] = useState<ClassroomLoadFailure | null>(null);
  const [boards, setBoards] = useState<Record<string, Board>>({});
  const [activityBoards, setActivityBoards] = useState<Record<string, Board>>({});
  const [boardAnnotations, setBoardAnnotations] = useState<Record<string, ClassroomBoardAnnotations>>({});
  const [synchronizingBoards, setSynchronizingBoards] = useState<Record<string, boolean>>({});
  const [students, setStudents] = useState<Record<string, Student[]>>({});
  const [attendances, setAttendances] = useState<Record<string, Attendance[]>>(
    {},
  );
  const [assignments, setAssignments] = useState<Record<string, Assignment[]>>(
    {},
  );
  const [puzzleSearches, setPuzzleSearches] = useState<Record<string, PuzzleSearch>>({});
  const [attempts, setAttempts] = useState<Record<string, Attempt[]>>({});
  const [gradeSummaries, setGradeSummaries] = useState<Record<string, AssignmentGradeSummary>>({});
  const [publishedResults, setPublishedResults] = useState<ClassroomExerciseResults | null>(null);
  const [publishedActivityRanking, setPublishedActivityRanking] = useState<ClassroomActivityRanking | null>(null);
  const [forms, setForms] = useState<Record<string, AssignmentForm>>({});
  const [exerciseRecordings, setExerciseRecordings] = useState<Record<string, ExerciseRecording>>({});
  const [exerciseRecordingTurns, setExerciseRecordingTurns] = useState<Record<string, "white" | "black">>({});
  const [lastExerciseRecordings, setLastExerciseRecordings] = useState<Record<string, string>>({});
  const [attemptReview, setAttemptReview] = useState<Attempt | null>(null);
  const [feedbackDrafts, setFeedbackDrafts] = useState<Record<string, string>>(
    {},
  );
  const [rubricScoreDrafts, setRubricScoreDrafts] = useState<
    Record<string, Record<string, { score: string; feedback: string }>>
  >({});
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
  const [screenSharingSessions, setScreenSharingSessions] = useState<Record<string, boolean>>({});
  const [videoExpandedSessions, setVideoExpandedSessions] = useState<Record<string, boolean>>({});
  const [boardVisualStates, setBoardVisualStates] = useState<Record<string, ClassroomBoardVisualState>>({});
  const [raisedHands, setRaisedHands] = useState<Record<string, string[]>>({});
  const [microphoneParticipants, setMicrophoneParticipants] = useState<Record<string, string | null>>({});
  const [activeMicrophones, setActiveMicrophones] = useState<Record<string, string[]>>({});
  const [starCelebrations, setStarCelebrations] = useState<Record<string, ClassroomStarGranted>>({});
  const [connectedStudents, setConnectedStudents] = useState<Record<string, string[]>>({});
  const [, setPresenceConnectionState] = useState<PresenceConnectionState>("Offline");
  const [courseContents, setCourseContents] = useState<Record<string, CourseModule[]>>({});
  const [selectedActivities, setSelectedActivities] = useState<Record<string, string>>({});
  const [contentDraft, setContentDraft] = useState<ContentDraft | null>(null);
  const [sheetOptionDraft, setSheetOptionDraft] = useState<SheetOptionDraft | null>(null);
  const [savingContent, setSavingContent] = useState(false);
  const [homeworkResults, setHomeworkResults] = useState<Record<string, HomeworkResults>>({});
  const [evaluationResults, setEvaluationResults] = useState<Record<string, EvaluationResults>>({});
  const [homeworkReviewDrafts, setHomeworkReviewDrafts] = useState<Record<string, { score: string; feedback: string }>>({});
  const [savingHomework, setSavingHomework] = useState(false);
  const [changingSessionId, setChangingSessionId] = useState<string | null>(null);
  const [classroomPanels, setClassroomPanels] = useState<Record<string, TeacherClassroomPanel>>({});
  const [classroomRecordingStates, setClassroomRecordingStates] = useState<Record<string, ClassroomRecordingCaptureState>>({});
  const [classroomLivePanels, setClassroomLivePanels] = useState<Record<string, TeacherClassroomLivePanel>>({});
  const [classroomToolTabs, setClassroomToolTabs] = useState<Record<string, TeacherClassroomToolTab>>({});
  const [boardToolbarCommands, setBoardToolbarCommands] = useState<Record<string, ClassroomBoardToolbarCommand>>({});
  const [boardEditingSessions, setBoardEditingSessions] = useState<Record<string, boolean>>({});
  const [classroomMenuPanels, setClassroomMenuPanels] = useState<Record<string, boolean>>({});
  const [classroomLiveBars, setClassroomLiveBars] = useState<Record<string, boolean>>({});
  const visibleSessions = classroomOnly
    ? sessions.filter((session) => session.id === sessionId)
    : sessions;
  useEffect(() => {
    if (!classroomOnly || !sessionId) return;
    const selectedSession = sessions.find((session) => session.id === sessionId);
    if (selectedSession && (selectedSession.status === "Closed" || selectedSession.status === "Cancelled")) {
      navigate(classroomReturnTo, { replace: true });
    }
  }, [classroomOnly, classroomReturnTo, navigate, sessionId, sessions]);
  const load = async () => {
    setLoading(true); setLoadFailure(null);
    try { setSessions((await apiClient.get<Session[]>("/teaching/mine")).data); }
    catch (error) { setLoadFailure(classroomLoadFailure(error)); throw error; }
    finally { setLoading(false); }
  };
  const recoverClassroomMessages = async (sessionIds: string[]) => {
    const recovered = await Promise.all(sessionIds.map(async (sessionId) => {
      try {
        return [sessionId, (await apiClient.get<ClassroomMessage[]>("/teaching/sessions/" + sessionId + "/messages")).data] as const;
      } catch {
        return null;
      }
    }));
    setMessages((current) => recovered.reduce<Record<string, ClassroomMessage[]>>((next, item) => {
      if (item) next[item[0]] = mergeClassroomMessages(current[item[0]] ?? [], item[1]);
      return next;
    }, { ...current }));
  };
  const recoverClassroomBoards = async (sessionIds: string[]) => {
    const recovered = await Promise.all(sessionIds.map(async (sessionId) => {
      try {
        return (await apiClient.get<Board>("/teaching/sessions/" + sessionId + "/board")).data;
      } catch {
        return null;
      }
    }));
    setBoards((current) => recovered.filter((board): board is Board => board !== null).reduce<Record<string, Board>>((next, board) => {
      if (!next[board.classroomSessionId] || board.revision >= next[board.classroomSessionId].revision) next[board.classroomSessionId] = board;
      return next;
    }, { ...current }));
  };
  const recoverClassroomAnnotations = async (sessionIds: string[]) => {
    const recovered = await Promise.all(sessionIds.map(async (sessionId) => { try { return (await apiClient.get<ClassroomBoardAnnotations>("/teaching/sessions/" + sessionId + "/board/annotations")).data; } catch { return null; } }));
    setBoardAnnotations((current) => recovered.filter((item): item is ClassroomBoardAnnotations => item !== null).reduce<Record<string, ClassroomBoardAnnotations>>((next, item) => !next[item.classroomSessionId] || item.revision >= next[item.classroomSessionId].revision ? { ...next, [item.classroomSessionId]: item } : next, { ...current }));
  };
  const loadCourseContent = async (classroomSessionId: string) => {
    const content = (await apiClient.get<CourseModule[]>(`/teaching/sessions/${classroomSessionId}/content`)).data;
    setCourseContents((current) => ({ ...current, [classroomSessionId]: content }));
    const activities = content.flatMap(module => module.categories.flatMap(category => category.activities));
    setSelectedActivities((current) => {
      const selected = activities.find(activity => activity.id === current[classroomSessionId]) ?? activities[0];
      if (!selected) return current;
      setClassroomPanels((panels) => ({ ...panels, [classroomSessionId]: getCourseActivityType(selected.activityType).tool === "board" ? "board" : "activity" }));
      return { ...current, [classroomSessionId]: selected.id };
    });
  };
  const selectClassroomActivity = async (classroomSessionId: string, activity: CourseActivity) => {
    const opensBoard = getCourseActivityType(activity.activityType).tool === "board";
    const previousActivityId = selectedActivities[classroomSessionId];
    const currentBoard = boards[classroomSessionId];
    if (previousActivityId && currentBoard && previousActivityId !== activity.id) {
      const previousKey = activityBoardKey(classroomSessionId, previousActivityId);
      storeActivityBoard(previousKey, currentBoard);
      setActivityBoards((current) => ({ ...current, [previousKey]: currentBoard }));
    }
    setSelectedActivities((current) => ({ ...current, [classroomSessionId]: activity.id }));
    setClassroomPanels((current) => ({ ...current, [classroomSessionId]: opensBoard ? "board" : "activity" }));
    setClassroomMenuPanels((current) => ({ ...current, [classroomSessionId]: false }));
    if (opensBoard && previousActivityId !== activity.id) {
      const board = currentBoard ?? await loadBoard(classroomSessionId);
      if (board) {
        const targetKey = activityBoardKey(classroomSessionId, activity.id);
        const saved = activityBoards[targetKey] ?? readStoredActivityBoard(targetKey);
        const boardPgn = saved?.pgn?.trim() || activity.sheets[0]?.text1?.trim();
        const response = boardPgn
          ? await apiClient.put<Board>(`/teaching/sessions/${classroomSessionId}/board/pgn`, { pgn: boardPgn, expectedRevision: board.revision, selectedPath: saved?.pgnSelectedPath ?? undefined })
          : await apiClient.put<Board>(`/teaching/sessions/${classroomSessionId}/board/fen`, { fen: saved?.fen ?? STANDARD_CLASSROOM_FEN, expectedRevision: board.revision });
        const updated = response.data;
        setBoards((current) => ({ ...current, [classroomSessionId]: updated }));
        storeActivityBoard(targetKey, updated);
        setActivityBoards((current) => ({ ...current, [targetKey]: updated }));
      }
    }
    try {
      await classroomConnection.current?.invoke("SetClassroomActivitySelection", classroomSessionId, activity.id, activity.activityType);
    } catch {
      feedback.error("No se pudo mostrar la actividad", "La selección quedó visible para ti, pero no pudo sincronizarse con los alumnos.");
    }
  };
  const setActivityVisibility = async (classroomSessionId: string, activityId: string, isVisible: boolean) => {
    try {
      await apiClient.put(`/teaching/sessions/${classroomSessionId}/activities/${activityId}/visibility`, { isVisible });
      setCourseContents((current) => ({ ...current, [classroomSessionId]: (current[classroomSessionId] ?? []).map(module => ({ ...module, categories: module.categories.map(category => ({ ...category, activities: category.activities.map(activity => activity.id === activityId ? { ...activity, isVisible } : activity) })) })) }));
      feedback.success(isVisible ? "Actividad habilitada" : "Actividad deshabilitada", isVisible ? "Los alumnos ya pueden verla." : "La actividad quedó interna para el docente.");
    } catch {
      feedback.error("No se pudo cambiar la visibilidad", "Verifica que sigas asignado al aula e inténtalo nuevamente.");
    }
  };
  const beginContentDraft = (sessionId: string, kind: ContentDraft["kind"], item?: CourseModule | CourseCategory | CourseActivity | CourseSheet, parentId?: string, parentName = "") => {
    const activity = kind === "activity" ? item as CourseActivity | undefined : undefined;
    const sheet = kind === "sheet" ? item as CourseSheet | undefined : undefined;
    setSheetOptionDraft(null);
    setContentDraft({ sessionId, kind, id: item?.id, parentId, parentName, name: item?.name ?? "", description: "description" in (item ?? {}) ? (item as CourseModule | CourseCategory | CourseActivity | CourseSheet).description ?? "" : "", isVisible: "isVisible" in (item ?? {}) ? (item as CourseModule | CourseCategory | CourseActivity).isVisible : true, sortOrder: item?.sortOrder ?? 1, activityType: activity?.activityType ?? "board", estimatedMinutes: String(activity?.estimatedMinutes ?? 0), maximumQuestions: activity?.maximumQuestions == null ? "" : String(activity.maximumQuestions), boardPgn: activity?.activityType === "board" ? activity.sheets[0]?.text1 ?? "" : "", boardPgnFileName: activity?.activityType === "board" && activity.sheets[0]?.text1 ? "PGN guardado" : "", text1: sheet?.text1 ?? "", score: String(sheet?.score ?? 0), questionType: sheet?.questionType ?? "UnaOpcion" });
  };
  const loadActivityBoardPgn = async (file?: File) => {
    if (!contentDraft || !file) return;
    if (!/\.pgn$/i.test(file.name)) {
      setContentDraft({ ...contentDraft, boardPgn: "", boardPgnFileName: "" });
      feedback.info("Archivo PGN", "Selecciona un archivo con extensión .pgn.");
      return;
    }
    const pgn = (await file.text()).trim();
    if (!pgn || (!/\b1\.(?:\.\.)?\s*\S+/.test(pgn) && !/^\s*\[FEN\s+"[^"]+"\]/im.test(pgn))) {
      setContentDraft({ ...contentDraft, boardPgn: "", boardPgnFileName: "" });
      feedback.info("Archivo PGN", "El archivo no contiene una partida PGN válida.");
      return;
    }
    setContentDraft({ ...contentDraft, boardPgn: pgn, boardPgnFileName: file.name });
  };
  const createLegacyModule = async (sessionId: string) => {
    if (savingContent) return;
    setSavingContent(true);
    try {
      const response = await apiClient.post<CourseModule[]>(`/teaching/sessions/${sessionId}/content/modules`, { name: "Nuevo", sortOrder: (courseContents[sessionId]?.length ?? 0) + 1 });
      setCourseContents(current => ({ ...current, [sessionId]: response.data }));
      feedback.success("Módulo creado", "Se creó Nuevo con su categoría y su actividad Tablero, igual que en legacy.");
    } catch {
      feedback.error("No se pudo crear el módulo", "Verifica que sigas asignado a esta sesión.");
    } finally { setSavingContent(false); }
  };
  const createLegacyCategory = async (sessionId: string, module: CourseModule) => {
    if (savingContent) return;
    setSavingContent(true);
    try {
      const response = await apiClient.post<CourseModule[]>(`/teaching/sessions/${sessionId}/content/modules/${module.id}/categories`, { name: "Categoría", description: "", sortOrder: module.categories.length + 1 });
      setCourseContents(current => ({ ...current, [sessionId]: response.data }));
    } catch {
      feedback.error("No se pudo crear la categoría", "Verifica que sigas asignado a esta sesión.");
    } finally { setSavingContent(false); }
  };
  const saveContentDraft = async (event: FormEvent) => {
    event.preventDefault();
    if (!contentDraft || !contentDraft.name.trim()) return;
    const { sessionId, kind, id, parentId } = contentDraft;
    const base = `/teaching/sessions/${sessionId}/content`;
    let url = "";
    let body: object;
    if (kind === "module") { url = id ? `${base}/modules/${id}` : `${base}/modules`; body = { name: contentDraft.name, description: contentDraft.description, isVisible: contentDraft.isVisible, sortOrder: contentDraft.sortOrder }; }
    else if (kind === "category") { url = id ? `${base}/categories/${id}` : `${base}/modules/${parentId}/categories`; body = { name: contentDraft.name, description: contentDraft.description, isVisible: contentDraft.isVisible, sortOrder: contentDraft.sortOrder }; }
    else if (kind === "activity") { url = id ? `${base}/activities/${id}` : `${base}/categories/${parentId}/activities`; body = { name: contentDraft.name, description: contentDraft.activityType === "board" ? "" : contentDraft.description, activityType: contentDraft.activityType, estimatedMinutes: contentDraft.activityType === "board" ? 0 : Number(contentDraft.estimatedMinutes), maximumQuestions: contentDraft.activityType === "board" ? null : contentDraft.maximumQuestions ? Number(contentDraft.maximumQuestions) : null, isVisible: contentDraft.isVisible, sortOrder: contentDraft.sortOrder, boardPgn: contentDraft.activityType === "board" ? contentDraft.boardPgn : null }; }
    else { url = id ? `${base}/sheets/${id}` : `${base}/activities/${parentId}/sheets`; body = { name: contentDraft.name, description: contentDraft.description, text1: contentDraft.text1 || null, score: Number(contentDraft.score), sortOrder: contentDraft.sortOrder, questionType: contentDraft.questionType }; }
    setSavingContent(true);
    try {
      const response = id ? await apiClient.put<CourseModule[]>(url, body) : await apiClient.post<CourseModule[]>(url, body);
      setCourseContents(current => ({ ...current, [sessionId]: response.data }));
      setContentDraft(null);
      feedback.success("Contenido actualizado", "La preparación quedó guardada dentro de esta aula.");
    } catch {
      feedback.error("No se pudo guardar el contenido", "Verifica los campos y que sigas asignado a esta sesión.");
    } finally { setSavingContent(false); }
  };
  const deleteContentNode = async (sessionId: string, kind: ContentDraft["kind"], id: string, name: string, closeEditor = false) => {
    const label = kind === "module" ? "módulo" : kind === "category" ? "categoría" : kind === "activity" ? "actividad" : "hoja";
    const confirmed = await feedback.confirm(`¿Eliminar ${label}?`, `Se eliminará “${name}” y todo el contenido que dependa de este registro.`, { confirmLabel: "Eliminar", cancelLabel: "Volver" });
    if (!confirmed) return;
    setSavingContent(true);
    try {
      const segment = kind === "module" ? "modules" : kind === "category" ? "categories" : kind === "activity" ? "activities" : "sheets";
      const response = await apiClient.delete<CourseModule[]>(`/teaching/sessions/${sessionId}/content/${segment}/${id}`);
      setCourseContents(current => ({ ...current, [sessionId]: response.data }));
      if (closeEditor || contentDraft?.id === id) { setContentDraft(null); setSheetOptionDraft(null); }
      feedback.success("Contenido eliminado", `El ${label} y sus dependencias fueron eliminados.`);
    } catch {
      feedback.error("No se pudo eliminar el contenido", "Puede existir información del aula asociada o tu asignación docente cambió.");
    } finally { setSavingContent(false); }
  };
  const beginSheetOptionDraft = (sessionId: string, sheet: CourseSheet, option?: CourseSheetOption) => {
    setSheetOptionDraft({ sessionId, sheetId: sheet.id, id: option?.id, name: option?.name ?? "", description: option?.description ?? "", isCorrect: option?.isCorrect ?? false, sortOrder: option?.sortOrder ?? (sheet.options?.length ?? 0) + 1 });
  };
  const persistSheetOptionDraft = async () => {
    if (!sheetOptionDraft || !sheetOptionDraft.name.trim()) return;
    const { sessionId, sheetId, id, name, description, isCorrect, sortOrder } = sheetOptionDraft;
    const url = `/teaching/sessions/${sessionId}/content/sheets/${sheetId}/options${id ? `/${id}` : ""}`;
    setSavingContent(true);
    try {
      const response = id
        ? await apiClient.put<CourseModule[]>(url, { name, description, isCorrect, sortOrder })
        : await apiClient.post<CourseModule[]>(url, { name, description, isCorrect, sortOrder });
      setCourseContents(current => ({ ...current, [sessionId]: response.data }));
      setSheetOptionDraft(null);
      feedback.success("Opción guardada", "La respuesta quedó disponible en la evaluación.");
    } catch {
      feedback.error("No se pudo guardar la opción", "Verifica el texto, el orden y que sigas asignado a esta sesión.");
    } finally { setSavingContent(false); }
  };
  const saveSheetOptionDraft = (event: FormEvent) => { event.preventDefault(); void persistSheetOptionDraft(); };
  const deleteSheetOption = async (sessionId: string, sheetId: string, option: CourseSheetOption) => {
    const confirmed = await feedback.confirm("¿Eliminar opción?", `Se eliminará “${option.name}”. Las opciones que ya tienen respuestas no pueden eliminarse.`, { confirmLabel: "Eliminar", cancelLabel: "Volver" });
    if (!confirmed) return;
    try {
      const response = await apiClient.delete<CourseModule[]>(`/teaching/sessions/${sessionId}/content/sheets/${sheetId}/options/${option.id}`);
      setCourseContents(current => ({ ...current, [sessionId]: response.data }));
      if (sheetOptionDraft?.id === option.id) setSheetOptionDraft(null);
      feedback.success("Opción eliminada", "El orden de respuestas fue actualizado.");
    } catch { feedback.error("No se pudo eliminar la opción", "Puede existir una respuesta de alumno asociada."); }
  };
  const moveSheetOption = async (sessionId: string, sheet: CourseSheet, optionId: string, direction: -1 | 1) => {
    const options = [...(sheet.options ?? [])].sort((left, right) => left.sortOrder - right.sortOrder);
    const index = options.findIndex(option => option.id === optionId);
    const target = index + direction;
    if (index < 0 || target < 0 || target >= options.length) return;
    [options[index], options[target]] = [options[target], options[index]];
    try {
      const response = await apiClient.put<CourseModule[]>(`/teaching/sessions/${sessionId}/content/sheets/${sheet.id}/options/order`, { optionIds: options.map(option => option.id) });
      setCourseContents(current => ({ ...current, [sessionId]: response.data }));
    } catch { feedback.error("No se pudo reordenar", "Recarga el contenido e inténtalo nuevamente."); }
  };
  const downloadPrivateFile = async (url: string, fileName: string) => {
    const response = await apiClient.get<Blob>(url, { responseType: "blob" });
    const href = URL.createObjectURL(response.data);
    const anchor = document.createElement("a");
    anchor.href = href;
    anchor.download = fileName;
    document.body.appendChild(anchor);
    anchor.click();
    anchor.remove();
    URL.revokeObjectURL(href);
  };
  const uploadHomeworkMaterial = async (sessionId: string, sheet: CourseSheet, file?: File) => {
    if (!file) return;
    const body = new FormData();
    body.append("file", file);
    setSavingHomework(true);
    try {
      const response = await apiClient.post<CourseMaterialAttachment>(`/teaching/sessions/${sessionId}/content/sheets/${sheet.id}/material`, body);
      setCourseContents(current => ({ ...current, [sessionId]: (current[sessionId] ?? []).map(module => ({ ...module, categories: module.categories.map(category => ({ ...category, activities: category.activities.map(activity => ({ ...activity, sheets: activity.sheets.map(candidate => candidate.id === sheet.id ? { ...candidate, attachment: response.data } : candidate) })) })) })) }));
      feedback.success("Material adjuntado", "El archivo de instrucciones ya está disponible para los alumnos.");
    } catch { feedback.error("No se pudo adjuntar el material", "Usa un PDF, DOCX, TXT, PGN o imagen válida de hasta 10 MB."); }
    finally { setSavingHomework(false); }
  };
  const evaluationResultKey = (sessionId: string, activityId: string) => `${sessionId}:${activityId}`;
  const loadEvaluationResults = async (sessionId: string, activityId: string) => {
    const key = evaluationResultKey(sessionId, activityId);
    if (evaluationResults[key]) {
      setEvaluationResults(current => { const next = { ...current }; delete next[key]; return next; });
      return;
    }
    try {
      const response = await apiClient.get<EvaluationResults>(`/teaching/sessions/${sessionId}/evaluations/${activityId}/results`);
      setEvaluationResults(current => ({ ...current, [key]: response.data }));
    } catch { feedback.error("No se pudieron cargar los resultados", "Verifica que la actividad sea una evaluación de este grupo."); }
  };
  const fetchHomeworkResults = async (sessionId: string, activityId: string) => {
    const response = await apiClient.get<HomeworkResults>(`/teaching/sessions/${sessionId}/homework/${activityId}/results`);
    const key = evaluationResultKey(sessionId, activityId);
    setHomeworkResults(current => ({ ...current, [key]: response.data }));
    setHomeworkReviewDrafts(current => response.data.students.flatMap(student => student.sheets).reduce((next, item) => item.submissionId ? ({ ...next, [item.submissionId]: next[item.submissionId] ?? { score: item.score == null ? "" : String(item.score), feedback: item.feedback ?? "" } }) : next, { ...current }));
  };
  const loadHomeworkResults = async (sessionId: string, activityId: string) => {
    const key = evaluationResultKey(sessionId, activityId);
    if (homeworkResults[key]) {
      setHomeworkResults(current => { const next = { ...current }; delete next[key]; return next; });
      return;
    }
    try { await fetchHomeworkResults(sessionId, activityId); }
    catch { feedback.error("No se pudieron cargar los resultados", "Verifica que la actividad sea una tarea de este grupo."); }
  };
  const reviewHomework = async (sessionId: string, activityId: string, submissionId: string) => {
    const draft = homeworkReviewDrafts[submissionId] ?? { score: "", feedback: "" };
    setSavingHomework(true);
    try {
      await apiClient.put<HomeworkSubmission>(`/teaching/sessions/${sessionId}/homework/submissions/${submissionId}/review`, { score: draft.score === "" ? null : Number(draft.score), feedback: draft.feedback || null });
      await fetchHomeworkResults(sessionId, activityId);
      feedback.success("Tarea revisada", "La calificación y la retroalimentación quedaron publicadas al alumno.");
    } catch { feedback.error("No se pudo revisar la tarea", "Verifica el puntaje y que sigas asignado al aula."); }
    finally { setSavingHomework(false); }
  };
  const publishActivityRanking = async (sessionId: string, activityId: string) => {
    try {
      const response = await apiClient.post<ClassroomActivityRanking>(`/teaching/sessions/${sessionId}/activities/${activityId}/results/publish`);
      setPublishedActivityRanking(response.data);
      feedback.success("Resultados publicados", "El ranking ya está disponible para los alumnos del grupo.");
    } catch {
      feedback.error("No se pudieron publicar los resultados", "Verifica la actividad, sus resultados y tu asignación docente.");
    }
  };
  useEffect(() => {
    void load().catch(() => undefined);
  }, [feedback]);
  useEffect(() => {
    const notifyUpcomingSessions = () => {
      sessions.forEach((session) => {
        if (session.status === "Cancelled" || remindedSessions.current.has(session.id)) return;
        const reminder = sessionStartReminder(session.startsAtUtc);
        if (!reminder) return;
        remindedSessions.current.add(session.id);
        feedback.info("Recordatorio de aula", `${reminder}. Prepárate para abrir tu aula.`);
      });
    };
    notifyUpcomingSessions();
    const timer = window.setInterval(notifyUpcomingSessions, 60_000);
    return () => window.clearInterval(timer);
  }, [feedback, sessions]);
  useEffect(() => {
    if (!classroomOnly || !sessionId || !sessions.some((session) => session.id === sessionId)) return;
    void loadCourseContent(sessionId).catch(() => feedback.error("No se pudo cargar el contenido", "Verifica tu asignación docente e inténtalo nuevamente."));
  }, [classroomOnly, feedback, sessionId, sessions]);
  useEffect(() => {
    const liveSessionIds = sessions
      .filter((session) => session.status === "Open")
      .map((session) => session.id);
    if (!accessToken || liveSessionIds.length === 0) return;
    const connection = createAuthenticatedHubConnection("/hubs/classrooms", () => accessToken);
    classroomConnection.current = connection;
    setPresenceConnectionState("Connecting");
    const clearLivePresence = () => setConnectedStudents((current) => liveSessionIds.reduce<Record<string, string[]>>((next, id) => ({ ...next, [id]: [] }), { ...current }));
    const recoverPresence = async () => {
      const snapshots = await Promise.all(liveSessionIds.map(async (liveSessionId) => {
        const response = await connection.invoke<unknown>("GetClassroomParticipantPresence", liveSessionId);
        return [liveSessionId, Array.isArray(response) ? response.filter((id): id is string => typeof id === "string") : []] as const;
      }));
      setConnectedStudents((current) => snapshots.reduce<Record<string, string[]>>((next, [id, users]) => ({ ...next, [id]: users }), { ...current }));
      setPresenceConnectionState("Live");
    };
    const applyModerationSnapshot = (snapshot: ClassroomModerationSnapshot | null | undefined) => {
      if (!snapshot?.classroomSessionId) return;
      setRaisedHands((current) => ({ ...current, [snapshot.classroomSessionId]: snapshot.raisedStudentUserIds ?? [] }));
      setMicrophoneParticipants((current) => ({ ...current, [snapshot.classroomSessionId]: snapshot.microphoneStudentUserId }));
      setActiveMicrophones((current) => ({ ...current, [snapshot.classroomSessionId]: snapshot.microphoneEnabled && snapshot.microphoneStudentUserId ? [snapshot.microphoneStudentUserId] : [] }));
    };
    const recoverModeration = async () => {
      const snapshots = await Promise.all(liveSessionIds.map((liveSessionId) => connection.invoke<ClassroomModerationSnapshot>("GetClassroomModerationSnapshot", liveSessionId)));
      snapshots.forEach(applyModerationSnapshot);
    };
    const recoverVideoPresentation = async () => {
      const states = await Promise.all(liveSessionIds.map((liveSessionId) => connection.invoke<ClassroomVideoPresentationState>("GetClassroomVideoPresentation", liveSessionId)));
      const validStates = states.filter((item): item is ClassroomVideoPresentationState => !!item?.classroomSessionId);
      setVideoExpandedSessions((current) => validStates.reduce<Record<string, boolean>>((next, item) => ({ ...next, [item.classroomSessionId]: item.expanded }), { ...current }));
    };
    const recoverBoardVisualState = async () => {
      const states = await Promise.all(liveSessionIds.map((id) => connection.invoke<ClassroomBoardVisualState>("GetClassroomBoardVisualState", id)));
      setBoardVisualStates((current) => states.reduce<Record<string, ClassroomBoardVisualState>>((next, item) => item?.classroomSessionId ? { ...next, [item.classroomSessionId]: item } : next, { ...current }));
    };
    const applyActivitySelection = (selection: ClassroomActivitySelectionState | null | undefined) => {
      if (!selection?.classroomSessionId || !selection.activityId) return;
      setSelectedActivities((current) => ({ ...current, [selection.classroomSessionId]: selection.activityId }));
      setClassroomPanels((current) => ({ ...current, [selection.classroomSessionId]: getCourseActivityType(selection.activityType).tool === "board" ? "board" : "activity" }));
    };
    const recoverActivitySelection = async () => {
      const states = await Promise.all(liveSessionIds.map((id) => connection.invoke<ClassroomActivitySelectionState | null>("GetClassroomActivitySelection", id)));
      states.forEach(applyActivitySelection);
    };
    const join = async () => {
      await Promise.all(liveSessionIds.map((liveSessionId) => connection.invoke("JoinClassroom", liveSessionId)));
      await Promise.all([recoverPresence(), recoverModeration(), recoverVideoPresentation(), recoverBoardVisualState(), recoverActivitySelection()]);
    };
    const chatReconciler = startClassroomMessageReconciliation(() => recoverClassroomMessages(liveSessionIds));
    const recoverChatAfterPageRestore = () => chatReconciler.request();
    window.addEventListener("pageshow", recoverChatAfterPageRestore);
    connection.on("classroom.message", (event: unknown) => { const message = acceptRealtimeEvent<ClassroomMessage>(event, "classroom.message", seenRealtimeEvents.current); if (message) setMessages((current) => ({ ...current, [message.classroomSessionId]: mergeClassroomMessages(current[message.classroomSessionId] ?? [], [message]) })); });
    connection.on("classroom.board.updated", (event: unknown) => { const board = acceptRealtimeEvent<Board>(event, "classroom.board.updated", seenRealtimeEvents.current); if (board && !exerciseRecordingsRef.current[board.classroomSessionId]?.active) setBoards((current) => !current[board.classroomSessionId] || board.revision >= current[board.classroomSessionId].revision ? { ...current, [board.classroomSessionId]: board } : current); });
    connection.on("classroom.board.annotations.updated", (event: unknown) => { const annotations = acceptRealtimeEvent<ClassroomBoardAnnotations>(event, "classroom.board.annotations.updated", seenRealtimeEvents.current); if (annotations) setBoardAnnotations((current) => !current[annotations.classroomSessionId] || annotations.revision >= current[annotations.classroomSessionId].revision ? { ...current, [annotations.classroomSessionId]: annotations } : current); });
    connection.on("classroom.board.synchronized", (event: unknown) => {
      const synchronization = acceptRealtimeEvent<ClassroomBoardSynchronization>(event, "classroom.board.synchronized", seenRealtimeEvents.current);
      if (!synchronization) return;
      const { board, annotations } = synchronization;
      setBoards((current) => !current[board.classroomSessionId] || board.revision >= current[board.classroomSessionId].revision ? { ...current, [board.classroomSessionId]: board } : current);
      setBoardAnnotations((current) => !current[annotations.classroomSessionId] || annotations.revision >= current[annotations.classroomSessionId].revision ? { ...current, [annotations.classroomSessionId]: annotations } : current);
    });
    connection.on("classroom.content.visibility.updated", (event: unknown) => { const change = acceptRealtimeEvent<CourseActivityVisibilityChanged>(event, "classroom.content.visibility.updated", seenRealtimeEvents.current); if (change) setCourseContents((current) => ({ ...current, [change.classroomSessionId]: (current[change.classroomSessionId] ?? []).map(module => ({ ...module, categories: module.categories.map(category => ({ ...category, activities: category.activities.map(activity => activity.id === change.activityId ? { ...activity, isVisible: change.isVisible } : activity) })) })) })); });
    connection.on("classroom.assignment.attempt.submitted", (event: unknown) => {
      const attempt = acceptRealtimeEvent<AssignmentAttemptSubmitted>(event, "classroom.assignment.attempt.submitted", seenRealtimeEvents.current);
      if (!attempt) return;
      void Promise.all([
        apiClient.get<Attempt[]>(`/teaching/sessions/${attempt.classroomSessionId}/assignments/${attempt.classroomAssignmentId}/attempts`),
        apiClient.get<AssignmentGradeSummary>(`/teaching/sessions/${attempt.classroomSessionId}/assignments/${attempt.classroomAssignmentId}/grade-summary`),
      ]).then(([rows, summary]) => {
        setAttempts((current) => ({ ...current, [attempt.classroomAssignmentId]: rows.data }));
        setGradeSummaries((current) => ({ ...current, [attempt.classroomAssignmentId]: summary.data }));
      }).catch(() => undefined);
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
      setSessions((current) => current.map((item) => item.id === change.classroomSessionId ? { ...item, status: change.status, meetingUrl: change.status === "Open" ? item.meetingUrl : "" } : item));
      if (change.status !== "Open") {
        try { localStorage.removeItem(`classroom_preloaded_selection_v1:${change.classroomSessionId}:${userId ?? "teacher"}`); } catch { /* localStorage can be unavailable */ }
        setActiveMeetingSessionId((current) => current === change.classroomSessionId ? null : current);
        setRaisedHands((current) => ({ ...current, [change.classroomSessionId]: [] }));
        setMicrophoneParticipants((current) => ({ ...current, [change.classroomSessionId]: null }));
        setActiveMicrophones((current) => ({ ...current, [change.classroomSessionId]: [] }));
        setConnectedStudents((current) => ({ ...current, [change.classroomSessionId]: [] }));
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
        if (classroomOnly && change.classroomSessionId === sessionId) {
          navigate(classroomReturnTo, { replace: true });
        }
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
      setSessions((current) => current.map((item) => item.id === change.classroomSessionId ? { ...item, transmissionActive: change.isActive, transmissionStartedAtUtc: change.startedAtUtc, transmissionEndedAtUtc: change.endedAtUtc } : item));
      if (!change.isActive) setActiveMeetingSessionId((current) => current === change.classroomSessionId ? null : current);
    });
    connection.on("classroom.video.presentation.updated", (event: ClassroomVideoPresentationState) => {
      if (!event?.classroomSessionId) return;
      setVideoExpandedSessions((current) => ({ ...current, [event.classroomSessionId]: event.expanded }));
    });
    connection.on("classroom.board.visual.updated", (event: ClassroomBoardVisualState) => {
      if (event?.classroomSessionId) setBoardVisualStates((current) => ({ ...current, [event.classroomSessionId]: event }));
    });
    connection.on("classroom.activity.selected", applyActivitySelection);
    connection.on("classroom.hand.raised", (event: { classroomSessionId: string; studentUserId: string }) => {
      setRaisedHands((current) => ({ ...current, [event.classroomSessionId]: [...new Set([...(current[event.classroomSessionId] ?? []), event.studentUserId])] }));
      // Receiving the request proves that this student's live classroom connection
      // is active. Keep the moderation action independent from a possibly stale
      // attendance snapshot loaded before the student entered the room.
      setConnectedStudents((current) => ({
        ...current,
        [event.classroomSessionId]: [...new Set([...(current[event.classroomSessionId] ?? []), event.studentUserId])],
      }));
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
    connection.on("classroom.microphone.invitation", (event: { classroomSessionId: string; studentUserId: string; enabled: boolean }) => {
      setChatEvents((current) => appendClassroomChatEventToMap(current, createClassroomChatEvent(event.classroomSessionId, event.enabled ? "microphone-invited" : "microphone-revoked", event.studentUserId)));
    });
    connection.on("classroom.microphone.state", (event: { classroomSessionId: string; studentUserId: string; enabled: boolean }) => setActiveMicrophones((current) => ({ ...current, [event.classroomSessionId]: event.enabled ? [...new Set([...(current[event.classroomSessionId] ?? []), event.studentUserId])] : (current[event.classroomSessionId] ?? []).filter((id) => id !== event.studentUserId) })));
    connection.on("classroom.microphone.assignment.updated", (event: ClassroomMicrophoneAssignment) => {
      setMicrophoneParticipants((current) => ({ ...current, [event.classroomSessionId]: event.studentUserId }));
      setActiveMicrophones((current) => ({ ...current, [event.classroomSessionId]: event.enabled && event.studentUserId ? [event.studentUserId] : [] }));
    });
    connection.on("classroom.moderation.snapshot.updated", applyModerationSnapshot);
    connection.on("classroom.participant.presence.updated", (event: ClassroomParticipantPresenceChanged) => setConnectedStudents((current) => ({ ...current, [event.classroomSessionId]: event.connected ? [...new Set([...(current[event.classroomSessionId] ?? []), event.studentUserId])] : (current[event.classroomSessionId] ?? []).filter((id) => id !== event.studentUserId) })));
    connection.onreconnecting(() => { clearLivePresence(); setPresenceConnectionState("Reconnecting"); });
    const stopSynchronization = maintainHubSynchronization(connection, async () => {
      setPresenceConnectionState("Connecting");
      await join();
      await Promise.all([recoverClassroomMessages(liveSessionIds), recoverClassroomBoards(liveSessionIds), recoverClassroomAnnotations(liveSessionIds), ...liveSessionIds.map(loadCourseContent)]);
    }, {
      onUnavailable: () => { clearLivePresence(); setPresenceConnectionState("Offline"); },
    });
    return () => { stopSynchronization(); chatReconciler.stop(); window.removeEventListener("pageshow", recoverChatAfterPageRestore); if (classroomConnection.current === connection) classroomConnection.current = null; connection.off("classroom.message"); connection.off("classroom.board.updated"); connection.off("classroom.board.annotations.updated"); connection.off("classroom.board.synchronized"); connection.off("classroom.content.visibility.updated"); connection.off("classroom.assignment.attempt.submitted"); connection.off("classroom.session.status.updated"); connection.off("classroom.transmission.status.updated"); connection.off("classroom.video.presentation.updated"); connection.off("classroom.board.visual.updated"); connection.off("classroom.activity.selected"); connection.off("classroom.hand.raised"); connection.off("classroom.star.granted"); connection.off("classroom.microphone.invitation"); connection.off("classroom.microphone.state"); connection.off("classroom.microphone.assignment.updated"); connection.off("classroom.moderation.snapshot.updated"); connection.off("classroom.participant.presence.updated"); void connection.stop(); };
  }, [accessToken, classroomOnly, classroomReturnTo, navigate, sessionId, sessions, userId]);
  const setVideoPresentation = async (sessionId: string, expanded: boolean) => {
    try {
      const state = await classroomConnection.current?.invoke<ClassroomVideoPresentationState>("SetClassroomVideoPresentation", sessionId, expanded);
      if (!state) throw new Error("Classroom connection unavailable.");
      setVideoExpandedSessions((current) => ({ ...current, [sessionId]: state.expanded }));
    } catch {
      feedback.error("No se pudo cambiar la presentación", "Verifica que el aula siga abierta y que seas el docente asignado.");
    }
  };
  const setBoardVisualState = async (sessionId: string, patch: { flipped?: boolean; fullScreen?: boolean }) => {
    const current = boardVisualStates[sessionId] ?? { classroomSessionId: sessionId, flipped: false, fullScreen: false, changedAtUtc: '' };
    try {
      const state = await classroomConnection.current?.invoke<ClassroomBoardVisualState>("SetClassroomBoardVisualState", sessionId, patch.flipped ?? current.flipped, patch.fullScreen ?? current.fullScreen);
      if (!state) throw new Error("Classroom connection unavailable.");
      setBoardVisualStates((value) => ({ ...value, [sessionId]: state }));
    } catch { feedback.error("No se pudo cambiar la vista del tablero", "Verifica que el aula siga abierta y que seas el docente asignado."); }
  };
  const setStudentMicrophone = async (sessionId: string, studentUserId: string, enabled: boolean) => {
    try {
      const assignment = await classroomConnection.current?.invoke<ClassroomMicrophoneAssignment>("SetMicrophoneParticipant", sessionId, studentUserId, enabled);
      if (!assignment) throw new Error("Classroom connection unavailable.");
      setMicrophoneParticipants((current) => ({ ...current, [sessionId]: assignment.studentUserId }));
      setActiveMicrophones((current) => ({ ...current, [sessionId]: assignment.enabled && assignment.studentUserId ? [assignment.studentUserId] : [] }));
      setRaisedHands((current) => ({ ...current, [sessionId]: (current[sessionId] ?? []).filter((id) => id !== studentUserId) }));
      feedback.success(enabled ? "Micrófono invitado" : "Micrófono retirado", enabled ? "El alumno recibió la invitación para participar." : "La autorización de micrófono fue retirada.");
    } catch {
      feedback.error("No se pudo moderar el micrófono", "Verifica que el aula siga abierta y que seas el docente asignado.");
    }
  };
  const clearRaisedHand = async (sessionId: string, studentUserId: string) => {
    try {
      const snapshot = await classroomConnection.current?.invoke<ClassroomModerationSnapshot>("ClearRaisedHand", sessionId, studentUserId);
      if (!snapshot) throw new Error("Classroom connection unavailable.");
      setRaisedHands((current) => ({ ...current, [sessionId]: snapshot.raisedStudentUserIds ?? [] }));
    } catch {
      feedback.error("No se pudo cerrar la solicitud", "Verifica que el aula siga abierta y vuelve a intentarlo.");
    }
  };
  const toggleTeacherMicrophone = (sessionId: string) => {
    const panel = meetingPanels.current[sessionId];
    if (panel) {
      panel.toggleMicrophone();
      return;
    }
    pendingMeetingMicrophoneToggles.current.add(sessionId);
    setActiveMeetingSessionId(sessionId);
  };
  const teacherMeetingConnected = (session: Session) => {
    if (!session.transmissionActive) void changeTransmission(session, true);
    if (!pendingMeetingMicrophoneToggles.current.delete(session.id)) return;
    meetingPanels.current[session.id]?.toggleMicrophone();
  };
  const grantClassroomStar = async (sessionId: string, studentUserId: string) => {
    try {
      const granted = await classroomConnection.current?.invoke<ClassroomStarGranted>("GrantClassroomStar", sessionId, studentUserId);
      if (!granted) throw new Error("Classroom connection unavailable.");
    } catch {
      feedback.error("No se pudo otorgar la estrella", "Verifica que el aula siga abierta y que el alumno haya ingresado.");
    }
  };
  const change = async (session: Session, action: "open" | "close") => {
    if (changingSessionId) return;
    if (action === "open" && !await feedback.confirm(
      "¿Iniciar sesión?",
      "El aula quedará abierta para los alumnos matriculados. La videollamada, el micrófono, la pantalla compartida y la grabación se activan después desde sus controles, igual que en legacy.",
      { confirmLabel: "Iniciar sesión", cancelLabel: "Volver" },
    )) return;
    if (action === "close" && !await feedback.confirm(
      "¿Finalizar sesión?",
      "Se cerrarán Jitsi, micrófonos, pantalla compartida, grabación e interacción de alumnos. El historial quedará disponible para consulta.",
      { confirmLabel: "Finalizar sesión", cancelLabel: "Continuar clase" },
    )) return;
    setChangingSessionId(session.id);
    try {
      if (action === "close") {
        const recordingFinish = await recordingPanels.current[session.id]?.finishCapture();
        if (recordingFinish === "failed") {
          feedback.error("No se pudo finalizar la clase", "La captura no alcanzó un estado final. El aula permanece abierta para que puedas reintentar sin perder los fragmentos confirmados.");
          return;
        }
      }
      const updated = (await apiClient.post<Session>("/teaching/sessions/" + session.id + "/" + action)).data;
      setSessions((current) => current.some((item) => item.id === updated.id)
        ? current.map((item) => item.id === updated.id ? updated : item)
        : [updated, ...current]);
      setChatEvents((current) => appendClassroomChatEventToMap(current, createClassroomChatEvent(updated.id, action === "open" ? "session-opened" : "session-closed")));
      await load();
      if (action === "open") {
        feedback.success(
          "Sesión iniciada",
          "El aula quedó abierta para los alumnos. A continuación autoriza la pantalla completa, su audio y el micrófono para iniciar la captura.",
        );
        if (classroomOnly && updated.id !== session.id) {
          navigate(classroomPathWithReturn(`/docente/aula/${updated.id}`, classroomReturnTo), { replace: true });
        }
        await recordingPanels.current[updated.id]?.requestCapture();
      } else {
        try { localStorage.removeItem(`classroom_preloaded_selection_v1:${session.id}:${userId ?? "teacher"}`); } catch { /* localStorage can be unavailable */ }
        feedback.success(
          "Sesión finalizada",
          "El aula quedó cerrada; se finalizaron las herramientas en vivo y ya no admite ingresos ni entregas.",
        );
        if (classroomOnly) navigate(classroomReturnTo, { replace: true });
      }
    } catch {
      feedback.error(
        "No se pudo actualizar el aula",
        "Solo puedes operar tus aulas asignadas.",
      );
    } finally { setChangingSessionId(null); }
  };
  const changeTransmission = async (session: Session, active: boolean) => {
    if (changingSessionId) return;
    setChangingSessionId(session.id);
    try {
      const updated = (await apiClient.post<Session>(`/teaching/sessions/${session.id}/transmission/${active ? "start" : "end"}`)).data;
      setSessions((current) => current.map((item) => item.id === updated.id ? updated : item));
      setChatEvents((current) => appendClassroomChatEventToMap(current, createClassroomChatEvent(updated.id, active ? "transmission-started" : "transmission-ended")));
      if (!active) setActiveMeetingSessionId(null);
      feedback.success(active ? "Transmisión iniciada" : "Transmisión finalizada", active ? "Los alumnos conectados y quienes ingresen tarde recibirán esta transmisión." : "Jitsi se cerró para todos los participantes del aula.");
    } catch {
      setActiveMeetingSessionId(null);
      feedback.error("No se pudo actualizar la transmisión", "Verifica que el aula siga abierta y que seas el docente asignado.");
    } finally { setChangingSessionId(null); }
  };
  const loadBoard = async (id: string) => {
    try {
      const [boardResponse, annotationsResponse] = await Promise.all([apiClient.get<Board>("/teaching/sessions/" + id + "/board"), apiClient.get<ClassroomBoardAnnotations>("/teaching/sessions/" + id + "/board/annotations")]);
      const board = boardResponse.data;
      setBoards((current) => !current[id] || board.revision >= current[id].revision ? { ...current, [id]: board } : current);
      setBoardAnnotations((current) => !current[id] || annotationsResponse.data.revision >= current[id].revision ? { ...current, [id]: annotationsResponse.data } : current);
      return board;
    } catch {
      feedback.error(
        "No se pudo cargar el tablero",
        "Verifica tu asignación docente.",
      );
      return undefined;
    }
  };
  const runBoardToolbarCommand = async (id: string, action: ClassroomBoardToolbarAction) => {
    setClassroomPanels((current) => ({ ...current, [id]: "board" }));
    if (!boards[id]) await loadBoard(id);
    setBoardToolbarCommands((current) => ({
      ...current,
      [id]: { id: (current[id]?.id ?? 0) + 1, action },
    }));
  };
  const recoverBoardPosition = async (id: string) => {
    const board = (await apiClient.get<Board>("/teaching/sessions/" + id + "/board")).data;
    setBoards((current) => !current[id] || board.revision >= current[id].revision
      ? { ...current, [id]: board }
      : current);
    return board;
  };
  const synchronizeClassroomBoard = async (id: string) => {
    if (synchronizingBoards[id]) return;
    setSynchronizingBoards((current) => ({ ...current, [id]: true }));
    try {
      const synchronization = (await apiClient.post<ClassroomBoardSynchronization>(`/teaching/sessions/${id}/board/synchronize`)).data;
      setBoards((current) => !current[id] || synchronization.board.revision >= current[id].revision
        ? { ...current, [id]: synchronization.board }
        : current);
      setBoardAnnotations((current) => !current[id] || synchronization.annotations.revision >= current[id].revision
        ? { ...current, [id]: synchronization.annotations }
        : current);
      feedback.success("Sincronización del tablero", "Estado del tablero enviado; esperando confirmación de los alumnos conectados.");
    } catch {
      feedback.error("No se pudo sincronizar", "Abre el tablero de una sesión activa y verifica la conexión.");
    } finally {
      setSynchronizingBoards((current) => ({ ...current, [id]: false }));
    }
  };
  const annotateBoard = async (id: string, annotation: { kind: "Arrow" | "Square"; fromSquare: string; toSquare?: string; color: string; expectedRevision: number }) => {
    const result = (await apiClient.post<ClassroomBoardAnnotations>("/teaching/sessions/" + id + "/board/annotations", annotation)).data;
    setBoardAnnotations((current) => ({ ...current, [id]: result })); return result;
  };
  const clearBoardAnnotations = async (id: string, expectedRevision: number) => {
    const result = (await apiClient.delete<ClassroomBoardAnnotations>("/teaching/sessions/" + id + "/board/annotations?expectedRevision=" + expectedRevision)).data;
    setBoardAnnotations((current) => ({ ...current, [id]: result })); return result;
  };
  const deleteBoardAnnotation = async (id: string, annotationId: string, expectedRevision: number) => {
    const result = (await apiClient.delete<ClassroomBoardAnnotations>("/teaching/sessions/" + id + "/board/annotations/" + annotationId + "?expectedRevision=" + expectedRevision)).data;
    setBoardAnnotations((current) => ({ ...current, [id]: result })); return result;
  };
  const moveBoard = async (
    id: string,
    from: string,
    to: string,
    promotion: string | undefined,
    revision: number,
  ) => {
    const board = (
      await apiClient.post<Board>("/teaching/sessions/" + id + "/board/moves", {
        from,
        to,
        promotion,
        expectedRevision: revision,
      })
    ).data;
    setBoards((current) => ({ ...current, [id]: board }));
    return board;
  };
  const assignBoardController = async (sessionId: string, role: "white" | "black" | "trainer", studentUserId?: string) => {
    const current = boards[sessionId];
    if (!current) return;
    try {
      const board = (await apiClient.put<Board>(`/teaching/sessions/${sessionId}/board/controllers`, { role, studentUserId, expectedRevision: current.revision })).data;
      setBoards((value) => ({ ...value, [sessionId]: board }));
      const bothTeacher = board.whiteControllerUserId === board.teacherUserId && board.blackControllerUserId === board.teacherUserId;
      feedback.success("Control del tablero actualizado", bothTeacher ? "El docente controla blancas y negras." : `${board.whiteControllerName ?? "Docente"} controla blancas y ${board.blackControllerName ?? "Docente"} controla negras.`);
    } catch {
      feedback.error("No se pudo asignar el tablero", "El alumno debe estar presente y la sesión debe continuar abierta.");
    }
  };
  const loadBoardFen = async (id: string, fen: string, revision: number) => {
    const board = (await apiClient.put<Board>("/teaching/sessions/" + id + "/board/fen", { fen, expectedRevision: revision })).data;
    setBoards((current) => ({ ...current, [id]: board }));
    return board;
  };
  const loadBoardPgn = async (id: string, pgn: string, revision: number, selectedPath?: string) => {
    const board = (await apiClient.put<Board>("/teaching/sessions/" + id + "/board/pgn", { pgn, expectedRevision: revision, selectedPath })).data;
    setBoards((current) => ({ ...current, [id]: board }));
    return board;
  };
  const selectBoardPgnNode = async (id: string, nodePath: string, revision: number) => {
    const board = (await apiClient.put<Board>("/teaching/sessions/" + id + "/board/pgn/selection", { nodePath, expectedRevision: revision })).data;
    setBoards((current) => ({ ...current, [id]: board }));
    return board;
  };
  const loadAttendance = async (id: string) => {
    try {
      const [roster, attendance] = await Promise.all([
        apiClient.get<Student[]>("/teaching/sessions/" + id + "/students"),
        apiClient.get<Attendance[]>("/teaching/sessions/" + id + "/attendance"),
      ]);
      setStudents((current) => ({ ...current, [id]: roster.data }));
      setAttendances((current) => ({ ...current, [id]: attendance.data }));
    } catch {
      feedback.error(
        "No se pudo cargar la asistencia",
        "Verifica tu asignación docente.",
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
          "/teaching/sessions/" + session.id + "/messages",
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
        "El aula debe estar abierta para enviar mensajes.",
      );
    } finally {
      messageSends.current.delete(session.id);
      setSendingMessageSessions((current) => ({ ...current, [session.id]: false }));
    }
  };
  const loadAssignments = async (id: string) => {
    try {
      const listed = await apiClient.get<Assignment[]>(
        "/teaching/sessions/" + id + "/assignments",
      );
      setAssignments((current) => ({ ...current, [id]: listed.data }));
      setForms((current) =>
        current[id]
          ? current
          : {
              ...current,
              [id]: {
                source: "preloaded",
                puzzleId: "",
                pgnText: "",
                pgnFileName: "",
                durationMinutes: "3",
                maximumAttempts: "1",
                correctScore: "100",
                incorrectScore: "0",
                instructions: "",
                rubricCriteria: [],
              },
            },
      );
    } catch {
      feedback.error(
        "No se pudieron cargar los ejercicios",
        "Verifica tu asignación docente.",
      );
    }
  };
  const puzzleSelectionStorageKey = (id: string) => `classroom_preloaded_selection_v1:${id}:${userId ?? "teacher"}`;
  const loadPuzzleTopics = async (id: string, difficulty: string) => (
    await apiClient.get<PuzzleTopic[]>(`/teaching/sessions/${id}/available-puzzle-topics?difficulty=${encodeURIComponent(difficulty)}`)
  ).data;
  const loadPuzzlesForTopic = async (id: string, difficulty: string, topicId: string) => (
    await apiClient.get<Puzzle[]>(`/teaching/sessions/${id}/available-puzzles?difficulty=${encodeURIComponent(difficulty)}&topicId=${encodeURIComponent(topicId)}`)
  ).data;
  const openPuzzleSearch = async (id: string) => {
    let remembered: { difficulty?: string; topicId?: string; exerciseId?: string } | null = null;
    try { remembered = JSON.parse(localStorage.getItem(puzzleSelectionStorageKey(id)) ?? "null"); } catch { remembered = null; }
    const difficulty = remembered?.difficulty ?? "";
    setPuzzleSearches((current) => ({ ...current, [id]: { open: true, difficulty, topicId: "", exerciseId: "", topics: [], exercises: [], loading: !!difficulty } }));
    if (!difficulty) return;
    try {
      const topics = await loadPuzzleTopics(id, difficulty);
      const topicId = topics.some((topic) => topic.id === remembered?.topicId) ? remembered!.topicId! : "";
      const exercises = topicId ? await loadPuzzlesForTopic(id, difficulty, topicId) : [];
      const exerciseId = exercises.some((exercise) => exercise.id === remembered?.exerciseId) ? remembered!.exerciseId! : "";
      setPuzzleSearches((current) => ({ ...current, [id]: { open: true, difficulty, topicId, exerciseId, topics, exercises, loading: false } }));
    } catch {
      setPuzzleSearches((current) => ({ ...current, [id]: { ...(current[id] ?? { open: true, difficulty, topicId: "", exerciseId: "", topics: [], exercises: [] }), loading: false } }));
      feedback.error("Ejercicios", "No se pudieron cargar los temas");
    }
  };
  const changePuzzleDifficulty = async (id: string, difficulty: string) => {
    setPuzzleSearches((current) => ({ ...current, [id]: { open: true, difficulty, topicId: "", exerciseId: "", topics: [], exercises: [], loading: !!difficulty } }));
    if (!difficulty) return;
    try {
      const topics = await loadPuzzleTopics(id, difficulty);
      setPuzzleSearches((current) => current[id]?.difficulty === difficulty
        ? ({ ...current, [id]: { ...current[id], topics, loading: false } })
        : current);
    } catch {
      setPuzzleSearches((current) => ({ ...current, [id]: { ...current[id], loading: false } }));
      feedback.error("Ejercicios", "No se pudieron cargar los temas");
    }
  };
  const changePuzzleTopic = async (id: string, topicId: string) => {
    const search = puzzleSearches[id];
    if (!search) return;
    setPuzzleSearches((current) => ({ ...current, [id]: { ...search, topicId, exerciseId: "", exercises: [], loading: !!topicId } }));
    if (!topicId) return;
    try {
      const exercises = await loadPuzzlesForTopic(id, search.difficulty, topicId);
      setPuzzleSearches((current) => current[id]?.difficulty === search.difficulty && current[id]?.topicId === topicId
        ? ({ ...current, [id]: { ...current[id], exercises, loading: false } })
        : current);
    } catch {
      setPuzzleSearches((current) => ({ ...current, [id]: { ...current[id], loading: false } }));
      feedback.error("Ejercicios", "No se pudieron cargar los ejercicios");
    }
  };
  const acceptPuzzleSelection = (id: string) => {
    const search = puzzleSearches[id];
    if (!search?.difficulty) { feedback.info("Ejercicios", "Debe seleccionar una dificultad"); return; }
    if (!search.topicId) { feedback.info("Ejercicios", "Debe seleccionar un tema"); return; }
    if (!search.exerciseId) { feedback.info("Ejercicios", "Debe seleccionar un ejercicio"); return; }
    setForms((current) => ({ ...current, [id]: { ...current[id], puzzleId: search.exerciseId } }));
    try { localStorage.setItem(puzzleSelectionStorageKey(id), JSON.stringify({ difficulty: search.difficulty, topicId: search.topicId, exerciseId: search.exerciseId })); } catch { /* localStorage can be unavailable without blocking the assignment */ }
    setPuzzleSearches((current) => ({ ...current, [id]: { ...search, open: false } }));
  };
  const startExerciseRecording = (id: string) => {
    const board = boards[id];
    if (!board || exerciseRecordingsRef.current[id]?.active) return;
    const fields = board.fen.split(" ");
    fields[1] = (exerciseRecordingTurns[id] ?? "white") === "white" ? "w" : "b";
    const startBoard = { ...board, fen: fields.join(" ") };
    const recording: ExerciseRecording = { active: true, startBoard, currentFen: startBoard.fen, moves: [], pgn: "" };
    exerciseRecordingsRef.current[id] = recording;
    setExerciseRecordings((current) => ({ ...current, [id]: recording }));
    void classroomConnection.current?.invoke<ClassroomBoardPresentationState>("SetClassroomBoardPresentation", id, startBoard.fen, startBoard.pgn ?? null, startBoard.revision, null, null)
      .catch(() => feedback.error("No se pudo compartir el tablero", "La grabación inició localmente, pero los alumnos no pueden verla en tiempo real."));
    feedback.success("Grabación", "Iniciar");
  };
  const recordExerciseMove = async (id: string, from: string, to: string, promotion: string | undefined) => {
    const recording = exerciseRecordingsRef.current[id];
    if (!recording?.active) throw new Error("No hay una grabación iniciada.");
    const coordinate = `${from}${to}${promotion ?? ""}`.toLowerCase();
    const position = recordedExercisePosition(recording.startBoard.fen, [...recording.moves, coordinate]);
    const next: ExerciseRecording = { ...recording, currentFen: position.fen, moves: [...recording.moves, coordinate], pgn: position.pgn };
    exerciseRecordingsRef.current[id] = next;
    setExerciseRecordings((current) => ({ ...current, [id]: next }));
    const localBoard: Board = { ...recording.startBoard, fen: position.fen, pgn: position.pgn, revision: recording.startBoard.revision + next.moves.length, lastMoveFrom: from, lastMoveTo: to };
    setBoards((current) => ({ ...current, [id]: localBoard }));
    const presentation = await classroomConnection.current?.invoke<ClassroomBoardPresentationState>("SetClassroomBoardPresentation", id, localBoard.fen, localBoard.pgn ?? null, localBoard.revision, from, to);
    if (!presentation) throw new Error("No se pudo compartir el tablero con los alumnos.");
    return localBoard;
  };
  const stopExerciseRecording = (id: string) => {
    const recording = exerciseRecordingsRef.current[id];
    if (!recording?.active) { feedback.info("Grabación", "No hay una grabación iniciada"); return; }
    const stopped = { ...recording, active: false };
    exerciseRecordingsRef.current[id] = stopped;
    setExerciseRecordings((current) => ({ ...current, [id]: stopped }));
    setBoards((current) => ({ ...current, [id]: recording.startBoard }));
    void classroomConnection.current?.invoke<ClassroomBoardPresentationState>("ClearClassroomBoardPresentation", id)
      .catch(() => feedback.error("No se pudo restaurar el tablero", "Actualiza el aula para recuperar el tablero autoritativo."));
    if (!recording.moves.length || !recording.pgn) { feedback.info("Ejercicios", "No hay PGN válido para descargar"); return; }
    setLastExerciseRecordings((current) => ({ ...current, [id]: recording.pgn }));
    setForms((current) => ({ ...current, [id]: { ...current[id], source: "last" } }));
    const blobUrl = URL.createObjectURL(new Blob([recording.pgn], { type: "text/plain;charset=utf-8" }));
    const link = document.createElement("a");
    link.href = blobUrl;
    link.download = `ejercicio_classroom_${new Date().toISOString().replace(/[-:T]/g, "").slice(0, 15)}.txt`;
    link.click();
    window.setTimeout(() => URL.revokeObjectURL(blobUrl), 0);
    feedback.success("Ejercicios", "Detener");
  };
  const loadExercisePgnFile = async (id: string, file?: File) => {
    if (!file) return;
    if (!/\.(pgn|txt)$/i.test(file.name)) { feedback.info("Ejercicios", "Debe seleccionar un archivo PGN"); return; }
    try {
      const pgnText = await file.text();
      if (!/\d+\.(?:\.\.)?\s+\S+/.test(pgnText)) { feedback.info("Ejercicios", "El archivo seleccionado no contiene un PGN válido"); return; }
      setForms((current) => ({ ...current, [id]: { ...current[id], source: "file", pgnText, pgnFileName: file.name } }));
    } catch { feedback.error("Ejercicios", "No se pudo leer el archivo PGN"); }
  };
  useEffect(() => {
    if (!classroomOnly || !sessionId) return;
    const activeSession = sessions.find((session) => session.id === sessionId && session.status === "Open");
    if (!activeSession) return;

    void Promise.all([
      recoverClassroomMessages([activeSession.id]),
      recoverClassroomBoards([activeSession.id]),
      recoverClassroomAnnotations([activeSession.id]),
      loadAttendance(activeSession.id),
      loadAssignments(activeSession.id),
      loadCourseContent(activeSession.id),
    ]).catch(() => undefined);
  }, [classroomOnly, sessionId, sessions]);
  const createAssignment = async (event: FormEvent, id: string) => {
    event.preventDefault();
    const form = forms[id];
    if (!form) return;
    const pgn = form.source === "last" ? lastExerciseRecordings[id] : form.pgnText;
    if (form.source === "preloaded" && !form.puzzleId) { feedback.info("Ejercicios", "Debe seleccionar un ejercicio precargado"); return; }
    if (form.source === "last" && !pgn) { feedback.info("Ejercicios", "No se ha realizado ninguna grabación"); return; }
    if (form.source === "file" && !pgn) { feedback.info("Ejercicios", "Debe seleccionar un archivo PGN"); return; }
    try {
      const shared = {
        dueAtUtc: null,
        durationMinutes: Number(form.durationMinutes),
        maximumAttempts: Number(form.maximumAttempts),
        correctScore: Number(form.correctScore),
        incorrectScore: Number(form.incorrectScore),
        instructions: form.instructions || null,
        rubricCriteria: form.rubricCriteria.map((criterion) => ({
          name: criterion.name,
          description: criterion.description || null,
          maximumScore: Number(criterion.maximumScore),
        })),
      };
      if (form.source === "preloaded") await apiClient.post("/teaching/sessions/" + id + "/assignments", { ...shared, puzzleId: form.puzzleId });
      else await apiClient.post("/teaching/sessions/" + id + "/assignments/pgn", { ...shared, source: form.source, pgn, fileName: form.pgnFileName || null });
      await loadAssignments(id);
      setForms((current) => ({
        ...current,
        [id]: {
          source: "preloaded",
          puzzleId: "",
          pgnText: "",
          pgnFileName: "",
          durationMinutes: "3",
          maximumAttempts: "1",
          correctScore: "100",
          incorrectScore: "0",
          instructions: "",
          rubricCriteria: [],
        },
      }));
      feedback.success(
        "Ejercicio asignado",
        "La tarea quedó asociada a esta sesión.",
      );
    } catch {
      feedback.error(
        "No se pudo asignar el ejercicio",
        "Verifica los puntajes, el ejercicio y el estado de la sesión.",
      );
    }
  };
  const loadAttempts = async (sessionId: string, assignmentId: string) => {
    try {
      const [rows, summary] = await Promise.all([
        apiClient.get<Attempt[]>(
          "/teaching/sessions/" +
            sessionId +
            "/assignments/" +
            assignmentId +
            "/attempts",
        ),
        apiClient.get<AssignmentGradeSummary>(`/teaching/sessions/${sessionId}/assignments/${assignmentId}/grade-summary`),
      ]);
      setAttempts((current) => ({ ...current, [assignmentId]: rows.data }));
      setGradeSummaries((current) => ({ ...current, [assignmentId]: summary.data }));
      setFeedbackDrafts((current) => ({
        ...current,
        ...Object.fromEntries(rows.data.map((row) => [row.id, row.teacherFeedback])),
      }));
      setRubricScoreDrafts((current) => ({
        ...current,
        ...Object.fromEntries(
          rows.data.map((row) => [
            row.id,
            Object.fromEntries(
              (row.rubricScores ?? []).map((score) => [
                score.criterionId,
                { score: String(score.score), feedback: score.feedback },
              ]),
            ),
          ]),
        ),
      }));
    } catch {
      feedback.error(
        "No se pudieron cargar los resultados",
        "El ejercicio debe pertenecer a tu sesión.",
      );
    }
  };
  const publishExerciseResults = async (classroomSessionId: string) => {
    try {
      const response = await apiClient.post<ClassroomExerciseResults>(`/teaching/sessions/${classroomSessionId}/exercise-results/publish`);
      setPublishedResults(response.data);
      feedback.success("Resultados publicados", "Los alumnos recibieron la clasificación de ejercicios.");
    } catch {
      feedback.error("No se pudieron publicar los resultados", "Aún no se asignan ejercicios o ya no tienes acceso a esta aula.");
    }
  };
  const saveFeedback = async (
    sessionId: string,
    assignmentId: string,
    attemptId: string,
  ) => {
    try {
      const row = (
        await apiClient.put<Attempt>(
          "/teaching/sessions/" +
            sessionId +
            "/assignments/" +
            assignmentId +
            "/attempts/" +
            attemptId +
            "/feedback",
          {
            feedback: feedbackDrafts[attemptId] ?? "",
            rubricScores:
              (attempts[assignmentId] ?? [])
                .find((item) => item.id === attemptId)
                ?.rubricScores?.map((score) => ({
                  criterionId: score.criterionId,
                  score: Number(
                    rubricScoreDrafts[attemptId]?.[score.criterionId]?.score ??
                      score.score,
                  ),
                  feedback:
                    rubricScoreDrafts[attemptId]?.[score.criterionId]
                      ?.feedback ?? score.feedback,
                })) ?? null,
          },
        )
      ).data;
      setAttempts((current) => ({
        ...current,
        [assignmentId]: (current[assignmentId] ?? []).map((item) =>
          item.id === attemptId ? row : item,
        ),
      }));
      feedback.success(
        "Comentario guardado",
        "La retroalimentación quedó registrada para este intento.",
      );
    } catch {
      feedback.error(
        "No se pudo guardar el comentario",
        "Verifica que el intento pertenezca a tu sesión.",
      );
    }
  };

  if (loading) return <main className="teacher-page"><section className="teacher-state" role="status">Cargando tus aulas asignadas…</section></main>;
  if (loadFailure) return <main className="teacher-page"><section className="teacher-state" role="status"><h1>{classroomOnly && loadFailure === "denied" ? "Acceso al aula no disponible" : classroomOnly ? "No se pudo validar el acceso al aula" : "No se pudieron cargar tus aulas"}</h1><p>{loadFailure === "denied" ? "Tu cuenta ya no tiene acceso docente a esta aula." : "Verifica tu conexión e inténtalo nuevamente."}</p>{loadFailure === "unavailable" && <button type="button" className="button button-green" onClick={() => void load().catch(() => undefined)}>Reintentar</button>}{classroomOnly && <Link className="button button-ghost" to={classroomReturnTo}>Volver</Link>}</section></main>;
  return (
    <div className={`workspace-page teacher-page${classroomOnly ? " teacher-classroom-page" : ""}`}>
      <div className={`page-container${classroomOnly ? " teacher-classroom-container" : ""}`}>
        {!classroomOnly && <div className="workspace-heading">
          <span className="eyebrow">Docencia</span>
          <h1>Mis aulas asignadas</h1>
          <p>Opera exclusivamente las sesiones de las ofertas donde eres docente.</p>
          <small>Horario mostrado en {timeZone}.</small>
        </div>}
        <div className="catalog-list teacher-session-list">
          {classroomOnly && visibleSessions.length === 0 && <section className="teacher-state" role="status"><h2>No se encontró esta aula</h2><p>La sesión no existe o ya no está asignada a tu cuenta docente.</p></section>}
          {visibleSessions.map((session) => {
            const roster = students[session.id];
            const present = attendances[session.id] ?? [];
            const tasks = assignments[session.id];
            const form = forms[session.id];
            const puzzleSearch = puzzleSearches[session.id];
            const selectedPuzzle = puzzleSearch?.exercises.find((exercise) => exercise.id === form?.puzzleId);
            return (
              <article className={`teacher-session-card${classroomOnly ? ` teacher-classroom-shell${classroomMenuPanels[session.id] === true ? " is-menu-open" : ""}${classroomLiveBars[session.id] === true ? " is-live-open" : ""}` : ""}`} key={session.id}>
                {starCelebrations[session.id] && <div key={starCelebrations[session.id].grantedAtUtc} className="classroom-star-celebration" role="status">
                  <FontAwesomeIcon icon={faStar} />
                  <span>Estrella para {(students[session.id] ?? []).find((student) => student.studentUserId === starCelebrations[session.id].studentUserId)?.studentName ?? "el alumno"}</span>
                </div>}
                <div className="teacher-classroom-course-header">
                {classroomOnly && <>
                  <Link className="teacher-classroom-back" to={classroomReturnTo} title="Volver" aria-label="Volver"><FontAwesomeIcon className="teacher-classroom-back-icon" aria-hidden="true" icon={faArrowLeft} /><span>Volver</span></Link>
                  <button className="teacher-classroom-responsive-toggle" type="button" aria-label="Mostrar u ocultar contenido del curso" aria-controls={`teacher-classroom-sidebar-${session.id}`} aria-expanded={classroomMenuPanels[session.id] === true} onClick={() => { const nextOpen = classroomMenuPanels[session.id] !== true; setClassroomMenuPanels((current) => ({ ...current, [session.id]: nextOpen })); if (nextOpen) setClassroomLiveBars((current) => ({ ...current, [session.id]: false })); }}><FontAwesomeIcon aria-hidden="true" icon={faBars} /></button>
                  <button className="teacher-classroom-responsive-toggle" type="button" aria-label="Mostrar u ocultar panel en vivo" aria-controls={`teacher-classroom-live-${session.id}`} aria-expanded={classroomLiveBars[session.id] === true} onClick={() => { const nextOpen = classroomLiveBars[session.id] !== true; setClassroomLiveBars((current) => ({ ...current, [session.id]: nextOpen })); if (nextOpen) setClassroomMenuPanels((current) => ({ ...current, [session.id]: false })); }}><FontAwesomeIcon aria-hidden="true" icon={faComments} /></button>
                </>}
                <header><b>{session.status.toUpperCase()}</b><span>{formatClassroomDateTime(session.startsAtUtc, timeZone)}</span></header>
                <span className="teacher-classroom-course-label">Curso:</span>
                <strong className="teacher-session-title">{session.courseName}</strong>
                <small>{session.academyName} · {session.offeringName}</small>
                <small>{formatClassroomDateTime(session.startsAtUtc, timeZone)} — {formatClassroomDateTime(session.endsAtUtc, timeZone)}</small>
                {session.status === "Closed" && <p className="status-copy" role="status">Esta sesión ya finalizó. Conservas el contexto del aula para consultar su información.</p>}
                {session.status === "Cancelled" && <p className="status-copy" role="status">Esta sesión fue cancelada y ya no admite interacción.</p>}
                {sessionStartReminder(session.startsAtUtc) && (
                  <small className="status-copy">{sessionStartReminder(session.startsAtUtc)}</small>
                )}
                </div>
                <div className={`catalog-actions${classroomOnly ? " teacher-classroom-toolbar" : ""}`} aria-label={classroomOnly ? "Herramientas del aula docente" : undefined}>
                  {!classroomOnly && <Link className="button button-ghost button-small" to={classroomPathWithReturn(`/docente/aula/${session.id}`, "/docente")} target="_blank" rel="noopener noreferrer">Entrar al aula</Link>}
                  {classroomOnly && <div className="teacher-classroom-tool-tabs" role="tablist" aria-label="Grupos de herramientas">
                    {([
                      ["session", "Sesión"],
                      ["presentation", "Presentación"],
                      ["board", "Tablero"],
                      ["exercise", "Ejercicio"],
                      ["edit", "Editar"],
                    ] as const)
                      .filter(([tab]) => session.status === "Open" || tab !== "presentation")
                      .map(([tab, label]) => <button key={tab} className={`teacher-classroom-tool-tab${(classroomToolTabs[session.id] ?? "session") === tab ? " is-active" : ""}`} type="button" role="tab" aria-selected={(classroomToolTabs[session.id] ?? "session") === tab} onClick={() => setClassroomToolTabs((current) => ({ ...current, [session.id]: tab }))}>{label}</button>)}
                  </div>}
                  <div className={`teacher-classroom-tool-group${!classroomOnly || (classroomToolTabs[session.id] ?? "session") === "session" ? " is-active" : ""}`} role={classroomOnly ? "tabpanel" : undefined}>
                  {(!classroomOnly || session.status !== "Open") && session.status !== "Cancelled" && <button
                    className="button button-green button-small teacher-classroom-tool-button"
                    type="button"
                    aria-label="Iniciar sesión"
                    disabled={changingSessionId !== null}
                    title={session.status === "Closed" ? "Iniciar una nueva clase y conservar esta sesión en el historial" : "Iniciar la clase ahora"}
                    onClick={() => void change(session, "open")}
                  >
                    {classroomOnly && <FontAwesomeIcon aria-hidden="true" icon={faPlay} />}
                    <span>{changingSessionId === session.id ? "Iniciando…" : classroomOnly ? "Iniciar" : "Iniciar sesión"}</span>
                  </button>}
                  {(!classroomOnly || session.status === "Open") && <button
                    className="button button-ghost button-small teacher-classroom-tool-button"
                    type="button"
                    aria-label="Finalizar sesión"
                    disabled={session.status !== "Open" || changingSessionId !== null}
                    title={session.status === "Open" ? "Finalizar la sesión abierta" : "No hay una sesión abierta para finalizar"}
                    onClick={() => void change(session, "close")}
                  >
                    {classroomOnly && <FontAwesomeIcon aria-hidden="true" icon={faStop} />}
                    <span>{classroomOnly ? "Finalizar" : "Finalizar sesión"}</span>
                  </button>}
                  {classroomOnly && session.status === "Open" && <button className="button button-small button-ghost teacher-classroom-tool-button" type="button" title="Consultar asistentes de la sesión" onClick={() => { setClassroomLivePanels((current) => ({ ...current, [session.id]: "attendance" })); setClassroomLiveBars((current) => ({ ...current, [session.id]: true })); setClassroomMenuPanels((current) => ({ ...current, [session.id]: false })); void loadAttendance(session.id); }}><FontAwesomeIcon aria-hidden="true" icon={faUsers} /><span>Asistentes</span></button>}
                  {classroomOnly && <button className="button button-small button-ghost teacher-classroom-tool-button" type="button" title="Recargar el estado del aula" onClick={() => void load()}><FontAwesomeIcon aria-hidden="true" icon={faArrowsRotate} /><span>Refrescar</span></button>}
                  {classroomOnly && session.status === "Open" && <span className={`teacher-classroom-recording-state is-${classroomRecordingStates[session.id]?.status ?? "idle"}`} aria-live="polite">
                    <span aria-hidden="true" />
                    {classroomRecordingStates[session.id]?.status === "preparing" && "Solicitando captura…"}
                    {classroomRecordingStates[session.id]?.status === "recording" && `Grabando pantalla${classroomRecordingStates[session.id]?.microphoneAudio ? " y micrófono" : ""}`}
                    {classroomRecordingStates[session.id]?.status === "pending" && "Grabación pendiente de reanudar"}
                    {(classroomRecordingStates[session.id]?.status ?? "idle") === "idle" && "Clase abierta sin captura"}
                  </span>}
                  </div>
                  <div className={`teacher-classroom-tool-group${classroomOnly && classroomToolTabs[session.id] === "presentation" ? " is-active" : ""}`} role={classroomOnly ? "tabpanel" : undefined}>
                  {classroomOnly && session.status === "Open" && !session.transmissionActive && <button className="button button-small button-ghost teacher-classroom-tool-button" type="button" disabled={changingSessionId !== null} title="Abrir los controles de presentación" onClick={() => setActiveMeetingSessionId(session.id)}><FontAwesomeIcon aria-hidden="true" icon={faTowerBroadcast} /><span>Transmitir</span></button>}
                  {classroomOnly && session.status === "Open" && <button className="button button-small button-ghost teacher-classroom-tool-button" type="button" aria-pressed={meetingMicrophones[session.id] === true} title={meetingMicrophones[session.id] === true ? "Desactivar micrófono docente" : "Activar micrófono docente"} onClick={() => toggleTeacherMicrophone(session.id)}><FontAwesomeIcon aria-hidden="true" icon={meetingMicrophones[session.id] === true ? faMicrophone : faMicrophoneSlash} /><span>{meetingMicrophones[session.id] === true ? "Silenciar" : "Micrófono"}</span></button>}
                  {classroomOnly && session.status === "Open" && session.transmissionActive && <>
                    <button className="button button-small button-gold teacher-classroom-tool-button" type="button" disabled={changingSessionId !== null} title="Detener la transmisión activa" onClick={() => void changeTransmission(session, false)}><FontAwesomeIcon aria-hidden="true" icon={faStop} /><span>Detener</span></button>
                    <button className="button button-small button-ghost teacher-classroom-tool-button" type="button" disabled title="La cámara se controla dentro de Jitsi"><FontAwesomeIcon aria-hidden="true" icon={faVideo} /><span>Cámara</span></button>
                    <button className="button button-small button-ghost teacher-classroom-tool-button" type="button" disabled title="La pantalla se controla dentro de Jitsi"><FontAwesomeIcon aria-hidden="true" icon={faDesktop} /><span>Pantalla</span></button>
                    <button className="button button-small button-ghost teacher-classroom-tool-button" type="button" title="Expandir o contraer la presentación" onClick={() => void setVideoPresentation(session.id, videoExpandedSessions[session.id] !== true)}><FontAwesomeIcon aria-hidden="true" icon={faExpand} /><span>Expandido</span></button>
                  </>}
                  </div>
                  <div className={`teacher-classroom-tool-group${classroomOnly && classroomToolTabs[session.id] === "board" ? " is-active" : ""}`} role={classroomOnly ? "tabpanel" : undefined}>
                  {classroomOnly && <>
                    <button className="button button-small button-ghost teacher-classroom-tool-button" type="button" title="Pantalla completa" onClick={() => void runBoardToolbarCommand(session.id, "fullScreen")}><FontAwesomeIcon aria-hidden="true" icon={faExpand} /><span>Pant. Completa</span></button>
                    <button className="button button-small button-ghost teacher-classroom-tool-button" type="button" title="Girar tablero" onClick={() => void runBoardToolbarCommand(session.id, "rotate")}><FontAwesomeIcon aria-hidden="true" icon={faRotate} /><span>Girar</span></button>
                    <button className="button button-small button-ghost teacher-classroom-tool-button" type="button" disabled={session.status === "Closed" || session.status === "Cancelled"} title="Cargar PGN" onClick={() => void runBoardToolbarCommand(session.id, "loadPgn")}><FontAwesomeIcon aria-hidden="true" icon={faFileImport} /><span>Cargar PGN</span></button>
                    <button className="button button-small button-ghost teacher-classroom-tool-button" type="button" disabled={session.status === "Closed" || session.status === "Cancelled"} title="Cargar FEN" onClick={() => void runBoardToolbarCommand(session.id, "loadFen")}><FontAwesomeIcon aria-hidden="true" icon={faTableCells} /><span>FEN</span></button>
                    <button className="button button-small button-ghost teacher-classroom-tool-button" type="button" disabled={session.status === "Closed" || session.status === "Cancelled"} title="Activar o desactivar análisis" onClick={() => void runBoardToolbarCommand(session.id, "analysis")}><FontAwesomeIcon aria-hidden="true" icon={faChartLine} /><span>Análisis</span></button>
                    {session.status === "Open" && <button className="button button-small button-ghost teacher-classroom-tool-button" type="button" disabled={synchronizingBoards[session.id] === true} title="Sincronizar tablero con los alumnos" onClick={() => void synchronizeClassroomBoard(session.id)}><FontAwesomeIcon aria-hidden="true" icon={faArrowsRotate} /><span>Sincronizar</span></button>}
                  </>}
                  </div>
                  <div className={`teacher-classroom-tool-group${classroomOnly && classroomToolTabs[session.id] === "exercise" ? " is-active" : ""}`} role={classroomOnly ? "tabpanel" : undefined}>
                  {classroomOnly && <>
                    <label className="teacher-classroom-turn-selector"><FontAwesomeIcon aria-hidden="true" icon={faShuffle} /><span>Turno</span><select aria-label="Turno inicial de la grabación" disabled={exerciseRecordings[session.id]?.active === true} value={exerciseRecordingTurns[session.id] ?? "white"} onChange={(event) => setExerciseRecordingTurns((current) => ({ ...current, [session.id]: event.target.value as "white" | "black" }))}><option value="white">Blancas</option><option value="black">Negras</option></select></label>
                    <button className="button button-small button-ghost teacher-classroom-tool-button" type="button" disabled={session.status === "Closed" || session.status === "Cancelled" || exerciseRecordings[session.id]?.active === true} title="Iniciar grabación de ejercicio" onClick={() => { setClassroomPanels((current) => ({ ...current, [session.id]: "board" })); startExerciseRecording(session.id); }}><FontAwesomeIcon aria-hidden="true" icon={faPlay} /><span>Iniciar</span></button>
                    <button className="button button-small button-ghost teacher-classroom-tool-button" type="button" disabled={exerciseRecordings[session.id]?.active !== true} title="Detener grabación de ejercicio" onClick={() => stopExerciseRecording(session.id)}><FontAwesomeIcon aria-hidden="true" icon={faStop} /><span>Detener</span></button>
                    <button className="button button-small button-ghost teacher-classroom-tool-button" type="button" disabled={session.status !== "Open" || !lastExerciseRecordings[session.id]} title="Asignar la grabación a los alumnos" onClick={() => { setClassroomPanels((current) => ({ ...current, [session.id]: "exercises" })); void loadAssignments(session.id); }}><FontAwesomeIcon aria-hidden="true" icon={faListCheck} /><span>Asignar</span></button>
                    {session.status === "Open" && <button className="button button-small button-ghost teacher-classroom-tool-button" type="button" disabled={!assignments[session.id]?.length} title="Publicar resultados de ejercicios" onClick={() => void publishExerciseResults(session.id)}><FontAwesomeIcon aria-hidden="true" icon={faShareNodes} /><span>Publicar</span></button>}
                  </>}
                  </div>
                  <div className={`teacher-classroom-tool-group${classroomOnly && classroomToolTabs[session.id] === "edit" ? " is-active" : ""}`} role={classroomOnly ? "tabpanel" : undefined}>
                  {classroomOnly && (!boardEditingSessions[session.id] ? <button className="button button-small button-ghost teacher-classroom-tool-button" type="button" disabled={session.status === "Closed" || session.status === "Cancelled"} title="Iniciar edición de posición" onClick={() => void runBoardToolbarCommand(session.id, "startEdit")}><FontAwesomeIcon aria-hidden="true" icon={faPen} /><span>Iniciar</span></button> : <>
                    <button className="button button-small button-ghost teacher-classroom-tool-button" type="button" title="Alternar borrador" onClick={() => void runBoardToolbarCommand(session.id, "eraser")}><FontAwesomeIcon aria-hidden="true" icon={faEraser} /><span>Borrador</span></button>
                    <button className="button button-small button-ghost teacher-classroom-tool-button" type="button" title="Limpiar tablero" onClick={() => void runBoardToolbarCommand(session.id, "clear")}><FontAwesomeIcon aria-hidden="true" icon={faTrash} /><span>Limpiar</span></button>
                    <button className="button button-small button-ghost teacher-classroom-tool-button" type="button" title="Reiniciar posición" onClick={() => void runBoardToolbarCommand(session.id, "restore")}><FontAwesomeIcon aria-hidden="true" icon={faRotateLeft} /><span>Reiniciar</span></button>
                    <button className="button button-small button-ghost teacher-classroom-tool-button" type="button" title="Configurar posición" onClick={() => void runBoardToolbarCommand(session.id, "configure")}><FontAwesomeIcon aria-hidden="true" icon={faGear} /><span>Configurar</span></button>
                    <button className="button button-small button-ghost teacher-classroom-tool-button" type="button" title="Finalizar edición" onClick={() => void runBoardToolbarCommand(session.id, "finishEdit")}><FontAwesomeIcon aria-hidden="true" icon={faCheck} /><span>Finalizar</span></button>
                  </>)}
                  </div>
                </div>
                <div id={classroomOnly ? `teacher-classroom-sidebar-${session.id}` : undefined} className={classroomOnly ? "teacher-classroom-sidebar" : "teacher-classroom-flow"}>
                {courseContents[session.id] && <section className="record-detail teacher-course-content">
                  <header className="teacher-content-heading"><div><h3>Preparar contenido del aula</h3><p>Agrega o edita módulos, categorías, actividades y hojas sin salir de esta sesión.</p></div>{!classroomOnly && <button aria-label="Nuevo módulo" className="button button-green button-small" type="button" onClick={() => beginContentDraft(session.id, "module", undefined, undefined)}>Nuevo módulo</button>}</header>
                  {contentDraft?.sessionId === session.id && createPortal(<div className="teacher-content-editor-backdrop" role="presentation" onMouseDown={event => { if (event.target === event.currentTarget) { setContentDraft(null); setSheetOptionDraft(null); } }}><form aria-labelledby="teacher-content-editor-title" aria-modal="true" className="teacher-content-editor" role="dialog" onSubmit={saveContentDraft}>
                    <header className="teacher-content-editor-heading"><div><FontAwesomeIcon aria-hidden="true" icon={faCube} /><span><b>{contentDraft.kind === "module" ? "Sesión" : contentDraft.kind === "category" ? "Categoría" : contentDraft.kind === "activity" ? "Actividad" : "Hoja"}</b><small>Información</small></span></div><button aria-label="Cerrar editor" type="button" onClick={() => { setContentDraft(null); setSheetOptionDraft(null); }}>×</button></header>
                    <div className="teacher-content-editor-body"><h4 id="teacher-content-editor-title">{contentDraft.id ? "Editar" : "Crear"} {contentDraft.kind === "module" ? "módulo" : contentDraft.kind === "category" ? "categoría" : contentDraft.kind === "activity" ? "actividad" : "hoja"}</h4>
                    {contentDraft.kind === "category" && <label>Módulo<input value={contentDraft.parentName} readOnly /></label>}
                    {contentDraft.kind === "activity" && <label>Categoría<input value={contentDraft.parentName} readOnly /></label>}
                    <label>{contentDraft.kind === "module" ? "Tema" : "Nombre"}<input value={contentDraft.name} maxLength={200} required onChange={event => setContentDraft(current => current ? { ...current, name: event.target.value } : current)} /></label>
                    {(contentDraft.kind !== "activity" || contentDraft.activityType !== "board") && <label>{contentDraft.kind === "module" ? "Desarrollo" : "Descripción"}<textarea value={contentDraft.description} maxLength={2000} onChange={event => setContentDraft(current => current ? { ...current, description: event.target.value } : current)} /></label>}
                    {contentDraft.kind !== "sheet" && !(contentDraft.kind === "activity" && contentDraft.activityType === "board") && <label>Visibilidad<select value={contentDraft.isVisible ? "public" : "internal"} onChange={event => setContentDraft(current => current ? { ...current, isVisible: event.target.value === "public" } : current)}><option value="internal">Interno</option><option value="public">Público</option></select></label>}
                    {contentDraft.kind === "activity" && <div className="teacher-content-fields"><label>Tipo<select value={contentDraft.activityType} onChange={event => setContentDraft(current => current ? { ...current, activityType: event.target.value, description: event.target.value === "board" ? "" : current.description, estimatedMinutes: event.target.value === "board" ? "0" : current.estimatedMinutes, maximumQuestions: event.target.value === "board" ? "" : current.maximumQuestions } : current)}><option value="test">Cuestionario</option><option value="forum">Foro</option><option value="lesson">Lección</option><option value="resource">Material</option><option value="board">Tablero</option><option value="homework">Trabajo</option><option value="video">Video</option></select></label>{contentDraft.activityType === "board" ? <label className="teacher-activity-pgn-field">Archivo PGN<input accept=".pgn" required={!contentDraft.boardPgn} type="file" onChange={event => void loadActivityBoardPgn(event.currentTarget.files?.[0])} /><small>{contentDraft.boardPgnFileName || "Selecciona el archivo PGN que abrirá esta actividad."}</small></label> : <><label>Minutos<input type="number" min="0" value={contentDraft.estimatedMinutes} onChange={event => setContentDraft(current => current ? { ...current, estimatedMinutes: event.target.value } : current)} /></label><label>Máx. preguntas<input type="number" min="0" value={contentDraft.maximumQuestions} onChange={event => setContentDraft(current => current ? { ...current, maximumQuestions: event.target.value } : current)} /></label><label>Orden<input type="number" min="1" value={contentDraft.sortOrder} onChange={event => setContentDraft(current => current ? { ...current, sortOrder: Number(event.target.value) } : current)} /></label></>}</div>}
                    {contentDraft.kind === "module" && contentDraft.id && (() => { const children = courseContents[session.id].find(item => item.id === contentDraft.id)?.categories ?? []; return <section className="teacher-content-editor-children"><header><h5>Categorías</h5><div><span>{children.length}</span><button type="button" onClick={() => beginContentDraft(session.id, "category", undefined, contentDraft.id, contentDraft.name)}><FontAwesomeIcon aria-hidden="true" icon={faPlus} /> Agregar categoría</button></div></header>{children.length ? children.map(item => <article className="teacher-content-editor-child" key={item.id}><FontAwesomeIcon aria-hidden="true" icon={faFlag} /><span><b>{item.name}</b><small>{item.description || "Sin descripción"} · {item.activities.length} actividad(es)</small></span><div className="teacher-content-editor-child-actions"><button aria-label={`Editar categoría ${item.name}`} type="button" onClick={() => beginContentDraft(session.id, "category", item, contentDraft.id, contentDraft.name)}><FontAwesomeIcon aria-hidden="true" icon={faPen} /> Editar</button><button aria-label={`Eliminar categoría ${item.name}`} className="is-danger" disabled={savingContent} type="button" onClick={() => void deleteContentNode(session.id, "category", item.id, item.name)}><FontAwesomeIcon aria-hidden="true" icon={faTrash} /> Eliminar</button></div></article>) : <p>No hay categorías dependientes de este módulo.</p>}</section>; })()}
                    {contentDraft.kind === "category" && contentDraft.id && (() => { const children = courseContents[session.id].flatMap(item => item.categories).find(item => item.id === contentDraft.id)?.activities ?? []; return <section className="teacher-content-editor-children"><header><h5>Actividades</h5><div><span>{children.length}</span><button type="button" onClick={() => beginContentDraft(session.id, "activity", undefined, contentDraft.id, contentDraft.name)}><FontAwesomeIcon aria-hidden="true" icon={faPlus} /> Agregar actividad</button></div></header>{children.length ? children.map(item => <article className="teacher-content-editor-child" key={item.id}><FontAwesomeIcon aria-hidden="true" icon={faChessBoard} /><span><b>{item.name}</b><small>{item.activityType} · {item.sheets.length} hoja(s)</small></span><div className="teacher-content-editor-child-actions"><button aria-label={`Editar actividad ${item.name}`} type="button" onClick={() => beginContentDraft(session.id, "activity", item, contentDraft.id, contentDraft.name)}><FontAwesomeIcon aria-hidden="true" icon={faPen} /> Editar</button><button aria-label={`Eliminar actividad ${item.name}`} className="is-danger" disabled={savingContent} type="button" onClick={() => void deleteContentNode(session.id, "activity", item.id, item.name)}><FontAwesomeIcon aria-hidden="true" icon={faTrash} /> Eliminar</button></div></article>) : <p>No hay actividades dependientes de esta categoría.</p>}</section>; })()}
                    {contentDraft.kind === "activity" && contentDraft.activityType !== "board" && contentDraft.id && (() => { const children = courseContents[session.id].flatMap(item => item.categories).flatMap(item => item.activities).find(item => item.id === contentDraft.id)?.sheets ?? []; return <section className="teacher-content-editor-children"><header><h5>Hojas</h5><div><span>{children.length}</span><button type="button" onClick={() => beginContentDraft(session.id, "sheet", undefined, contentDraft.id, contentDraft.name)}><FontAwesomeIcon aria-hidden="true" icon={faPlus} /> Agregar hoja</button></div></header>{children.length ? children.map(item => <article className="teacher-content-editor-child" key={item.id}><FontAwesomeIcon aria-hidden="true" icon={faBookOpen} /><span><b>{item.name}</b><small>{item.description || "Sin descripción"}</small></span><div className="teacher-content-editor-child-actions"><button aria-label={`Editar hoja ${item.name}`} type="button" onClick={() => beginContentDraft(session.id, "sheet", item, contentDraft.id, contentDraft.name)}><FontAwesomeIcon aria-hidden="true" icon={faPen} /> Editar</button><button aria-label={`Eliminar hoja ${item.name}`} className="is-danger" disabled={savingContent} type="button" onClick={() => void deleteContentNode(session.id, "sheet", item.id, item.name)}><FontAwesomeIcon aria-hidden="true" icon={faTrash} /> Eliminar</button></div></article>) : <p>No hay hojas dependientes de esta actividad.</p>}</section>; })()}
                    {contentDraft.kind === "activity" && (() => {
                      const activity = courseContents[session.id].flatMap(item => item.categories).flatMap(item => item.activities).find(item => item.id === contentDraft.id);
                      if (!activity) return null;
                      return <div className="teacher-content-editor-activity-actions">
                        {activity.activityType === "test" && <button className="button button-ghost button-small" type="button" onClick={() => void loadEvaluationResults(session.id, activity.id)}>{evaluationResults[evaluationResultKey(session.id, activity.id)] ? "Ocultar resultados" : "Resultados"}</button>}
                        {activity.activityType === "homework" && <button className="button button-ghost button-small" type="button" onClick={() => void loadHomeworkResults(session.id, activity.id)}>{homeworkResults[evaluationResultKey(session.id, activity.id)] ? "Ocultar resultados" : "Resultados"}</button>}
                        <button className={`button button-small ${activity.isVisible ? "button-ghost" : "button-green"}`} type="button" onClick={() => { setContentDraft(current => current ? { ...current, isVisible: !activity.isVisible } : current); void setActivityVisibility(session.id, activity.id, !activity.isVisible); }}>{activity.isVisible ? "Deshabilitar" : "Habilitar"}</button>
                      </div>;
                    })()}
                    {contentDraft.kind === "sheet" && <><label>Contenido<textarea value={contentDraft.text1} maxLength={12000} onChange={event => setContentDraft(current => current ? { ...current, text1: event.target.value } : current)} /></label><div className="teacher-content-fields"><label>Puntaje<input type="number" min="0" step="0.01" value={contentDraft.score} onChange={event => setContentDraft(current => current ? { ...current, score: event.target.value } : current)} /></label><label>Tipo de pregunta<select value={contentDraft.questionType} onChange={event => setContentDraft(current => current ? { ...current, questionType: event.target.value } : current)}><option value="UnaOpcion">Una opción</option><option value="SeleccionMultiple">Selección múltiple</option></select></label></div></>}
                    {contentDraft.kind === "sheet" && contentDraft.id && (() => { const sheet = courseContents[session.id].flatMap(item => item.categories).flatMap(item => item.activities).flatMap(item => item.sheets).find(item => item.id === contentDraft.id); const children = sheet?.options ?? []; return <section className="teacher-content-editor-children"><header><h5>Opciones</h5><div><span>{children.length}</span><button type="button" onClick={() => sheet && beginSheetOptionDraft(session.id, sheet)}><FontAwesomeIcon aria-hidden="true" icon={faPlus} /> Agregar opción</button></div></header>{children.length ? children.map(item => <article className="teacher-content-editor-child" key={item.id}><FontAwesomeIcon aria-hidden="true" icon={faPuzzlePiece} /><span><b>{item.name}</b><small>{item.description || "Sin descripción"} · {item.isCorrect ? "Correcta" : "Incorrecta"}</small></span><div className="teacher-content-editor-child-actions"><button aria-label={`Editar opción ${item.name}`} type="button" onClick={() => sheet && beginSheetOptionDraft(session.id, sheet, item)}><FontAwesomeIcon aria-hidden="true" icon={faPen} /> Editar</button><button aria-label={`Eliminar opción ${item.name}`} className="is-danger" disabled={savingContent} type="button" onClick={() => void deleteSheetOption(session.id, contentDraft.id!, item)}><FontAwesomeIcon aria-hidden="true" icon={faTrash} /> Eliminar</button></div></article>) : <p>No hay opciones dependientes de esta hoja.</p>}{sheetOptionDraft?.sheetId === contentDraft.id && <section className="teacher-content-editor-option"><h6>{sheetOptionDraft.id ? "Editar opción" : "Nueva opción"}</h6><label>Respuesta<input aria-label="Respuesta del editor" required maxLength={500} value={sheetOptionDraft.name} onChange={event => setSheetOptionDraft(current => current ? { ...current, name: event.target.value } : current)} /></label><label>Descripción<textarea aria-label="Descripción de la opción del editor" maxLength={2000} value={sheetOptionDraft.description} onChange={event => setSheetOptionDraft(current => current ? { ...current, description: event.target.value } : current)} /></label><label className="teacher-content-editor-option-validity"><input aria-label="Respuesta correcta del editor" type="checkbox" checked={sheetOptionDraft.isCorrect} onChange={event => setSheetOptionDraft(current => current ? { ...current, isCorrect: event.target.checked } : current)} /> Respuesta correcta</label><div><button className="button button-green button-small" disabled={savingContent} type="button" onClick={() => void persistSheetOptionDraft()}>{savingContent ? "Guardando..." : "Guardar opción"}</button><button className="button button-ghost button-small" type="button" onClick={() => setSheetOptionDraft(null)}>Cancelar</button></div></section>}</section>; })()}
                    </div><div className="teacher-content-editor-footer">{contentDraft.id && <button className="button button-small teacher-content-delete" disabled={savingContent} type="button" onClick={() => void deleteContentNode(session.id, contentDraft.kind, contentDraft.id!, contentDraft.name, true)}><FontAwesomeIcon aria-hidden="true" icon={faTrash} /> Eliminar</button>}<span /><button className="button button-ghost button-small" type="button" onClick={() => { setContentDraft(null); setSheetOptionDraft(null); }}>Volver</button><button className="button button-green button-small" disabled={savingContent} type="submit">{savingContent ? "Guardando..." : "Guardar"}</button></div>
                  </form></div>, document.body)}
                  {courseContents[session.id].map(module => <details className="teacher-content-module" open={classroomOnly || undefined} key={module.id}><summary><span><FontAwesomeIcon aria-hidden="true" icon={faCube} /><b>{module.name}</b></span><span className="teacher-node-actions"><button aria-label={`Agregar categoría a ${module.name}`} className="button button-green button-small teacher-node-add" disabled={savingContent} type="button" onClick={event => { event.preventDefault(); void createLegacyCategory(session.id, module); }}><FontAwesomeIcon aria-hidden="true" icon={faPlus} /></button><button aria-label={`Editar módulo ${module.name}`} className="button button-ghost button-small teacher-node-edit" type="button" onClick={event => { event.preventDefault(); beginContentDraft(session.id, "module", module); }}><FontAwesomeIcon aria-hidden="true" icon={faPen} /></button></span></summary>
                    {module.categories.map(category => <details open={classroomOnly || undefined} key={category.id} className="teacher-content-category"><summary><span><FontAwesomeIcon aria-hidden="true" icon={faFlag} /><b>{category.name}</b>{category.description && <small>{category.description}</small>}</span><span className="teacher-node-actions"><button aria-label={`Agregar actividad a ${category.name}`} className="button button-green button-small teacher-node-add" disabled={savingContent} type="button" onClick={event => { event.preventDefault(); beginContentDraft(session.id, "activity", undefined, category.id, category.name); }}><FontAwesomeIcon aria-hidden="true" icon={faPlus} /></button><button aria-label={`Editar categoría ${category.name}`} className="button button-ghost button-small teacher-node-edit" type="button" onClick={event => { event.preventDefault(); beginContentDraft(session.id, "category", category, module.id, module.name); }}><FontAwesomeIcon aria-hidden="true" icon={faPen} /></button></span></summary>
                      {category.activities.map(activity => <article key={activity.id} role={classroomOnly ? "button" : undefined} tabIndex={classroomOnly ? 0 : undefined} aria-pressed={classroomOnly ? selectedActivities[session.id] === activity.id : undefined} onClick={event => { if (!classroomOnly || (event.target as HTMLElement).closest("button,input,textarea,select,a")) return; void selectClassroomActivity(session.id, activity); }} onKeyDown={event => { if (classroomOnly && (event.key === "Enter" || event.key === " ")) { event.preventDefault(); void selectClassroomActivity(session.id, activity); } }} className={`teacher-content-activity${activity.isVisible ? " is-public" : " is-private"}${classroomOnly && selectedActivities[session.id] === activity.id ? " is-selected" : ""}`}><div><strong>{activity.name}</strong><small>{getCourseActivityType(activity.activityType).name} · {activity.estimatedMinutes} min. · {activity.isVisible ? "Público" : "Interno"}</small>{activity.description && <p>{activity.description}</p>}{activity.sheets?.map(sheet => <div className="teacher-content-sheet" key={sheet.id}>
                        <div className="teacher-content-sheet-heading"><span><b>{sheet.name}</b>{sheet.description && ` · ${sheet.description}`}</span><span className="teacher-node-actions"><button className="button button-ghost button-small" type="button" onClick={() => beginContentDraft(session.id, "sheet", sheet, activity.id)}>Editar hoja</button>{activity.activityType === "test" && <button className="button button-green button-small" type="button" onClick={() => beginSheetOptionDraft(session.id, sheet)}>Nueva opción</button>}</span></div>
                        {activity.activityType === "homework" && <section className="teacher-homework-tools">
                          <div className="teacher-homework-material"><label>Material de la tarea<input aria-label={`Adjuntar material de ${sheet.name}`} disabled={savingHomework} type="file" accept=".pdf,.docx,.txt,.pgn,.png,.jpg,.jpeg,.webp" onChange={event => { const file = event.currentTarget.files?.[0]; event.currentTarget.value = ""; void uploadHomeworkMaterial(session.id, sheet, file); }} /></label>{sheet.attachment && <button className="button button-ghost button-small" type="button" onClick={() => void downloadPrivateFile(`/teaching/sessions/${session.id}/content/sheets/${sheet.id}/material`, sheet.attachment!.fileName)}>Descargar {sheet.attachment.fileName}</button>}</div>
                        </section>}
                        {activity.activityType === "test" && <div className="teacher-sheet-options" aria-label={`Opciones de ${sheet.name}`}>
                          {[...(sheet.options ?? [])].sort((left, right) => left.sortOrder - right.sortOrder).map((option, optionIndex, options) => <div className={`teacher-sheet-option${option.isCorrect ? " is-correct" : ""}`} key={option.id}><span><b>{option.sortOrder}. {option.name}</b>{option.description && <small>{option.description}</small>}<small>{option.isCorrect ? "Respuesta correcta" : "Respuesta incorrecta"}</small></span><span className="teacher-node-actions"><button aria-label={`Subir ${option.name}`} className="button button-ghost button-small" disabled={optionIndex === 0} type="button" onClick={() => void moveSheetOption(session.id, sheet, option.id, -1)}>↑</button><button aria-label={`Bajar ${option.name}`} className="button button-ghost button-small" disabled={optionIndex === options.length - 1} type="button" onClick={() => void moveSheetOption(session.id, sheet, option.id, 1)}>↓</button><button className="button button-ghost button-small" type="button" onClick={() => beginSheetOptionDraft(session.id, sheet, option)}>Editar opción</button><button className="button button-ghost button-small" type="button" onClick={() => void deleteSheetOption(session.id, sheet.id, option)}>Eliminar opción</button></span></div>)}
                          {(sheet.options ?? []).length === 0 && <small className="teacher-sheet-options-empty">Agrega las respuestas y marca al menos una como correcta antes de habilitar la evaluación.</small>}
                        </div>}
                        {sheetOptionDraft?.sessionId === session.id && sheetOptionDraft.sheetId === sheet.id && <form className="teacher-sheet-option-editor" onSubmit={saveSheetOptionDraft}><h5>{sheetOptionDraft.id ? "Editar opción" : "Nueva opción"}</h5><label>Respuesta<input aria-label="Respuesta" required maxLength={500} value={sheetOptionDraft.name} onChange={event => setSheetOptionDraft(current => current ? { ...current, name: event.target.value } : current)} /></label><label>Descripción<textarea aria-label="Descripción de la opción" maxLength={2000} value={sheetOptionDraft.description} onChange={event => setSheetOptionDraft(current => current ? { ...current, description: event.target.value } : current)} /></label><label className="teacher-sheet-option-validity"><input aria-label="Respuesta correcta" type="checkbox" checked={sheetOptionDraft.isCorrect} onChange={event => setSheetOptionDraft(current => current ? { ...current, isCorrect: event.target.checked } : current)} /> Respuesta correcta</label><div className="catalog-actions"><button className="button button-green button-small" disabled={savingContent} type="submit">{savingContent ? "Guardando..." : "Guardar opción"}</button><button className="button button-ghost button-small" type="button" onClick={() => setSheetOptionDraft(null)}>Cancelar</button></div></form>}
                      </div>)}
                      {activity.activityType === "homework" && homeworkResults[evaluationResultKey(session.id, activity.id)] && <section className="teacher-homework-results" aria-label={`Resultados de ${activity.name}`}>
                        <header><div><h5>Resultados · {activity.name}</h5><small>Grupo: {session.offeringName} · incluye entregas pendientes</small></div><span className="teacher-node-actions"><button className="button button-green button-small" type="button" onClick={() => void publishActivityRanking(session.id, activity.id)}>Publicar ranking</button><button className="button button-ghost button-small" type="button" onClick={() => void loadHomeworkResults(session.id, activity.id)}>Cerrar resultados</button></span></header>
                        <ClassroomGroupSummary summary={homeworkResults[evaluationResultKey(session.id, activity.id)].summary} />
                        <div className="teacher-homework-results-table"><table><thead><tr><th>Alumno</th><th>Nota total</th><th>Hoja</th><th>Estado y archivo</th><th>Puntaje</th><th>Retroalimentación</th><th>Acción</th></tr></thead><tbody>
                          {homeworkResults[evaluationResultKey(session.id, activity.id)].students.flatMap(student => student.sheets.length > 0 ? student.sheets.map((sheetResult, index) => <tr key={`${student.enrollmentId}:${sheetResult.courseSheetId}`}><td>{index === 0 && <><b>{student.studentName}</b><small>{student.studentEmail}</small><small>{student.submittedSheets}/{student.totalSheets} entregada(s) · {student.reviewedSheets} revisada(s)</small></>}</td><td>{index === 0 ? `${student.score} / ${student.maximumScore}` : ""}</td><td>{sheetResult.sheetName}</td><td>{sheetResult.submissionId ? <><b>{sheetResult.status === "Reviewed" ? "Revisada" : "Entregada"}</b><small>{sheetResult.submittedAtUtc ? new Date(sheetResult.submittedAtUtc).toLocaleString() : ""}</small><button className="button button-ghost button-small" type="button" onClick={() => void downloadPrivateFile(`/teaching/sessions/${session.id}/homework/submissions/${sheetResult.submissionId}/file`, sheetResult.fileName ?? "tarea")}>Descargar {sheetResult.fileName}</button></> : <b>Pendiente · Sin entrega</b>}</td><td>{sheetResult.submissionId ? <input aria-label={`Puntaje de ${student.studentName} en ${sheetResult.sheetName}`} type="number" min="0" max={sheetResult.maximumScore > 0 ? sheetResult.maximumScore : undefined} step="0.01" value={homeworkReviewDrafts[sheetResult.submissionId]?.score ?? ""} onChange={event => setHomeworkReviewDrafts(current => ({ ...current, [sheetResult.submissionId!]: { score: event.target.value, feedback: current[sheetResult.submissionId!]?.feedback ?? "" } }))} /> : "—"}<small>{sheetResult.maximumScore > 0 ? `Máximo ${sheetResult.maximumScore}` : "Sin máximo"}</small></td><td>{sheetResult.submissionId ? <textarea aria-label={`Retroalimentación de ${student.studentName} en ${sheetResult.sheetName}`} maxLength={4000} value={homeworkReviewDrafts[sheetResult.submissionId]?.feedback ?? ""} onChange={event => setHomeworkReviewDrafts(current => ({ ...current, [sheetResult.submissionId!]: { score: current[sheetResult.submissionId!]?.score ?? "", feedback: event.target.value } }))} /> : "—"}</td><td>{sheetResult.submissionId && <button className="button button-green button-small" disabled={savingHomework} type="button" onClick={() => void reviewHomework(session.id, activity.id, sheetResult.submissionId!)}>Guardar y publicar revisión</button>}</td></tr>) : [<tr key={student.enrollmentId}><td><b>{student.studentName}</b><small>{student.studentEmail}</small></td><td>0 / 0</td><td colSpan={5}>Tarea sin hojas configuradas</td></tr>])}
                        </tbody></table></div>
                        {homeworkResults[evaluationResultKey(session.id, activity.id)].students.length === 0 && <p>No hay alumnos matriculados en este grupo.</p>}
                      </section>}
                      {activity.activityType === "test" && evaluationResults[evaluationResultKey(session.id, activity.id)] && <section className="teacher-evaluation-results" aria-label={`Resultados de ${activity.name}`}>
                        <header><div><h5>Resultados · {activity.name}</h5><small>Grupo: {session.offeringName}</small></div><span className="teacher-node-actions"><button className="button button-green button-small" type="button" onClick={() => void publishActivityRanking(session.id, activity.id)}>Publicar ranking</button><button className="button button-ghost button-small" type="button" onClick={() => void loadEvaluationResults(session.id, activity.id)}>Cerrar resultados</button></span></header>
                        <ClassroomGroupSummary summary={evaluationResults[evaluationResultKey(session.id, activity.id)].summary} />
                        <div className="teacher-evaluation-results-table"><table><thead><tr><th>Alumno</th><th>Nota total</th><th>Pregunta</th><th>Puntaje</th><th>Tiempo</th><th>Respuesta</th><th>Estado</th></tr></thead><tbody>
                          {evaluationResults[evaluationResultKey(session.id, activity.id)].students.flatMap(student => student.questions.length > 0 ? student.questions.map((question, index) => <tr key={`${student.enrollmentId}:${question.courseSheetId}`}><td>{index === 0 && <><b>{student.studentName}</b><small>{student.studentEmail}</small></>}</td><td>{index === 0 ? `${student.score} / ${student.maximumScore}` : ""}</td><td>{question.questionNumber}. {question.questionName}</td><td>{question.score} / {question.maximumScore}</td><td>{question.elapsedSeconds == null ? "—" : `${question.elapsedSeconds} s`}</td><td>{question.selectedAnswers || "Sin respuesta"}</td><td>{question.isCorrect == null ? student.status : question.isCorrect ? "Correcta" : "Incorrecta"}</td></tr>) : [<tr key={student.enrollmentId}><td><b>{student.studentName}</b><small>{student.studentEmail}</small></td><td>0 / 0</td><td colSpan={4}>Evaluación sin preguntas seleccionadas</td><td>{student.status}</td></tr>])}
                        </tbody></table></div>
                        {evaluationResults[evaluationResultKey(session.id, activity.id)].students.length === 0 && <p>No hay alumnos matriculados en este grupo.</p>}
                      </section>}
                      </div>{classroomOnly ? <span className="teacher-node-actions"><button aria-label={`Agregar hoja a ${activity.name}`} className="button button-green button-small teacher-node-add" type="button" onClick={() => beginContentDraft(session.id, "sheet", undefined, activity.id, activity.name)}><FontAwesomeIcon aria-hidden="true" icon={faPlus} /></button><button aria-label={`Editar actividad ${activity.name}`} className="button button-ghost button-small teacher-node-edit" type="button" onClick={() => beginContentDraft(session.id, "activity", activity, category.id, category.name)}><FontAwesomeIcon aria-hidden="true" icon={faPen} /></button></span> : <span className="teacher-node-actions"><button className="button button-ghost button-small" type="button" onClick={() => beginContentDraft(session.id, "activity", activity, category.id, category.name)}>Editar</button><button className="button button-green button-small" type="button" onClick={() => beginContentDraft(session.id, "sheet", undefined, activity.id, activity.name)}>Nueva hoja</button>{activity.activityType === "test" && <button className="button button-green button-small" type="button" onClick={() => void loadEvaluationResults(session.id, activity.id)}>{evaluationResults[evaluationResultKey(session.id, activity.id)] ? "Ocultar resultados" : "Resultados"}</button>}{activity.activityType === "homework" && <button className="button button-green button-small" type="button" onClick={() => void loadHomeworkResults(session.id, activity.id)}>{homeworkResults[evaluationResultKey(session.id, activity.id)] ? "Ocultar resultados" : "Resultados"}</button>}<button className={`button button-small ${activity.isVisible ? "button-ghost" : "button-green"}`} type="button" onClick={() => void setActivityVisibility(session.id, activity.id, !activity.isVisible)}>{activity.isVisible ? "Deshabilitar" : "Habilitar"}</button></span>}</article>)}
                    </details>)}
                  </details>)}
                  {classroomOnly && <button aria-label="Nuevo módulo" className="teacher-classroom-add-module" disabled={savingContent} type="button" onClick={() => void createLegacyModule(session.id)}>+ Nuevo</button>}
                </section>}
                {activeMeetingSessionId === session.id && <JitsiMeetingPanel ref={(panel) => { meetingPanels.current[session.id] = panel; }} session={session} displayName={displayName} role="trainer" allowInactiveMeeting expanded={videoExpandedSessions[session.id] === true} onExpandedChange={(expanded) => void setVideoPresentation(session.id, expanded)} onConnected={() => teacherMeetingConnected(session)} onMicrophoneStateChanged={(enabled) => setMeetingMicrophones((current) => ({ ...current, [session.id]: enabled }))} onScreenSharingStateChanged={(enabled) => setScreenSharingSessions(current => ({ ...current, [session.id]: enabled }))} onClose={() => { meetingPanels.current[session.id] = null; if (session.transmissionActive) void changeTransmission(session, false); else setActiveMeetingSessionId(null); }} />}
                </div>
                {classroomOnly && <ClassroomRecordingPanel
                  ref={(panel) => { recordingPanels.current[session.id] = panel; }}
                  sessionId={session.id}
                  classroomIsOpen={session.status === "Open"}
                  conferenceScreenSharing={screenSharingSessions[session.id] === true}
                  controllerOnly
                  onCaptureStateChange={(state) => setClassroomRecordingStates((current) => {
                    const previous = current[session.id];
                    return previous?.status === state.status && previous.displayAudio === state.displayAudio && previous.microphoneAudio === state.microphoneAudio
                      ? current
                      : { ...current, [session.id]: state };
                  })}
                />}
                <div className={classroomOnly ? "teacher-classroom-workspace" : "teacher-classroom-flow"}>
                {!classroomOnly && <section className="teacher-classroom-main-panel teacher-classroom-recording is-active">
                <ClassroomRecordingPanel
                  ref={(panel) => { recordingPanels.current[session.id] = panel; }}
                  sessionId={session.id}
                  classroomIsOpen={session.status === "Open"}
                  conferenceScreenSharing={screenSharingSessions[session.id] === true}
                />
                </section>}
                {classroomOnly && (() => {
                  const selectedActivity = courseContents[session.id]?.flatMap(module => module.categories.flatMap(category => category.activities)).find(activity => activity.id === selectedActivities[session.id]);
                  return selectedActivity && getCourseActivityType(selectedActivity.activityType).tool !== "board"
                    ? <section className={`teacher-classroom-main-panel teacher-classroom-activity${classroomPanels[session.id] === "activity" ? " is-active" : ""}`}><TeacherClassroomActivity activity={selectedActivity} /></section>
                    : null;
                })()}
                {(classroomOnly || messages[session.id]) && (
                  <section id={classroomOnly ? `teacher-classroom-live-${session.id}` : undefined} className="record-detail teacher-classroom-live-panel teacher-classroom-chat is-active">
                    <div id={`teacher-classroom-pgn-${session.id}`} className="teacher-classroom-pgn-slot" aria-label="Panel PGN del aula" />
                    <h3>Chat del aula</h3>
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
                    {(roster ?? []).filter((student) => {
                      const attendance = present.find((item) => item.studentUserId === student.studentUserId);
                      return (connectedStudents[session.id] ?? []).includes(student.studentUserId) || Boolean(attendance?.joinedAtUtc && !attendance.leftAtUtc);
                    }).map((student) => {
                      const attendance = present.find((item) => item.studentUserId === student.studentUserId);
                      const connected = (connectedStudents[session.id] ?? []).includes(student.studentUserId);
                      const available = session.status === "Open" && (connected || Boolean(attendance?.joinedAtUtc && !attendance.leftAtUtc));
                      return <article key={`participant-${student.studentUserId}`} className={`classroom-participant-card${connected ? " is-connected" : ""}`}>
                        <span className="classroom-participant-card-copy"><strong>{student.studentName}</strong><small>{connected ? "Ingresó al aula" : "Asistencia registrada"}</small>{(raisedHands[session.id] ?? []).includes(student.studentUserId) && <em className="classroom-moderation-state is-requesting">✋ Solicitó participar</em>}{microphoneParticipants[session.id] === student.studentUserId && <em className={`classroom-moderation-state${activeMicrophones[session.id]?.includes(student.studentUserId) ? " is-speaking" : " is-authorized"}`}>{activeMicrophones[session.id]?.includes(student.studentUserId) ? "🎙 Micrófono activo" : "🎙 Autorizado"}</em>}</span>
                        <span className="classroom-chat-board-roles" aria-label={`Controles de ${student.studentName}`}>
                          <button className="is-trainer" disabled={session.status !== "Open"} type="button" title="Devolver ambas piezas al docente" aria-label="Devolver piezas al entrenador" onClick={() => void assignBoardController(session.id, "trainer")}><FontAwesomeIcon icon={faRotateLeft} /></button>
                          <button className={`is-black${boards[session.id]?.blackControllerUserId === student.studentUserId ? " is-selected" : ""}`} disabled={!available} type="button" title="Asignar piezas negras" aria-label={`Asignar negras a ${student.studentName}`} onClick={() => void assignBoardController(session.id, "black", student.studentUserId)}><FontAwesomeIcon icon={faChessKing} /></button>
                          <button className={`is-white${boards[session.id]?.whiteControllerUserId === student.studentUserId ? " is-selected" : ""}`} disabled={!available} type="button" title="Asignar piezas blancas" aria-label={`Asignar blancas a ${student.studentName}`} onClick={() => void assignBoardController(session.id, "white", student.studentUserId)}><FontAwesomeIcon icon={faChessKing} /></button>
                          <button className="is-star" disabled={!available} type="button" title="Otorgar estrella" aria-label={`Otorgar estrella a ${student.studentName}`} onClick={() => void grantClassroomStar(session.id, student.studentUserId)}><FontAwesomeIcon icon={faStar} /></button>
                          <button className={`is-microphone${activeMicrophones[session.id]?.includes(student.studentUserId) ? " is-active" : ""}${microphoneParticipants[session.id] === student.studentUserId ? " is-selected" : ""}`} disabled={!available} type="button" title={microphoneParticipants[session.id] === student.studentUserId ? "Retirar permiso de micrófono" : "Autorizar micrófono"} aria-label={`${microphoneParticipants[session.id] === student.studentUserId ? "Quitar micrófono a" : "Asignar micrófono a"} ${student.studentName}`} onClick={() => void setStudentMicrophone(session.id, student.studentUserId, microphoneParticipants[session.id] !== student.studentUserId)}><FontAwesomeIcon icon={faMicrophone} /></button>
                        </span>
                      </article>;
                    })}
                    <ClassroomOperationalEvents
                      events={chatEvents[session.id] ?? []}
                      viewerUserId={userId}
                      participantName={(studentUserId) => (students[session.id] ?? []).find((student) => student.studentUserId === studentUserId)?.studentName}
                    />
                    {filterClassroomMessages(messages[session.id] ?? [], messageSearches[session.id] ?? "").map((message) => {
                      const classroomStudent = roster?.find((student) => student.studentUserId === message.senderUserId);
                      return <p key={message.id} className={`classroom-chat-message${message.senderUserId === userId ? " is-own" : ""}${classroomStudent ? " has-participant-controls" : ""}${activeMicrophones[session.id]?.includes(message.senderUserId) ? " is-speaking" : microphoneParticipants[session.id] === message.senderUserId ? " is-microphone-authorized" : ""}`}>
                        <strong className="classroom-chat-sender">{message.senderName}</strong>
                        {classroomStudent && microphoneParticipants[session.id] === message.senderUserId && <span className="classroom-chat-microphone-state">{activeMicrophones[session.id]?.includes(message.senderUserId) ? "Hablando" : "Autorizado"}</span>}
                        <span className="classroom-chat-body">{message.body}</span>
                        {message.attachmentKey && message.attachmentFileName && message.attachmentContentType && <button className="button button-ghost button-small" type="button" onClick={() => void downloadClassroomChatAttachment(session.id, { attachmentKey: message.attachmentKey!, attachmentFileName: message.attachmentFileName!, attachmentContentType: message.attachmentContentType! })}>Descargar {message.attachmentFileName}</button>}
                      </p>
                    })}
                    {(messages[session.id] ?? []).length === 0 && (
                      <p>Aún no hay mensajes escritos en esta aula.</p>
                    )}
                    {(messages[session.id] ?? []).length > 0 && filterClassroomMessages(messages[session.id] ?? [], messageSearches[session.id] ?? "").length === 0 && (
                      <p>No hay mensajes que coincidan con la búsqueda.</p>
                    )}
                    </div>
                    {(raisedHands[session.id] ?? []).length > 0 && <section className="classroom-speaking-requests" aria-label="Solicitudes para hablar">
                      <strong>Solicitudes para hablar</strong>
                      {(raisedHands[session.id] ?? []).map((studentUserId) => {
                        const student = roster?.find((item) => item.studentUserId === studentUserId);
                        if (!student) return null;
                        const assigned = microphoneParticipants[session.id] === studentUserId;
                        return <div key={studentUserId}>
                          <span>✋ {student.studentName}</span>
                          <span className="catalog-actions"><button className="button button-small button-ghost" disabled={session.status !== "Open"} type="button" onClick={() => void setStudentMicrophone(session.id, studentUserId, !assigned)}>{assigned ? "Retirar permiso" : "Autorizar a hablar"}</button><button className="button button-small button-ghost" disabled={session.status !== "Open"} type="button" onClick={() => void clearRaisedHand(session.id, studentUserId)}>Descartar</button></span>
                        </div>;
                      })}
                    </section>}
                    <form className="inline-form" onSubmit={(event) => { event.preventDefault(); void sendMessage(session); }}>
                      <textarea
                        maxLength={1200}
                        placeholder="Escribe un mensaje para tus alumnos"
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
                            ["Closed", "Cancelled"].includes(session.status)
                            || sendingMessageSessions[session.id] === true
                            || (!(messageDrafts[session.id] ?? "").trim() && !messageAttachments[session.id])
                          ) return;
                          void sendMessage(session);
                        }}
                      />
                      <label>Adjunto opcional (PDF, PNG, JPG o WebP; máximo 5 MB)<input key={`${session.id}:${messageAttachmentInputVersions[session.id] ?? 0}`} aria-label={`Adjunto de ${session.id}`} type="file" accept="application/pdf,image/png,image/jpeg,image/webp" onChange={(event) => setMessageAttachments((current) => ({ ...current, [session.id]: event.target.files?.[0] }))} /></label>
                      <button
                        className="button button-green button-small"
                        disabled={["Closed", "Cancelled"].includes(session.status) || sendingMessageSessions[session.id] === true || (!(messageDrafts[session.id] ?? "").trim() && !messageAttachments[session.id])}
                        type="submit"
                      >
                        {sendingMessageSessions[session.id] ? "Enviando…" : "Enviar"}
                      </button>
                    </form>
                  </section>
                )}
                {roster && (!classroomOnly || classroomLivePanels[session.id] === "attendance") && (
                  <div
                    className={`teacher-classroom-attendance-dialog${classroomOnly ? (classroomLivePanels[session.id] === "attendance" ? " is-active" : "") : " is-inline"}`}
                    onMouseDown={(event) => {
                      if (classroomOnly && event.target === event.currentTarget) setClassroomLivePanels((current) => ({ ...current, [session.id]: "chat" }));
                    }}
                  >
                  <section className="record-detail teacher-classroom-attendance" role={classroomOnly ? "dialog" : undefined} aria-modal={classroomOnly ? "true" : undefined} aria-labelledby={`classroom-attendance-title-${session.id}`}>
                    <header className="teacher-classroom-attendance-heading"><div><span>SESIÓN EN VIVO</span><h3 id={`classroom-attendance-title-${session.id}`}>Asistentes y asistencia</h3></div>{classroomOnly && <button type="button" aria-label="Cerrar asistentes" onClick={() => setClassroomLivePanels((current) => ({ ...current, [session.id]: "chat" }))}>×</button>}</header>
                    <div className="teacher-classroom-attendance-actions"><button className="button button-ghost button-small" type="button" onClick={() => { const attendeeStudents = present.filter((attendance) => attendance.joinedAtUtc).map((attendance) => { const student = roster.find((candidate) => candidate.studentUserId === attendance.studentUserId); return { studentUserId: attendance.studentUserId, studentName: attendance.studentName || student?.studentName || "Alumno", studentEmail: attendance.studentEmail || student?.studentEmail || "" }; }); downloadClassroomAttendanceCsv({ id: session.id, name: `${session.courseName} · ${session.offeringName}`, startsAtUtc: session.startsAtUtc, endsAtUtc: session.endsAtUtc }, attendeeStudents, present); }}>Exportar</button></div>
                    <div className="teacher-classroom-attendance-table-wrap">
                      <table className="teacher-classroom-attendance-table">
                        <thead><tr><th>Alumno</th><th>Puntaje</th><th>Inicio</th><th>Presencia</th><th>Fin</th></tr></thead>
                        <tbody>
                          {present.filter((attendance) => attendance.joinedAtUtc).map((attendance) => <tr key={attendance.id}>
                            <td><strong>{attendance.studentName || roster.find((student) => student.studentUserId === attendance.studentUserId)?.studentName || "Alumno"}</strong>{(attendance.studentEmail || roster.find((student) => student.studentUserId === attendance.studentUserId)?.studentEmail) && <small>{attendance.studentEmail || roster.find((student) => student.studentUserId === attendance.studentUserId)?.studentEmail}</small>}</td>
                            <td>0</td>
                            <td>{attendance.joinedAtUtc ? formatClassroomDateTime(attendance.joinedAtUtc) : "—"}</td>
                            <td>Sí</td>
                            <td>{attendance.leftAtUtc ? formatClassroomDateTime(attendance.leftAtUtc) : "—"}</td>
                          </tr>)}
                        </tbody>
                      </table>
                      {present.filter((attendance) => attendance.joinedAtUtc).length === 0 && <p className="teacher-classroom-attendance-empty">No se encontró ningún registro</p>}
                    </div>
                  </section>
                  </div>
                )}
                {tasks && form && (
                  <section className={`record-detail teacher-classroom-main-panel teacher-classroom-exercises${!classroomOnly || classroomPanels[session.id] === "exercises" ? " is-active" : ""}`}>
                    <h3>Ejercicios y resultados</h3>
                    <form
                      className="inline-form"
                      onSubmit={(event) =>
                        void createAssignment(event, session.id)
                      }
                    >
                      <fieldset className="teacher-exercise-source">
                        <legend>Origen del ejercicio</legend>
                        <label><input type="radio" name={`exercise-source-${session.id}`} checked={form.source === "last"} onChange={() => setForms((current) => ({ ...current, [session.id]: { ...form, source: "last" } }))} /> Última grabación realizada</label>
                        <label><input type="radio" name={`exercise-source-${session.id}`} checked={form.source === "file"} onChange={() => setForms((current) => ({ ...current, [session.id]: { ...form, source: "file" } }))} /> Subir archivo PGN</label>
                        <label><input type="radio" name={`exercise-source-${session.id}`} checked={form.source === "preloaded"} onChange={() => setForms((current) => ({ ...current, [session.id]: { ...form, source: "preloaded" } }))} /> Buscar Ejercicio Precargado</label>
                      </fieldset>
                      <div className="teacher-exercise-recording-actions">
                        <button className="button button-ghost button-small" type="button" disabled={session.status !== "Open" || exerciseRecordings[session.id]?.active === true} onClick={() => startExerciseRecording(session.id)}>Iniciar grabación PGN</button>
                        <button className="button button-ghost button-small" type="button" disabled={exerciseRecordings[session.id]?.active !== true} onClick={() => stopExerciseRecording(session.id)}>Detener grabación PGN</button>
                        <small>{exerciseRecordings[session.id]?.active ? `Grabando ${exerciseRecordings[session.id].moves.length} jugada(s); los alumnos observan esta posición en tiempo real.` : lastExerciseRecordings[session.id] ? "Última grabación disponible y descargada." : "No se ha realizado ninguna grabación"}</small>
                      </div>
                      {form.source === "file" && <label className="teacher-exercise-file">Archivo PGN<input aria-label="Archivo PGN" type="file" accept=".pgn,.txt" onChange={(event) => void loadExercisePgnFile(session.id, event.target.files?.[0])} /><small>{form.pgnFileName || "Debe seleccionar un archivo PGN"}</small></label>}
                      {form.source === "preloaded" && <div className="teacher-exercise-preloaded">
                        <button className="button button-ghost button-small" type="button" disabled={session.status !== "Open"} onClick={() => void openPuzzleSearch(session.id)}>Buscar ejercicio</button>
                        <strong>{selectedPuzzle ? `Ejercicio - ${selectedPuzzle.code}` : "No se ha seleccionado ejercicio"}</strong>
                      </div>}
                      {session.status !== "Open" && <small>Inicia la sesión para asignar un ejercicio al aula.</small>}
                      <fieldset className="teacher-exercise-time">
                        <legend>Tiempo (minutos)</legend>
                        <div className="button-row" aria-label="Tiempos rápidos del ejercicio">
                          {[1, 3, 5, 10].map((minutes) => (
                            <button
                              key={minutes}
                              className={`button button-small ${form.durationMinutes === String(minutes) ? "button-green" : "button-ghost"}`}
                              type="button"
                              onClick={() => setForms((current) => ({ ...current, [session.id]: { ...form, durationMinutes: String(minutes) } }))}
                            >
                              {minutes} min
                            </button>
                          ))}
                        </div>
                        <input
                          aria-label="Tiempo del ejercicio en minutos"
                          required
                          min="1"
                          max="1440"
                          step="1"
                          type="number"
                          value={form.durationMinutes}
                          onChange={(event) => setForms((current) => ({ ...current, [session.id]: { ...form, durationMinutes: event.target.value } }))}
                        />
                        <small>El contador común empieza dos segundos después de asignar y no se reinicia al recargar.</small>
                      </fieldset>
                      <label>
                        Máx. intentos
                        <input
                          required
                          min="1"
                          type="number"
                          value={form.maximumAttempts}
                          onChange={(event) =>
                            setForms((current) => ({
                              ...current,
                              [session.id]: {
                                ...form,
                                maximumAttempts: event.target.value,
                              },
                            }))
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
                          value={form.correctScore}
                          onChange={(event) =>
                            setForms((current) => ({
                              ...current,
                              [session.id]: {
                                ...form,
                                correctScore: event.target.value,
                              },
                            }))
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
                          value={form.incorrectScore}
                          onChange={(event) =>
                            setForms((current) => ({
                              ...current,
                              [session.id]: {
                                ...form,
                                incorrectScore: event.target.value,
                              },
                            }))
                          }
                        />
                      </label>
                      <label>
                        Instrucciones para el alumno
                        <textarea
                          value={form.instructions}
                          onChange={(event) =>
                            setForms((current) => ({
                              ...current,
                              [session.id]: {
                                ...form,
                                instructions: event.target.value,
                              },
                            }))
                          }
                        />
                      </label>
                      <div className="record-detail">
                        <strong>Rúbrica por criterios (opcional)</strong>
                        <small>
                          El total debe coincidir con el puntaje correcto (
                          {form.correctScore || "0"}).
                        </small>
                        {form.rubricCriteria.map((criterion, index) => (
                          <div className="inline-form" key={index}>
                            <input
                              required
                              placeholder="Criterio"
                              value={criterion.name}
                              onChange={(event) =>
                                setForms((current) => ({
                                  ...current,
                                  [session.id]: {
                                    ...form,
                                    rubricCriteria: form.rubricCriteria.map(
                                      (item, itemIndex) =>
                                        itemIndex === index
                                          ? {
                                              ...item,
                                              name: event.target.value,
                                            }
                                          : item,
                                    ),
                                  },
                                }))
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
                                setForms((current) => ({
                                  ...current,
                                  [session.id]: {
                                    ...form,
                                    rubricCriteria: form.rubricCriteria.map(
                                      (item, itemIndex) =>
                                        itemIndex === index
                                          ? {
                                              ...item,
                                              maximumScore: event.target.value,
                                            }
                                          : item,
                                    ),
                                  },
                                }))
                              }
                            />
                            <input
                              placeholder="Descripción pedagógica"
                              value={criterion.description}
                              onChange={(event) =>
                                setForms((current) => ({
                                  ...current,
                                  [session.id]: {
                                    ...form,
                                    rubricCriteria: form.rubricCriteria.map(
                                      (item, itemIndex) =>
                                        itemIndex === index
                                          ? {
                                              ...item,
                                              description: event.target.value,
                                            }
                                          : item,
                                    ),
                                  },
                                }))
                              }
                            />
                            <button
                              type="button"
                              className="button button-small button-ghost"
                              onClick={() =>
                                setForms((current) => ({
                                  ...current,
                                  [session.id]: {
                                    ...form,
                                    rubricCriteria: form.rubricCriteria.filter(
                                      (_, itemIndex) => itemIndex !== index,
                                    ),
                                  },
                                }))
                              }
                            >
                              Quitar
                            </button>
                          </div>
                        ))}
                        <button
                          type="button"
                          className="button button-small button-ghost"
                          disabled={form.rubricCriteria.length >= 10}
                          onClick={() =>
                            setForms((current) => ({
                              ...current,
                              [session.id]: {
                                ...form,
                                rubricCriteria: [
                                  ...form.rubricCriteria,
                                  {
                                    name: "",
                                    description: "",
                                    maximumScore: "",
                                  },
                                ],
                              },
                            }))
                          }
                        >
                          Agregar criterio
                        </button>
                      </div>
                      <button className="button button-green" disabled={session.status !== "Open" || (form.source === "preloaded" && !form.puzzleId) || (form.source === "last" && !lastExerciseRecordings[session.id]) || (form.source === "file" && !form.pgnText)}>
                        Asignar ejercicio
                      </button>
                    </form>
                    {puzzleSearch?.open && (
                      <div className="teacher-exercise-modal-backdrop" role="presentation">
                        <section className="teacher-exercise-search-dialog" role="dialog" aria-modal="true" aria-labelledby={`puzzle-search-title-${session.id}`}>
                          <header>
                            <h2 id={`puzzle-search-title-${session.id}`}>Buscar Ejercicio Precargado</h2>
                            <button type="button" aria-label="Cerrar" onClick={() => setPuzzleSearches((current) => ({ ...current, [session.id]: { ...puzzleSearch, open: false } }))}>×</button>
                          </header>
                          <div className="teacher-exercise-search-body">
                            <label>
                              Dificultad
                              <select aria-label="Dificultad" value={puzzleSearch.difficulty} onChange={(event) => void changePuzzleDifficulty(session.id, event.target.value)}>
                                <option value="">Seleccione...</option>
                                <option value="Easy">Fácil</option>
                                <option value="Normal">Normal</option>
                                <option value="Hard">Difícil</option>
                              </select>
                            </label>
                            <label>
                              Tema
                              <select aria-label="Tema" value={puzzleSearch.topicId} disabled={!puzzleSearch.difficulty || puzzleSearch.loading} onChange={(event) => void changePuzzleTopic(session.id, event.target.value)}>
                                <option value="">{puzzleSearch.difficulty ? "Seleccione..." : "Seleccione una dificultad primero..."}</option>
                                {puzzleSearch.topics.map((topic) => <option key={topic.id} value={topic.id}>{topic.name}</option>)}
                              </select>
                            </label>
                            <label>
                              Ejercicio
                              <select aria-label="Ejercicio" value={puzzleSearch.exerciseId} disabled={!puzzleSearch.topicId || puzzleSearch.loading} onChange={(event) => setPuzzleSearches((current) => ({ ...current, [session.id]: { ...puzzleSearch, exerciseId: event.target.value } }))}>
                                <option value="">{!puzzleSearch.topicId ? "Seleccione un tema primero..." : puzzleSearch.exercises.length === 0 && !puzzleSearch.loading ? "No hay ejercicios para este tema" : "Seleccione..."}</option>
                                {puzzleSearch.exercises.map((exercise) => <option key={exercise.id} value={exercise.id}>{`Ejercicio - ${exercise.code}`}</option>)}
                              </select>
                            </label>
                            {puzzleSearch.loading && <p className="teacher-exercise-loading" role="status">Cargando...</p>}
                          </div>
                          <footer>
                            <button className="button button-ghost" type="button" onClick={() => setPuzzleSearches((current) => ({ ...current, [session.id]: { ...puzzleSearch, open: false } }))}>Cancelar</button>
                            <button className="button button-green" type="button" onClick={() => acceptPuzzleSelection(session.id)}>Aceptar</button>
                          </footer>
                        </section>
                      </div>
                    )}
                    <button className="button button-green button-small" type="button" disabled={tasks.length === 0} onClick={() => void publishExerciseResults(session.id)}>Publicar resultados</button>
                    {tasks.map((task) => (
                      <div key={task.id}>
                        <strong>
                          {task.puzzleCode} · {task.puzzleName}
                        </strong>
                        <small>
                          Tiempo: {task.durationMinutes > 0 ? `${task.durationMinutes} min` : "sin contador"}
                          {task.startsAtUtc ? ` · inicia ${new Date(task.startsAtUtc).toLocaleTimeString()}` : ""}
                          {task.dueAtUtc ? ` · finaliza ${new Date(task.dueAtUtc).toLocaleTimeString()}` : ""}
                          {` · Intentos: ${task.maximumAttempts}`}
                        </small>
                        <small>Posición del aula capturada · revisión {task.boardRevisionSnapshot}</small>
                        {task.instructions && (
                          <small>Instrucciones: {task.instructions}</small>
                        )}
                        {task.rubricCriteria?.length > 0 && (
                          <small>
                            Rúbrica:{" "}
                            {task.rubricCriteria
                              .map(
                                (criterion) =>
                                  `${criterion.name} (${criterion.maximumScore})`,
                              )
                              .join(" · ")}
                          </small>
                        )}
                        <button
                          className="button button-small button-ghost"
                          type="button"
                          onClick={() => void loadAttempts(session.id, task.id)}
                        >
                          Ver resultados
                        </button>
                        {gradeSummaries[task.id] && <ClassroomGroupSummary summary={{ registeredStudents: gradeSummaries[task.id].registeredStudents, submittedStudents: gradeSummaries[task.id].submittedStudents, completedStudents: gradeSummaries[task.id].completedStudents, averageScore: gradeSummaries[task.id].averageLatestScore, highestScore: gradeSummaries[task.id].highestLatestScore, lowestScore: gradeSummaries[task.id].lowestLatestScore }} />}
                        {attempts[task.id]?.map((attempt) => (
                          <div key={attempt.id}>
                            <small>
                              {attempt.studentName} · intento{" "}
                              {attempt.attemptNumber} ·{" "}
                              {attempt.isCorrect ? "Correcto" : "Incorrecto"} ·
                              Puntaje: {attempt.score} · {attempt.answer}
                            </small>
                            <textarea
                              value={
                                feedbackDrafts[attempt.id] ??
                                attempt.teacherFeedback
                              }
                              onChange={(event) =>
                                setFeedbackDrafts((current) => ({
                                  ...current,
                                  [attempt.id]: event.target.value,
                                }))
                              }
                            />
                            {attempt.rubricScores?.length > 0 && (
                              <div className="record-detail">
                                <strong>Calificación por rúbrica</strong>
                                {attempt.rubricScores.map((rubricScore) => (
                                  <div
                                    className="inline-form"
                                    key={rubricScore.criterionId}
                                  >
                                    <label>
                                      {rubricScore.criterionName} (máx.{" "}
                                      {rubricScore.maximumScore})
                                      <input
                                        required
                                        min="0"
                                        max={rubricScore.maximumScore}
                                        step="0.01"
                                        type="number"
                                        value={
                                          rubricScoreDrafts[attempt.id]?.[
                                            rubricScore.criterionId
                                          ]?.score ?? String(rubricScore.score)
                                        }
                                        onChange={(event) =>
                                          setRubricScoreDrafts((current) => ({
                                            ...current,
                                            [attempt.id]: {
                                              ...current[attempt.id],
                                              [rubricScore.criterionId]: {
                                                score: event.target.value,
                                                feedback:
                                                  current[attempt.id]?.[
                                                    rubricScore.criterionId
                                                  ]?.feedback ??
                                                  rubricScore.feedback,
                                              },
                                            },
                                          }))
                                        }
                                      />
                                    </label>
                                    <label>
                                      Comentario del criterio
                                      <input
                                        value={
                                          rubricScoreDrafts[attempt.id]?.[
                                            rubricScore.criterionId
                                          ]?.feedback ?? rubricScore.feedback
                                        }
                                        onChange={(event) =>
                                          setRubricScoreDrafts((current) => ({
                                            ...current,
                                            [attempt.id]: {
                                              ...current[attempt.id],
                                              [rubricScore.criterionId]: {
                                                score:
                                                  current[attempt.id]?.[
                                                    rubricScore.criterionId
                                                  ]?.score ??
                                                  String(rubricScore.score),
                                                feedback: event.target.value,
                                              },
                                            },
                                          }))
                                        }
                                      />
                                    </label>
                                  </div>
                                ))}
                              </div>
                            )}
                            {attempt.initialFen && <button className="button button-small button-ghost" type="button" onClick={() => setAttemptReview(attempt)}>Revisar tablero</button>}
                            <button
                              className="button button-small button-ghost"
                              type="button"
                              onClick={() =>
                                void saveFeedback(
                                  session.id,
                                  task.id,
                                  attempt.id,
                                )
                              }
                            >
                              Guardar comentario
                            </button>
                          </div>
                        ))}
                      </div>
                    ))}
                    {tasks.length === 0 && (
                      <p>Aún no hay ejercicios asignados en esta sesión.</p>
                    )}
                  </section>
                )}
                {boards[session.id] && (
                  <section className={`record-detail teacher-classroom-main-panel teacher-classroom-board${!classroomOnly || (classroomPanels[session.id] ?? "board") === "board" ? " is-active" : ""}`}>
                  {!classroomOnly && <button className="button button-ghost button-small" type="button" disabled={session.status !== "Open" || synchronizingBoards[session.id] === true} onClick={() => void synchronizeClassroomBoard(session.id)}>
                    {synchronizingBoards[session.id] ? "Sincronizando…" : "Sincronizar"}
                  </button>}
                  {!classroomOnly && <button className="button button-ghost button-small" type="button" onClick={() => downloadClassroomBoardExport(boards[session.id], boardAnnotations[session.id])}>Exportar posición y anotaciones</button>}
                  <ClassroomChessBoard
                    key={`${session.id}:${selectedActivities[session.id] ?? "session-board"}`}
                    mode="classroom"
                    fen={boards[session.id].fen}
                    revision={boards[session.id].revision}
                    pgn={boards[session.id].pgn}
                    pgnSelectedPath={boards[session.id].pgnSelectedPath}
                    displayOrientation={boardVisualStates[session.id]?.flipped ? "b" : "w"}
                    displayFullScreen={boardVisualStates[session.id]?.fullScreen === true}
                    onOrientationChange={(value) => { void setBoardVisualState(session.id, { flipped: value === "b" }); }}
                    onFullScreenChange={(value) => { void setBoardVisualState(session.id, { fullScreen: value }); }}
                    lastMove={boards[session.id].lastMoveFrom && boards[session.id].lastMoveTo ? { from: boards[session.id].lastMoveFrom as import("chess.js").Square, to: boards[session.id].lastMoveTo as import("chess.js").Square } : null}
                    disabled={session.status !== "Open"}
                    whitePlayerName={boards[session.id].whiteControllerName ?? "Docente"}
                    whitePlayerDetail="Controla las piezas blancas"
                    blackPlayerName={boards[session.id].blackControllerName ?? "Docente"}
                    blackPlayerDetail="Controla las piezas negras"
                    controllableColors={exerciseRecordings[session.id]?.active ? ["w", "b"] : [
                      ...(boards[session.id].whiteControllerUserId === userId ? ["w" as const] : []),
                      ...(boards[session.id].blackControllerUserId === userId ? ["b" as const] : []),
                    ]}
                    onMove={(from, to, promotion, revision) =>
                      exerciseRecordingsRef.current[session.id]?.active
                        ? recordExerciseMove(session.id, from, to, promotion)
                        : moveBoard(session.id, from, to, promotion, revision)
                    }
                    onRecoverPosition={() => recoverBoardPosition(session.id)}
                    onLoadFen={(fen, revision) => loadBoardFen(session.id, fen, revision)}
                    onLoadPgn={(pgn, revision, selectedPath) => loadBoardPgn(session.id, pgn, revision, selectedPath)}
                    onSelectPgnNode={(nodePath, revision) => selectBoardPgnNode(session.id, nodePath, revision)}
                    annotations={boardAnnotations[session.id]}
                    onAddAnnotation={(annotation) => annotateBoard(session.id, annotation)}
                    onDeleteAnnotation={(annotationId, expectedRevision) => deleteBoardAnnotation(session.id, annotationId, expectedRevision)}
                    onClearAnnotations={(expectedRevision) => clearBoardAnnotations(session.id, expectedRevision)}
                    toolbarCommand={boardToolbarCommands[session.id]}
                    onPositionEditingChange={(editing) => setBoardEditingSessions((current) => current[session.id] === editing ? current : { ...current, [session.id]: editing })}
                    livePanelTargetId={classroomOnly ? `teacher-classroom-pgn-${session.id}` : undefined}
                  />
                  </section>
                )}
                </div>
              </article>
            );
          })}
          {sessions.length === 0 && <p>Aún no tienes aulas asignadas.</p>}
        </div>
      </div>
      {publishedResults && <ClassroomExerciseResultsDialog publication={publishedResults} onClose={() => setPublishedResults(null)} />}
      {publishedActivityRanking && <ClassroomActivityRankingDialog publication={publishedActivityRanking} onClose={() => setPublishedActivityRanking(null)} />}
      {attemptReview && <div className="teacher-attempt-review-backdrop" role="presentation">
        <section className="teacher-attempt-review" role="dialog" aria-modal="true" aria-labelledby="teacher-attempt-review-title">
          <header><div><h2 id="teacher-attempt-review-title">Revisión del intento</h2><small>{attemptReview.studentName} · intento {attemptReview.attemptNumber}</small></div><button type="button" aria-label="Cerrar revisión" onClick={() => setAttemptReview(null)}>×</button></header>
          <p>La navegación reconstruye la posición inicial y las jugadas validadas de esta entrega. El PGN y FEN asignados permanecen inmutables.</p>
          <ClassroomChessBoard title="Intento del alumno" readOnly mode="read" showSidePanel fen={attemptReviewFen(attemptReview)} revision={0} pgn={attemptReview.attemptPgn || null} />
          <details><summary>PGN asociado al ejercicio</summary><pre>{attemptReview.assignedExercisePgn}</pre></details>
          <details><summary>Posición del aula al asignar</summary><pre>{attemptReview.returnBoardFen}{attemptReview.returnBoardPgn ? `\n\n${attemptReview.returnBoardPgn}` : ""}</pre></details>
          <footer><button className="button button-ghost" type="button" onClick={() => setAttemptReview(null)}>Volver</button></footer>
        </section>
      </div>}
    </div>
  );
}
