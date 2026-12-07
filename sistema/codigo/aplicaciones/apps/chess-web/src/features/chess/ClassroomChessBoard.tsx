import { type Color, type PieceSymbol, type Square } from "chess.js";
import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import { faAngleLeft, faAngleRight, faAnglesLeft, faAnglesRight, faChartLine, faCompress, faCopy, faDownload, faExpand, faRotateLeft } from "@fortawesome/free-solid-svg-icons";
import { useEffect, useLayoutEffect, useMemo, useRef, useState } from "react";
import { createPortal } from "react-dom";
import { useAppSelector } from "../../app/hooks";
import { useFeedback } from "../../components/FeedbackDialog";
import { SharedChessBoard, type ChessBoardMode } from './SharedChessBoard';
import { ChessPromotionPicker } from './ChessPromotionPicker';
import { createChessPosition } from './chessNotation';
import { playChessBoardSound, prepareChessBoardSound } from './chessBoardSound';
import { replayKeyboardAction, replayPlyAfterKeyboardAction } from './replayKeyboard';
import { validateClassroomFen } from './classroomFen';
import { applyClassroomEditorSquare, buildClassroomEditorFen, clearClassroomEditorPosition, readClassroomEditorConfig, restoreClassroomEditorPosition, validateClassroomEditorKings, type ClassroomEditorConfig, type ClassroomEditorPiece } from './classroomPositionEditor';
import { appendClassroomPgnVariation, classroomPgnFilename, deleteClassroomPgnVariation, exportClassroomPgn, findClassroomPgnNode, navigateClassroomPgnNode, parseClassroomPgn, promoteClassroomPgnVariation, type ClassroomPgnNavigationDirection, type ClassroomPgnNode } from './classroomPgn';
import { ClassroomAnalysisPanel } from './ClassroomAnalysisPanel';
import { gameMoveProblemFrom } from './gameMoveProblem';
import type { UserPreferences } from '../auth/preferences';

export type ClassroomClientMoveResult = {
  fen: string;
  revision: number;
  pgn?: string | null;
  accepted?: boolean;
  intermediateFen?: string;
  moves?: string[];
  replyDelayMs?: number;
  lastMove?: { from: string; to: string };
};

type Props = {
  fen: string;
  revision: number;
  /** Durable PGN loaded for this board, including headers and RAV variations. */
  pgn?: string | null;
  pgnSelectedPath?: string | null;
  /** Variant-specific interaction remains server-authoritative. */
  variant?: string;
  disabled?: boolean;
  readOnly?: boolean;
  title?: string;
  /** Labels around the board. Game viewers supply persisted player names. */
  whitePlayerName?: string;
  whitePlayerDetail?: string;
  whitePlayerClock?: string;
  whitePlayerAvatarUrl?: string;
  blackPlayerName?: string;
  blackPlayerDetail?: string;
  blackPlayerClock?: string;
  blackPlayerAvatarUrl?: string;
  /** Exposes the authoritative game-clock state without mixing it into player metadata. */
  playerClockStatus?: "running" | "paused" | "stopped";
  /** Highlights the participant whose clock and turn are active. */
  activePlayerColor?: Color | null;
  /** Identifies the viewing player for legacy own-piece last-move coloring. */
  playerColor?: Color | null;
  /** Optional private-game projection used to reproduce the rival's visual half. */
  opponentPreferences?: UserPreferences;
  opponentColor?: Color | null;
  /** Classroom colors this viewer may move. Omitted means both colors. */
  controllableColors?: Color[];
  /** Parent-projected latest move, used by read-only/live game viewers. */
  lastMove?: { from: Square; to: Square } | null;
  /** Spectators must not expose classroom configuration or position controls. */
  showSidePanel?: boolean;
  /** Moves the legacy PGN navigator into the classroom live bar without duplicating board state. */
  livePanelTargetId?: string;
  /** Allows a composed workspace to own its visible orientation. */
  displayOrientation?: Color;
  displayFullScreen?: boolean;
  onOrientationChange?: (orientation: Color) => void;
  onFullScreenChange?: (fullScreen: boolean) => void;
  mode?: ChessBoardMode;
  onMove?: (
    from: string,
    to: string,
    promotion: string | undefined,
    revision: number,
  ) => Promise<{ fen: string; revision: number; pgn?: string | null }>;
  /** Recovers the durable shared position after a rejected or stale move. */
  onRecoverPosition?: () => Promise<{ fen: string; revision: number; pgn?: string | null }>;
  /** Legacy classroom FEN tool. Only teachers/backoffice receive this command. */
  onLoadFen?: (fen: string, revision: number) => Promise<{ fen: string; revision: number; pgn?: string | null }>;
  /** Legacy classroom PGN file tool. Only teachers/backoffice receive this command. */
  onLoadPgn?: (pgn: string, revision: number, selectedPath?: string) => Promise<{ fen: string; revision: number; pgn?: string | null; pgnSelectedPath?: string | null; pgnMainlineMoveCount?: number; pgnVariationCount?: number }>;
  /** Selects a durable node and broadcasts the resulting position to the classroom. */
  onSelectPgnNode?: (nodePath: string, revision: number) => Promise<{ fen: string; revision: number; pgn?: string | null; pgnSelectedPath?: string | null }>;
  onClientMove?: (
    from: string,
    to: string,
    promotion: string | undefined,
    revision: number,
    currentFen: string,
  ) => Promise<ClassroomClientMoveResult>;
  onPositionChange?: (position: { fen: string; moves: string[] }) => void;
  /** A game page may collect a future premove while the rival owns the turn. */
  premoveEnabled?: boolean;
  premove?: { from: Square; to: Square } | null;
  premoveOrigin?: Square | null;
  onPremoveIntent?: (from: Square, to: Square, promotion?: PieceSymbol) => void;
  onPremoveCancel?: (from: Square) => void;
  annotations?: ClassroomBoardAnnotations;
  onAddAnnotation?: (annotation: { kind: "Arrow" | "Square"; fromSquare: string; toSquare?: string; color: string; expectedRevision: number }) => Promise<ClassroomBoardAnnotations>;
  onDeleteAnnotation?: (annotationId: string, expectedRevision: number) => Promise<ClassroomBoardAnnotations>;
  onClearAnnotations?: (expectedRevision: number) => Promise<ClassroomBoardAnnotations>;
  /** Allows the legacy classroom footer to drive the same board tools without duplicating them. */
  toolbarCommand?: ClassroomBoardToolbarCommand | null;
  onPositionEditingChange?: (editing: boolean) => void;
};

export type ClassroomBoardAnnotation = { id: string; kind: "Arrow" | "Square"; fromSquare: string; toSquare?: string | null; color: string };
export type ClassroomBoardAnnotations = { classroomSessionId: string; revision: number; annotations: ClassroomBoardAnnotation[] };
export type ClassroomBoardToolbarAction = "fullScreen" | "rotate" | "loadPgn" | "loadFen" | "analysis" | "startEdit" | "eraser" | "clear" | "restore" | "configure" | "finishEdit";
export type ClassroomBoardToolbarCommand = { id: number; action: ClassroomBoardToolbarAction };

type PendingPromotion = { from: Square; to: Square; color: Color; isPremove?: boolean };

function ClassroomPgnBranch({ node, selectedPath, mainline, onSelect, onContext }: { node: ClassroomPgnNode; selectedPath: string; mainline: boolean; onSelect: (node: ClassroomPgnNode) => void; onContext?: (event: React.MouseEvent, node: ClassroomPgnNode) => void }) {
  return <li className={mainline ? 'is-mainline' : 'is-variation'}>
    <button type="button" className={node.path === selectedPath ? 'is-current' : undefined} onClick={() => onSelect(node)} onContextMenu={onContext ? (event) => onContext(event, node) : undefined}>
      <small>{node.plyIndex % 2 ? `${Math.ceil(node.plyIndex / 2)}.` : `${node.plyIndex / 2}...`}</small> {node.san}
    </button>
    {node.children.length > 0 && <ol>{node.children.map((child, index) => <ClassroomPgnBranch key={child.path} node={child} selectedPath={selectedPath} mainline={mainline && index === 0} onSelect={onSelect} onContext={onContext} />)}</ol>}
  </li>
}

/** chess.js deliberately models orthodox castling only. For Chess960 it still renders
 * and validates ordinary moves; these two server-authoritative targets unblock the
 * different king starting files without teaching the client to decide legality. */
function chess960CastlingTargets(fen: string, game: { get(square: Square): { type: string; color: Color } | undefined; turn(): Color }, from: string): Square[] {
  const fields = fen.split(" ");
  const rights = fields[2] ?? "-";
  const side = game.turn();
  const rank = side === "w" ? "1" : "8";
  const king = game.get(from as Square);
  if (!king || king.type !== "k" || king.color !== side || !from.endsWith(rank)) return [];
  const targets: Square[] = [];
  if (rights.includes(side === "w" ? "K" : "k")) targets.push(`g${rank}` as Square);
  if (rights.includes(side === "w" ? "Q" : "q")) targets.push(`c${rank}` as Square);
  return targets;
}

export function ClassroomChessBoard({
  fen,
  revision,
  pgn = null,
  pgnSelectedPath = null,
  variant = "standard",
  disabled = false,
  readOnly = false,
  title = "Tablero de aula",
  whitePlayerName = "Blancas",
  whitePlayerDetail,
  whitePlayerClock,
  whitePlayerAvatarUrl,
  blackPlayerName = "Negras",
  blackPlayerDetail,
  blackPlayerClock,
  blackPlayerAvatarUrl,
  playerClockStatus = "stopped",
  activePlayerColor = null,
  playerColor = null,
  opponentPreferences,
  opponentColor = null,
  controllableColors,
  lastMove: projectedLastMove = null,
  showSidePanel = true,
  livePanelTargetId,
  displayOrientation,
  displayFullScreen,
  onOrientationChange,
  onFullScreenChange,
  mode,
  onMove,
  onRecoverPosition,
  onLoadFen,
  onLoadPgn,
  onSelectPgnNode,
  onClientMove,
  onPositionChange,
  premoveEnabled = false,
  premove = null,
  premoveOrigin = null,
  onPremoveIntent,
  onPremoveCancel,
  annotations,
  onAddAnnotation,
  onDeleteAnnotation,
  onClearAnnotations,
  toolbarCommand = null,
  onPositionEditingChange,
}: Props) {
  const feedback = useFeedback();
  const preferredOrientation = useAppSelector((state) => state.auth.preferences.boardOrientation === "Black" ? "b" : "w");
  const autoQueenPromotion = useAppSelector((state) => state.auth.preferences.autoQueenPromotion === true);
  const [game, setGame] = useState(() => createChessPosition(fen));
  const [selected, setSelected] = useState<Square | null>(null);
  const [orientation, setOrientation] = useState<Color>(displayOrientation ?? preferredOrientation);
  const [fullScreen, setFullScreen] = useState(displayFullScreen ?? false);
  const [analysisEnabled, setAnalysisEnabled] = useState(false);
  const [currentRevision, setCurrentRevision] = useState(revision);
  const currentRevisionRef = useRef(revision);
  const [submitting, setSubmitting] = useState(false);
  const [pendingPromotion, setPendingPromotion] = useState<PendingPromotion | null>(null);
  const [annotationMode, setAnnotationMode] = useState<"Arrow" | "Square" | null>(null);
  const [annotationColor, setAnnotationColor] = useState("red");
  const [annotationStart, setAnnotationStart] = useState<Square | null>(null);
  const [, setMoves] = useState<string[]>([]);
  const [positionHistory, setPositionHistory] = useState<string[]>(() => [fen]);
  const [historyPly, setHistoryPly] = useState(0);
  const historyPlyRef = useRef(0);
  const [lastMove, setLastMove] = useState<{ from: Square; to: Square } | null>(projectedLastMove);
  const [fenDialogOpen, setFenDialogOpen] = useState(false);
  const [fenInput, setFenInput] = useState(fen);
  const [positionEditing, setPositionEditing] = useState(false);
  const [editorPiece, setEditorPiece] = useState<ClassroomEditorPiece | null>(null);
  const [editorDeleteMode, setEditorDeleteMode] = useState(false);
  const [editorConfigOpen, setEditorConfigOpen] = useState(false);
  const [editorConfig, setEditorConfig] = useState<ClassroomEditorConfig>(() => readClassroomEditorConfig(fen));
  const [editorConfigDraft, setEditorConfigDraft] = useState<ClassroomEditorConfig>(() => readClassroomEditorConfig(fen));
  const [currentPgn, setCurrentPgn] = useState<string | null>(pgn);
  const [livePanelTarget, setLivePanelTarget] = useState<HTMLElement | null>(null);
  const [selectedPgnPath, setSelectedPgnPath] = useState<string>('root');
  const [pgnContextMenu, setPgnContextMenu] = useState<{ path: string; x: number; y: number } | null>(null);
  const pgnContextMenuRef = useRef<HTMLDivElement>(null);
  const pgnFileRef = useRef<HTMLInputElement>(null);
  const isClassroomMode = (mode ?? (readOnly ? 'read' : 'classroom')) === 'classroom';
  const canControlColor = (color: Color) => !controllableColors || controllableColors.includes(color);
  const isClassroomReplay = isClassroomMode && positionHistory.length > 1;
  const isReviewingHistory = isClassroomReplay && historyPly < positionHistory.length - 1;
  const playerBand = (color: Color, bottom: boolean) => {
    const isWhite = color === 'w';
    const name = isWhite ? whitePlayerName : blackPlayerName;
    const detail = isWhite ? whitePlayerDetail : blackPlayerDetail;
    const clock = isWhite ? whitePlayerClock : blackPlayerClock;
    const avatarUrl = isWhite ? whitePlayerAvatarUrl : blackPlayerAvatarUrl;
    const isActive = activePlayerColor === color;
    const isSelf = playerColor === color;
    return <div className={`practice-player${bottom ? ' bottom' : ''}${isActive ? ' is-active' : ''}${isSelf ? ' is-self' : ''}`} data-player-color={color === 'w' ? 'white' : 'black'} data-player-position={bottom ? 'bottom' : 'top'} aria-label={`${name} · ${isWhite ? 'Blancas' : 'Negras'}${isActive ? ' · turno activo' : ''}${isSelf ? ' · tú' : ''}`}>
      {avatarUrl ? <img className="practice-avatar practice-avatar-image" src={avatarUrl} alt="" /> : <span className="practice-avatar" aria-hidden="true">{isWhite ? '♔' : '♚'}</span>}
      <div className="practice-player-identity"><strong>{name}</strong><small>{detail ?? (isWhite ? readOnly ? 'Visualización del aula' : 'Selecciona una pieza y su destino' : title)}</small></div>
      {clock ? <span
        className={`practice-player-clock${isActive ? ' is-active' : ''}${playerClockStatus === 'paused' ? ' is-paused' : ''}`}
        data-testid={`player-clock-${isWhite ? 'white' : 'black'}`}
        data-clock-status={playerClockStatus}
        aria-label={`Reloj de ${name}: ${clock}${playerClockStatus === 'paused' ? ', pausado' : ''}`}
        aria-live={isActive && playerClockStatus === 'running' ? 'off' : undefined}
      >{clock}</span> : isActive && <span className="practice-player-turn" aria-hidden="true">Turno</span>}
    </div>;
  };
  useLayoutEffect(() => {
    setLivePanelTarget(livePanelTargetId ? document.getElementById(livePanelTargetId) : null);
  }, [livePanelTargetId]);
  useEffect(() => { historyPlyRef.current = historyPly; }, [historyPly]);
  useEffect(() => {
    if (positionEditing) return;
    setGame(createChessPosition(fen));
    setSelected(null);
    setPendingPromotion(null);
    currentRevisionRef.current = revision;
    setCurrentRevision(revision);
    setCurrentPgn(pgn);
    let importedPgn: ReturnType<typeof parseClassroomPgn> | null = null;
    try { importedPgn = pgn?.trim() ? parseClassroomPgn(pgn) : null; } catch { importedPgn = null; }
    setMoves(importedPgn?.mainlineMoves ?? []);
    setSelectedPgnPath(importedPgn && findClassroomPgnNode(importedPgn.tree, pgnSelectedPath ?? '') ? pgnSelectedPath! : importedPgn?.selectedPath ?? 'root');
    setLastMove(projectedLastMove);
    setPositionHistory((current) => {
      if (importedPgn) {
        setHistoryPly(importedPgn.mainlineFens.length - 1);
        return importedPgn.mainlineFens;
      }
      if (current[current.length - 1] === fen) return current;
      const next = [...current, fen];
      if (historyPlyRef.current === current.length - 1) setHistoryPly(next.length - 1);
      return next;
    });
  }, [fen, pgn, pgnSelectedPath, positionEditing, projectedLastMove?.from, projectedLastMove?.to, revision]);
  const parsedPgn = useMemo(() => {
    try { return currentPgn?.trim() ? parseClassroomPgn(currentPgn) : null; } catch { return null; }
  }, [currentPgn]);
  const selectedPgnNode = useMemo(
    () => parsedPgn ? findClassroomPgnNode(parsedPgn.tree, selectedPgnPath) ?? parsedPgn.tree : null,
    [parsedPgn, selectedPgnPath],
  );
  useEffect(() => {
    if (!pgnContextMenu) return;
    const close = () => setPgnContextMenu(null);
    document.addEventListener('click', close);
    return () => document.removeEventListener('click', close);
  }, [pgnContextMenu]);
  useLayoutEffect(() => {
    if (!pgnContextMenu || !pgnContextMenuRef.current) return;
    const box = pgnContextMenuRef.current.getBoundingClientRect();
    const x = Math.max(8, Math.min(pgnContextMenu.x, window.innerWidth - box.width - 8));
    const y = Math.max(8, Math.min(pgnContextMenu.y, window.innerHeight - box.height - 8));
    if (x !== pgnContextMenu.x || y !== pgnContextMenu.y) setPgnContextMenu({ ...pgnContextMenu, x, y });
  }, [pgnContextMenu]);
  useEffect(() => setOrientation(displayOrientation ?? preferredOrientation), [displayOrientation, preferredOrientation]);
  useEffect(() => { if (displayFullScreen !== undefined) setFullScreen(displayFullScreen); }, [displayFullScreen]);
  useEffect(() => { if (readOnly || !isClassroomMode || disabled) setAnalysisEnabled(false); }, [disabled, isClassroomMode, readOnly]);
  const toggleOrientation = () => {
    const next = orientation === 'w' ? 'b' : 'w';
    setOrientation(next);
    onOrientationChange?.(next);
  };
  const toggleFullScreen = () => {
    const next = !fullScreen;
    setFullScreen(next);
    onFullScreenChange?.(next);
  };
  useEffect(() => {
    if (!fenDialogOpen) return;
    const close = (event: KeyboardEvent) => { if (event.key === 'Escape' && !submitting) setFenDialogOpen(false); };
    document.addEventListener('keydown', close);
    return () => document.removeEventListener('keydown', close);
  }, [fenDialogOpen, submitting]);
  const chess960Targets = selected && variant.toLowerCase() === "chess960"
    ? chess960CastlingTargets(fen, game, selected)
    : [];
  const targets = selected && !premoveEnabled
    ? new Set(
        [...game.moves({ square: selected, verbose: true }).map((move) => move.to), ...chess960Targets],
      )
    : new Set<Square>();
  const submitMove = async (from: Square, to: Square, promotion?: PieceSymbol) => {
    prepareChessBoardSound();
    setSubmitting(true);
    try {
      const isChess960Castle = variant.toLowerCase() === "chess960" && chess960CastlingTargets(fen, game, from).includes(to);
      const preview = createChessPosition(game.fen());
      const applied = isChess960Castle ? null : preview.move({ from, to, promotion });
      if (parsedPgn && onLoadPgn && applied && selectedPgnPath !== parsedPgn.selectedPath) {
        const edited = appendClassroomPgnVariation(currentPgn!, selectedPgnPath, applied.san, preview.fen());
        const result = await onLoadPgn(edited.pgn, currentRevisionRef.current, edited.selectedPath);
        const durable = parseClassroomPgn(result.pgn?.trim() ? result.pgn : edited.pgn);
        const durablePath = result.pgnSelectedPath ?? edited.selectedPath;
        const durableNode = findClassroomPgnNode(durable.tree, durablePath);
        if (!durableNode || durableNode.fen !== result.fen) throw new Error('La variante confirmada no coincide con el tablero.');
        setGame(createChessPosition(result.fen)); setCurrentPgn(result.pgn?.trim() ? result.pgn : edited.pgn); setSelectedPgnPath(durablePath);
        currentRevisionRef.current = result.revision; setCurrentRevision(result.revision); setPositionHistory(durable.mainlineFens); setHistoryPly(durable.mainlineFens.length - 1);
        setMoves(durable.mainlineMoves); setLastMove({ from, to }); setSelected(null); setPendingPromotion(null); playChessBoardSound(applied.captured ? 'capture' : 'move');
        return;
      }
      const result: ClassroomClientMoveResult = onClientMove
        ? await onClientMove(from, to, promotion, currentRevisionRef.current, game.fen())
        : await onMove!(from, to, promotion, currentRevisionRef.current);
      if (result.accepted === false) {
        setSelected(null);
        setPendingPromotion(null);
        return;
      }
      const notation = applied ? `${applied.from}${applied.to}${applied.promotion ?? ""}` : `${from}${to}`;
      const emittedMoves = result.moves?.length ? result.moves : [notation];
      if (result.intermediateFen && emittedMoves.length > 1) {
        setGame(createChessPosition(result.intermediateFen));
        setPositionHistory((current) => [...current, result.intermediateFen!]);
        playChessBoardSound(applied?.captured ? 'capture' : 'move');
        setMoves((current) => {
          const next = [...current, emittedMoves[0]];
          onPositionChange?.({ fen: result.intermediateFen!, moves: next });
          return next;
        });
        setLastMove({ from, to });
        setSelected(null);
        setPendingPromotion(null);
        await new Promise((resolve) => window.setTimeout(resolve, result.replyDelayMs ?? 800));
      }
      setGame(createChessPosition(result.fen));
      currentRevisionRef.current = result.revision;
      setCurrentRevision(result.revision);
      if (result.pgn !== undefined) setCurrentPgn(result.pgn);
      if (result.pgn) {
        const nextPgn = parseClassroomPgn(result.pgn);
        setSelectedPgnPath(nextPgn.selectedPath);
      }
      setPositionHistory((current) => {
        const next = [...current, result.fen];
        setHistoryPly(next.length - 1);
        return next;
      });
      if (!result.intermediateFen || emittedMoves.length === 1) playChessBoardSound(applied?.captured ? 'capture' : 'move');
      else playChessBoardSound('move');
      setMoves((current) => {
        const next = result.intermediateFen && emittedMoves.length > 1
          ? [...current, ...emittedMoves.slice(1)]
          : [...current, ...emittedMoves];
        onPositionChange?.({ fen: result.fen, moves: next });
        return next;
      });
      setLastMove(result.lastMove ? { from: result.lastMove.from as Square, to: result.lastMove.to as Square } : { from, to });
      setSelected(null);
      setPendingPromotion(null);
    } catch (error) {
      const problem = gameMoveProblemFrom(error);
      if (onRecoverPosition) {
        try {
          const recovered = await onRecoverPosition();
          if (recovered.revision >= currentRevisionRef.current) {
            setGame(createChessPosition(recovered.fen));
            currentRevisionRef.current = recovered.revision;
            setCurrentRevision(recovered.revision);
            if (recovered.pgn !== undefined) setCurrentPgn(recovered.pgn);
            setPositionHistory([recovered.fen]);
            setHistoryPly(0);
          }
          setSelected(null);
          setPendingPromotion(null);
          setLastMove(null);
          setMoves([]);
          feedback.info(
            problem.kind === 'synchronization' || problem.kind === 'turn' ? problem.title : "Tablero sincronizado",
            `${problem.message} La jugada fue descartada y se recuperó la posición compartida más reciente.`,
          );
          return;
        } catch {
          // Preserve the original failure below when the authoritative snapshot is unavailable.
        }
      }
      feedback.error(problem.title, problem.message);
    } finally {
      setSubmitting(false);
    }
  };
  const cancelPromotion = () => {
    setPendingPromotion(null);
    setSelected(null);
  };
  const moveFromIntent = (from: Square, to: Square) => {
    if (disabled || readOnly || submitting || pendingPromotion || annotationMode || (!onMove && !onClientMove)) return;
    const moving = game.get(from);
    if (!moving || moving.color !== game.turn() || !canControlColor(moving.color)) return;
    const legal = game.moves({ square: from, verbose: true }).some((move) => move.to === to) || (variant.toLowerCase() === "chess960" && chess960CastlingTargets(fen, game, from).includes(to));
    if (!legal) return;
    if (moving.type === "p" && (to.endsWith("1") || to.endsWith("8"))) {
      if (autoQueenPromotion) return submitMove(from, to, "q");
      setSelected(from);
      setPendingPromotion({ from, to, color: moving.color });
      return;
    }
    return submitMove(from, to);
  };
  const queuePremoveIntent = (from: Square, to: Square) => {
    if (!premoveEnabled || !onPremoveIntent || disabled || submitting || pendingPromotion || annotationMode || from === to) return;
    const moving = game.get(from);
    if (!moving || moving.color !== playerColor) return;
    // A premove must remember the chosen promotion before it enters the queue.
    // It intentionally does not use the immediate-move auto-queen preference.
    if (moving.type === "p" && (to.endsWith("1") || to.endsWith("8"))) {
      setSelected(from);
      setPendingPromotion({ from, to, color: moving.color, isPremove: true });
      return;
    }
    onPremoveIntent(from, to);
    setSelected(null);
  };
  const select = async (square: Square) => {
    const collectingPremove = premoveEnabled && Boolean(onPremoveIntent) && !annotationMode;
    if (disabled || (readOnly && !collectingPremove) || submitting || pendingPromotion || (!collectingPremove && !onMove && !onClientMove && !onAddAnnotation)) return;
    if (collectingPremove) {
      const target = game.get(square);
      if (!selected) {
        if (target?.color === playerColor) setSelected(square);
        return;
      }
      if (selected === square) { setSelected(null); return; }
      queuePremoveIntent(selected, square);
      return;
    }
    if (annotationMode && onAddAnnotation) {
      if (annotationMode === "Square") {
        setSubmitting(true);
        try { await onAddAnnotation({ kind: "Square", fromSquare: square, color: annotationColor, expectedRevision: annotations?.revision ?? 0 }); setAnnotationMode(null); }
        catch { feedback.error("No se pudo guardar la anotación", "Actualiza el aula e inténtalo nuevamente."); }
        finally { setSubmitting(false); }
        return;
      }
      if (!annotationStart) { setAnnotationStart(square); return; }
      if (annotationStart === square) { setAnnotationStart(null); return; }
      setSubmitting(true);
      try { await onAddAnnotation({ kind: "Arrow", fromSquare: annotationStart, toSquare: square, color: annotationColor, expectedRevision: annotations?.revision ?? 0 }); setAnnotationStart(null); setAnnotationMode(null); }
      catch { feedback.error("No se pudo guardar la anotación", "Actualiza el aula e inténtalo nuevamente."); }
      finally { setSubmitting(false); }
      return;
    }
    const target = game.get(square);
    if (!selected) {
      if (target?.color === game.turn() && canControlColor(target.color)) setSelected(square);
      return;
    }
    if (selected === square) {
      setSelected(null);
      return;
    }
    if (target?.color === game.turn() && canControlColor(target.color)) {
      setSelected(square);
      return;
    }
    if (!targets.has(square)) return;
    const moving = game.get(selected);
    const from = selected;
    if (moving?.type === "p" && (square.endsWith("1") || square.endsWith("8"))) {
      if (autoQueenPromotion) { await submitMove(from, square, "q"); return; }
      setPendingPromotion({ from, to: square, color: moving.color });
      return;
    }
    await submitMove(from, square);
  };
  const deleteAnnotation = async (annotationId: string) => {
    if (!onDeleteAnnotation) return;
    setSubmitting(true);
    try { await onDeleteAnnotation(annotationId, annotations?.revision ?? 0); }
    catch { feedback.error("No se pudo eliminar la anotación", "Actualiza el aula e inténtalo nuevamente."); }
    finally { setSubmitting(false); }
  };
  const clearAnnotations = async () => {
    if (!onClearAnnotations) return;
    setSubmitting(true);
    try { await onClearAnnotations(annotations?.revision ?? 0); }
    catch { feedback.error("No se pudieron limpiar las anotaciones", "Actualiza el aula e inténtalo nuevamente."); }
    finally { setSubmitting(false); }
  };

  const clearTransientAnnotations = async () => {
    if (!onClearAnnotations || readOnly || disabled || submitting || !annotations?.annotations.some((annotation) => annotation.color !== 'gold')) return;
    try { await onClearAnnotations(annotations.revision); }
    catch { feedback.error("No se pudieron limpiar las anotaciones", "Actualiza el aula e inténtalo nuevamente."); }
  };
  const addAnnotation = async (annotation: { kind: "Arrow" | "Square"; fromSquare: string; toSquare?: string; color: string }) => {
    if (!onAddAnnotation || submitting || disabled || readOnly) return;
    setSubmitting(true);
    try { await onAddAnnotation({ ...annotation, expectedRevision: annotations?.revision ?? 0 }); }
    catch { feedback.error("No se pudo guardar la anotación", "Actualiza el aula e inténtalo nuevamente."); }
    finally { setSubmitting(false); }
  };
  const openFenDialog = () => { setFenInput(game.fen()); setFenDialogOpen(true); };
  const restoreFenInput = () => { setFenInput(game.fen()); feedback.info('FEN', 'FEN restaurado'); };
  const copyFenInput = async () => {
    if (!fenInput.trim()) { feedback.validation('FEN', 'No hay FEN para copiar'); return; }
    try {
      await navigator.clipboard.writeText(fenInput);
      feedback.info('FEN', 'FEN copiado');
    } catch {
      feedback.error('No se pudo copiar el FEN', 'Selecciona el contenido del campo y cópialo manualmente.');
    }
  };
  const loadFen = async () => {
    if (!onLoadFen || submitting) return;
    const validation = validateClassroomFen(fenInput);
    if (!validation.ok) { feedback.validation('FEN inválido', validation.message); return; }
    try { createChessPosition(validation.fen); }
    catch { feedback.validation('FEN inválido', 'El FEN no representa una posición de ajedrez válida.'); return; }
    setSubmitting(true);
    try {
      const result = await onLoadFen(validation.fen, currentRevisionRef.current);
      setGame(createChessPosition(result.fen));
      currentRevisionRef.current = result.revision;
      setCurrentRevision(result.revision);
      setSelected(null);
      setPendingPromotion(null);
      setMoves([]);
      setCurrentPgn(result.pgn ?? null);
      setLastMove(null);
      setPositionHistory([result.fen]);
      setHistoryPly(0);
      onPositionChange?.({ fen: result.fen, moves: [] });
      setFenDialogOpen(false);
      feedback.success('FEN', 'FEN cargado correctamente');
    } catch {
      feedback.error('No se pudo cargar el FEN', 'Verifica el texto ingresado o recupera la posición compartida más reciente.');
    } finally { setSubmitting(false); }
  };
  const beginPositionEdit = () => {
    const initialConfig = readClassroomEditorConfig(game.fen());
    setEditorConfig(initialConfig);
    setEditorConfigDraft(initialConfig);
    setEditorPiece(null);
    setEditorDeleteMode(false);
    setSelected(null);
    setAnnotationMode(null);
    setPositionEditing(true);
  };
  const selectEditorPiece = (piece: ClassroomEditorPiece) => {
    setEditorDeleteMode(false);
    setEditorPiece((current) => current?.color === piece.color && current.type === piece.type ? null : piece);
  };
  const editPositionSquare = (square: Square) => {
    if (!positionEditing || submitting) return;
    const result = applyClassroomEditorSquare(game, square, editorPiece, editorDeleteMode);
    if (result.error) { feedback.validation('Editar posición', result.error); return; }
    setGame(result.position);
  };
  const clearEditor = () => {
    setGame(clearClassroomEditorPosition(editorConfig));
    setEditorPiece(null);
    setEditorDeleteMode(false);
  };
  const restoreEditor = () => {
    const restored = restoreClassroomEditorPosition();
    setGame(restored.position);
    setEditorConfig(restored.config);
    setEditorPiece(null);
    setEditorDeleteMode(false);
  };
  const finishPositionEdit = async () => {
    if (!onLoadFen || submitting) return;
    const kingError = validateClassroomEditorKings(game);
    if (kingError) { feedback.validation('Editar posición', kingError); return; }
    const editedFen = buildClassroomEditorFen(game, editorConfig);
    setSubmitting(true);
    try {
      const result = await onLoadFen(editedFen, currentRevisionRef.current);
      setGame(createChessPosition(result.fen));
      currentRevisionRef.current = result.revision;
      setCurrentRevision(result.revision);
      setSelected(null);
      setPendingPromotion(null);
      setMoves([]);
      setCurrentPgn(result.pgn ?? null);
      setLastMove(null);
      setPositionHistory([result.fen]);
      setHistoryPly(0);
      setPositionEditing(false);
      setEditorPiece(null);
      setEditorDeleteMode(false);
      onPositionChange?.({ fen: result.fen, moves: [] });
      feedback.success('Editar posición', 'Posición publicada correctamente');
    } catch {
      feedback.error('No se pudo publicar la posición', 'Recupera la posición compartida más reciente e inténtalo nuevamente.');
    } finally { setSubmitting(false); }
  };
  useEffect(() => { onPositionEditingChange?.(positionEditing); }, [onPositionEditingChange, positionEditing]);
  useEffect(() => {
    if (!toolbarCommand) return;
    switch (toolbarCommand.action) {
      case "fullScreen": toggleFullScreen(); break;
      case "rotate": toggleOrientation(); break;
      case "loadPgn": pgnFileRef.current?.click(); break;
      case "loadFen": openFenDialog(); break;
      case "analysis": setAnalysisEnabled((value) => !value); break;
      case "startEdit": beginPositionEdit(); break;
      case "eraser": setEditorDeleteMode((value) => !value); setEditorPiece(null); break;
      case "clear": clearEditor(); break;
      case "restore": restoreEditor(); break;
      case "configure": setEditorConfigDraft(editorConfig); setEditorConfigOpen(true); break;
      case "finishEdit": void finishPositionEdit(); break;
    }
  // The monotonically increasing command id intentionally makes repeated actions observable.
  // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [toolbarCommand?.id]);
  const loadPgnFile = async (file: File | null) => {
    if (!onLoadPgn || !file || submitting) return;
    try {
      const content = await file.text();
      const parsed = parseClassroomPgn(content);
      setSubmitting(true);
      const result = await onLoadPgn(parsed.pgn, currentRevisionRef.current, parsed.selectedPath);
      const durable = parseClassroomPgn(result.pgn?.trim() ? result.pgn : parsed.pgn);
      const durablePath = result.pgnSelectedPath ?? parsed.selectedPath;
      const durableNode = findClassroomPgnNode(durable.tree, durablePath);
      if (!durableNode || durableNode.fen !== result.fen) throw new Error('La posición seleccionada no coincide con el PGN confirmado.');
      setGame(createChessPosition(result.fen));
      currentRevisionRef.current = result.revision;
      setCurrentRevision(result.revision);
      setSelected(null);
      setPendingPromotion(null);
      setMoves(durable.mainlineMoves);
      setCurrentPgn(result.pgn?.trim() ? result.pgn : parsed.pgn);
      setSelectedPgnPath(durablePath);
      setLastMove(null);
      setPositionHistory(durable.mainlineFens);
      setHistoryPly(durable.mainlineFens.length - 1);
      onPositionChange?.({ fen: result.fen, moves: durable.mainlineMoves });
      feedback.success('PGN', `PGN cargado correctamente: ${durable.mainlineMoves.length} jugadas y ${durable.variationCount} variantes.`);
    } catch (error) {
      feedback.error('No se pudo cargar el PGN', error instanceof Error ? error.message : 'Verifica el archivo seleccionado.');
    } finally {
      if (pgnFileRef.current) pgnFileRef.current.value = '';
      setSubmitting(false);
    }
  };
  const selectPgnNode = async (node: ClassroomPgnNode) => {
    if (submitting || disabled || node.path === selectedPgnPath) return;
    setSubmitting(true);
    try {
      if (onSelectPgnNode) {
        const result = await onSelectPgnNode(node.path, currentRevisionRef.current);
        currentRevisionRef.current = result.revision; setCurrentRevision(result.revision); setGame(createChessPosition(result.fen)); setCurrentPgn(result.pgn ?? currentPgn); setSelectedPgnPath(result.pgnSelectedPath ?? node.path);
      } else {
        setGame(createChessPosition(node.fen)); setSelectedPgnPath(node.path);
      }
      setSelected(null); setPendingPromotion(null); setLastMove(null);
    } catch { feedback.error('No se pudo seleccionar la jugada', 'El árbol cambió; recupera la posición compartida.'); }
    finally { setSubmitting(false); }
  };
  const mutatePgnTree = async (action: 'promote' | 'delete', path: string) => {
    if (!currentPgn || !onLoadPgn || submitting) return;
    if (action === 'delete' && !await feedback.confirm('Eliminar variante', '¿Estás seguro de eliminar esta variante?', { confirmLabel: 'Eliminar', cancelLabel: 'Cancelar' })) return;
    setSubmitting(true);
    try {
      const edited = action === 'promote' ? promoteClassroomPgnVariation(currentPgn, path) : deleteClassroomPgnVariation(currentPgn, path);
      const result = await onLoadPgn(edited.pgn, currentRevisionRef.current, edited.selectedPath);
      setCurrentPgn(result.pgn?.trim() ? result.pgn : edited.pgn); setSelectedPgnPath(result.pgnSelectedPath ?? edited.selectedPath); setGame(createChessPosition(result.fen)); currentRevisionRef.current = result.revision; setCurrentRevision(result.revision); setLastMove(null);
    } catch { feedback.error('No se pudo modificar la variante', 'El árbol cambió; recupera la posición compartida.'); }
    finally { setSubmitting(false); setPgnContextMenu(null); }
  };
  const navigatePgn = (direction: ClassroomPgnNavigationDirection) => {
    if (!parsedPgn || disabled || submitting) return;
    const target = navigateClassroomPgnNode(parsedPgn.tree, selectedPgnPath, direction);
    if (target.path !== selectedPgnPath) void selectPgnNode(target);
  };
  const downloadPgn = () => {
    if (!currentPgn?.trim()) { feedback.info('PGN', 'No hay PGN para descargar'); return; }
    try {
      const content = exportClassroomPgn(currentPgn);
      const blob = new Blob([content], { type: 'text/plain;charset=utf-8' });
      const url = URL.createObjectURL(blob);
      const anchor = document.createElement('a');
      anchor.href = url;
      anchor.download = classroomPgnFilename();
      document.body.appendChild(anchor);
      anchor.click();
      setTimeout(() => { anchor.remove(); URL.revokeObjectURL(url); }, 0);
    } catch (error) {
      feedback.error('No se pudo exportar el PGN', error instanceof Error ? error.message : 'El PGN actual no es válido.');
    }
  };
  const livePgnPanel = livePanelTarget && createPortal(
    <section className={`classroom-live-pgn-panel${fullScreen ? " is-board-fullscreen" : ""}`} aria-label="Movimientos del aula">
      <header>
        <strong>Movimientos</strong>
        <button type="button" disabled={submitting || !currentPgn?.trim()} onClick={downloadPgn}><FontAwesomeIcon icon={faDownload} /> Exportar PGN</button>
      </header>
      {analysisEnabled && !readOnly && isClassroomMode && <ClassroomAnalysisPanel fen={game.fen()} />}
      <div className="classroom-live-pgn-moves">
        {parsedPgn?.tree.children.length
          ? <ol>{parsedPgn.tree.children.map((node, index) => <ClassroomPgnBranch key={node.path} node={node} selectedPath={selectedPgnPath} mainline={index === 0} onSelect={(item) => { void selectPgnNode(item); }} onContext={onLoadPgn && onSelectPgnNode && !readOnly ? (event, item) => { event.preventDefault(); setPgnContextMenu({ path: item.path, x: event.clientX, y: event.clientY }); } : undefined} />)}</ol>
          : <p>No hay movimientos registrados.</p>}
      </div>
      <nav className="classroom-pgn-navigation" aria-label="Navegación PGN">
        <button type="button" title="Inicio" aria-label="Inicio" disabled={!parsedPgn || submitting || disabled} onClick={() => navigatePgn('first')}><FontAwesomeIcon icon={faAnglesLeft} /></button>
        <button type="button" title="Anterior" aria-label="Anterior" disabled={!parsedPgn || submitting || disabled} onClick={() => navigatePgn('previous')}><FontAwesomeIcon icon={faAngleLeft} /></button>
        <button type="button" title="Siguiente" aria-label="Siguiente" disabled={!parsedPgn || submitting || disabled} onClick={() => navigatePgn('next')}><FontAwesomeIcon icon={faAngleRight} /></button>
        <button type="button" title="Final" aria-label="Final" disabled={!parsedPgn || submitting || disabled} onClick={() => navigatePgn('last')}><FontAwesomeIcon icon={faAnglesRight} /></button>
      </nav>
      <textarea className="sr-only" aria-label="FEN actual" readOnly value={game.fen()} />
    </section>,
    livePanelTarget,
  );
  useEffect(() => {
    const canNavigateTree = Boolean(parsedPgn?.tree.children.length) && !readOnly && Boolean(onSelectPgnNode);
    if ((!canNavigateTree && !isClassroomReplay) || pendingPromotion || annotationMode || positionEditing) return;
    const onKeyDown = (event: KeyboardEvent) => {
      const action = replayKeyboardAction(event);
      if (!action) return;
      if (canNavigateTree) {
        if (submitting || disabled || !parsedPgn) return;
        event.preventDefault();
        event.stopImmediatePropagation();
        const target = navigateClassroomPgnNode(parsedPgn.tree, selectedPgnPath, action);
        if (target.path !== selectedPgnPath) void selectPgnNode(target);
        return;
      }
      event.preventDefault();
      event.stopImmediatePropagation();
      setHistoryPly((current) => {
        const next = replayPlyAfterKeyboardAction(current, positionHistory.length - 1, action);
        if (next !== current) {
          setGame(createChessPosition(positionHistory[next]));
          setSelected(null);
          setPendingPromotion(null);
        }
        return next;
      });
    };
    document.addEventListener("keydown", onKeyDown);
    return () => document.removeEventListener("keydown", onKeyDown);
  }, [annotationMode, disabled, isClassroomReplay, onSelectPgnNode, parsedPgn, pendingPromotion, positionEditing, positionHistory, readOnly, selectedPgnPath, submitting]);
  return (
    <section
      className={`practice-game${fullScreen ? ' classroom-board-fullscreen' : ''}${livePanelTargetId ? ' classroom-live-composition' : ''}`}
      aria-label={title}
      aria-busy={submitting}
    >
      <div>
        {playerBand(orientation === 'w' ? 'b' : 'w', false)}
        <div className="classroom-board-stage-slot">
          <SharedChessBoard mode={mode ?? (readOnly ? 'read' : 'classroom')} variant={variant} game={game} orientation={orientation} title={title} selected={selected} legalTargets={positionEditing ? new Set<Square>() : targets} lastMove={positionEditing ? null : lastMove} premove={positionEditing ? null : premove} playerColor={playerColor} opponentPreferences={opponentPreferences} opponentColor={opponentColor} disabled={disabled || (readOnly && !premoveEnabled) || submitting || isReviewingHistory} annotations={positionEditing ? [] : annotations?.annotations} editorPalette={positionEditing ? { selectedPiece: editorPiece, onPieceSelect: selectEditorPiece } : undefined} onAnnotationIntent={!positionEditing && onAddAnnotation && !readOnly ? (annotation) => { void addAnnotation(annotation); } : undefined} onClearTransientAnnotations={!positionEditing && onClearAnnotations && !readOnly ? () => { void clearTransientAnnotations(); } : undefined} onSquareSelect={positionEditing ? editPositionSquare : (square) => { void select(square); }} onSquareDoubleClick={(square) => { if (!positionEditing && premoveEnabled && premoveOrigin === square) onPremoveCancel?.(square); }} onMoveIntent={positionEditing || annotationMode || isReviewingHistory ? undefined : premoveEnabled ? queuePremoveIntent : moveFromIntent} />
        </div>
        {pendingPromotion && <ChessPromotionPicker color={pendingPromotion.color} disabled={submitting} onCancel={cancelPromotion} onSelect={(piece) => {
          if (pendingPromotion.isPremove) {
            onPremoveIntent?.(pendingPromotion.from, pendingPromotion.to, piece);
            cancelPromotion();
            return;
          }
          void submitMove(pendingPromotion.from, pendingPromotion.to, piece);
        }} />}
        {playerBand(orientation, true)}
      </div>
      {showSidePanel && !livePanelTargetId && <aside className="practice-sidepanel">
        <div className="practice-status">
          <div>
            <span>{title}</span>
            <strong>
              {disabled
                ? "Aula cerrada"
                : readOnly
                  ? "Visualización del alumno"
                  : isReviewingHistory
                    ? `Revisando jugada ${historyPly} de ${positionHistory.length - 1}`
                  : submitting
                    ? "Validando jugada…"
                    : positionEditing
                      ? "Editando posición"
                      : `${game.turn() === "w" ? "Blancas" : "Negras"} juegan`}
            </strong>
          </div>
        </div>
        <p>Revisión autoritativa: {currentRevision}</p>
        {parsedPgn && !readOnly
          ? <p aria-live="polite">Secuencia del aula: {selectedPgnNode?.plyIndex ?? 0} de {parsedPgn.mainlineMoves.length}. Usa ← → ↑ ↓ para navegar.</p>
          : isClassroomReplay && <p aria-live="polite">Secuencia del aula: {historyPly} de {positionHistory.length - 1}. Usa ← → ↑ ↓ para navegar.</p>}
        {parsedPgn && !readOnly && <section className="classroom-pgn-tree" aria-label="Árbol de jugadas PGN">
          <strong>Árbol de jugadas</strong>
          <ol>{parsedPgn.tree.children.map((node, index) => <ClassroomPgnBranch key={node.path} node={node} selectedPath={selectedPgnPath} mainline={index === 0} onSelect={(item) => { void selectPgnNode(item); }} onContext={onLoadPgn && onSelectPgnNode && !readOnly ? (event, item) => { event.preventDefault(); setPgnContextMenu({ path: item.path, x: event.clientX, y: event.clientY }); } : undefined} />)}</ol>
          <div className="classroom-pgn-navigation" aria-label="Navegación PGN">
            <button type="button" title="Inicio" aria-label="Inicio" disabled={submitting || disabled} onClick={() => navigatePgn('first')}><FontAwesomeIcon icon={faAnglesLeft} /></button>
            <button type="button" title="Anterior" aria-label="Anterior" disabled={submitting || disabled} onClick={() => navigatePgn('previous')}><FontAwesomeIcon icon={faAngleLeft} /></button>
            <button type="button" title="Siguiente" aria-label="Siguiente" disabled={submitting || disabled} onClick={() => navigatePgn('next')}><FontAwesomeIcon icon={faAngleRight} /></button>
            <button type="button" title="Final" aria-label="Final" disabled={submitting || disabled} onClick={() => navigatePgn('last')}><FontAwesomeIcon icon={faAnglesRight} /></button>
          </div>
          <small>Clic derecho sobre una jugada para administrar su rama.</small>
        </section>}
        {analysisEnabled && !readOnly && isClassroomMode && <ClassroomAnalysisPanel fen={game.fen()} />}
        {onAddAnnotation && !readOnly && (
          <div className="classroom-annotation-tools" aria-label="Herramientas de anotación">
            <strong>Anotaciones compartidas</strong>
            <select aria-label="Color de anotación" value={annotationColor} onChange={(event) => setAnnotationColor(event.target.value)} disabled={disabled || submitting}>
              <option value="red">Rojo</option><option value="green">Verde</option><option value="blue">Azul</option><option value="yellow">Amarillo</option><option value="gold">Dorado</option>
            </select>
            <button className="button button-ghost button-small" type="button" disabled={disabled || submitting} onClick={() => { setAnnotationMode(annotationMode === "Arrow" ? null : "Arrow"); setAnnotationStart(null); }}>Flecha</button>
            <button className="button button-ghost button-small" type="button" disabled={disabled || submitting} onClick={() => { setAnnotationMode(annotationMode === "Square" ? null : "Square"); setAnnotationStart(null); }}>Marcar casilla</button>
            {onClearAnnotations && <button className="button button-ghost button-small" type="button" disabled={disabled || submitting || !annotations?.annotations.length} onClick={() => { void clearAnnotations(); }}>Limpiar</button>}
            {annotationMode && <small>{annotationMode === "Arrow" ? (annotationStart ? "Selecciona el destino de la flecha." : "Selecciona el origen de la flecha.") : "Selecciona una casilla para marcar."}</small>}
            <small>Clic derecho marca una casilla; arrastra con clic derecho para una flecha. Shift: verde, Ctrl: azul, Alt: amarillo, Shift+Ctrl: dorado.</small>
          </div>
        )}
        {annotations?.annotations.length ? (
          <div className="classroom-annotation-list" aria-label="Anotaciones actuales">
            <strong>Anotaciones actuales</strong>
            {annotations.annotations.map((annotation) => (
              <div key={annotation.id}>
                <span>{annotation.kind === "Arrow" ? `Flecha ${annotation.fromSquare} → ${annotation.toSquare}` : `Casilla ${annotation.fromSquare}`} · {annotation.color}</span>
                {onDeleteAnnotation && !readOnly && <button className="button button-ghost button-small" type="button" disabled={disabled || submitting} onClick={() => { void deleteAnnotation(annotation.id); }}>Eliminar</button>}
              </div>
            ))}
          </div>
        ) : null}
        {readOnly && annotations?.annotations.length ? <p>El docente dejó {annotations.annotations.length} anotación(es) sobre el tablero.</p> : null}
        <button
          className="button button-ghost"
          type="button"
          onClick={toggleFullScreen}
          aria-pressed={fullScreen}
        >
          <FontAwesomeIcon icon={fullScreen ? faCompress : faExpand} /> {fullScreen ? 'Salir de pantalla completa' : 'Pant. Completa'}
        </button>
        <button
          className="button button-ghost"
          type="button"
          onClick={toggleOrientation}
          aria-label="Girar tablero"
        >
          Girar
        </button>
        {!readOnly && isClassroomMode && <button
          className={`button button-ghost classroom-analysis-toggle${analysisEnabled ? ' is-selected' : ''}`}
          type="button"
          aria-pressed={analysisEnabled}
          disabled={disabled}
          onClick={() => setAnalysisEnabled(value => !value)}
        >
          <FontAwesomeIcon icon={faChartLine} /> Análisis
        </button>}
        {onLoadFen && !readOnly && <div className="classroom-position-editor-actions" aria-label="Editar posición">
          {!positionEditing
            ? <button className="button button-ghost" type="button" disabled={disabled || submitting} onClick={beginPositionEdit}>Iniciar</button>
            : <>
              <button className={`button button-ghost${editorDeleteMode ? ' is-selected' : ''}`} type="button" aria-pressed={editorDeleteMode} disabled={disabled || submitting} onClick={() => { setEditorDeleteMode((value) => !value); setEditorPiece(null); }}>Borrador</button>
              <button className="button button-ghost" type="button" disabled={disabled || submitting} onClick={clearEditor}>Limpiar</button>
              <button className="button button-ghost" type="button" disabled={disabled || submitting} onClick={restoreEditor}>Reiniciar</button>
              <button className="button button-ghost" type="button" disabled={disabled || submitting} onClick={() => { setEditorConfigDraft(editorConfig); setEditorConfigOpen(true); }}>Configurar</button>
              <button className="button button-green" type="button" disabled={disabled || submitting} onClick={() => { void finishPositionEdit(); }}>Finalizar</button>
            </>}
          <button className="button button-ghost" type="button" disabled={disabled || submitting || positionEditing} onClick={openFenDialog}>Cargar FEN</button>
        </div>}
        {onLoadPgn && !readOnly && <>
          <input ref={pgnFileRef} className="classroom-pgn-file" type="file" accept=".pgn,.txt" aria-label="Archivo PGN" onChange={(event) => { void loadPgnFile(event.target.files?.[0] ?? null); }} />
          <button className="button button-ghost" type="button" disabled={disabled || submitting} onClick={() => pgnFileRef.current?.click()}>Cargar PGN</button>
        </>}
        {isClassroomMode && <button className="button button-ghost" type="button" disabled={submitting} title="Exportar PGN" aria-label="Exportar PGN" onClick={downloadPgn}><FontAwesomeIcon icon={faDownload} /> Exportar PGN</button>}
        <details className="position-details">
          <summary>FEN actual</summary>
          <textarea readOnly value={game.fen()} />
        </details>
      </aside>}
      {livePgnPanel}
      {pgnContextMenu && parsedPgn && <div ref={pgnContextMenuRef} className="classroom-pgn-context" role="menu" style={{ left: pgnContextMenu.x, top: pgnContextMenu.y }} onClick={(event) => event.stopPropagation()}>
        <button type="button" role="menuitem" onClick={() => {
          const parentPath = pgnContextMenu.path.includes('/') ? pgnContextMenu.path.slice(0, pgnContextMenu.path.lastIndexOf('/')) : 'root';
          const parent = findClassroomPgnNode(parsedPgn.tree, parentPath); if (parent) void selectPgnNode(parent); setPgnContextMenu(null);
        }}>Agregar variante</button>
        <button type="button" role="menuitem" onClick={() => { void mutatePgnTree('promote', pgnContextMenu.path); }}>Promover a principal</button>
        <button type="button" role="menuitem" onClick={() => { void mutatePgnTree('delete', pgnContextMenu.path); }}>Eliminar rama</button>
      </div>}
      {fenDialogOpen && <div className="classroom-fen-backdrop" role="presentation" onMouseDown={(event) => { if (event.target === event.currentTarget && !submitting) setFenDialogOpen(false); }}>
        <section className="classroom-fen-dialog" role="dialog" aria-modal="true" aria-labelledby="classroom-fen-title">
          <header><h2 id="classroom-fen-title">FEN</h2></header>
          <div className="classroom-fen-body">
            <label htmlFor="classroom-fen-input">FEN</label>
            <div className="classroom-fen-row">
              <input id="classroom-fen-input" autoFocus value={fenInput} placeholder="Ingresa el FEN" disabled={submitting} onChange={(event) => setFenInput(event.target.value)} />
              <button type="button" title="Copiar FEN" aria-label="Copiar FEN" disabled={submitting} onClick={() => { void copyFenInput(); }}><FontAwesomeIcon icon={faCopy} /></button>
              <button type="button" title="Restaurar FEN actual" aria-label="Restaurar FEN actual" disabled={submitting} onClick={restoreFenInput}><FontAwesomeIcon icon={faRotateLeft} /></button>
            </div>
          </div>
          <footer><button className="button button-ghost" type="button" disabled={submitting} onClick={() => setFenDialogOpen(false)}>Cancelar</button><button className="button button-green" type="button" disabled={submitting} onClick={() => { void loadFen(); }}>{submitting ? 'Cargando…' : 'Aceptar'}</button></footer>
        </section>
      </div>}
      {editorConfigOpen && <div className="classroom-fen-backdrop" role="presentation" onMouseDown={(event) => { if (event.target === event.currentTarget) setEditorConfigOpen(false); }}>
        <section className="classroom-fen-dialog classroom-position-config-dialog" role="dialog" aria-modal="true" aria-labelledby="classroom-position-config-title">
          <header><h2 id="classroom-position-config-title">Configurar tablero</h2></header>
          <div className="classroom-position-config-body">
            <fieldset><legend>Quién mueve</legend><label><input type="radio" name="classroom-editor-turn" checked={editorConfigDraft.turn === 'w'} onChange={() => setEditorConfigDraft((value) => ({ ...value, turn: 'w' }))} /> Blancas</label><label><input type="radio" name="classroom-editor-turn" checked={editorConfigDraft.turn === 'b'} onChange={() => setEditorConfigDraft((value) => ({ ...value, turn: 'b' }))} /> Negras</label></fieldset>
            <fieldset><legend>Enroque</legend><div className="classroom-position-castling-grid"><strong>Blancas</strong><label><input type="checkbox" checked={editorConfigDraft.castling.whiteKing} onChange={(event) => setEditorConfigDraft((value) => ({ ...value, castling: { ...value.castling, whiteKing: event.target.checked } }))} /> O-O</label><label><input type="checkbox" checked={editorConfigDraft.castling.whiteQueen} onChange={(event) => setEditorConfigDraft((value) => ({ ...value, castling: { ...value.castling, whiteQueen: event.target.checked } }))} /> O-O-O</label><strong>Negras</strong><label><input type="checkbox" checked={editorConfigDraft.castling.blackKing} onChange={(event) => setEditorConfigDraft((value) => ({ ...value, castling: { ...value.castling, blackKing: event.target.checked } }))} /> O-O</label><label><input type="checkbox" checked={editorConfigDraft.castling.blackQueen} onChange={(event) => setEditorConfigDraft((value) => ({ ...value, castling: { ...value.castling, blackQueen: event.target.checked } }))} /> O-O-O</label></div></fieldset>
          </div>
          <footer><button className="button button-ghost" type="button" onClick={() => setEditorConfigOpen(false)}>Cancelar</button><button className="button button-green" type="button" onClick={() => { setEditorConfig(editorConfigDraft); setEditorConfigOpen(false); }}>Aceptar</button></footer>
        </section>
      </div>}
    </section>
  );
}
